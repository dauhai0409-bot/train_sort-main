using System.Collections.Generic;
using UnityEngine;
using TrainSort.Level;

namespace TrainSort.Train
{
    public partial class TrainGrid
    {
        public void InitializeGrid()
        {
            ClearNodeGameObjects();
            gridNodes.Clear();
            gridNodeDict.Clear();
            occupiedCells.Clear();
            trackNodeSet.Clear();
            selectedNodeIndex = new Vector2Int(-1, -1);

            for (int row = 0; row < gridSize.y; row++)
            {
                for (int col = 0; col < gridSize.x; col++)
                {
                    Vector2Int index = new Vector2Int(col, row);
                    Vector3 worldPos = gridOrigin + new Vector3(col * xSpacing, 0, row * zSpacing);
                    
                    GridNodeData node = new GridNodeData(index, worldPos, true);
                    node.isTrackNode = false;
                    gridNodes.Add(node);
                    gridNodeDict[index] = node;

                    if (nodePrefab != null)
                    {
                        SpawnNodeGameObject(node);
                    }
                }
            }
        }

        public void InitializeGrid(List<GridNodeData> customNodes)
        {
            ClearNodeGameObjects();
            gridNodes = new List<GridNodeData>(customNodes);
            gridNodeDict.Clear();
            occupiedCells.Clear();
            trackNodeSet.Clear();
            selectedNodeIndex = new Vector2Int(-1, -1);

            foreach (var node in gridNodes)
            {
                gridNodeDict[node.index] = node;
                if (node.isTrackNode)
                {
                    trackNodeSet.Add(node.index);
                }

                if (nodePrefab != null)
                {
                    SpawnNodeGameObject(node);
                }
            }

            foreach (var node in gridNodes)
            {
                if (node.isTrackNode)
                {
                    SpawnTrackPrefab(node.index);
                }
            }

            Debug.Log($"[TrainGrid] Initialized grid with {gridNodes.Count} custom nodes");
        }

        public Vector3 GridToWorldPosition(Vector2Int gridPos)
        {
            float x = gridOrigin.x + gridPos.x * xSpacing;
            float z = gridOrigin.z + gridPos.y * zSpacing;
            return new Vector3(x, gridOrigin.y, z);
        }

        public Vector2Int WorldToGridPosition(Vector3 worldPos)
        {
            int col = Mathf.RoundToInt((worldPos.x - gridOrigin.x) / xSpacing);
            int row = Mathf.RoundToInt((worldPos.z - gridOrigin.z) / zSpacing);
            return new Vector2Int(col, row);
        }

        public bool IsValidGridPosition(Vector2Int gridPos)
        {
            if (!gridNodeDict.ContainsKey(gridPos))
                return false;

            return gridNodeDict[gridPos].isValid;
        }

        public GridNodeData GetNodeFromTapPosition(Vector3 raycastHitPos)
        {
            Vector2Int gridPos = WorldToGridPosition(raycastHitPos);
            
            GridNodeData node = GetNodeData(gridPos);
            
            if (node == null)
            {
                node = FindNearestNode(raycastHitPos);
            }
            
            return node;
        }

        private GridNodeData FindNearestNode(Vector3 worldPos)
        {
            if (gridNodes == null || gridNodes.Count == 0)
                return null;

            GridNodeData nearestNode = null;
            float nearestDistance = float.MaxValue;

            foreach (var node in gridNodes)
            {
                if (!node.isValid)
                    continue;

                float distance = Vector3.Distance(worldPos, node.worldPosition);
                if (distance < nearestDistance)
                {
                    nearestDistance = distance;
                    nearestNode = node;
                }
            }

            float maxDistance = Mathf.Max(xSpacing, zSpacing) * 1.5f;
            if (nearestDistance <= maxDistance)
            {
                return nearestNode;
            }

            return null;
        }

        public void SetSelectedNode(Vector2Int nodeIndex)
        {
            if (selectedNodeIndex == nodeIndex)
                return;

            Vector2Int previous = selectedNodeIndex;
            selectedNodeIndex = nodeIndex;

            if (previous.x >= 0 && previous.y >= 0)
            {
                UpdateNodeVisual(previous);
            }

            if (nodeIndex.x >= 0 && nodeIndex.y >= 0)
            {
                UpdateNodeVisual(nodeIndex);
            }
        }

        public void ClearSelectedNode()
        {
            if (selectedNodeIndex.x < 0 || selectedNodeIndex.y < 0)
                return;

            Vector2Int previous = selectedNodeIndex;
            selectedNodeIndex = new Vector2Int(-1, -1);
            UpdateNodeVisual(previous);
        }

        private void ClearNodeGameObjects()
        {
            ClearAllNodeSpriteHighlights();
            foreach (var kvp in nodeGameObjects)
            {
                if (kvp.Value == null)
                    continue;

                DetachTrainChildren(kvp.Value.transform);

                #if UNITY_EDITOR
                DestroyImmediate(kvp.Value);
                #else
                Destroy(kvp.Value);
                #endif
            }
            nodeGameObjects.Clear();
            nodeControllers.Clear();
            
            HighlightTrackNodes(null);
            foreach (var kvp in trackPrefabObjects)
            {
                if (kvp.Value == null)
                    continue;

                #if UNITY_EDITOR
                DestroyImmediate(kvp.Value);
                #else
                Destroy(kvp.Value);
                #endif
            }
            trackPrefabObjects.Clear();
            trackHighlighters.Clear();
            highlightedTrackNodes.Clear();

            ClearAllBarricades();

            Transform parentTransform = nodeParent != null ? nodeParent : transform;
            for (int i = parentTransform.childCount - 1; i >= 0; i--)
            {
                Transform child = parentTransform.GetChild(i);
                if (child == null)
                    continue;

                bool shouldDestroy = parentTransform == nodeParent || child.name.StartsWith("Node_");
                if (!shouldDestroy)
                    continue;

                DetachTrainChildren(child);

                #if UNITY_EDITOR
                DestroyImmediate(child.gameObject);
                #else
                Destroy(child.gameObject);
                #endif
            }
        }

        private void DetachTrainChildren(Transform nodeTransform)
        {
            if (nodeTransform == null)
                return;

            TrainCar[] trainChildren = nodeTransform.GetComponentsInChildren<TrainCar>(true);
            foreach (var train in trainChildren)
            {
                if (train == null)
                    continue;

                Transform trainTransform = train.transform;
                if (trainTransform == null)
                    continue;

                trainTransform.SetParent(transform, true);
            }
        }
    }
}

