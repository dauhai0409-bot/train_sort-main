using UnityEngine;
using TrainSort.Data;
using TrainSort.Train;

namespace TrainSort.Train.SpecialTrains
{
    public class KeyTrainBehavior : ISpecialTrainBehavior
    {
        private TrainCar trainCar;
        private TrainTypeData trainTypeData;

        public void Initialize(TrainCar trainCar, TrainTypeData trainTypeData)
        {
            this.trainCar = trainCar;
            this.trainTypeData = trainTypeData;
            
            if (trainCar != null)
            {
                trainCar.SetKeyObjectActive(true);
            }
        }

        public void UpdateBehavior()
        {
            // Key train không cần update gì đặc biệt
        }

        public bool ShouldDisablePathfinding()
        {
            return false;
        }

        public Material GetCurrentMaterial(Material defaultMaterial)
        {
            return defaultMaterial;
        }

        public void OnTrainMoved(Vector2Int newPosition)
        {
            // Key train không cần xử lý gì khi di chuyển
        }

        public void OnBlockedTap()
        {
            // Key train có thể được chọn bình thường
        }

        public bool IsKeyTrain()
        {
            return true;
        }
    }
}

