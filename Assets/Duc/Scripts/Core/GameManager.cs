using UnityEngine;
using System.Collections;
using System.Collections.Generic;
using TrainSort.Data;
using TrainSort.Train;
using TrainSort.Train.SpecialTrains;

namespace TrainSort.Core
{
    public class GameManager : MonoBehaviour
    {
        [Header("Level Management")]
        [SerializeField] private LevelData currentLevelData;
        
        [Header("References")]
        [SerializeField] private TrainGrid trainGrid;
        [SerializeField] private CameraController cameraController;
        [SerializeField] private TimeManager timeManager;
        [SerializeField] private TrainTypeData[] trainTypeDatabase;

        [Header("Train Prefab")]
        [SerializeField] private GameObject trainCarPrefab;

        private static GameManager instance;
        public static GameManager Instance => instance;
        
        public LevelData CurrentLevelData => currentLevelData;

        private void Awake()
        {
            if (instance == null)
            {
                instance = this;
            }
            else if (instance != this)
            {
                Destroy(gameObject);
                return;
            }
        }

        private void Start()
        {
            Application.targetFrameRate = 60;
            
            LevelLoader levelLoader = FindObjectOfType<LevelLoader>();
            if (levelLoader == null && currentLevelData != null)
            {
                LoadLevel(currentLevelData);
            }
        }

        void Update()
        {
            Application.targetFrameRate = 60;
        }

        public void LoadLevel(LevelData levelData)
        {
            if (levelData == null)
            {
                return;
            }

            currentLevelData = levelData;

            if (trainGrid != null)
            {
                trainGrid.SetGridSize(levelData.gridSize);
                trainGrid.InitializeGrid();
                trainGrid.ApplyInvalidNodes(levelData.invalidNodeIndices);
                trainGrid.ApplyTrackNodes(levelData.trackNodeIndices);
            }

            if (cameraController != null)
            {
                cameraController.ApplyLevelCameraSettings(levelData);
            }

            if (timeManager != null)
            {
                timeManager.CancelActiveFreeze();
                timeManager.ApplyLevelTimeSettings(levelData);
                timeManager.ResetTimer();
            }

            if (AudioManager.Instance != null)
            {
                AudioManager.Instance.PlayDefaultMusic();
            }

            if (UIManager.Instance != null)
            {
                UIManager.Instance.UpdateLevelName();
                UIManager.Instance.ResetGameState();
                UIManager.Instance.QueueMissionPopup();
                if (trainGrid != null)
                {
                    trainGrid.SetContentActive(false);
                }
            }

            ClearAllExistingTrains();
            
            if (SpecialTrainBehaviorManager.Instance != null)
            {
                SpecialTrainBehaviorManager.Instance.ClearAllBehaviors();
            }
            SpawnTrainsFromLevelData(levelData);

            if (TutorialManager.Instance != null)
            {
                TutorialManager.Instance.ShowTutorialForLevelWithDelay(levelData, 3.5f);
            }

            if (AudioManager.Instance != null)
            {
                AudioManager.Instance.PlaySFX("level_start");
            }

            if (UIManager.Instance != null)
            {
                StartCoroutine(DelayedShowMissionPopup());
            }
        }

        private void ClearAllExistingTrains()
        {
            TrainCar[] allTrains = FindObjectsOfType<TrainCar>();
            foreach (TrainCar train in allTrains)
            {
                if (train != null && train.gameObject != null)
                {
                    if (trainGrid != null)
                    {
                        trainGrid.RemoveTrainCar(train);
                    }
                    
                    Destroy(train.gameObject);
                }
            }
        }

        private void SpawnTrainsFromLevelData(LevelData levelData)
        {
            if (trainGrid == null)
            {
                return;
            }

            foreach (var placement in levelData.trainPlacements)
            {
                // spawn all placements (including Rock)
                TrainTypeData trainType = GetTrainTypeData(placement.trainID);
                if (trainType == null)
                {
                    continue;
                }
                SpawnTrainCarFromPlacement(trainType, placement);
            }
        }

        public TrainCar SpawnTrainCar(TrainTypeData trainType, Vector2Int gridPosition, int direction, TrainSpecialType specialType = TrainSpecialType.Normal, int iceBreakCount = 0)
        {
            if (trainCarPrefab == null)
            {
                return null;
            }

            if (trainGrid == null)
            {
                return null;
            }

            GameObject trainObj = Instantiate(trainCarPrefab);
            TrainCar trainCar = trainObj.GetComponent<TrainCar>();
            
            if (trainCar == null)
            {
                trainCar = trainObj.AddComponent<TrainCar>();
            }

            trainCar.Initialize(trainType, gridPosition, direction, specialType);

            if (specialType == TrainSpecialType.Ice && iceBreakCount > 0)
            {
                SpecialTrainBehaviorManager.Instance?.SetIceTrainCount(trainCar, iceBreakCount);
            }
            trainGrid.PlaceTrainCar(trainCar, gridPosition);

            return trainCar;
        }

        private TrainTypeData GetTrainTypeData(int trainID)
        {
            if (trainTypeDatabase == null || trainTypeDatabase.Length == 0)
            {
                return null;
            }

            foreach (var trainType in trainTypeDatabase)
            {
                if (trainType != null && trainType.trainID == trainID)
                {
                    return trainType;
                }
            }

            return null;
        }

        public void ResetCurrentLevelState()
        {
            ClearAllExistingTrains();
            SpecialTrainBehaviorManager.Instance?.ClearAllBehaviors();

            trainGrid?.ClearPathVisualization();
            trainGrid?.ClearDestinationHighlight();
            trainGrid?.ClearSelectedNode();
        }

        private IEnumerator DelayedShowMissionPopup()
        {
            while (UIManager.Instance == null)
            {
                yield return null;
            }

            yield return null;

            UIManager.Instance.ShowMissionPopup();
        }

        private TrainCar SpawnTrainCarFromPlacement(
            TrainTypeData trainType,
            TrainInitialPlacement placement)
        {
            if (trainCarPrefab == null || trainGrid == null)
                return null;

            GameObject trainObj = Instantiate(trainCarPrefab);
            TrainCar trainCar = trainObj.GetComponent<TrainCar>();

            if (trainCar == null)
                trainCar = trainObj.AddComponent<TrainCar>();

            trainCar.Initialize(
                trainType,
                placement.gridPosition,
                placement.direction,
                placement.specialType);

            if (placement.specialType == TrainSpecialType.Ice && placement.iceBreakCount > 0)
            {
                SpecialTrainBehaviorManager.Instance
                    ?.SetIceTrainCount(trainCar, placement.iceBreakCount);
            }

            if (placement.specialType == TrainSpecialType.BombStep && placement.bombStepCount > 0)
            {
                SpecialTrainBehaviorManager.Instance
                    ?.SetBombTrainStepCount(trainCar, placement.bombStepCount);
            }

            trainGrid.PlaceTrainCar(trainCar, placement.gridPosition);
            ApplyOverlayFromPlacement(trainCar, placement);

            return trainCar;
        }
        private void ApplyOverlayFromPlacement(
            TrainCar trainCar,
            TrainInitialPlacement placement)
        {
            if (trainCar == null || placement == null)
                return;

            if (trainCar.QuestionMarkObject != null)
            {
                trainCar.QuestionMarkObject.transform.localRotation =
                    Quaternion.Euler(trainCar.QuestionMarkBaseEuler) *
                    Quaternion.Euler(0f, 0f, -(int)placement.questionMarkDirection * 90f);
            }

            if (trainCar.IceCountLabel != null)
            {
                trainCar.IceCountLabel.transform.localRotation =
                    Quaternion.Euler(trainCar.IceLabelBaseEuler) *
                    Quaternion.Euler(0f, 0f, -(int)placement.iceLabelDirection * 90f);
            }

            if (trainCar.LockOverlayObject != null)
            {
                trainCar.LockOverlayObject.transform.localRotation =
                    Quaternion.Euler(trainCar.LockOverlayBaseEuler) *
                    Quaternion.Euler(0f, -(int)placement.lockOverlayDirection * 90f, 0f);
            }

            if (trainCar.BombCountLabel != null)
            {
                trainCar.BombCountLabel.transform.localRotation =
                    Quaternion.Euler(trainCar.BombLabelBaseEuler) *
                    Quaternion.Euler(0f, 0f, -(int)placement.bombOverlayDirection * 90f);
            }
        }
    }
}

