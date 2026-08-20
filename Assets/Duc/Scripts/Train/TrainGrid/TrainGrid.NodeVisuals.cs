using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using TrainSort.Level;

namespace TrainSort.Train
{
    public partial class TrainGrid
    {
        [Header("Node Prefab")]
        [Tooltip("Prefab để spawn cho mỗi node (optional)")]
        [SerializeField] private GameObject nodePrefab;
        
        [Tooltip("Parent transform để chứa các node GameObjects")]
        [SerializeField] private Transform nodeParent;
        
        [Tooltip("Parent cho các train cars (nếu null sẽ dùng transform của grid)")]
        [SerializeField] private Transform trainParent;

        [Header("Debug")]
        [SerializeField] private bool showGridGizmos = true;
        [SerializeField] private Color validCellColor = Color.green;
        [SerializeField] private Color invalidCellColor = Color.red;
        [SerializeField] private Color occupiedCellColor = Color.yellow;
        [SerializeField] private Color trackCellColor = Color.blue;
        [SerializeField] private Color selectedCellColor = new Color(1f, 0.55f, 0f);
        
        [Header("Selection")]
        [SerializeField] private Vector2Int selectedNodeIndex = new Vector2Int(-1, -1);

        [Header("Feedback")]
        [SerializeField] private float invalidFeedbackDuration = 0.25f;
        [SerializeField] private Color moveBlockedColor = Color.red;

        [Header("Highlights")]
        [SerializeField] private Color nodeSpriteHighlightColor = Color.yellow;

        private Dictionary<Vector2Int, GameObject> nodeGameObjects = new Dictionary<Vector2Int, GameObject>();
        private Dictionary<Vector2Int, NodeVisualController> nodeControllers = new Dictionary<Vector2Int, NodeVisualController>();
        private Dictionary<TrainCar, Vector2Int> selectedTrainHighlightPositions = new Dictionary<TrainCar, Vector2Int>();
        private Vector2Int destinationHighlightNode = InvalidHighlightIndex;

        private static readonly Vector2Int InvalidHighlightIndex = new Vector2Int(int.MinValue, int.MinValue);

        public GameObject GetNodeGameObject(Vector2Int nodeIndex)
        {
            nodeGameObjects.TryGetValue(nodeIndex, out GameObject nodeObj);
            return nodeObj;
        }

        public void PlayNodeParticle(Vector2Int nodeIndex)
        {
            if (!nodeControllers.TryGetValue(nodeIndex, out NodeVisualController controller) || controller == null)
                return;

            controller.PlaySparkle();
        }

        public void RefreshAllNodeVisuals()
        {
            foreach (var node in gridNodes)
            {
                UpdateNodeVisual(node.index);
            }
        }

        public void ShowInvalidNodeFeedback(Vector2Int nodeIndex)
        {
            PlayNodeFeedback(nodeIndex, moveBlockedColor, invalidFeedbackDuration);
        }

        private void PlayNodeFeedback(Vector2Int nodeIndex, Color color, float duration)
        {
            if (!nodeControllers.TryGetValue(nodeIndex, out NodeVisualController controller) || controller == null)
                return;

            controller.PlayFeedback(color, duration);
        }

        public void HighlightTrainSelectionNodes(IEnumerable<TrainCar> trains)
        {
            ClearTrainSelectionHighlights();

            if (trains == null)
                return;

            foreach (TrainCar train in trains)
            {
                if (train == null)
                    continue;

                Vector2Int position = train.CurrentGridPosition;
                if (SetNodeSpriteHighlight(position, true))
                {
                    selectedTrainHighlightPositions[train] = position;
                }
            }
        }

        public void ClearTrainSelectionHighlights()
        {
            if (selectedTrainHighlightPositions.Count == 0)
                return;

            foreach (var kvp in selectedTrainHighlightPositions)
            {
                SetNodeSpriteHighlight(kvp.Value, false);
            }

            selectedTrainHighlightPositions.Clear();
        }

        public void HighlightDestinationNode(Vector2Int nodeIndex)
        {
            if (nodeIndex == destinationHighlightNode)
                return;

            ClearDestinationHighlight();

            if (!gridNodeDict.ContainsKey(nodeIndex))
                return;

            if (SetNodeSpriteHighlight(nodeIndex, true))
            {
                destinationHighlightNode = nodeIndex;
            }
        }

        public void ClearDestinationHighlight()
        {
            if (destinationHighlightNode == InvalidHighlightIndex)
                return;

            // Force clear highlight immediately (may bypass ref-count) so destination doesn't linger
            if (nodeControllers.TryGetValue(destinationHighlightNode, out NodeVisualController controller) && controller != null)
            {
                controller.ResetHighlight();
            }
            else
            {
                SetNodeSpriteHighlight(destinationHighlightNode, false);
            }

            destinationHighlightNode = InvalidHighlightIndex;
        }

        public void ClearDestinationHighlightForNode(Vector2Int nodeIndex)
        {
            if (destinationHighlightNode != nodeIndex)
                return;

            ClearDestinationHighlight();
        }

        private void UpdateSelectedTrainHighlightPosition(TrainCar trainCar, Vector2Int newPosition)
        {
            if (trainCar == null || selectedTrainHighlightPositions.Count == 0)
                return;

            if (!selectedTrainHighlightPositions.TryGetValue(trainCar, out Vector2Int previousPosition))
                return;

            if (previousPosition == newPosition)
                return;

            SetNodeSpriteHighlight(previousPosition, false);

            if (SetNodeSpriteHighlight(newPosition, true))
            {
                selectedTrainHighlightPositions[trainCar] = newPosition;
            }
            else
            {
                selectedTrainHighlightPositions.Remove(trainCar);
            }
        }

        private void RemoveSelectedTrainHighlight(TrainCar trainCar)
        {
            if (trainCar == null)
                return;

            if (!selectedTrainHighlightPositions.TryGetValue(trainCar, out Vector2Int nodeIndex))
                return;

            SetNodeSpriteHighlight(nodeIndex, false);
            selectedTrainHighlightPositions.Remove(trainCar);
        }

        private bool SetNodeSpriteHighlight(Vector2Int nodeIndex, bool highlight)
        {
            if (!nodeControllers.TryGetValue(nodeIndex, out NodeVisualController controller) || controller == null)
            {
                // Try to get controller from existing node GameObject
                if (nodeGameObjects.TryGetValue(nodeIndex, out GameObject nodeObj) && nodeObj != null)
                {
                    controller = nodeObj.GetComponent<NodeVisualController>();
                    if (controller == null)
                    {
                        controller = nodeObj.AddComponent<NodeVisualController>();
                    }
                    nodeControllers[nodeIndex] = controller;
                }
                else
                {
                    // If node GameObject not present but node data exists, spawn it
                    if (gridNodeDict.TryGetValue(nodeIndex, out GridNodeData nodeData) && nodeData != null)
                    {
                        SpawnNodeGameObject(nodeData);
                        nodeControllers.TryGetValue(nodeIndex, out controller);
                    }
                }
            }

            if (controller == null)
                return false;

            if (highlight)
            {
                return controller.AddHighlight(nodeSpriteHighlightColor);
            }

            return controller.RemoveHighlight();
        }

        private void ClearAllNodeSpriteHighlights()
        {
            foreach (var controller in nodeControllers.Values)
            {
                controller?.ResetHighlight();
            }

            selectedTrainHighlightPositions.Clear();
            destinationHighlightNode = InvalidHighlightIndex;
        }

        private void SpawnNodeGameObject(GridNodeData node)
        {
            if (nodePrefab == null || node == null)
                return;

            GameObject nodeObj = Instantiate(nodePrefab, node.worldPosition, Quaternion.identity);
            
            if (nodeParent != null)
            {
                nodeObj.transform.SetParent(nodeParent);
            }
            else
            {
                nodeObj.transform.SetParent(transform);
            }

            nodeObj.name = $"Node_{node.index.x}_{node.index.y}";

            nodeGameObjects[node.index] = nodeObj;
            NodeVisualController controller = nodeObj.GetComponent<NodeVisualController>();
            if (controller == null)
            {
                controller = nodeObj.AddComponent<NodeVisualController>();
            }
            nodeControllers[node.index] = controller;

            UpdateNodeVisual(node.index);
        }

        private void UpdateNodeVisual(Vector2Int nodeIndex)
        {
            if (!nodeGameObjects.ContainsKey(nodeIndex))
                return;

            GameObject nodeObj = nodeGameObjects[nodeIndex];
            if (nodeObj == null)
                return;

            GridNodeData node = GetNodeData(nodeIndex);
            if (node == null)
                return;

            if (nodeObj.activeSelf != node.isValid)
            {
                nodeObj.SetActive(node.isValid);
            }

            bool isSelected = selectedNodeIndex == nodeIndex;
            if (!node.isValid)
            {
                return;
            }

            bool isOccupied = IsCellOccupied(nodeIndex);
            bool isTrack = node.isTrackNode;

            Color targetColor;
            if (isSelected)
            {
                targetColor = selectedCellColor;
            }
            else if (isOccupied)
            {
                targetColor = occupiedCellColor;
            }
            else if (isTrack)
            {
                targetColor = trackCellColor;
            }
            else
            {
                targetColor = validCellColor;
            }

            if (nodeControllers.TryGetValue(nodeIndex, out NodeVisualController controller) && controller != null)
            {
                controller.SetBaseColor(targetColor);
            }
            else
            {
                Renderer renderer = nodeObj.GetComponent<Renderer>();
                if (renderer != null)
                {
                    renderer.material.color = targetColor;
                }
            }
        }

        private void OnDrawGizmos()
        {
            if (!showGridGizmos) return;

            if (currentPathfindingStart.x >= 0 && reachablePaths.Count > 0)
            {
                Gizmos.color = new Color(0f, 1f, 0f, 0.5f);
                
                foreach (var kvp in reachablePaths)
                {
                    List<Vector2Int> path = kvp.Value;
                    if (path == null || path.Count < 2)
                        continue;

                    for (int i = 0; i < path.Count - 1; i++)
                    {
                        Vector3 startPos = GridToWorldPosition(path[i]);
                        Vector3 endPos = GridToWorldPosition(path[i + 1]);
                        startPos.y += 0.1f; 
                        endPos.y += 0.1f;
                        Gizmos.DrawLine(startPos, endPos);
                    }
                }

                Gizmos.color = new Color(0f, 1f, 1f, 0.3f); 
                foreach (Vector2Int nodeIndex in reachableNodes)
                {
                    if (nodeIndex == currentPathfindingStart)
                        continue;
                    
                    Vector3 worldPos = GridToWorldPosition(nodeIndex);
                    worldPos.y += 0.1f;
                    float size = Mathf.Min(xSpacing, zSpacing) * 0.3f;
                    Gizmos.DrawSphere(worldPos, size);
                }
            }

            foreach (var node in gridNodes)
            {
                Vector3 worldPos = node.worldPosition;
                Vector2Int index = node.index;
                
                bool isValid = node.isValid;
                bool isOccupied = IsCellOccupied(index);
                bool isTrack = node.isTrackNode;
                bool isSelected = selectedNodeIndex == index;
                bool isReachable = reachableNodes.Contains(index);

                if (isSelected)
                {
                    Gizmos.color = selectedCellColor;
                }
                else if (isReachable && currentPathfindingStart.x >= 0)
                {
                    Gizmos.color = new Color(0f, 1f, 0f, 0.7f); 
                }
                else if (isOccupied)
                {
                    Gizmos.color = occupiedCellColor;
                }
                else if (isTrack)
                {
                    Gizmos.color = trackCellColor;
                }
                else if (isValid)
                {
                    Gizmos.color = validCellColor;
                }
                else
                {
                    Gizmos.color = invalidCellColor;
                }

                float size = Mathf.Min(xSpacing, zSpacing) * 0.8f;
                Gizmos.DrawWireCube(worldPos, new Vector3(size, 0.1f, size));
                
                Gizmos.DrawSphere(worldPos, size * 0.15f);
            }
        }

        private void OnDrawGizmosSelected()
        {
            if (!showGridGizmos) return;

            foreach (var node in gridNodes)
            {
                if (node.isValid)
                {
                    Gizmos.color = Color.white;
                    Gizmos.DrawLine(gridOrigin, node.worldPosition);
                }
            }
        }
    }
}

