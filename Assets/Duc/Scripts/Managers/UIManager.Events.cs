using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace TrainSort.Core
{
    public partial class UIManager
    {
        #region Time Manager Events
        private void OnTimeChanged(float currentTime)
        {
            UpdateTimeDisplay();

            if (currentTime > timeWarningThreshold)
            {
                timeWarningPlayed = false;
                StopTimeWarningLoop();
            }
            else if (currentTime > 0f && !timeWarningPlayed)
            {
                StartTimeWarningLoop();
                timeWarningPlayed = true;
            }
        }

        private void OnTimeUp()
        {
            StopTimeWarningLoop();
            if (!gameEnded && !keepPlayingPanelShown)
            {
                ShowKeepPlayingPanel();
            }
        }

        private void OnTimeFreezeChanged(float remainingFreezeTime)
        {
            UpdateTimeFreezeDisplay(remainingFreezeTime);
        }
        #endregion

        #region Time Warning Loop
        private void StartTimeWarningLoop()
        {
            if (timeWarningCoroutine != null)
                return;

            timeWarningCoroutine = StartCoroutine(TimeWarningLoop());
        }

        private void StopTimeWarningLoop()
        {
            if (timeWarningCoroutine != null)
            {
                StopCoroutine(timeWarningCoroutine);
                timeWarningCoroutine = null;
            }
        }

        private IEnumerator TimeWarningLoop()
        {
            while (true)
            {
                if (gameEnded || timeManager == null)
                {
                    break;
                }

                float remaining = timeManager.CurrentTime;
                if (remaining <= 0f)
                {
                    break;
                }

                if (remaining > timeWarningThreshold)
                {
                    break;
                }

                if (AudioManager.Instance != null)
                {
                    AudioManager.Instance.PlaySFX("time_warning");
                }

                yield return new WaitForSeconds(timeWarningInterval);
            }

            timeWarningCoroutine = null;
        }
        #endregion

        #region Boost Manager Events
        private void OnFreezeCountChanged(int freezeCount)
        {
            UpdateFreezeCountDisplay(freezeCount);
        }

        private void OnHammerCountChanged(int hammerCount)
        {
            UpdateHammerCountDisplay(hammerCount);
        }

        private void OnShuffleCountChanged(int shuffleCount)
        {
            UpdateShuffleCountDisplay(shuffleCount);
        }
        #endregion
    }
}

