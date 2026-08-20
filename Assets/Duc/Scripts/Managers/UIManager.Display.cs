using UnityEngine;
using TMPro;

namespace TrainSort.Core
{
    public partial class UIManager
    {
        #region Train Count Display
        public void UpdateTrainCount()
        {
            UpdateMaxTrainCountFromLevelData();

            if (maxTrainCount <= 0)
                return;

            currentTrainCount = Mathf.Clamp(currentTrainCount, 0, maxTrainCount);

            if (!gameEnded && currentTrainCount >= maxTrainCount)
                HandleWin();

            UpdateTrainCountText();
            UpdateMaxTrainCountText();
        }

        private void UpdateMaxTrainCountFromLevelData()
        {
            if (gameManager != null && gameManager.CurrentLevelData != null)
            {
                int newMaxTrainCount = 0;
                var placements = gameManager.CurrentLevelData.trainPlacements;
                if (placements != null)
                {
                    for (int i = 0; i < placements.Count; i++)
                    {
                        var p = placements[i];
                        if (p != null && p.specialType != TrainSort.Train.SpecialTrains.TrainSpecialType.Rock)
                            newMaxTrainCount++;
                    }
                }

                if (newMaxTrainCount != maxTrainCount)
                {
                    maxTrainCount = newMaxTrainCount;
                    currentTrainCount = 0;
                }
            }
        }

        private void UpdateTrainCountText()
        {
            string trainCountStr = $"{currentTrainCount}/{maxTrainCount}";

            if (trainCountStr != lastTrainCountString)
            {
                lastTrainCountString = trainCountStr;
                SetText(trainCountText, trainCountStr);
            }
        }

        private void UpdateMaxTrainCountText()
        {
            string maxTrainStr = $"Sort {maxTrainCount} Bogies";

            if (maxTrainStr != lastMaxTrainCountString)
            {
                lastMaxTrainCountString = maxTrainStr;
                SetText(maxTrainCountText, maxTrainStr);
            }
        }
        #endregion

        #region Time Display
        public void UpdateTimeDisplay()
        {
            UpdateTimeText();
            UpdateTimeFillAmount();
        }

        private void UpdateTimeText()
        {
            string timeStr = GetTimeString();

            if (timeStr != lastTimeString)
            {
                lastTimeString = timeStr;
                SetText(timeText, timeStr);
            }
        }

        private void UpdateTimeFillAmount()
        {
            if (timeFillImage == null || timeManager == null)
                return;

            float currentTime = timeManager.CurrentTime;
            float timeLimit = timeManager.TimeLimit;

            if (timeLimit <= 0f)
            {
                timeFillImage.fillAmount = 1f;
                return;
            }

            float fillAmount = Mathf.Clamp01(currentTime / timeLimit);
            timeFillImage.fillAmount = fillAmount;
        }

        private string GetTimeString()
        {
            if (timeManager == null)
                return "-";

            float currentTime = timeManager.CurrentTime;
            float timeLimit = timeManager.TimeLimit;

            if (timeLimit <= 0f)
                return "∞";

            int totalSeconds = Mathf.CeilToInt(Mathf.Max(0f, currentTime));
            int minutes = totalSeconds / 60;
            int seconds = totalSeconds % 60;
            return $"{minutes:D2}:{seconds:D2}";
        }
        #endregion

        #region Freeze Display
        private void UpdateTimeFreezeDisplay(float remainingFreezeTime)
        {
            if (timeManager == null)
                return;

            bool shouldShowFreeze = timeManager.IsFreezing && timeManager.TotalFreezeTime > 0f;

            UpdateTimeFreezeSlider(shouldShowFreeze, remainingFreezeTime);

            if (shouldShowFreeze)
                ShowFreezePanel();
            else
                HideFreezePanel();
        }

        private void UpdateTimeFreezeSlider(bool shouldShow, float remainingFreezeTime)
        {
            if (timeFreezeSlider == null)
                return;

            if (shouldShow)
            {
                if (!timeFreezeSlider.gameObject.activeSelf)
                    timeFreezeSlider.gameObject.SetActive(true);

                float normalizedValue = remainingFreezeTime / timeManager.TotalFreezeTime;
                timeFreezeSlider.value = Mathf.Clamp01(normalizedValue);
            }
            else
            {
                if (timeFreezeSlider.gameObject.activeSelf)
                    timeFreezeSlider.gameObject.SetActive(false);
            }
        }

        private void ShowFreezePanel()
        {
            if (freezePanel == null)
                return;

            if (!freezePanel.activeSelf)
            {
                freezePanel.SetActive(true);
                if (freezePanelBackground != null)
                    freezePanelBackground.SetActive(true);
            }
        }

        private void HideFreezePanel()
        {
            if (freezePanel == null)
                return;

            if (freezePanel.activeSelf)
            {
                freezePanel.SetActive(false);
                if (freezePanelBackground != null)
                    freezePanelBackground.SetActive(false);
            }
        }
        #endregion

        #region Boost Count Display
        private void UpdateFreezeCountDisplay(int freezeCount)
        {
            string freezeCountStr = freezeCount == 0 ? "+" : freezeCount.ToString();

            if (freezeCountStr != lastFreezeCountString)
            {
                lastFreezeCountString = freezeCountStr;
                SetText(freezeCountText, freezeCountStr);
            }
        }

        private void UpdateHammerCountDisplay(int hammerCount)
        {
            string hammerCountStr = hammerCount == 0 ? "+" : hammerCount.ToString();

            if (hammerCountStr != lastHammerCountString)
            {
                lastHammerCountString = hammerCountStr;
                SetText(hammerCountText, hammerCountStr);
            }
        }

        private void UpdateShuffleCountDisplay(int shuffleCount)
        {
            string shuffleCountStr = shuffleCount == 0 ? "+" : shuffleCount.ToString();

            if (shuffleCountStr != lastShuffleCountString)
            {
                lastShuffleCountString = shuffleCountStr;
                SetText(shuffleCountText, shuffleCountStr);
            }
        }
        #endregion
    }
}

