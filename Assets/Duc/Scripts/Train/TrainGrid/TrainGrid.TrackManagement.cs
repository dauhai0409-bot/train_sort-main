using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using TrainSort.Level;

namespace TrainSort.Train
{
    public partial class TrainGrid
    {
        [Header("Track Prefabs")]
        [SerializeField] private GameObject trackStraightHorizontal;
        [SerializeField] private GameObject trackStraightVertical;
        [SerializeField] private GameObject trackT3Horizontal;
        [SerializeField] private GameObject trackT3Vertical;
        [SerializeField] private GameObject trackCross4;
        [SerializeField] private GameObject trackTurnLeftUp;
        [SerializeField] private GameObject trackTurnRightUp;
        [SerializeField] private GameObject trackTurnLeftDown;
        [SerializeField] private GameObject trackTurnRightDown;
        [SerializeField] private GameObject trackTunnel;
        [SerializeField] private GameObject trackBarricade;

        private Dictionary<Vector2Int, GameObject> trackPrefabObjects = new Dictionary<Vector2Int, GameObject>();
        private Dictionary<Vector2Int, TrackRailingHighlighter> trackHighlighters = new Dictionary<Vector2Int, TrackRailingHighlighter>();
        private HashSet<Vector2Int> highlightedTrackNodes = new HashSet<Vector2Int>();
        private HashSet<Vector2Int> trackNodeSet = new HashSet<Vector2Int>();
        private Dictionary<Vector2Int, GameObject> barricadeObjects = new Dictionary<Vector2Int, GameObject>();
        private Dictionary<Vector2Int, Vector2Int> trackNodeToBarricade = new Dictionary<Vector2Int, Vector2Int>();

        public List<Vector2Int> GetTrackNodeIndices()
        {
            return new List<Vector2Int>(trackNodeSet);
        }

        public void ApplyTrackNodes(IEnumerable<Vector2Int> trackNodeIndices)
        {
            trackNodeSet.Clear();
            HashSet<Vector2Int> trackSet = trackNodeIndices != null ? new HashSet<Vector2Int>(trackNodeIndices) : null;

            foreach (var node in gridNodes)
            {
                bool shouldBeTrack = trackSet != null && trackSet.Contains(node.index);
                node.isTrackNode = shouldBeTrack;
                if (shouldBeTrack)
                {
                    trackNodeSet.Add(node.index);
                }
                UpdateNodeVisual(node.index);
            }

            foreach (var node in gridNodes)
            {
                if (node.isTrackNode)
                {
                    SpawnTrackPrefab(node.index);
                }
                else
                {
                    RemoveTrackPrefab(node.index);
                }
            }
        }

        public bool IsTrackNode(Vector2Int nodeIndex)
        {
            return trackNodeSet.Contains(nodeIndex);
        }

        public bool SetTrackNode(Vector2Int nodeIndex, bool isTrack)
        {
            if (!gridNodeDict.TryGetValue(nodeIndex, out GridNodeData node))
                return false;

            if (node.isTrackNode == isTrack)
                return false;

            node.isTrackNode = isTrack;
            if (isTrack)
            {
                trackNodeSet.Add(nodeIndex);
            }
            else
            {
                trackNodeSet.Remove(nodeIndex);
            }

            UpdateNodeVisual(nodeIndex);
            UpdateTrackPrefabs(nodeIndex); 
            return true;
        }

        public bool? ToggleTrackNode(Vector2Int nodeIndex)
        {
            if (!gridNodeDict.TryGetValue(nodeIndex, out GridNodeData node))
                return null;

            bool newState = !node.isTrackNode;
            SetTrackNode(nodeIndex, newState);
            return newState;
        }

        private TrackType DetectTrackType(Vector2Int nodeIndex)
        {
            if (!gridNodeDict.TryGetValue(nodeIndex, out GridNodeData node) || !node.isTrackNode)
                return TrackType.None;

            bool hasRight = IsTrackNode(nodeIndex + Vector2Int.right);
            bool hasLeft = IsTrackNode(nodeIndex + Vector2Int.left);
            bool hasUp = IsTrackNode(nodeIndex + Vector2Int.up);
            bool hasDown = IsTrackNode(nodeIndex + Vector2Int.down);

            int connectionCount = (hasRight ? 1 : 0) + (hasLeft ? 1 : 0) + (hasUp ? 1 : 0) + (hasDown ? 1 : 0);

            if (connectionCount == 4)
                return TrackType.Cross4;

            if (connectionCount == 3)
            {
                if (hasRight && hasLeft && hasUp) return TrackType.T3Horizontal;
                if (hasRight && hasLeft && hasDown) return TrackType.T3Horizontal;
                if (hasUp && hasDown && hasRight) return TrackType.T3Vertical;
                if (hasUp && hasDown && hasLeft) return TrackType.T3Vertical;
            }

            if (connectionCount == 2)
            {
                if (hasRight && hasLeft) return TrackType.StraightHorizontal;
                if (hasUp && hasDown) return TrackType.StraightVertical;

                if (hasRight && hasUp) return TrackType.TurnRightUp;
                if (hasRight && hasDown) return TrackType.TurnRightDown;
                if (hasLeft && hasUp) return TrackType.TurnLeftUp;
                if (hasLeft && hasDown) return TrackType.TurnLeftDown;
            }

            if (connectionCount == 1)
            {
                if (TryGetDeadEndDirections(nodeIndex, out Vector2Int _, out Vector2Int forwardDir))
                {
                    Vector2Int forwardIndex = nodeIndex + forwardDir;
                    if (gridNodeDict.TryGetValue(forwardIndex, out GridNodeData forwardNode) &&
                        forwardNode != null &&
                        !forwardNode.isValid)
                    {
                        return TrackType.Barricade;
                    }
                }
                return TrackType.Tunnel;
            }

            return TrackType.StraightHorizontal; // Default
        }

        private GameObject GetTrackPrefab(TrackType trackType)
        {
            switch (trackType)
            {
                case TrackType.StraightHorizontal: return trackStraightHorizontal;
                case TrackType.StraightVertical: return trackStraightVertical;
                case TrackType.T3Horizontal: return trackT3Horizontal;
                case TrackType.T3Vertical: return trackT3Vertical;
                case TrackType.Cross4: return trackCross4;
                case TrackType.TurnLeftUp: return trackTurnLeftUp;
                case TrackType.TurnRightUp: return trackTurnRightUp;
                case TrackType.TurnLeftDown: return trackTurnLeftDown;
                case TrackType.TurnRightDown: return trackTurnRightDown;
                case TrackType.Tunnel: return trackTunnel;
                case TrackType.Barricade: return null;
                default: return null;
            }
        }

        private Quaternion GetTrackRotation(Vector2Int nodeIndex, TrackType trackType)
        {
            bool hasRight = IsTrackNode(nodeIndex + Vector2Int.right);
            bool hasLeft = IsTrackNode(nodeIndex + Vector2Int.left);
            bool hasUp = IsTrackNode(nodeIndex + Vector2Int.up);
            bool hasDown = IsTrackNode(nodeIndex + Vector2Int.down);

            switch (trackType)
            {
                case TrackType.T3Vertical:
                    if (hasLeft && !hasRight)
                        return Quaternion.Euler(0, 180, 0);
                    return Quaternion.identity;
                
                case TrackType.T3Horizontal:
                    if (hasDown && !hasUp)
                        return Quaternion.Euler(0, 180, 0);
                    return Quaternion.identity;
                
                case TrackType.StraightVertical:
                    return Quaternion.identity;
                
                case TrackType.StraightHorizontal:
                    return Quaternion.identity;
                
                case TrackType.Tunnel:
                    if (hasRight) return Quaternion.Euler(0, 180, 0);
                    if (hasLeft) return Quaternion.Euler(0, 0, 0);
                    if (hasUp) return Quaternion.Euler(0, 90, 0);
                    if (hasDown) return Quaternion.Euler(0, 270, 0);
                    return Quaternion.identity;
                
                case TrackType.Barricade:
                    return Quaternion.identity;
                
                default:
                    return Quaternion.identity;
            }
        }

        private void SpawnTrackPrefab(Vector2Int nodeIndex)
        {
            if (!gridNodeDict.TryGetValue(nodeIndex, out GridNodeData node))
                return;

            if (trackPrefabObjects.TryGetValue(nodeIndex, out GameObject oldPrefab) && oldPrefab != null)
            {
                #if UNITY_EDITOR
                DestroyImmediate(oldPrefab);
                #else
                Destroy(oldPrefab);
                #endif
                trackPrefabObjects.Remove(nodeIndex);
            }

            Transform parentTransform = nodeParent != null ? nodeParent : transform;
            for (int i = parentTransform.childCount - 1; i >= 0; i--)
            {
                Transform child = parentTransform.GetChild(i);
                if (child != null && child.name.Contains($"Track_{nodeIndex.x}_{nodeIndex.y}"))
                {
                    #if UNITY_EDITOR
                    DestroyImmediate(child.gameObject);
                    #else
                    Destroy(child.gameObject);
                    #endif
                }
            }

            TrackType trackType = DetectTrackType(nodeIndex);
            node.trackType = trackType;

            if (trackType == TrackType.Barricade)
            {
                SpawnBarricadeTrack(nodeIndex);
                return;
            }
            else
            {
                RemoveBarricadeForTrackNode(nodeIndex);
            }

            GameObject prefab = GetTrackPrefab(trackType);
            if (prefab == null)
                return;

            Quaternion rotation = GetTrackRotation(nodeIndex, trackType);

            GameObject trackObj = Instantiate(prefab, node.worldPosition, rotation, parentTransform);
            trackObj.name = $"Track_{nodeIndex.x}_{nodeIndex.y}_{trackType}";
            trackPrefabObjects[nodeIndex] = trackObj;

            TrackRailingHighlighter highlighter = trackObj.GetComponentInChildren<TrackRailingHighlighter>();
            if (highlighter != null)
            {
                trackHighlighters[nodeIndex] = highlighter;
            }
            else
            {
                trackHighlighters.Remove(nodeIndex);
            }
        }

        private void RemoveTrackPrefab(Vector2Int nodeIndex)
        {
            RemoveBarricadeForTrackNode(nodeIndex);

            if (trackPrefabObjects.TryGetValue(nodeIndex, out GameObject trackObj) && trackObj != null)
            {
                #if UNITY_EDITOR
                DestroyImmediate(trackObj);
                #else
                Destroy(trackObj);
                #endif
            }
            trackPrefabObjects.Remove(nodeIndex);
            if (trackHighlighters.TryGetValue(nodeIndex, out TrackRailingHighlighter highlighter) && highlighter != null)
            {
                highlighter.SetHighlighted(false);
            }
            trackHighlighters.Remove(nodeIndex);
            highlightedTrackNodes.Remove(nodeIndex);

            if (gridNodeDict.TryGetValue(nodeIndex, out GridNodeData node))
            {
                node.trackType = TrackType.None;
            }
        }

        private void UpdateTrackPrefabs(Vector2Int centerNodeIndex)
        {
            if (gridNodeDict.TryGetValue(centerNodeIndex, out GridNodeData centerNode) && centerNode.isTrackNode)
            {
                SpawnTrackPrefab(centerNodeIndex);
            }
            else
            {
                RemoveTrackPrefab(centerNodeIndex);
            }

            foreach (Vector2Int offset in NeighborOffsets)
            {
                Vector2Int neighborIndex = centerNodeIndex + offset;
                if (gridNodeDict.TryGetValue(neighborIndex, out GridNodeData neighbor) && neighbor.isTrackNode)
                {
                    SpawnTrackPrefab(neighborIndex);
                }
            }
        }

        private void SpawnBarricadeTrack(Vector2Int nodeIndex)
        {
            if (!gridNodeDict.TryGetValue(nodeIndex, out GridNodeData node))
                return;

            if (!TryGetDeadEndDirections(nodeIndex, out Vector2Int connectionDir, out Vector2Int forwardDir))
                return;

            Transform parentTransform = nodeParent != null ? nodeParent : transform;

            GameObject basePrefab = Mathf.Abs(connectionDir.x) == 1 ? trackStraightHorizontal : trackStraightVertical;
            if (basePrefab == null)
                return;

            GameObject trackObj = Instantiate(basePrefab, node.worldPosition, Quaternion.identity, parentTransform);
            trackObj.name = $"Track_{nodeIndex.x}_{nodeIndex.y}_Barricade";
            trackPrefabObjects[nodeIndex] = trackObj;

            TrackRailingHighlighter highlighter = trackObj.GetComponentInChildren<TrackRailingHighlighter>();
            if (highlighter != null)
            {
                trackHighlighters[nodeIndex] = highlighter;
            }
            else
            {
                trackHighlighters.Remove(nodeIndex);
            }

            SpawnBarricadeVisual(nodeIndex, forwardDir);
        }

        private void SpawnBarricadeVisual(Vector2Int trackNodeIndex, Vector2Int forwardDir)
        {
            if (trackBarricade == null)
                return;

            Vector2Int barricadeIndex = trackNodeIndex + forwardDir;
            RemoveBarricadeAt(barricadeIndex);

            Transform parentTransform = nodeParent != null ? nodeParent : transform;
            Vector3 spawnPosition;
            if (gridNodeDict.TryGetValue(barricadeIndex, out GridNodeData targetNode) && targetNode != null)
            {
                spawnPosition = targetNode.worldPosition;
            }
            else
            {
                spawnPosition = GridToWorldPosition(barricadeIndex);
            }

            Quaternion rotation = GetRotationFacingDirection(forwardDir);
            GameObject barricadeObj = Instantiate(trackBarricade, spawnPosition, rotation, parentTransform);
            barricadeObjects[barricadeIndex] = barricadeObj;
            trackNodeToBarricade[trackNodeIndex] = barricadeIndex;
        }

        private void RemoveBarricadeForTrackNode(Vector2Int nodeIndex)
        {
            if (trackNodeToBarricade.TryGetValue(nodeIndex, out Vector2Int barricadeIndex))
            {
                RemoveBarricadeAt(barricadeIndex);
                trackNodeToBarricade.Remove(nodeIndex);
            }
        }

        private void RemoveBarricadeAt(Vector2Int barricadeIndex)
        {
            if (barricadeObjects.TryGetValue(barricadeIndex, out GameObject barricadeObj) && barricadeObj != null)
            {
#if UNITY_EDITOR
                DestroyImmediate(barricadeObj);
#else
                Destroy(barricadeObj);
#endif
            }

            barricadeObjects.Remove(barricadeIndex);
        }

        private bool TryGetDeadEndDirections(Vector2Int nodeIndex, out Vector2Int connectionDir, out Vector2Int forwardDir)
        {
            connectionDir = Vector2Int.zero;
            forwardDir = Vector2Int.zero;

            if (!gridNodeDict.TryGetValue(nodeIndex, out GridNodeData node) || !node.isTrackNode)
                return false;

            foreach (Vector2Int offset in NeighborOffsets)
            {
                if (IsTrackNode(nodeIndex + offset))
                {
                    if (connectionDir != Vector2Int.zero)
                    {
                        return false;
                    }

                    connectionDir = offset;
                }
            }

            if (connectionDir == Vector2Int.zero)
                return false;

            forwardDir = -connectionDir;
            return true;
        }

        private Quaternion GetRotationFacingDirection(Vector2Int forwardDir)
        {
            Vector3 forward = new Vector3(-forwardDir.x, 0f, -forwardDir.y);
            if (forward == Vector3.zero)
            {
                forward = Vector3.forward;
            }

            return Quaternion.LookRotation(forward, Vector3.up);
        }

        private void ClearAllBarricades()
        {
            foreach (var kvp in barricadeObjects)
            {
                if (kvp.Value == null)
                    continue;
#if UNITY_EDITOR
                DestroyImmediate(kvp.Value);
#else
                Destroy(kvp.Value);
#endif
            }

            barricadeObjects.Clear();
            trackNodeToBarricade.Clear();
        }

        public void HighlightTrackNodes(IEnumerable<Vector2Int> trackNodes)
        {
            int nodeCount = trackNodes != null ? trackNodes.Count() : 0;

            if (highlightedTrackNodes.Count > 0)
            {
                foreach (Vector2Int node in highlightedTrackNodes)
                {
                    if (trackHighlighters.TryGetValue(node, out TrackRailingHighlighter highlighter) && highlighter != null)
                    {
                        highlighter.ClearAllHighlights();
                    }
                }
                highlightedTrackNodes.Clear();
            }

            if (trackNodes == null)
            {
                return;
            }

            int highlightedCount = 0;
            foreach (Vector2Int node in trackNodes)
            {
                if (!trackHighlighters.TryGetValue(node, out TrackRailingHighlighter highlighter) || highlighter == null)
                {
                    continue;
                }

                highlighter.HighlightAllDirections();
                highlightedTrackNodes.Add(node);
                highlightedCount++;
            }
        }

        public void HighlightTrackNodesWithPaths(Dictionary<Vector2Int, List<Vector2Int>> paths)
        {
            if (highlightedTrackNodes.Count > 0)
            {
                foreach (Vector2Int node in highlightedTrackNodes)
                {
                    if (trackHighlighters.TryGetValue(node, out TrackRailingHighlighter highlighter) && highlighter != null)
                    {
                        highlighter.ClearAllHighlights();
                    }
                }
                highlightedTrackNodes.Clear();
            }

            if (paths == null || paths.Count == 0)
            {
                return;
            }

            Dictionary<Vector2Int, HashSet<RailDirection>> nodeDirections = new Dictionary<Vector2Int, HashSet<RailDirection>>();

            foreach (var kvp in paths)
            {
                List<Vector2Int> path = kvp.Value;
                if (path == null || path.Count == 0)
                {
                    continue;
                }

                List<Vector2Int> pathForHighlight = path;
                if (pathForHighlight.Count > 0)
                {
                    pathForHighlight = new List<Vector2Int>(pathForHighlight);
                    pathForHighlight.RemoveAt(0);
                }

                if (pathForHighlight.Count == 0)
                {
                    continue;
                }

                for (int i = 0; i < pathForHighlight.Count; i++)
                {
                    Vector2Int currentNode = pathForHighlight[i];
                    
                    if (!nodeDirections.ContainsKey(currentNode))
                    {
                        nodeDirections[currentNode] = new HashSet<RailDirection>();
                    }

                    bool isT3Junction = false;
                    TrackType currentTrackType = TrackType.None;
                    if (gridNodeDict.TryGetValue(currentNode, out GridNodeData nodeData))
                    {
                        currentTrackType = nodeData.trackType;
                        isT3Junction = nodeData.trackType == TrackType.T3Horizontal || 
                                       nodeData.trackType == TrackType.T3Vertical;
                    }

                    Vector2Int? deltaFrom = null;
                    Vector2Int? deltaTo = null;

                    if (i > 0)
                    {
                        deltaFrom = currentNode - pathForHighlight[i - 1];
                        RailDirection? dirFrom = GetRailDirectionFromDelta(deltaFrom.Value);
                        if (dirFrom.HasValue)
                        {
                            if (!isT3Junction)
                            {
                                nodeDirections[currentNode].Add(dirFrom.Value);
                            }
                        }
                    }
                    else if (path.Count > 1)
                    {
                        deltaFrom = currentNode - path[0];
                        RailDirection? dirFrom = GetRailDirectionFromDelta(deltaFrom.Value);
                        if (dirFrom.HasValue)
                        {
                            nodeDirections[currentNode].Add(dirFrom.Value);
                        }
                    }

                    if (i < pathForHighlight.Count - 1)
                    {
                        deltaTo = pathForHighlight[i + 1] - currentNode;
                        RailDirection? dirTo = GetRailDirectionFromDelta(deltaTo.Value);
                        if (dirTo.HasValue)
                        {
                            if (!isT3Junction)
                            {
                                nodeDirections[currentNode].Add(dirTo.Value);
                            }
                        }
                    }

                    if (isT3Junction && deltaFrom.HasValue && deltaTo.HasValue)
                    {
                        RailDirection? dirFrom = GetRailDirectionFromDelta(deltaFrom.Value);
                        RailDirection? dirTo = GetRailDirectionFromDelta(deltaTo.Value);
                        
                        if (dirFrom.HasValue && dirTo.HasValue)
                        {
                            RailDirection? combinedDirection = GetCombinedDirection(dirFrom.Value, dirTo.Value);
                            
                            if (combinedDirection.HasValue)
                            {
                                // Không xóa, chỉ thêm direction
                                nodeDirections[currentNode].Add(combinedDirection.Value);
                            }
                            else
                            {
                                if (nodeData.trackType == TrackType.T3Horizontal)
                                {
                                    // Không xóa, chỉ thêm
                                    nodeDirections[currentNode].Add(RailDirection.Horizontal);
                                }
                                else if (nodeData.trackType == TrackType.T3Vertical)
                                {
                                    // Không xóa, chỉ thêm
                                    nodeDirections[currentNode].Add(RailDirection.Vertical);
                                }
                            }
                        }
                    }
                    else if (isT3Junction)
                    {
                        if (deltaFrom.HasValue)
                        {
                            RailDirection? dirFrom = GetRailDirectionFromDelta(deltaFrom.Value);
                            if (dirFrom.HasValue)
                            {
                                nodeDirections[currentNode].Add(dirFrom.Value);
                            }
                        }
                        if (deltaTo.HasValue)
                        {
                            RailDirection? dirTo = GetRailDirectionFromDelta(deltaTo.Value);
                            if (dirTo.HasValue)
                            {
                                nodeDirections[currentNode].Add(dirTo.Value);
                            }
                        }
                    }
                }
            }

            HashSet<Vector2Int> pathNodesSet = new HashSet<Vector2Int>();
            foreach (var kvp in paths)
            {
                if (kvp.Value != null)
                {
                    foreach (Vector2Int pathNode in kvp.Value)
                    {
                        pathNodesSet.Add(pathNode);
                    }
                }
            }
            foreach (var kvp in nodeDirections)
            {
                Vector2Int node = kvp.Key;
                HashSet<RailDirection> directions = kvp.Value;

                if (!trackHighlighters.TryGetValue(node, out TrackRailingHighlighter highlighter) || highlighter == null)
                {
                    continue;
                }

                if (directions.Count > 0)
                {
                    string dirsStr = string.Join(", ", directions);
                    highlighter.HighlightDirections(directions, true);
                    highlightedTrackNodes.Add(node);
                }
            }
        }

        private RailDirection? GetRailDirectionFromDelta(Vector2Int delta)
        {
            RailDirection? result = null;
            if (delta.x > 0) result = RailDirection.Right;
            else if (delta.x < 0) result = RailDirection.Left;
            else if (delta.y > 0) result = RailDirection.Up;
            else if (delta.y < 0) result = RailDirection.Down;
            
            return result;
        }

        private RailDirection? GetCombinedDirection(RailDirection dirFrom, RailDirection dirTo)
        {
            RailDirection? result = null;
            
            if (dirFrom == RailDirection.Up && dirTo == RailDirection.Left)
                result = RailDirection.UpLeft;
            else if (dirFrom == RailDirection.Up && dirTo == RailDirection.Right)
                result = RailDirection.UpRight;
            else if (dirFrom == RailDirection.Down && dirTo == RailDirection.Left)
                result = RailDirection.DownLeft;
            else if (dirFrom == RailDirection.Down && dirTo == RailDirection.Right)
                result = RailDirection.DownRight;
            else if (dirFrom == RailDirection.Left && dirTo == RailDirection.Up)
                result = RailDirection.LeftUp;
            else if (dirFrom == RailDirection.Left && dirTo == RailDirection.Down)
                result = RailDirection.LeftDown;
            else if (dirFrom == RailDirection.Right && dirTo == RailDirection.Up)
                result = RailDirection.RightUp;
            else if (dirFrom == RailDirection.Right && dirTo == RailDirection.Down)
                result = RailDirection.RightDown;

            return result;
        }
    }
}
