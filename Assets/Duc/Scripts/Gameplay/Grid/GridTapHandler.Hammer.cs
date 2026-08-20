using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using TrainSort.Train;
using TrainSort.Train.SpecialTrains;

namespace TrainSort.Core
{
    public partial class GridTapHandler
    {
        [Header("Hammer Boost Settings")]
        [Tooltip("Bật/tắt chế độ hammer boost")]
        [SerializeField] private bool hammerBoostEnabled = false;
        [SerializeField] private GameObject hammerPanelObject;

        private bool isHammerModeActive = false;
        // Ngăn người dùng bật liên tiếp khi chưa chọn train hoặc đang phá hủy
        private bool hammerAwaitingTarget = false;
        private bool hammerActionInProgress = false;

        public void SetHammerBoostMode(bool enabled)
        {
            if (enabled)
            {
                if (hammerAwaitingTarget || hammerActionInProgress)
                {
                    // Đang chờ target hoặc đang chạy hammer, bỏ qua lần bật thêm
                    return;
                }

                if (BoostManager.Instance == null || !BoostManager.Instance.CanUseHammer())
                {
                    hammerBoostEnabled = false;
                    isHammerModeActive = false;
                    hammerAwaitingTarget = false;
                    hammerActionInProgress = false;
                    UpdateHammerPanelState(false);
                    return;
                }

                if (!BoostManager.Instance.UseHammer())
                {
                    hammerBoostEnabled = false;
                    isHammerModeActive = false;
                    hammerAwaitingTarget = false;
                    hammerActionInProgress = false;
                    UpdateHammerPanelState(false);
                    return;
                }

                hammerAwaitingTarget = true;

                // Play hammer use sound
                if (AudioManager.Instance != null)
                {
                    AudioManager.Instance.PlaySFX("hammer_use");
                }
            }

            hammerBoostEnabled = enabled;
            isHammerModeActive = enabled;
            if (!enabled)
            {
                hammerAwaitingTarget = false;
                // hammerActionInProgress được reset khi coroutine hoàn tất
            }
            UpdateHammerPanelState(enabled);
        }

        public bool IsHammerModeActive => isHammerModeActive && hammerBoostEnabled;

        private bool HandleHammerTrainSelection(TrainCar targetTrain)
        {
            if (!hammerBoostEnabled || !isHammerModeActive)
                return false;

            if (targetTrain == null)
                return false;

            hammerAwaitingTarget = false;
            hammerActionInProgress = true;
            StartCoroutine(DestroyAllTrainsWithSameIDCoroutine(targetTrain, () =>
            {
                hammerActionInProgress = false;
                SetHammerBoostMode(false);
            }));

            return true;
        }

        private IEnumerator DestroyAllTrainsWithSameIDCoroutine(TrainCar targetTrain, System.Action onComplete = null)
        {
            if (targetTrain == null || trainGrid == null)
            {
                onComplete?.Invoke();
                yield break;
            }

            int targetTrainID = targetTrain.TrainID;
            List<TrainCar> trainsToDestroy = new List<TrainCar>();

            TrainCar[] allTrainsInScene = Object.FindObjectsOfType<TrainCar>();
            foreach (TrainCar train in allTrainsInScene)
            {
                if (train != null && train.TrainID == targetTrainID && train.gameObject.activeSelf)
                {
                    trainsToDestroy.Add(train);
                }
            }

            if (trainsToDestroy.Count == 0)
            {
                onComplete?.Invoke();
                yield break;
            }

            int completedAnimations = 0;
            int totalAnimations = 0;

            foreach (TrainCar train in trainsToDestroy)
            {
                if (train == null || !train.gameObject.activeSelf)
                    continue;

                totalAnimations++;
                train.PlayHammerAnimation(() =>
                {
                    completedAnimations++;
                });
            }

            if (totalAnimations > 0)
            {
                while (completedAnimations < totalAnimations)
                {
                    yield return null;
                }
            }

            List<TrainCar> destroyedTrains = new List<TrainCar>();
            foreach (TrainCar train in trainsToDestroy)
            {
                if (train == null || !train.gameObject.activeSelf)
                    continue;

                trainGrid.RemoveTrainCar(train);

                train.gameObject.SetActive(false);
                destroyedTrains.Add(train);
            }

            if (destroyedTrains.Count > 0 && UIManager.Instance != null)
            {
                UIManager.Instance.OnTrainEnteredTunnel(destroyedTrains.Count);
            }

            if (destroyedTrains.Count > 0)
            {
                SpecialTrainBehaviorManager.Instance?.OnTunnelClusterDelivered(destroyedTrains);
            }

            selectionManager?.ClearAllSelections();
            trainGrid?.ClearPathVisualization();

            CheckAndMoveTrainsToTunnel();

            onComplete?.Invoke();
        }

        private void UpdateHammerPanelState(bool active)
        {
            if (hammerPanelObject != null)
            {
                hammerPanelObject.SetActive(active);
            }
        }
    }
}

