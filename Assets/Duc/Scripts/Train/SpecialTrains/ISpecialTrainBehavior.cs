using UnityEngine;
using TrainSort.Data;
using TrainSort.Train;

namespace TrainSort.Train.SpecialTrains
{
    public interface ISpecialTrainBehavior
    {
        /// <summary>
        /// Khởi tạo behavior với train car
        /// </summary>
        void Initialize(TrainCar trainCar, TrainTypeData trainTypeData);
        
        /// <summary>
        /// Cập nhật behavior mỗi frame (nếu cần)
        /// </summary>
        void UpdateBehavior();
        
        /// <summary>
        /// Kiểm tra xem train có nên bị vô hiệu hóa pathfinding không
        /// </summary>
        bool ShouldDisablePathfinding();
        
        /// <summary>
        /// Lấy material hiện tại cho train (có thể thay đổi dựa trên state)
        /// </summary>
        Material GetCurrentMaterial(Material defaultMaterial);
        
        /// <summary>
        /// Được gọi khi train di chuyển đến vị trí mới
        /// </summary>
        void OnTrainMoved(Vector2Int newPosition);

        /// <summary>
        /// Được gọi khi người chơi cố gắng tương tác với train nhưng bị chặn
        /// </summary>
        void OnBlockedTap();
    }
}

