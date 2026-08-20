using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using TrainSort.Level;
using TrainSort.Train;

namespace TrainSort.Core
{
    public partial class GridTapHandler
    {
        private void TryMoveSelectedTrainToNode(GridNodeData targetNode)
        {
            if (trainGrid == null || selectionManager == null || targetNode == null)
                return;

            TrainCar train = selectionManager.SelectedTrain;
            if (train == null)
                return;

            if (!trainGrid.IsTargetNodeAllowed(targetNode.index, train))
            {
                TriggerCannotMoveAnimation();
                trainGrid.ShowInvalidNodeFeedback(targetNode.index);
                return;
            }

            if (!targetNode.isValid)
            {
                TriggerCannotMoveAnimation();
                trainGrid.ShowInvalidNodeFeedback(targetNode.index);
                return;
            }

            List<TrainCar> sourceCluster = BuildSourceClusterForMovement(train);
            if (sourceCluster.Count == 0)
            {
                TriggerCannotMoveAnimation();
                trainGrid.ShowInvalidNodeFeedback(targetNode.index);
                return;
            }

            if (!trainGrid.TryGetClusterMovePlan(targetNode.index, train, sourceCluster, out List<Vector2Int> destinationNodes) ||
                destinationNodes == null || destinationNodes.Count == 0)
            {
                TriggerCannotMoveAnimation();
                trainGrid.ShowInvalidNodeFeedback(targetNode.index);
                return;
            }

            List<Vector2Int> targetCluster = new List<Vector2Int>();
            HashSet<Vector2Int> targetClusterSet = new HashSet<Vector2Int>();
            trainGrid.BuildNodeCluster(targetNode.index, targetCluster, targetClusterSet);

            List<Vector2Int> emptyNodes = FindEmptyNodesInTargetCluster(targetCluster, targetNode.index);
            if (emptyNodes.Count == 0)
            {
                TriggerCannotMoveAnimation();
                trainGrid.ShowInvalidNodeFeedback(targetNode.index);
                return;
            }

            if (AudioManager.Instance != null)
            {
                AudioManager.Instance.PlaySFX("node_select");
            }

            ProcessClusterMovement(sourceCluster, targetClusterSet, emptyNodes, destinationNodes, targetNode, train);
        }

        private List<TrainCar> BuildSourceClusterForMovement(TrainCar train)
        {
            List<TrainCar> sourceCluster = new List<TrainCar>();
            IReadOnlyList<TrainCar> selectedCluster = selectionManager.SelectedTrainCluster;

            if (selectedCluster != null && selectedCluster.Count > 0)
            {
                foreach (TrainCar clusterTrain in selectedCluster)
                {
                    if (clusterTrain == null)
                        continue;

                    if (!clusterTrain.ShouldDisablePathfinding)
                        sourceCluster.Add(clusterTrain);
                }
            }
            else
            {
                List<Vector2Int> nodeCluster = new List<Vector2Int>();
                List<TrainCar> trainCluster = new List<TrainCar>();
                trainGrid.GetNodeAndTrainClusters(train, nodeCluster, trainCluster);
                
                int trainID = train.TrainID;
                foreach (TrainCar trainInCluster in trainCluster)
                {
                    if (trainInCluster != null && trainInCluster.TrainID == trainID)
                        sourceCluster.Add(trainInCluster);
                }

                if (!sourceCluster.Contains(train))
                    sourceCluster.Add(train);
            }

            return sourceCluster;
        }

        private List<Vector2Int> FindEmptyNodesInTargetCluster(List<Vector2Int> targetCluster, Vector2Int targetPos)
        {
            List<Vector2Int> emptyNodes = new List<Vector2Int>();

            foreach (Vector2Int nodePos in targetCluster)
            {
                if (!trainGrid.IsCellOccupied(nodePos))
                    emptyNodes.Add(nodePos);
            }

            emptyNodes.Sort((a, b) =>
            {
                if (a == targetPos) return -1;
                if (b == targetPos) return 1;

                int distA = Mathf.Abs(a.x - targetPos.x) + Mathf.Abs(a.y - targetPos.y);
                int distB = Mathf.Abs(b.x - targetPos.x) + Mathf.Abs(b.y - targetPos.y);
                return distA.CompareTo(distB);
            });

            return emptyNodes;
        }

        private void ProcessClusterMovement(
            List<TrainCar> sourceCluster,
            HashSet<Vector2Int> targetClusterSet,
            List<Vector2Int> emptyNodes,
            List<Vector2Int> destinationNodes,
            GridNodeData targetNode,
            TrainCar train)
        {
            Vector2Int targetPos = targetNode.index;
            int trainID = train.TrainID;

            HashSet<Vector2Int> reachableEmptyNodes = FindReachableEmptyNodes(targetClusterSet, emptyNodes, trainID, targetPos);
            HashSet<Vector2Int> reachableSameIDTrainNodes = FindReachableSameIDTrainNodes(targetClusterSet, trainID, targetPos);

            List<Vector2Int> filteredEmptyNodes = emptyNodes
                .Where(node => reachableEmptyNodes.Contains(node))
                .Distinct()
                .ToList();

            if (filteredEmptyNodes.Count == 0)
            {
                TriggerCannotMoveAnimation();
                trainGrid.ShowInvalidNodeFeedback(targetNode.index);
                return;
            }

            List<TrainCar> trainsToAssign = FilterMovableTrains(sourceCluster);
            if (trainsToAssign.Count == 0)
            {
                TriggerCannotMoveAnimation();
                trainGrid.ShowInvalidNodeFeedback(targetNode.index);
                return;
            }

            List<Vector2Int> chainDestinations = BuildChainDestinations(filteredEmptyNodes, reachableSameIDTrainNodes, targetPos);
            Dictionary<TrainCar, int> chainOrder = BuildChainOrder(reachableSameIDTrainNodes, trainsToAssign, targetPos);

            int maxTrainsToMove = CalculateMaxTrainsToMove(trainsToAssign, filteredEmptyNodes, reachableSameIDTrainNodes, targetClusterSet, destinationNodes);
            if (maxTrainsToMove <= 0)
            {
                TriggerCannotMoveAnimation();
                trainGrid.ShowInvalidNodeFeedback(targetNode.index);
                return;
            }

            SortTrainsByChainOrder(trainsToAssign, chainOrder, targetPos);

            List<Vector2Int> sharedAnchorPath = GetCachedHighlightedPath(targetPos);
            if (sharedAnchorPath == null || sharedAnchorPath.Count == 0)
            {
                HashSet<Vector2Int> initialCleared = GetInitialClearedPositions(trainsToAssign);
                sharedAnchorPath = BuildFallbackAnchorPath(train, targetPos, initialCleared);
            }

            List<Vector2Int> filteredDestinations = FilterDestinationsByReachability(
                destinationNodes,
                reachableEmptyNodes,
                reachableSameIDTrainNodes);
            if (filteredDestinations != null && filteredDestinations.Count > 0)
                destinationNodes = filteredDestinations;

            ExecuteClusterMovement(trainsToAssign, maxTrainsToMove, sharedAnchorPath, targetClusterSet, chainDestinations, targetNode, train);
        }

        private HashSet<Vector2Int> FindReachableEmptyNodes(HashSet<Vector2Int> targetClusterSet, List<Vector2Int> emptyNodes, int trainID, Vector2Int targetPos)
        {
            HashSet<Vector2Int> reachableEmptyNodes = new HashSet<Vector2Int>();
            Dictionary<Vector2Int, int> bfsDistance = new Dictionary<Vector2Int, int>();
            Queue<Vector2Int> bfsQueue = new Queue<Vector2Int>();
            bfsQueue.Enqueue(targetPos);
            bfsDistance[targetPos] = 0;

            Vector2Int[] neighborOffsets = TrainGrid.GetNeighborOffsets();

            while (bfsQueue.Count > 0)
            {
                Vector2Int current = bfsQueue.Dequeue();
                bool isOccupied = trainGrid.IsCellOccupied(current);
                bool isSameIDTrain = false;

                if (isOccupied)
                {
                    TrainCar trainAtCurrent = trainGrid.GetTrainCarAt(current);
                    isSameIDTrain = trainAtCurrent != null && trainAtCurrent.TrainID == trainID;
                }
                else
                {
                    reachableEmptyNodes.Add(current);
                }

                bool canExpand = !isOccupied || isSameIDTrain || current == targetPos;
                if (!canExpand)
                    continue;

                foreach (Vector2Int offset in neighborOffsets)
                {
                    Vector2Int neighbor = current + offset;
                    if (!targetClusterSet.Contains(neighbor))
                        continue;
                    if (bfsDistance.ContainsKey(neighbor))
                        continue;

                    bool neighborOccupied = trainGrid.IsCellOccupied(neighbor);
                    if (neighborOccupied)
                    {
                        TrainCar neighborTrain = trainGrid.GetTrainCarAt(neighbor);
                        bool neighborSameID = neighborTrain != null && neighborTrain.TrainID == trainID;
                        if (!neighborSameID)
                            continue;
                    }

                    bfsQueue.Enqueue(neighbor);
                    bfsDistance[neighbor] = bfsDistance[current] + 1;
                }
            }

            return reachableEmptyNodes;
        }

        private HashSet<Vector2Int> FindReachableSameIDTrainNodes(HashSet<Vector2Int> targetClusterSet, int trainID, Vector2Int targetPos)
        {
            HashSet<Vector2Int> reachableSameIDTrainNodes = new HashSet<Vector2Int>();
            Dictionary<Vector2Int, int> bfsDistance = new Dictionary<Vector2Int, int>();
            Queue<Vector2Int> bfsQueue = new Queue<Vector2Int>();
            bfsQueue.Enqueue(targetPos);
            bfsDistance[targetPos] = 0;

            Vector2Int[] neighborOffsets = TrainGrid.GetNeighborOffsets();

            while (bfsQueue.Count > 0)
            {
                Vector2Int current = bfsQueue.Dequeue();
                bool isOccupied = trainGrid.IsCellOccupied(current);

                if (isOccupied)
                {
                    TrainCar trainAtCurrent = trainGrid.GetTrainCarAt(current);
                    bool isSameIDTrain = trainAtCurrent != null && trainAtCurrent.TrainID == trainID;
                    if (isSameIDTrain)
                        reachableSameIDTrainNodes.Add(current);
                }

                bool canExpand = !isOccupied || (isOccupied && trainGrid.GetTrainCarAt(current)?.TrainID == trainID) || current == targetPos;
                if (!canExpand)
                    continue;

                foreach (Vector2Int offset in neighborOffsets)
                {
                    Vector2Int neighbor = current + offset;
                    if (!targetClusterSet.Contains(neighbor))
                        continue;
                    if (bfsDistance.ContainsKey(neighbor))
                        continue;

                    bool neighborOccupied = trainGrid.IsCellOccupied(neighbor);
                    if (neighborOccupied)
                    {
                        TrainCar neighborTrain = trainGrid.GetTrainCarAt(neighbor);
                        bool neighborSameID = neighborTrain != null && neighborTrain.TrainID == trainID;
                        if (!neighborSameID)
                            continue;
                    }

                    bfsQueue.Enqueue(neighbor);
                    bfsDistance[neighbor] = bfsDistance[current] + 1;
                }
            }

            return reachableSameIDTrainNodes;
        }

        private List<Vector2Int> BuildChainDestinations(List<Vector2Int> emptyNodes, HashSet<Vector2Int> reachableSameIDTrainNodes, Vector2Int targetPos)
        {
            Dictionary<Vector2Int, int> bfsDistance = new Dictionary<Vector2Int, int>();
            Queue<Vector2Int> bfsQueue = new Queue<Vector2Int>();
            bfsQueue.Enqueue(targetPos);
            bfsDistance[targetPos] = 0;

            Vector2Int[] neighborOffsets = TrainGrid.GetNeighborOffsets();
            HashSet<Vector2Int> visited = new HashSet<Vector2Int>();

            while (bfsQueue.Count > 0)
            {
                Vector2Int current = bfsQueue.Dequeue();
                visited.Add(current);

                foreach (Vector2Int offset in neighborOffsets)
                {
                    Vector2Int neighbor = current + offset;
                    if (visited.Contains(neighbor) || bfsDistance.ContainsKey(neighbor))
                        continue;

                    bool neighborOccupied = trainGrid.IsCellOccupied(neighbor);
                    if (neighborOccupied)
                    {
                        TrainCar neighborTrain = trainGrid.GetTrainCarAt(neighbor);
                        if (neighborTrain != null && reachableSameIDTrainNodes.Contains(neighbor))
                        {
                            bfsQueue.Enqueue(neighbor);
                            bfsDistance[neighbor] = bfsDistance[current] + 1;
                        }
                    }
                    else if (emptyNodes.Contains(neighbor))
                    {
                        bfsQueue.Enqueue(neighbor);
                        bfsDistance[neighbor] = bfsDistance[current] + 1;
                    }
                }
            }

            // Only include targetPos as destination for the selected train
            // Other trains will be pushed only if they block the path (push logic in MoveTrainAlongPath)
            List<Vector2Int> chainDestinations = new List<Vector2Int> { targetPos };
            return chainDestinations;
        }

        private Dictionary<TrainCar, int> BuildChainOrder(HashSet<Vector2Int> reachableSameIDTrainNodes, List<TrainCar> trainsToAssign, Vector2Int targetPos)
        {
            Dictionary<TrainCar, int> chainOrder = new Dictionary<TrainCar, int>();
            Dictionary<Vector2Int, int> bfsDistance = new Dictionary<Vector2Int, int>();
            Queue<Vector2Int> bfsQueue = new Queue<Vector2Int>();
            bfsQueue.Enqueue(targetPos);
            bfsDistance[targetPos] = 0;

            Vector2Int[] neighborOffsets = TrainGrid.GetNeighborOffsets();
            HashSet<Vector2Int> visited = new HashSet<Vector2Int>();

            while (bfsQueue.Count > 0)
            {
                Vector2Int current = bfsQueue.Dequeue();
                visited.Add(current);

                foreach (Vector2Int offset in neighborOffsets)
                {
                    Vector2Int neighbor = current + offset;
                    if (visited.Contains(neighbor) || bfsDistance.ContainsKey(neighbor))
                        continue;

                    if (reachableSameIDTrainNodes.Contains(neighbor))
                    {
                        bfsQueue.Enqueue(neighbor);
                        bfsDistance[neighbor] = bfsDistance[current] + 1;
                    }
                }
            }

            foreach (Vector2Int trainNode in reachableSameIDTrainNodes)
            {
                TrainCar chainTrain = trainGrid.GetTrainCarAt(trainNode);
                if (chainTrain == null)
                    continue;

                if (!chainOrder.ContainsKey(chainTrain))
                {
                    int dist = bfsDistance.TryGetValue(trainNode, out int d) ? d : int.MaxValue;
                    chainOrder[chainTrain] = dist;
                }
            }

            if (reachableSameIDTrainNodes.Count == 0)
            {
                foreach (TrainCar candidate in trainsToAssign)
                {
                    if (candidate == null)
                        continue;
                    int fallbackDist = Mathf.Abs(candidate.CurrentGridPosition.x - targetPos.x) +
                                       Mathf.Abs(candidate.CurrentGridPosition.y - targetPos.y);
                    chainOrder[candidate] = fallbackDist;
                }
            }

            return chainOrder;
        }

        private int CalculateMaxTrainsToMove(
            List<TrainCar> trainsToAssign,
            List<Vector2Int> emptyNodes,
            HashSet<Vector2Int> reachableSameIDTrainNodes,
            HashSet<Vector2Int> targetClusterSet,
            List<Vector2Int> destinationNodes)
        {
            int reachableChainTrainCount = reachableSameIDTrainNodes.Count;
            int effectiveSlotCount = Mathf.Max(emptyNodes.Count, reachableChainTrainCount);
            int maxTrainsToMove = Mathf.Min(trainsToAssign.Count, effectiveSlotCount);

            int destinationSlotCount = CountAvailableDestinationSlots(targetClusterSet, emptyNodes, trainsToAssign);
            if (destinationSlotCount > 0)
                maxTrainsToMove = Mathf.Min(maxTrainsToMove, destinationSlotCount);

            if (targetClusterSet.Count >= 3 && destinationNodes.Count > 0)
                maxTrainsToMove = Mathf.Min(maxTrainsToMove, destinationNodes.Count);

            return maxTrainsToMove;
        }

        private void SortTrainsByChainOrder(List<TrainCar> trainsToAssign, Dictionary<TrainCar, int> chainOrder, Vector2Int targetPos)
        {
            trainsToAssign.Sort((a, b) =>
            {
                bool hasAChain = chainOrder.TryGetValue(a, out int orderA);
                bool hasBChain = chainOrder.TryGetValue(b, out int orderB);

                if (hasAChain && hasBChain)
                {
                    int compare = orderA.CompareTo(orderB);
                    if (compare != 0)
                        return compare;
                }
                else if (hasAChain)
                    return -1;
                else if (hasBChain)
                    return 1;

                int distA = Mathf.Abs(a.CurrentGridPosition.x - targetPos.x) + Mathf.Abs(a.CurrentGridPosition.y - targetPos.y);
                int distB = Mathf.Abs(b.CurrentGridPosition.x - targetPos.x) + Mathf.Abs(b.CurrentGridPosition.y - targetPos.y);
                return distA.CompareTo(distB);
            });
        }

        private void ExecuteClusterMovement(
            List<TrainCar> trainsToAssign,
            int maxTrainsToMove,
            List<Vector2Int> sharedAnchorPath,
            HashSet<Vector2Int> targetClusterSet,
            List<Vector2Int> chainDestinations,
            GridNodeData targetNode,
            TrainCar train)
        {
            if (trainsToAssign == null || trainsToAssign.Count == 0 || maxTrainsToMove <= 0)
            {
                TriggerCannotMoveAnimation();
                trainGrid?.ShowInvalidNodeFeedback(targetNode?.index ?? Vector2Int.zero);
                return;
            }

            int moveCount = Mathf.Min(maxTrainsToMove, trainsToAssign.Count);
            List<TrainCar> assignedTrains = trainsToAssign.Take(moveCount).ToList();
            List<List<Vector2Int>> clusterPaths = new List<List<Vector2Int>>(moveCount);
            List<GridNodeData> destinationNodeData = new List<GridNodeData>(moveCount);

            HashSet<Vector2Int> initialCleared = GetInitialClearedPositions(trainsToAssign);

            for (int i = 0; i < moveCount; i++)
            {
                TrainCar t = assignedTrains[i];
                Vector2Int destPos = (i < chainDestinations.Count) ? chainDestinations[i] : chainDestinations.LastOrDefault();

                GridNodeData destNode = trainGrid.GetNodeData(destPos) ?? targetNode;
                destinationNodeData.Add(destNode);

                HashSet<Vector2Int> tempCleared = new HashSet<Vector2Int>(initialCleared);
                AddMovingTrainPositionsToCleared(tempCleared);
                AddHighlightedTrainPositionsToCleared(tempCleared, trainsToAssign);

                List<Vector2Int> path = null;
                if (t != null && destNode != null)
                {
                    path = trainGrid.FindPathThroughTrackNodes(t.CurrentGridPosition, destNode.index, tempCleared, null);
                }

                if (path == null || path.Count == 0)
                {
                    TriggerCannotMoveAnimation();
                    trainGrid.ShowInvalidNodeFeedback(destNode.index);
                    return;
                }
                clusterPaths.Add(path);
            }

            for (int i = 0; i < moveCount; i++)
            {
                var dest = destinationNodeData[i];
                if (dest != null)
                    ReserveNodesForTrain(assignedTrains[i], new List<Vector2Int> { dest.index });
            }
            trainGrid.ClearPathVisualization();
            selectionManager.ClearNodeSelection();
            StartCoroutine(ClusterMovementWrapper(assignedTrains, clusterPaths, destinationNodeData, trainsToAssign));
        }
    }
}

