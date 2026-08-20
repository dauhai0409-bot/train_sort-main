using UnityEngine;
using System.Collections.Generic;

namespace TrainSort.Data
{
    [CreateAssetMenu(fileName = "LevelData", menuName = "TrainSort/Data/LevelData", order = 2)]
    public class LevelData : ScriptableObject
    {
        [Header("Level Information")]
        public string levelName = "Level 1";

        [Header("Train Placements")]
        public List<TrainInitialPlacement> trainPlacements = new List<TrainInitialPlacement>();

        [Header("Grid Settings")]
        public Vector2Int gridSize = new Vector2Int(8, 8);

        [Header("Grid Node Overrides")]
        public List<Vector2Int> invalidNodeIndices = new List<Vector2Int>();
        public List<Vector2Int> trackNodeIndices = new List<Vector2Int>();

        [Header("Camera Settings")]
        public float cameraSize = 12f;

        [Header("Time Settings")]
        public float timeLimit = 60f;
    }
}
