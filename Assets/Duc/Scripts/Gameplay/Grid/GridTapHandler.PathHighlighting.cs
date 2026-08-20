using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using TrainSort.Train;
using TrainSort.Level;

namespace TrainSort.Core
{
    public partial class GridTapHandler
    {
        private HashSet<Vector2Int> lastHighlightedClusterPositions = new HashSet<Vector2Int>();
        
        private void HighlightPathsToValidTargets(TrainCar trainCar)
        {
            if (trainGrid == null)
                return;

            trainGrid.HighlightTrackNodes(null);

            List<TrainCar> sourceCluster = BuildSourceCluster(trainCar);
            if (sourceCluster.Count == 0)
            {
                trainGrid.HighlightTrackNodes(null);
                lastHighlightedClusterPositions.Clear();
                ClearHighlightedPathCache();
                return;
            }

            HashSet<Vector2Int> currentClusterPositions = new HashSet<Vector2Int>();
            foreach (TrainCar clusterTrain in sourceCluster)
            {
                if (clusterTrain != null)
                    currentClusterPositions.Add(clusterTrain.CurrentGridPosition);
            }

            bool hasMovingTrains = movingTrains != null && movingTrains.Count > 0;
            bool clusterPositionsChanged = !currentClusterPositions.SetEquals(lastHighlightedClusterPositions);
            bool shouldUseCache = !hasMovingTrains && !clusterPositionsChanged && 
                                  cachedHighlightedPaths != null && cachedHighlightedPaths.Count > 0;

            if (shouldUseCache)
            {
                trainGrid.HighlightTrackNodesWithPaths(cachedHighlightedPaths);
                return;
            }

            ClearHighlightedPathCache();
            lastHighlightedClusterPositions.Clear();

            Dictionary<Vector2Int, List<Vector2Int>> allClusterPaths = new Dictionary<Vector2Int, List<Vector2Int>>();
            HashSet<Vector2Int> allHighlightNodes = new HashSet<Vector2Int>();

            foreach (TrainCar clusterTrain in sourceCluster)
            {
                if (clusterTrain == null || clusterTrain.ShouldDisablePathfinding)
                    continue;

                HashSet<Vector2Int> initialCleared = GetInitialClearedPositions(sourceCluster);
                HashSet<Vector2Int> validTargetNodes = FindValidTargetNodes(clusterTrain, sourceCluster, initialCleared, out HashSet<Vector2Int> trainHighlightNodes);

                Dictionary<Vector2Int, List<Vector2Int>> trainPaths = BuildPathsToTargets(validTargetNodes, clusterTrain, sourceCluster, initialCleared);
                
                foreach (var kvp in trainPaths)
                {
                    if (!allClusterPaths.ContainsKey(kvp.Key))
                    {
                        allClusterPaths[kvp.Key] = new List<Vector2Int>(kvp.Value);
                    }
                    else
                    {
                        HashSet<Vector2Int> existingNodes = new HashSet<Vector2Int>(allClusterPaths[kvp.Key]);
                        foreach (Vector2Int node in kvp.Value)
                        {
                            if (!existingNodes.Contains(node))
                            {
                                allClusterPaths[kvp.Key].Add(node);
                                existingNodes.Add(node);
                            }
                        }
                    }
                }

                foreach (Vector2Int node in trainHighlightNodes)
                {
                    allHighlightNodes.Add(node);
                }
            }

            lastHighlightedClusterPositions = currentClusterPositions;
            
            ApplyPathHighlighting(allClusterPaths, allHighlightNodes);
        }

        private List<TrainCar> BuildSourceCluster(TrainCar trainCar)
        {
            List<TrainCar> sourceCluster = new List<TrainCar>();
            IReadOnlyList<TrainCar> selectedCluster = selectionManager?.SelectedTrainCluster;

            if (selectedCluster != null && selectedCluster.Count > 0)
            {
                foreach (TrainCar clusterTrain in selectedCluster)
                {
                    if (clusterTrain == null || clusterTrain.ShouldDisablePathfinding)
                        continue;
                    sourceCluster.Add(clusterTrain);
                }

                if (sourceCluster.Count > 0)
                {
                    trainGrid.HighlightTrainSelectionNodes(sourceCluster);
                }
                else
                {
                    trainGrid.HighlightTrainSelectionNodes(null);
                }
            }
            else if (trainCar != null && !trainCar.ShouldDisablePathfinding)
            {
                singleTrainHighlightBuffer.Clear();
                singleTrainHighlightBuffer.Add(trainCar);
                trainGrid.HighlightTrainSelectionNodes(singleTrainHighlightBuffer);
                sourceCluster.Add(trainCar);
            }
            else
            {
                trainGrid.HighlightTrainSelectionNodes(null);
                trainGrid.HighlightTrackNodes(null);
            }

            return sourceCluster;
        }

        private TrainCar GetPrimaryTrain(List<TrainCar> sourceCluster)
        {
            foreach (TrainCar trainInCluster in sourceCluster)
            {
                if (trainInCluster != null)
                    return trainInCluster;
            }
            return null;
        }

        private HashSet<Vector2Int> GetInitialClearedPositions(List<TrainCar> sourceCluster)
        {
            HashSet<Vector2Int> initialCleared = new HashSet<Vector2Int>();
            foreach (TrainCar trainInCluster in sourceCluster)
            {
                if (trainInCluster != null)
                    initialCleared.Add(trainInCluster.CurrentGridPosition);
            }
            return initialCleared;
        }

        private HashSet<Vector2Int> FindValidTargetNodes(
            TrainCar primaryTrain,
            List<TrainCar> sourceCluster,
            HashSet<Vector2Int> initialCleared,
            out HashSet<Vector2Int> allHighlightNodes)
        {
            HashSet<Vector2Int> validTargetNodes = new HashSet<Vector2Int>();
            allHighlightNodes = new HashSet<Vector2Int>();

            Queue<Vector2Int> queue = new Queue<Vector2Int>();
            HashSet<Vector2Int> visited = new HashSet<Vector2Int>();
            Dictionary<Vector2Int, Vector2Int> cameFrom = new Dictionary<Vector2Int, Vector2Int>();

            Vector2Int startPos = primaryTrain.CurrentGridPosition;
            queue.Enqueue(startPos);
            visited.Add(startPos);
            allHighlightNodes.Add(startPos);

            Vector2Int[] neighborOffsets = TrainGrid.GetNeighborOffsets();

            while (queue.Count > 0)
            {
                Vector2Int current = queue.Dequeue();

                foreach (Vector2Int offset in neighborOffsets)
                {
                    Vector2Int neighbor = current + offset;

                    if (visited.Contains(neighbor))
                        continue;

                    GridNodeData neighborNode = trainGrid.GetNodeData(neighbor);
                    if (neighborNode == null || !neighborNode.isTrackNode)
                        continue;

                    if (trainGrid.IsCellOccupied(neighbor))
                    {
                        TrainCar blockingTrain = trainGrid.GetTrainCarAt(neighbor);
                        bool isClusterTrain = blockingTrain != null && sourceCluster.Contains(blockingTrain);
                        bool isMovingTrain = blockingTrain != null && movingTrains.Contains(blockingTrain);
                        
                        // Cho phép đi qua train đang di chuyển hoặc train trong cluster
                        if (!isClusterTrain && !isMovingTrain)
                            continue;
                    }

                    visited.Add(neighbor);
                    cameFrom[neighbor] = current;
                    queue.Enqueue(neighbor);
                    allHighlightNodes.Add(neighbor);

                    if (neighborNode.isValid && trainGrid.IsTargetNodeAllowed(neighbor, primaryTrain))
                        validTargetNodes.Add(neighbor);
                }
            }

            return validTargetNodes;
        }

        private void AddMovingTrainPositionsToCleared(HashSet<Vector2Int> clearedPositions)
        {
            if (clearedPositions == null) return;

            // add current moving train positions
            if (movingTrains != null && movingTrains.Count > 0)
            {
                foreach (TrainCar movingTrain in movingTrains)
                {
                    if (movingTrain != null)
                        clearedPositions.Add(movingTrain.CurrentGridPosition);
                }
            }

            // also add planned positions (if any)
            if (movingTrainPlannedPositions != null && movingTrainPlannedPositions.Count > 0)
            {
                foreach (var kvp in movingTrainPlannedPositions)
                {
                    var set = kvp.Value;
                    if (set == null) continue;
                    foreach (var pos in set)
                        clearedPositions.Add(pos);
                }
            }
        }

        private void AddHighlightedTrainPositionsToCleared(HashSet<Vector2Int> clearedPositions, List<TrainCar> sourceCluster)
        {
            if (sourceCluster == null)
                return;

            foreach (TrainCar train in sourceCluster)
            {
                if (train != null && train != selectionManager?.SelectedTrain)
                {
                    clearedPositions.Add(train.CurrentGridPosition);
                }
            }
        }

        private Dictionary<Vector2Int, List<Vector2Int>> BuildPathsToTargets(
            HashSet<Vector2Int> validTargetNodes,
            TrainCar primaryTrain,
            List<TrainCar> sourceCluster,
            HashSet<Vector2Int> initialCleared)
        {
            Dictionary<Vector2Int, List<Vector2Int>> paths = new Dictionary<Vector2Int, List<Vector2Int>>();

            foreach (Vector2Int targetNode in validTargetNodes)
            {
                if (!trainGrid.TryGetClusterMovePlan(targetNode, primaryTrain, sourceCluster, out List<Vector2Int> destinationNodes) ||
                    destinationNodes == null || destinationNodes.Count == 0)
                    continue;

                HashSet<Vector2Int> allPathNodes = new HashSet<Vector2Int>();
                
                foreach (TrainCar clusterTrain in sourceCluster)
                {
                    if (clusterTrain == null)
                        continue;

                    foreach (Vector2Int destination in destinationNodes)
                    {
                        HashSet<Vector2Int> tempCleared = new HashSet<Vector2Int>(initialCleared);
                        // Thêm các vị trí của moving train vào clearable để pathfinding có thể bypass qua
                        AddMovingTrainPositionsToCleared(tempCleared);
                        // Thêm các train khác trong highlight cluster
                        AddHighlightedTrainPositionsToCleared(tempCleared, sourceCluster);
                        
                        List<Vector2Int> path = trainGrid.FindPathThroughTrackNodes(
                            clusterTrain.CurrentGridPosition,
                            destination,
                            tempCleared,
                            null);

                        if (path != null && path.Count > 0)
                        {
                            foreach (Vector2Int pathNode in path)
                            {
                                allPathNodes.Add(pathNode);
                            }
                            if (!path.Contains(destination))
                            {
                                allPathNodes.Add(destination);
                            }
                        }
                    }
                }

                if (allPathNodes.Count > 0)
                {
                    List<Vector2Int> bestPath = FindBestPathToTarget(targetNode, sourceCluster, initialCleared);
                    if (bestPath != null && bestPath.Count > 0)
                    {
                        HashSet<Vector2Int> pathSet = new HashSet<Vector2Int>(bestPath);
                        foreach (Vector2Int node in allPathNodes)
                        {
                            if (!pathSet.Contains(node))
                            {
                                bestPath.Add(node);
                                pathSet.Add(node);
                            }
                        }
                        paths[targetNode] = bestPath;
                    }
                    else
                    {
                        paths[targetNode] = new List<Vector2Int>(allPathNodes);
                    }
                }
            }

            return paths;
        }

        private List<Vector2Int> FindBestPathToTarget(
            Vector2Int targetDestination,
            List<TrainCar> sourceCluster,
            HashSet<Vector2Int> initialCleared)
        {
            TrainCar closestTrain = null;
            List<Vector2Int> bestPath = null;
            float bestDistance = float.MaxValue;

            foreach (TrainCar candidateTrain in sourceCluster)
            {
                if (candidateTrain == null)
                    continue;

                HashSet<Vector2Int> tempCleared = new HashSet<Vector2Int>(initialCleared);
                // Thêm các vị trí của moving train vào clearable
                AddMovingTrainPositionsToCleared(tempCleared);
                // Thêm các train khác trong highlight cluster
                AddHighlightedTrainPositionsToCleared(tempCleared, sourceCluster);
                
                List<Vector2Int> path = trainGrid.FindPathThroughTrackNodes(
                    candidateTrain.CurrentGridPosition,
                    targetDestination,
                    tempCleared,
                    null);

                if (path != null && path.Count > 0)
                {
                    if (!path.Contains(targetDestination))
                        path.Add(targetDestination);

                    float pathDistance = path.Count;
                    Vector2Int pos = candidateTrain.CurrentGridPosition;
                    float manhattanDistance = Mathf.Abs(pos.x - targetDestination.x) + Mathf.Abs(pos.y - targetDestination.y);
                    float combinedDistance = pathDistance * 1000f + manhattanDistance;

                    if (combinedDistance < bestDistance)
                    {
                        bestDistance = combinedDistance;
                        closestTrain = candidateTrain;
                        bestPath = path;
                    }
                }
            }

            return bestPath;
        }

        private void ApplyPathHighlighting(Dictionary<Vector2Int, List<Vector2Int>> paths, HashSet<Vector2Int> allHighlightNodes)
        {
            HashSet<Vector2Int> finalHighlightNodes = new HashSet<Vector2Int>();
            
            if (paths != null && paths.Count > 0)
            {
                foreach (var kvp in paths)
                {
                    foreach (Vector2Int node in kvp.Value)
                        finalHighlightNodes.Add(node);
                }

                trainGrid.HighlightTrackNodesWithPaths(paths);
                CacheHighlightedPaths(paths);
            }
            else if (allHighlightNodes != null && allHighlightNodes.Count > 0)
            {
                foreach (Vector2Int node in allHighlightNodes)
                    finalHighlightNodes.Add(node);

                trainGrid.HighlightTrackNodes(finalHighlightNodes);
                ClearHighlightedPathCache();
                lastHighlightedClusterPositions.Clear();
            }
            else
            {
                trainGrid.HighlightTrackNodes(null);
                ClearHighlightedPathCache();
                lastHighlightedClusterPositions.Clear();
            }
        }
    }
}

