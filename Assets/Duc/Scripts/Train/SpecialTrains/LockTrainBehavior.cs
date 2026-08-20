using System.Collections;
using UnityEngine;
using TrainSort.Data;
using TrainSort.Train;
using TrainSort.Core;

namespace TrainSort.Train.SpecialTrains
{
    public class LockTrainBehavior : ISpecialTrainBehavior
    {
        private TrainCar trainCar;
        private TrainTypeData trainTypeData;
        private bool isLocked = true;
        private bool lastLockedState = true;
        private bool unlockingInProgress = false;

        public void Initialize(TrainCar trainCar, TrainTypeData trainTypeData)
        {
            this.trainCar = trainCar;
            this.trainTypeData = trainTypeData;
            isLocked = true;
            UpdateVisualState(forceRefresh: true);
        }

        public void UpdateBehavior()
        {
            UpdateVisualState();
        }

        public bool ShouldDisablePathfinding()
        {
            return isLocked;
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
            // Lock trains ignore taps while locked
        }

        public void Unlock()
        {
            if (!isLocked || unlockingInProgress)
                return;

            unlockingInProgress = true;

            if (AudioManager.Instance != null)
            {
                AudioManager.Instance.PlaySFX("unlock");
            }

            trainCar.PlayUnlockAnimation(() =>
            {
                if (trainCar != null)
                {
                    trainCar.SetLockOverlayActive(false);
                }

                isLocked = false;
                lastLockedState = false;
                unlockingInProgress = false;

                if (trainCar != null)
                {
                    GridTapHandler gridTapHandler = Object.FindObjectOfType<GridTapHandler>();
                    if (gridTapHandler != null)
                    {
                        gridTapHandler.StartCoroutine(gridTapHandler.DelayedCheckTunnelAfterMovement());
                    }
                }
            });
        }

        public bool IsLocked()
        {
            return isLocked;
        }

        private void UpdateVisualState(bool forceRefresh = false)
        {
            if (trainCar == null)
                return;

            if (unlockingInProgress)
                return;

            bool locked = ShouldDisablePathfinding();
            bool wasLocked = lastLockedState;
            
            if (forceRefresh || locked != lastLockedState)
            {
                if (wasLocked && !locked)
                {
                    lastLockedState = locked;
                }
                else
                {
                    trainCar.SetLockOverlayActive(locked);
                    lastLockedState = locked;

                    if (locked && AudioManager.Instance != null)
                    {
                        AudioManager.Instance.PlaySFX("lock");
                    }
                }
            }
        }

    }
}

