using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using TrainSort.Level;

namespace TrainSort.Train
{
    public partial class TrainGrid
    {
        private Dictionary<Vector2Int, List<Vector2Int>> reachablePaths = new Dictionary<Vector2Int, List<Vector2Int>>();
        private HashSet<Vector2Int> reachableNodes = new HashSet<Vector2Int>();
        private Vector2Int currentPathfindingStart = new Vector2Int(-1, -1);

        private static readonly Vector2Int[] NeighborOffsets = {
            Vector2Int.right, Vector2Int.left, Vector2Int.up, Vector2Int.down
        };

        public static Vector2Int[] GetNeighborOffsets() => NeighborOffsets;

        private class PathNode
        {
            public Vector2Int position;
            public PathNode parent;
            public float G; 
            public float H; 
            public float F => G + H; 

            public PathNode(Vector2Int pos)
            {
                position = pos;
                G = 0;
                H = 0;
                parent = null;
            }
        }

        private class PathNodeComparer : IComparer<PathNode>
        {
            public int Compare(PathNode x, PathNode y)
            {
                if (x == null && y == null) return 0;
                if (x == null) return 1;
                if (y == null) return -1;

                int fCompare = x.F.CompareTo(y.F);
                if (fCompare != 0) return fCompare;

                int hCompare = x.H.CompareTo(y.H);
                if (hCompare != 0) return hCompare;

                int xCompare = x.position.x.CompareTo(y.position.x);
                if (xCompare != 0) return xCompare;

                return x.position.y.CompareTo(y.position.y);
            }
        }

        private static readonly PathNodeComparer pathNodeComparer = new PathNodeComparer();

        public List<Vector2Int> FindPathThroughTrackNodes(
            Vector2Int start,
            Vector2Int end,
            HashSet<Vector2Int> temporarilyClearedCells = null,
            HashSet<Vector2Int> reservedBlockedCells = null,
            HashSet<Vector2Int> allowedPathNodes = null)
        {
            if (start == end)
            {
                return new List<Vector2Int> { end };
            }

            if (!gridNodeDict.ContainsKey(start))
            {
                return null;
            }

            if (!gridNodeDict.ContainsKey(end))
            {
                return null;
            }

            GridNodeData startNodeData = gridNodeDict[start];
            GridNodeData endNodeData = gridNodeDict[end];

            if (!startNodeData.isValid)
            {
                return null;
            }

            if (!endNodeData.isValid && !(endNodeData.trackType == TrackType.Tunnel && endNodeData.isTrackNode))
            {
                return null;
            }

            SortedSet<PathNode> openSet = new SortedSet<PathNode>(pathNodeComparer);
            HashSet<Vector2Int> openSetPositions = new HashSet<Vector2Int>(); // Track positions trong openSet để check nhanh
            HashSet<Vector2Int> closedSet = new HashSet<Vector2Int>();
            Dictionary<Vector2Int, PathNode> allNodes = new Dictionary<Vector2Int, PathNode>();

            PathNode startPathNode = new PathNode(start);
            startPathNode.G = 0;
            startPathNode.H = Heuristic(start, end);
            allNodes[start] = startPathNode;
            openSet.Add(startPathNode);
            openSetPositions.Add(start);

            int iterationCount = 0;
            const int maxIterations = 1000; 

            while (openSet.Count > 0)
            {
                iterationCount++;
                if (iterationCount > maxIterations)
                {
                    break;
                }

                // Lấy node có F nhỏ nhất (phần tử đầu tiên trong SortedSet)
                PathNode current = openSet.Min;
                openSet.Remove(current);
                openSetPositions.Remove(current.position);
                closedSet.Add(current.position);

                if (current.position == end)
                {
                    List<Vector2Int> path = new List<Vector2Int>();
                    PathNode node = current;
                    while (node != null)
                    {
                        path.Add(node.position);
                        node = node.parent;
                    }
                    path.Reverse();
                    return path;
                }

                int validNeighbors = 0;
                
                foreach (Vector2Int offset in NeighborOffsets)
                {
                    Vector2Int neighborPos = current.position + offset;

                    if (allowedPathNodes != null && !allowedPathNodes.Contains(neighborPos) && neighborPos != end)
                    {
                        continue;
                    }

                    if (closedSet.Contains(neighborPos))
                    {
                        continue;
                    }

                    if (!gridNodeDict.TryGetValue(neighborPos, out GridNodeData neighborNode))
                    {
                        continue;
                    }

                    bool neighborIsTarget = neighborPos == end;
                    bool neighborIsPassableTrack = neighborNode.isTrackNode;
                    bool isTunnelTarget = neighborIsTarget && neighborNode.trackType == TrackType.Tunnel && neighborNode.isTrackNode;

                    if (isTunnelTarget)
                    {
                        // Tunnel target được phép, tiếp tục xử lý
                    }
                    else if (!neighborNode.isValid && (!neighborIsPassableTrack || neighborIsTarget))
                    {
                        // continue;
                    }

                    if (neighborIsTarget)
                    {
                        // if (iterationCount <= 3) Debug.Log($"[TrainGrid] Found target node {neighborPos}!");
                    }
                    else
                    {
                        if (!neighborNode.isTrackNode)
                        {
                            continue;
                        }

                        if (IsCellOccupiedForPathfinding(neighborPos, temporarilyClearedCells, reservedBlockedCells))
                        {
                            continue;
                        }
                    }

                    float moveCost = 1f; 
                    float tentativeG = current.G + moveCost;

                    PathNode neighborPathNode;
                    bool isNewNode = !allNodes.TryGetValue(neighborPos, out neighborPathNode);
                    if (isNewNode)
                    {
                        neighborPathNode = new PathNode(neighborPos);
                        neighborPathNode.G = float.MaxValue; 
                        allNodes[neighborPos] = neighborPathNode;
                    }

                    if (tentativeG >= neighborPathNode.G)
                        continue;

                    bool wasInOpenSet = openSetPositions.Contains(neighborPos);
                    if (wasInOpenSet)
                    {
                        openSet.Remove(neighborPathNode);
                        openSetPositions.Remove(neighborPos);
                    }

                    neighborPathNode.parent = current;
                    neighborPathNode.G = tentativeG;
                    neighborPathNode.H = Heuristic(neighborPos, end);

                    openSet.Add(neighborPathNode);
                    openSetPositions.Add(neighborPos);
                    if (!wasInOpenSet)
                    {
                        validNeighbors++;
                    }
                }
            }
            return null;
        }

        private float Heuristic(Vector2Int a, Vector2Int b)
        {
            return Mathf.Abs(a.x - b.x) + Mathf.Abs(a.y - b.y);
        }

        private bool IsCellOccupiedForPathfinding(
            Vector2Int gridPos,
            HashSet<Vector2Int> temporarilyClearedCells,
            HashSet<Vector2Int> reservedBlockedCells)
        {
            if (temporarilyClearedCells != null && temporarilyClearedCells.Contains(gridPos))
                return false;

            bool isActuallyOccupied = IsCellOccupied(gridPos);
            
            if (isActuallyOccupied)
                return true;
            
            return false;
        }

        public void FindAllReachableNodes(Vector2Int start, TrainCar referenceTrain)
        {
            reachablePaths.Clear();
            reachableNodes.Clear();
            currentPathfindingStart = start;

            if (referenceTrain == null)
            {
                HighlightTrackNodes(null);
                return;
            }

            if (!gridNodeDict.ContainsKey(start) || !gridNodeDict[start].isValid)
                return;

            Queue<Vector2Int> queue = new Queue<Vector2Int>();
            HashSet<Vector2Int> visited = new HashSet<Vector2Int>();
            Dictionary<Vector2Int, Vector2Int> cameFrom = new Dictionary<Vector2Int, Vector2Int>();
            HashSet<Vector2Int> highlightNodes = new HashSet<Vector2Int>();

            queue.Enqueue(start);
            visited.Add(start);
            reachableNodes.Add(start);
            highlightNodes.Add(start);

            while (queue.Count > 0)
            {
                Vector2Int current = queue.Dequeue();

                foreach (Vector2Int offset in NeighborOffsets)
                {
                    Vector2Int neighborPos = current + offset;

                    if (visited.Contains(neighborPos))
                        continue;

                    if (!gridNodeDict.TryGetValue(neighborPos, out GridNodeData neighborNode))
                        continue;

                    if (!neighborNode.isTrackNode)
                        continue;

                    TrainCar occupiedBy = GetTrainCarAt(neighborPos);
                    if (occupiedBy != null)
                    {
                        if (occupiedBy.ShouldDisablePathfinding)
                            continue;
                        continue;
                    }

                    visited.Add(neighborPos);
                    cameFrom[neighborPos] = current;
                    queue.Enqueue(neighborPos);

                    if (neighborNode.isValid)
                    {
                        List<Vector2Int> path = ReconstructPath(start, neighborPos, cameFrom);
                        bool allowed = IsTargetNodeAllowed(neighborPos, referenceTrain);

                        // Chỉ lưu và highlight khi target được phép
                        if (allowed)
                        {
                            reachablePaths[neighborPos] = path;
                            reachableNodes.Add(neighborPos);
                            HighlightPathSegments(highlightNodes, path);
                        }
                    }
                }
            }

            HighlightTrackNodesWithPaths(reachablePaths);
        }

        public void FindAllReachableNodesForCluster(IReadOnlyList<TrainCar> cluster)
        {
            reachablePaths.Clear();
            reachableNodes.Clear();
            currentPathfindingStart = new Vector2Int(-1, -1);

            if (cluster == null || cluster.Count == 0)
            {
                HighlightTrackNodes(null);
                return;
            }

            HashSet<TrainCar> clusterSet = new HashSet<TrainCar>(cluster);
            HashSet<Vector2Int> clusterPositions = new HashSet<Vector2Int>();
            foreach (TrainCar train in cluster)
            {
                if (train != null)
                {
                    clusterPositions.Add(train.CurrentGridPosition);
                }
            }

            HashSet<Vector2Int> allHighlightNodes = new HashSet<Vector2Int>();
            Dictionary<Vector2Int, List<Vector2Int>> allReachablePaths = new Dictionary<Vector2Int, List<Vector2Int>>();
            HashSet<Vector2Int> allReachableNodes = new HashSet<Vector2Int>();

            foreach (TrainCar train in cluster)
            {
                if (train == null)
                    continue;

                Vector2Int start = train.CurrentGridPosition;
                if (!gridNodeDict.ContainsKey(start) || !gridNodeDict[start].isValid)
                    continue;

                Queue<Vector2Int> queue = new Queue<Vector2Int>();
                HashSet<Vector2Int> visited = new HashSet<Vector2Int>();
                Dictionary<Vector2Int, Vector2Int> cameFrom = new Dictionary<Vector2Int, Vector2Int>();
                HashSet<Vector2Int> trainHighlightNodes = new HashSet<Vector2Int>();

                queue.Enqueue(start);
                visited.Add(start);
                allReachableNodes.Add(start);
                trainHighlightNodes.Add(start);

                while (queue.Count > 0)
                {
                    Vector2Int current = queue.Dequeue();

                    foreach (Vector2Int offset in NeighborOffsets)
                    {
                        Vector2Int neighborPos = current + offset;

                        if (visited.Contains(neighborPos))
                            continue;

                        if (!gridNodeDict.TryGetValue(neighborPos, out GridNodeData neighborNode))
                            continue;

                        if (!neighborNode.isTrackNode)
                            continue;

                        TrainCar occupiedBy = GetTrainCarAt(neighborPos);
                        if (occupiedBy != null)
                        {
                            if (occupiedBy.ShouldDisablePathfinding)
                                continue;
                            
                            if (!clusterSet.Contains(occupiedBy))
                            {
                                continue; 
                            }
                        }

                        visited.Add(neighborPos);
                        cameFrom[neighborPos] = current;
                        queue.Enqueue(neighborPos);

                        if (neighborNode.isValid)
                        {
                            List<Vector2Int> path = ReconstructPath(start, neighborPos, cameFrom);
                            bool allowed = IsTargetNodeAllowed(neighborPos, train);

                            if (allowed)
                            {
                                allReachableNodes.Add(neighborPos);
                                if (!allReachablePaths.ContainsKey(neighborPos))
                                {
                                    allReachablePaths[neighborPos] = path;
                                }
                                HighlightPathSegments(trainHighlightNodes, path);
                            }
                        }
                    }
                }

                foreach (Vector2Int node in trainHighlightNodes)
                {
                    allHighlightNodes.Add(node);
                }
            }

            reachablePaths = allReachablePaths;
            reachableNodes = allReachableNodes;
            if (cluster.Count > 0 && cluster[0] != null)
            {
                currentPathfindingStart = cluster[0].CurrentGridPosition;
            }

            HighlightTrackNodesWithPaths(allReachablePaths);
        }

        public void ClearPathVisualization()
        {
            reachablePaths.Clear();
            reachableNodes.Clear();
            currentPathfindingStart = new Vector2Int(-1, -1);
            HighlightTrackNodes(null);
        }

        public HashSet<Vector2Int> GetReachableNodes()
        {
            return new HashSet<Vector2Int>(reachableNodes);
        }

        public List<Vector2Int> GetPathToNode(Vector2Int targetNode)
        {
            if (reachablePaths.TryGetValue(targetNode, out List<Vector2Int> path))
            {
                return new List<Vector2Int>(path);
            }
            return null;
        }

        private List<Vector2Int> ReconstructPath(Vector2Int start, Vector2Int target, Dictionary<Vector2Int, Vector2Int> cameFrom)
        {
            List<Vector2Int> path = new List<Vector2Int>();
            Vector2Int node = target;
            while (node != start)
            {
                path.Add(node);
                if (!cameFrom.TryGetValue(node, out node))
                    break;
            }
            path.Add(start);
            path.Reverse();
            return path;
        }

        private void HighlightPathSegments(HashSet<Vector2Int> highlightNodes, List<Vector2Int> path)
        {
            if (path == null)
                return;

            foreach (var node in path)
            {
                highlightNodes.Add(node);
            }
        }
    }
}

