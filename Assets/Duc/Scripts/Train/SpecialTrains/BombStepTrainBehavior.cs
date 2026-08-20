using UnityEngine;
using TrainSort.Data;
using TrainSort.Train;
using TrainSort.Core;

namespace TrainSort.Train.SpecialTrains
{
    public class BombStepTrainBehavior : ISpecialTrainBehavior
    {
        private TrainCar trainCar;
        private TrainTypeData trainTypeData;
        private int currentStepCount = 0;
        private bool lastOverlayState;
        private int lastRecordedCount = -1;

        public void Initialize(TrainCar trainCar, TrainTypeData trainTypeData)
        {
            this.trainCar = trainCar;
            this.trainTypeData = trainTypeData;
            UpdateVisualState(forceRefresh: true);
        }

        public void UpdateBehavior()
        {
            UpdateVisualState();
        }

        public bool ShouldDisablePathfinding()
        {
            // Bomb trains are moveable, pathfinding is active
            return false;
        }

        public Material GetCurrentMaterial(Material defaultMaterial)
        {
            return defaultMaterial;
        }

        public void OnTrainMoved(Vector2Int newPosition)
        {
            UpdateVisualState();
        }

        public void OnBlockedTap()
        {
        }

        public void SetStepCount(int count)
        {
            currentStepCount = Mathf.Max(0, count);
            Debug.Log($"[BombStep] SetStepCount -> {currentStepCount} for trainCar instanceId={trainCar?.GetInstanceID()}");
            UpdateVisualState(forceRefresh: true);
            
            if (currentStepCount == 1)
            {
                trainCar.TriggerBombExplodeWarning();
            }
        }

        public void DecreaseStepCount(int amount)
        {
            if (amount <= 0)
                return;

            // Guard: if count was never initialized (still 0), do NOT trigger loss
            if (currentStepCount <= 0)
            {
                Debug.LogWarning($"[BombStep] DecreaseStepCount skipped — count not initialized (=0) for trainCar instanceId={trainCar?.GetInstanceID()}");
                return;
            }

            int before = currentStepCount;
            currentStepCount = Mathf.Max(0, currentStepCount - amount);
            Debug.Log($"[BombStep] DecreaseStepCount: {before} -> {currentStepCount} for trainCar instanceId={trainCar?.GetInstanceID()}");
            UpdateVisualState(forceRefresh: true);

            if (currentStepCount == 1 && before > 1)
            {
                trainCar.TriggerBombExplodeWarning();
            }

            if (currentStepCount <= 0)
            {
                Debug.Log("[BombStep] Steps exhausted! Triggering SkipAndLose.");
                trainCar.TriggerBombExplosionSequence(() => {
                    UIManager.Instance?.SkipAndLose();
                });
            }
        }

        private void UpdateVisualState(bool forceRefresh = false)
        {
            if (trainCar == null)
                return;

            // Always display bomb overlay for a bomb step train, as long as it has steps or is active
            bool showOverlay = true;

            if (forceRefresh || showOverlay != lastOverlayState)
            {
                trainCar.SetBombOverlayActive(showOverlay);
                lastOverlayState = showOverlay;
            }

            if (forceRefresh || lastRecordedCount != currentStepCount)
            {
                trainCar.SetBombCountText(currentStepCount);
                lastRecordedCount = currentStepCount;
            }
        }
    }
}
