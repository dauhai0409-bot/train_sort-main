using UnityEngine;
using TrainSort.Train.SpecialTrains;

namespace TrainSort.Data
{
    [System.Serializable]
    public class TrainInitialPlacement
    {
        public int trainID;
        public Vector2Int gridPosition;

        [Range(0, 3)]
        public int direction = 0;
        public TrainSpecialType specialType = TrainSpecialType.Normal;
        
        [Min(0)]
        public int iceBreakCount = 0;
        
        [Min(0)]
        public int bombStepCount = 0;
        
        public OverlayDirection questionMarkDirection = OverlayDirection.Up;
        public OverlayDirection iceLabelDirection = OverlayDirection.Up;
        public OverlayDirection lockOverlayDirection = OverlayDirection.Up;
        public OverlayDirection bombOverlayDirection = OverlayDirection.Up;

        public TrainInitialPlacement(int id, Vector2Int pos, int dir)
        {
            trainID = id;
            gridPosition = pos;
            direction = dir;
            specialType = TrainSpecialType.Normal;
            iceBreakCount = 0;
            bombStepCount = 0;
        }

        public TrainInitialPlacement(
            int id,
            Vector2Int pos,
            int dir,
            TrainSpecialType special,
            int iceCount = 0,
            int bombCount = 0,
            OverlayDirection questionDir = OverlayDirection.Up,
            OverlayDirection iceLabelDir = OverlayDirection.Up,
            OverlayDirection lockDir = OverlayDirection.Up,
            OverlayDirection bombDir = OverlayDirection.Up)
        {
            trainID = id;
            gridPosition = pos;
            direction = dir;
            specialType = special;
            iceBreakCount = Mathf.Max(0, iceCount);
            bombStepCount = Mathf.Max(0, bombCount);
            questionMarkDirection = questionDir;
            iceLabelDirection = iceLabelDir;
            lockOverlayDirection = lockDir;
            bombOverlayDirection = bombDir;
        }
    }
}
