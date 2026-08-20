using System.Collections;
using UnityEngine;
using TrainSort.Data;
using TrainSort.Train;
using TrainSort.Core;

namespace TrainSort.Train.SpecialTrains
{
    public class IceTrainBehavior : ISpecialTrainBehavior
    {
        private TrainCar trainCar;
        private TrainTypeData trainTypeData;
        private int currentBreakCount;
        private bool lastOverlayState;
        private int lastRecordedCount = -1;

        public void Initialize(TrainCar trainCar, TrainTypeData trainTypeData)
        {
            this.trainCar = trainCar;
            this.trainTypeData = trainTypeData;
            currentBreakCount = 0;
            UpdateVisualState(forceRefresh: true);
        }

        public void UpdateBehavior()
        {
            UpdateVisualState();
        }

        public bool ShouldDisablePathfinding()
        {
            return currentBreakCount > 0;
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
            // Ice trains ignore taps while frozen; thaw progress is handled elsewhere.
            // Play ice tap sound when tapping frozen train
            if (currentBreakCount > 0 && AudioManager.Instance != null)
            {
                AudioManager.Instance.PlaySFX("ice_tap");
            }
        }

        public void DecreaseIceCount(int amount)
        {
            if (amount <= 0)
                return;

            int previousCount = currentBreakCount;
            currentBreakCount = Mathf.Max(0, currentBreakCount - amount);

            if (currentBreakCount != previousCount)
            {
                UpdateVisualState(forceRefresh: true);

                if (previousCount > 0 && currentBreakCount <= 0)
                {
                    // Play ice break sound
                    if (AudioManager.Instance != null)
                    {
                        AudioManager.Instance.PlaySFX("ice_break");
                    }
                }
                else if (currentBreakCount > 0)
                {
                    // Play ice tap sound (partial break)
                    if (AudioManager.Instance != null)
                    {
                        AudioManager.Instance.PlaySFX("ice_tap");
                    }
                }
            }
        }

        public void SetIceCount(int newCount)
        {
            int clamped = Mathf.Max(0, newCount);
            if (clamped == currentBreakCount)
                return;

            currentBreakCount = clamped;
            UpdateVisualState(forceRefresh: true);

            // Không tự động bật panel mua Ice Boost khi hết băng nữa
        }

        public void OnTunnelClusterDelivered()
        {
            if (currentBreakCount <= 0)
                return;

            DecreaseIceCount(1);
        }

        private void UpdateVisualState(bool forceRefresh = false)
        {
            if (trainCar == null)
                return;

            bool frozen = ShouldDisablePathfinding();
            bool wasFrozen = lastOverlayState;
            
            if (forceRefresh || frozen != lastOverlayState)
            {
                trainCar.SetIceOverlayActive(frozen);
                lastOverlayState = frozen;
                
                // Nếu băng vừa bị phá (chuyển từ frozen về không frozen), chạy particle và check cluster
                if (wasFrozen && !frozen)
                {
                    trainCar.PlayIceBreakParticle();
                    
                    // Tự động check cluster sau khi rã băng để di chuyển về tunnel nếu đủ 4 train
                    if (trainCar != null)
                    {
                        GridTapHandler gridTapHandler = Object.FindObjectOfType<GridTapHandler>();
                        if (gridTapHandler != null)
                        {
                            gridTapHandler.StartCoroutine(gridTapHandler.DelayedCheckTunnelAfterMovement());
                        }
                    }
                }
            }

            if (forceRefresh || lastRecordedCount != currentBreakCount)
            {
                trainCar.SetIceCountText(currentBreakCount);
                lastRecordedCount = currentBreakCount;
            }
        }

    }
}

