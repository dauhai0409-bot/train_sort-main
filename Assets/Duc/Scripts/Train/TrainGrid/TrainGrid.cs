using UnityEngine;
using System.Collections.Generic;
using TrainSort.Level;

namespace TrainSort.Train
{
    public partial class TrainGrid : MonoBehaviour
    {
        [Header("Grid Settings")]
        [SerializeField] private Vector2Int gridSize = new Vector2Int(8, 8);
        
        [Header("Spacing")]
        [SerializeField] private float xSpacing = 1f;
        [SerializeField] private float zSpacing = 1f;
        
        [Header("Origin")]
        [SerializeField] private Vector3 gridOrigin = Vector3.zero;

        [Header("Grid Data")]
        [SerializeField] private List<GridNodeData> gridNodes = new List<GridNodeData>();

        protected readonly Dictionary<Vector2Int, GridNodeData> gridNodeDict = new Dictionary<Vector2Int, GridNodeData>();
        protected readonly Dictionary<Vector2Int, TrainCar> occupiedCells = new Dictionary<Vector2Int, TrainCar>();

        public Vector2Int GridSize => gridSize;
        public float XSpacing => xSpacing;
        public float ZSpacing => zSpacing;
        public Vector3 GridOrigin => gridOrigin;
        public IReadOnlyList<GridNodeData> GridNodes => gridNodes;

        public void SetContentActive(bool isActive)
        {
            if (nodeParent != null)
            {
                nodeParent.gameObject.SetActive(isActive);
            }

            if (trainParent != null)
            {
                trainParent.gameObject.SetActive(isActive);
            }
        }

        public void SetGridSize(Vector2Int newSize)
        {
            gridSize = newSize;
        }

        private void Awake()
        {
            InitializeGrid();
        }

    }
}

