using UnityEngine;
using System.Collections;

namespace TrainSort.Core
{
    public partial class UIManager
    {
        #region Win/Lose Handling
        private void HandleWin()
        {
            if (gameEnded)
                return;

            gameEnded = true;

            if (timeManager != null)
            {
                timeManager.StopTimer();
                timeManager.CancelActiveFreeze();
            }

            if (freezePanel != null)
                freezePanel.SetActive(false);
            if (freezePanelBackground != null)
                freezePanelBackground.SetActive(false);

            if (losePanel != null)
                losePanel.SetActive(false);

            StartCoroutine(DelayedShowWinPanel());
        }

        private void HandleLose()
        {
            if (gameEnded)
                return;

            gameEnded = true;

            if (timeManager != null)
            {
                timeManager.CancelActiveFreeze();
            }

            if (freezePanel != null)
                freezePanel.SetActive(false);
            if (freezePanelBackground != null)
                freezePanelBackground.SetActive(false);

            if (winPanel != null)
                winPanel.SetActive(false);

            ShowLosePanel();
        }

        private IEnumerator DelayedShowWinPanel()
        {
            yield return new WaitForSeconds(0.5f);
            ShowWinPanel();
        }

        private void ShowWinPanel()
        {
            if (winPanel == null)
                return;

            LevelLoader levelLoader = FindObjectOfType<LevelLoader>();
            if (levelLoader != null)
            {
                int currentLevelIndex = levelLoader.GetCurrentLevelIndex();
                levelLoader.IncrementLevelCount();
            }

            if (AudioManager.Instance != null)
            {
                AudioManager.Instance.PlaySFX("win");
            }

            if (effectManager != null)
            {
                effectManager.ShowPanelPopup(winPanel, winPanelBackground);
            }
            else
            {
                winPanel.SetActive(true);
                if (winPanelBackground != null)
                    winPanelBackground.SetActive(true);
            }
        }

        private void ShowLosePanel()
        {
            if (losePanel == null)
                return;

            HideKeepPlayingPanel();

            if (AudioManager.Instance != null)
            {
                AudioManager.Instance.PlaySFX("lose");
            }

            if (effectManager != null)
            {
                effectManager.ShowPanelPopup(losePanel, losePanelBackground);
            }
            else
            {
                losePanel.SetActive(true);
                if (losePanelBackground != null)
                    losePanelBackground.SetActive(true);
            }
        }

        #region Keep Playing Panel
        private void ShowKeepPlayingPanel()
        {
            if (keepPlayingPanel == null)
            {
                HandleLose();
                return;
            }

            keepPlayingPanelShown = true;
            if (timeManager != null)
            {
                timeManager.StopTimer();
                timeManager.CancelActiveFreeze();
            }

            if (freezePanel != null)
                freezePanel.SetActive(false);
            if (freezePanelBackground != null)
                freezePanelBackground.SetActive(false);

            if (winPanel != null)
                winPanel.SetActive(false);
            if (losePanel != null)
                losePanel.SetActive(false);

            if (AudioManager.Instance != null)
            {
                AudioManager.Instance.PlaySFX("keep_playing_show");
            }

            if (effectManager != null)
            {
                effectManager.ShowPanelPopup(keepPlayingPanel, keepPlayingPanelBackground);
            }
            else
            {
                keepPlayingPanel.SetActive(true);
                if (keepPlayingPanelBackground != null)
                    keepPlayingPanelBackground.SetActive(true);
            }
        }

        private void HideKeepPlayingPanel()
        {
            if (keepPlayingPanel == null)
                return;

            keepPlayingPanelShown = false;

            keepPlayingPanel.SetActive(false);
            keepPlayingPanelBackground.SetActive(false);
        }

        public void BuyTimeWithCoins()
        {
            if (coinManager == null)
            {
                coinManager = CoinManager.Instance;
            }

            if (coinManager == null)
            {
                SkipAndLose();
                return;
            }

            if (!coinManager.HasEnoughCoins(coinCostForTime))
            {
                return;
            }

            if (!coinManager.SpendCoins(coinCostForTime))
            {
                return;
            }

            if (timeManager != null)
            {
                timeManager.AddTime(additionalTimeAmount);
                timeManager.StartTimer();
            }

            if (AudioManager.Instance != null)
            {
                AudioManager.Instance.PlaySFX("boost_purchase");
            }

            HideKeepPlayingPanel();
        }

        public void SkipAndLose()
        {
            HideKeepPlayingPanel();
            HandleLose();
        }
        #endregion
        #endregion
    }
}

