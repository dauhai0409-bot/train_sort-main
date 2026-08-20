using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using TrainSort.Data;
using TrainSort.Train;
using TrainSort.Level;

namespace TrainSort.Train.SpecialTrains
{
    public class SpecialTrainBehaviorManager : MonoBehaviour
    {
        #region Singleton
        private static SpecialTrainBehaviorManager instance;
        public static SpecialTrainBehaviorManager Instance
        {
            get
            {
                // Do NOT auto-create — prevents spawning GameObjects during OnDestroy (scene teardown leak)
                if (instance == null)
                {
                    instance = FindObjectOfType<SpecialTrainBehaviorManager>();
                }
                return instance;
            }
        }
        #endregion

        #region Fields
        private readonly Dictionary<int, ISpecialTrainBehavior> trainBehaviors = new Dictionary<int, ISpecialTrainBehavior>();
        private readonly Dictionary<int, TrainCar> trainCars = new Dictionary<int, TrainCar>();
        private readonly Dictionary<int, IceTrainBehavior> iceTrainBehaviors = new Dictionary<int, IceTrainBehavior>();
        private readonly Dictionary<int, LockTrainBehavior> lockTrainBehaviors = new Dictionary<int, LockTrainBehavior>();
        private readonly Dictionary<int, BombStepTrainBehavior> bombStepTrainBehaviors = new Dictionary<int, BombStepTrainBehavior>();
        private TrainGrid trainGrid;
        
        private bool isProcessingClusterDelivery = false;
        #endregion

        #region Unity Lifecycle
        private void Awake()
        {
            InitializeSingleton();
        }

        private void Start()
        {
            InitializeTrainGrid();
        }

        private void Update()
        {
            UpdateAllBehaviors();
        }

        private void InitializeSingleton()
        {
            if (instance == null)
            {
                instance = this;
                // No DontDestroyOnLoad — manager is per-scene, recreated with each scene load
            }
            else if (instance != this)
            {
                Destroy(gameObject);
            }
        }

        private void OnDestroy()
        {
            if (instance == this)
            {
                instance = null;
            }
        }

        private void InitializeTrainGrid()
        {
            trainGrid = FindObjectOfType<TrainGrid>();
        }

        private void UpdateAllBehaviors()
        {
            foreach (var kvp in trainBehaviors)
            {
                if (kvp.Value != null)
                {
                    kvp.Value.UpdateBehavior();
                }
            }
        }
        #endregion

        #region Train Registration
        public void RegisterTrain(TrainCar trainCar, TrainTypeData trainTypeData, TrainSpecialType specialType = TrainSpecialType.Normal)
        {
            if (!ValidateRegistration(trainCar, trainTypeData))
                return;
            
            int instanceId = trainCar.GetInstanceID();
            
            if (trainBehaviors.ContainsKey(instanceId))
            {
                UnregisterTrain(trainCar);
            }
            
            ISpecialTrainBehavior behavior = CreateBehaviorIfNeeded(trainTypeData, specialType, trainCar);
            
            trainCars[instanceId] = trainCar;
            if (behavior != null)
            {
                trainBehaviors[instanceId] = behavior;
                TrackSpecialBehavior(instanceId, behavior);
            }
        }

        private bool ValidateRegistration(TrainCar trainCar, TrainTypeData trainTypeData)
        {
            return trainCar != null;
        }

        private ISpecialTrainBehavior CreateBehaviorIfNeeded(TrainTypeData trainTypeData, TrainSpecialType specialType, TrainCar trainCar)
        {
            if (trainTypeData == null)
                return null;
            
            if (!SpecialTrainBehaviorFactory.HasBehavior(specialType))
                return null;
            
            ISpecialTrainBehavior behavior = SpecialTrainBehaviorFactory.CreateBehavior(specialType);
            if (behavior != null)
            {
                behavior.Initialize(trainCar, trainTypeData);
            }
            
            return behavior;
        }

        public void UnregisterTrain(TrainCar trainCar)
        {
            if (trainCar == null)
                return;
            
            int instanceId = trainCar.GetInstanceID();
            if (trainBehaviors.Remove(instanceId))
            {
                UntrackSpecialBehavior(instanceId);
            }
            trainCars.Remove(instanceId);
        }
        #endregion

        #region Behavior Access
        public ISpecialTrainBehavior GetBehavior(TrainCar trainCar)
        {
            if (trainCar == null)
                return null;
            
            int instanceId = trainCar.GetInstanceID();
            trainBehaviors.TryGetValue(instanceId, out ISpecialTrainBehavior behavior);
            return behavior;
        }

        public bool ShouldDisablePathfinding(TrainCar trainCar)
        {
            ISpecialTrainBehavior behavior = GetBehavior(trainCar);
            if (behavior == null)
                return false;

            // Rock trains should remain selectable/movable (do not disable pathfinding here)
            // but they still act as blockers for cluster delivery logic elsewhere.
            if (behavior is RockTrainBehavior)
                return false;

            return behavior.ShouldDisablePathfinding();
        }

        public Material GetCurrentMaterial(TrainCar trainCar, Material defaultMaterial)
        {
            ISpecialTrainBehavior behavior = GetBehavior(trainCar);
            if (behavior != null)
            {
                return behavior.GetCurrentMaterial(defaultMaterial);
            }
            return defaultMaterial;
        }

        public bool HandleBlockedTap(TrainCar trainCar)
        {
            ISpecialTrainBehavior behavior = GetBehavior(trainCar);
            if (behavior == null)
                return false;

            behavior.OnBlockedTap();
            return true;
        }

        public bool ReduceIceTrainCount(TrainCar trainCar, int amount = 1)
        {
            if (GetBehavior(trainCar) is IceTrainBehavior iceBehavior)
            {
                iceBehavior.DecreaseIceCount(amount);
                return true;
            }

            return false;
        }

        public bool SetIceTrainCount(TrainCar trainCar, int newCount)
        {
            if (GetBehavior(trainCar) is IceTrainBehavior iceBehavior)
            {
                iceBehavior.SetIceCount(newCount);
                return true;
            }

            return false;
        }

        public bool SetBombTrainStepCount(TrainCar trainCar, int count)
        {
            if (GetBehavior(trainCar) is BombStepTrainBehavior bombBehavior)
            {
                bombBehavior.SetStepCount(count);
                return true;
            }
            return false;
        }

        public void OnMoveActionCompleted(TrainCar trainCar)
        {
            if (trainCar == null)
                return;

            if (GetBehavior(trainCar) is BombStepTrainBehavior bombBehavior)
            {
                bombBehavior.DecreaseStepCount(1);
            }
        }

        public void OnTunnelClusterDelivered(List<TrainCar> deliveredTrains = null)
        {
            int keyTrainCount = 0;
            if (deliveredTrains != null)
            {
                foreach (var train in deliveredTrains)
                {
                    if (train != null)
                    {
                        ISpecialTrainBehavior behavior = GetBehavior(train);
                        if (behavior is KeyTrainBehavior)
                        {
                            keyTrainCount++;
                        }
                    }
                }
            }

            if (keyTrainCount > 0)
            {
                UnlockLockTrains(keyTrainCount);
            }

            if (isProcessingClusterDelivery)
                return;
            
            isProcessingClusterDelivery = true;
            
            try
            {
                foreach (var iceBehavior in iceTrainBehaviors.Values)
                {
                    if (iceBehavior != null)
                    {
                        iceBehavior.OnTunnelClusterDelivered();
                    }
                }
            }
            finally
            {
                StartCoroutine(ResetClusterDeliveryFlag());
            }
        }
        
        private IEnumerator ResetClusterDeliveryFlag()
        {
            yield return new WaitForSeconds(1f);
            isProcessingClusterDelivery = false;
        }

        private void UnlockLockTrains(int unlockCount)
        {
            if (unlockCount <= 0)
                return;

            int unlocked = 0;
            foreach (var lockBehavior in lockTrainBehaviors.Values)
            {
                if (unlocked >= unlockCount)
                    break;

                if (lockBehavior != null && lockBehavior.IsLocked())
                {
                    lockBehavior.Unlock();
                    unlocked++;
                }
            }
        }

        private void TrackSpecialBehavior(int instanceId, ISpecialTrainBehavior behavior)
        {
            if (behavior is IceTrainBehavior iceBehavior)
            {
                iceTrainBehaviors[instanceId] = iceBehavior;
            }
            else if (behavior is LockTrainBehavior lockBehavior)
            {
                lockTrainBehaviors[instanceId] = lockBehavior;
            }
            else if (behavior is BombStepTrainBehavior bombBehavior)
            {
                bombStepTrainBehaviors[instanceId] = bombBehavior;
            }
        }

        private void UntrackSpecialBehavior(int instanceId)
        {
            iceTrainBehaviors.Remove(instanceId);
            lockTrainBehaviors.Remove(instanceId);
            bombStepTrainBehaviors.Remove(instanceId);
        }
        #endregion

        #region Train Movement Events
        public void OnTrainMoved(TrainCar trainCar, Vector2Int newPosition)
        {
            if (trainCar == null)
                return;
            
            ISpecialTrainBehavior behavior = GetBehavior(trainCar);
            if (behavior != null)
            {
                behavior.OnTrainMoved(newPosition);
            }
            
            UpdateNearbyHiddenTrains(newPosition);
            
            Vector2Int oldPosition = trainCar.CurrentGridPosition;
            if (oldPosition != newPosition)
            {
                UpdateNearbyHiddenTrains(oldPosition);
            }
        }

        private void UpdateNearbyHiddenTrains(Vector2Int position)
        {
            if (trainGrid == null)
                return;
            
            Vector2Int[] offsets = { Vector2Int.up, Vector2Int.down, Vector2Int.left, Vector2Int.right };
            
            foreach (var offset in offsets)
            {
                Vector2Int neighborPos = position + offset;
                TrainCar neighborTrain = trainGrid.GetTrainCarAt(neighborPos);
                
                if (neighborTrain != null)
                {
                    UpdateHiddenTrainBehavior(neighborTrain);
                }
            }
        }

        private void UpdateHiddenTrainBehavior(TrainCar train)
        {
            ISpecialTrainBehavior behavior = GetBehavior(train);
            if (behavior is HiddenTrainBehavior hiddenBehavior)
            {
                hiddenBehavior.UpdateBehavior();
            }
        }
        #endregion

        #region Utility
        public void ClearAllBehaviors()
        {
            trainBehaviors.Clear();
            trainCars.Clear();
            iceTrainBehaviors.Clear();
            lockTrainBehaviors.Clear();
        }

        public int GetActiveBehaviorCount()
        {
            return trainBehaviors.Count;
        }
        #endregion
    }
}
