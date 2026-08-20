using UnityEngine;

namespace TrainSort.Level
{
    public enum TrackType
    {
        None = 0,
        StraightHorizontal = 1,      // Ray ngang (trái-phải)
        StraightVertical = 2,         // Ray dọc (trên-dưới)
        T3Horizontal = 3,             // Ngã 3 ngang (trái-phải-trên hoặc trái-phải-dưới)
        T3Vertical = 4,               // Ngã 3 dọc (trên-dưới-trái hoặc trên-dưới-phải)
        Cross4 = 5,                   // Ngã 4 (4 hướng)
        TurnLeftUp = 6,               // Rẽ trái từ ngang lên dọc
        TurnRightUp = 7,              // Rẽ phải từ ngang lên dọc
        TurnLeftDown = 8,             // Rẽ trái từ ngang xuống dọc
        TurnRightDown = 9,            // Rẽ phải từ ngang xuống dọc
        Tunnel = 10,                  // Hầm (đường ray cuối - chỉ có 1 kết nối)
        Barricade = 11                // Đường ray cuối có rào chắn (node tiếp theo là invalid)
    }

    public enum NodeState
    {
        Empty = 0,
        Occupied = 1,
        Reserved = 2
    }

    [System.Serializable]
    public class GridNodeData
    {
        [Header("Grid Index")]
        public Vector2Int index;

        [Header("Node State")]
        public NodeState nodeState = NodeState.Empty;

        [Header("World Position")]
        public Vector3 worldPosition;

        [Header("Node Properties")]
        public bool isValid = true;
        public bool isTrackNode = false;
        public TrackType trackType = TrackType.None;

        public GridNodeData(Vector2Int idx, Vector3 worldPos, bool valid = true)
        {
            index = idx;
            worldPosition = worldPos;
            isValid = valid;
            isTrackNode = false;
            trackType = TrackType.None;
            nodeState = NodeState.Empty;
        }

        public GridNodeData(int row, int col, Vector3 worldPos, bool valid = true)
        {
            index = new Vector2Int(row, col);
            worldPosition = worldPos;
            isValid = valid;
            isTrackNode = false;
            trackType = TrackType.None;
            nodeState = NodeState.Empty;
        }
    }
}
