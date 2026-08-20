using UnityEngine;
using TrainSort.Data;
using TrainSort.Train;

namespace TrainSort.Train.SpecialTrains
{
    public class RockTrainBehavior : ISpecialTrainBehavior
    {
        private TrainCar trainCar;
        private TrainTypeData trainTypeData;
        private Material rockMaterial;
        private Material originalMaterial;

        public void Initialize(TrainCar trainCar, TrainTypeData trainTypeData)
        {
            this.trainCar = trainCar;
            this.trainTypeData = trainTypeData;
            this.originalMaterial = trainTypeData?.trainMaterial;

            // Chỉ dùng rockMaterial, nếu null thì fallback về trainMaterial
            rockMaterial = trainTypeData?.rockMaterial ?? originalMaterial;
        }

        public void UpdateBehavior()
        {
            // No per-frame logic needed for Rock train
        }

        // CHANGED: Rock train luôn chặn (không cho cluster di chuyển về tunnel)
        public bool ShouldDisablePathfinding()
        {
            return true;
        }

        public Material GetCurrentMaterial(Material defaultMaterial)
        {
            // Trả về duy nhất rockMaterial (hoặc trainMaterial nếu rockMaterial không được set)
            return rockMaterial ?? originalMaterial ?? defaultMaterial;
        }

        public void OnTrainMoved(Vector2Int newPosition)
        {
            // No special move handling
        }

        public void OnBlockedTap()
        {
            // Rock train can be tapped/selected like normal (no special reaction)
        }
    }
}
