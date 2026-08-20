using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using TrainSort.Train;

namespace TrainSort.Core
{
    public partial class GridTapHandler
    {
        public void UseShuffleBoost()
        {
            if (BoostManager.Instance == null || !BoostManager.Instance.CanUseShuffle())
            {
                return;
            }

            if (!BoostManager.Instance.UseShuffle())
            {
                return;
            }

            // Play shuffle use sound
            if (AudioManager.Instance != null)
            {
                AudioManager.Instance.PlaySFX("hammer_use"); // Or a specific shuffle sound if available
            }

            if (trainGrid != null)
            {
                trainGrid.ShuffleAllTrains();
            }
        }
    }
}
