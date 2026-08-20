using System.Collections.Generic;
using UnityEngine;
using TrainSort.Level;

namespace TrainSort.Train
{
    public partial class TrainGrid
    {
        /// <summary>
        /// Xây dựng cluster train: chỉ bao gồm các train cùng ID liên tiếp nhau (không bị ngăn cách bởi ô trống)
        /// Khác với cluster node: cluster node bao gồm tất cả các nodes liên tiếp nhau
        /// </summary>
        public void BuildTrainCluster(TrainCar startTrain, List<TrainCar> trainCluster)
        {
            if (startTrain == null || trainCluster == null)
                return;

            trainCluster.Clear();

            Vector2Int startIndex = startTrain.CurrentGridPosition;
            if (!gridNodeDict.ContainsKey(startIndex))
                return;

            int targetTrainID = startTrain.TrainID;
            HashSet<TrainCar> addedTrains = new HashSet<TrainCar>();
            Queue<Vector2Int> queue = new Queue<Vector2Int>();
            HashSet<Vector2Int> visited = new HashSet<Vector2Int>();

            queue.Enqueue(startIndex);
            visited.Add(startIndex);
            addedTrains.Add(startTrain);
            trainCluster.Add(startTrain);

            Vector2Int[] neighborOffsets = GetNeighborOffsets();

            while (queue.Count > 0)
            {
                Vector2Int current = queue.Dequeue();

                foreach (Vector2Int offset in neighborOffsets)
                {
                    Vector2Int neighbor = current + offset;
                    
                    if (visited.Contains(neighbor))
                        continue;

                    if (!gridNodeDict.TryGetValue(neighbor, out GridNodeData neighborNode))
                        continue;

                    if (!neighborNode.isValid)
                        continue;

                    visited.Add(neighbor);

                    TrainCar trainAtNeighbor = GetTrainCarAt(neighbor);
                    
                    // Chỉ thêm train nếu:
                    // 1. Có train ở neighbor
                    // 2. Train có cùng TrainID
                    // 3. Train chưa được thêm vào cluster
                    if (trainAtNeighbor != null && 
                        trainAtNeighbor.TrainID == targetTrainID && 
                        addedTrains.Add(trainAtNeighbor))
                    {
                        trainCluster.Add(trainAtNeighbor);
                        queue.Enqueue(neighbor); // Tiếp tục tìm từ train này
                    }
                    // Nếu không có train (ô trống), KHÔNG tiếp tục tìm - đây là điểm ngăn cách
                    // Nếu có train nhưng khác ID, cũng KHÔNG tiếp tục - đây là điểm ngăn cách
                }
            }
        }

        public void GetNodeAndTrainClusters(TrainCar startTrain, List<Vector2Int> nodeCluster, List<TrainCar> trainCluster)
        {
            if (startTrain == null || nodeCluster == null || trainCluster == null)
                return;

            nodeCluster.Clear();
            trainCluster.Clear();

            Vector2Int startIndex = startTrain.CurrentGridPosition;
            if (!gridNodeDict.ContainsKey(startIndex))
                return;

            // Xây dựng cluster node (tất cả nodes liên tiếp)
            HashSet<Vector2Int> clusterSet = new HashSet<Vector2Int>();
            BuildNodeCluster(startIndex, nodeCluster, clusterSet);

            // Xây dựng cluster train (chỉ các train cùng ID liên tiếp)
            BuildTrainCluster(startTrain, trainCluster);
        }

        public bool TryGetClusterMovePlan(Vector2Int targetIndex, TrainCar referenceTrain, IReadOnlyList<TrainCar> sourceCluster,
            out List<Vector2Int> destinationNodes)
        {
            destinationNodes = null;

            if (referenceTrain == null || !gridNodeDict.TryGetValue(targetIndex, out GridNodeData targetNode) || !targetNode.isValid)
                return false;

            List<Vector2Int> targetCluster = new List<Vector2Int>();
            HashSet<Vector2Int> targetClusterSet = new HashSet<Vector2Int>();
            BuildNodeCluster(targetIndex, targetCluster, targetClusterSet);

            if (targetClusterSet.Count == 0)
                return false;

            TrainCar closestTrain = FindClosestTrainInCluster(targetIndex, targetClusterSet);
            if (closestTrain != null && closestTrain.TrainID != referenceTrain.TrainID)
            {
                return false;
            }

            Vector2Int referenceTrainPosition = referenceTrain.CurrentGridPosition;
            List<Vector2Int> orderedEmptyNodes = GetOrderedEmptyNodesWithinCluster(targetIndex, targetClusterSet, sourceCluster, referenceTrainPosition);
            
            List<Vector2Int> neighborEmptyNodes = new List<Vector2Int>();
            if (!IsCellOccupied(targetIndex))
            {
                neighborEmptyNodes.Add(targetIndex);
            }
            Vector2Int[] neighborOffsets = TrainGrid.GetNeighborOffsets();
            foreach (Vector2Int offset in neighborOffsets)
            {
                Vector2Int neighbor = targetIndex + offset;
                if (!targetClusterSet.Contains(neighbor))
                    continue;

                if (!gridNodeDict.TryGetValue(neighbor, out GridNodeData neighborNode))
                    continue;

                if (!neighborNode.isValid)
                    continue;

                if (!IsCellOccupied(neighbor))
                {
                    neighborEmptyNodes.Add(neighbor);
                }
            }

            bool isMovingWithinSameCluster = false;
            if (sourceCluster != null)
            {
                foreach (TrainCar train in sourceCluster)
                {
                    if (train != null && targetClusterSet.Contains(train.CurrentGridPosition))
                    {
                        isMovingWithinSameCluster = true;
                        break;
                    }
                }
            }
            
            int targetDistance = Mathf.Abs(targetIndex.x - referenceTrainPosition.x) + Mathf.Abs(targetIndex.y - referenceTrainPosition.y);
            
            List<Vector2Int> filteredNodes = new List<Vector2Int>();
            foreach (Vector2Int node in orderedEmptyNodes)
            {
                int nodeDistance = Mathf.Abs(node.x - referenceTrainPosition.x) + Mathf.Abs(node.y - referenceTrainPosition.y);
                if (nodeDistance <= targetDistance)
                {
                    filteredNodes.Add(node);
                }
            }
            
            if (!filteredNodes.Contains(targetIndex))
            {
                filteredNodes.Add(targetIndex);
            }
            
            if (isMovingWithinSameCluster && sourceCluster != null)
            {
                HashSet<Vector2Int> trainPositionsInCluster = new HashSet<Vector2Int>();
                foreach (TrainCar train in sourceCluster)
                {
                    if (train != null && targetClusterSet.Contains(train.CurrentGridPosition))
                    {
                        trainPositionsInCluster.Add(train.CurrentGridPosition);
                    }
                }
                
                foreach (Vector2Int trainPos in trainPositionsInCluster)
                {
                    if (!filteredNodes.Contains(trainPos))
                    {
                        int trainPosDistance = Mathf.Abs(trainPos.x - referenceTrainPosition.x) + Mathf.Abs(trainPos.y - referenceTrainPosition.y);
                        if (trainPosDistance <= targetDistance)
                        {
                            filteredNodes.Add(trainPos);
                            Debug.Log($"[TrainGrid] Added train position {trainPos} to destinations (train will vacate this position)");
                        }
                    }
                }
            }
            
            filteredNodes.Sort((a, b) =>
            {
                int distA = Mathf.Abs(a.x - referenceTrainPosition.x) + Mathf.Abs(a.y - referenceTrainPosition.y);
                int distB = Mathf.Abs(b.x - referenceTrainPosition.x) + Mathf.Abs(b.y - referenceTrainPosition.y);
                return distB.CompareTo(distA); // Xa nhất trước
            });
            
            bool targetEmpty = !IsCellOccupied(targetIndex);

            if (targetEmpty)
            {
                filteredNodes.Remove(targetIndex);
                filteredNodes.Insert(0, targetIndex);
            }
            
            orderedEmptyNodes = filteredNodes;
            
            if (orderedEmptyNodes.Count == 0)
            {
                return false;
            }

            int sourceCount = sourceCluster != null && sourceCluster.Count > 0 ? sourceCluster.Count : 1;
            int availableSlotCount = orderedEmptyNodes.Count;
            if (neighborEmptyNodes.Count > availableSlotCount)
            {
                availableSlotCount = neighborEmptyNodes.Count;
            }
            int moveCount = Mathf.Min(sourceCount, availableSlotCount);

            destinationNodes = new List<Vector2Int>();
            HashSet<Vector2Int> addedNodes = new HashSet<Vector2Int>();

            if (neighborEmptyNodes.Count > 0)
            {
                neighborEmptyNodes.Sort((a, b) =>
                {
                    int distA = Mathf.Abs(a.x - referenceTrainPosition.x) + Mathf.Abs(a.y - referenceTrainPosition.y);
                    int distB = Mathf.Abs(b.x - referenceTrainPosition.x) + Mathf.Abs(b.y - referenceTrainPosition.y);
                    return distA.CompareTo(distB);
                });

                foreach (Vector2Int node in neighborEmptyNodes)
                {
                    if (addedNodes.Add(node))
                    {
                        destinationNodes.Add(node);
                    }
                }
            }
            else
            {
                List<Vector2Int> contiguousEmptyNodes = BuildContiguousEmptySegment(targetIndex, orderedEmptyNodes, targetClusterSet);
                foreach (Vector2Int node in contiguousEmptyNodes)
                {
                    if (addedNodes.Add(node))
                    {
                        destinationNodes.Add(node);
                    }
                }
            }

            if (destinationNodes.Count < moveCount)
            {
                foreach (Vector2Int node in orderedEmptyNodes)
                {
                    if (!addedNodes.Add(node))
                        continue;

                    destinationNodes.Add(node);
                    if (destinationNodes.Count >= moveCount)
                        break;
                }
            }

            if (destinationNodes.Count < moveCount)
            {
                List<Vector2Int> pushNodes = BuildSequentialPushNodes(targetIndex, sourceCluster, referenceTrainPosition, moveCount - destinationNodes.Count, targetClusterSet);
                foreach (Vector2Int node in pushNodes)
                {
                    if (!addedNodes.Add(node))
                        continue;

                    destinationNodes.Add(node);
                    if (destinationNodes.Count >= moveCount)
                        break;
                }
            }

            if (destinationNodes.Count > moveCount)
            {
                destinationNodes = destinationNodes.GetRange(0, moveCount);
            }

            return destinationNodes.Count > 0;
        }

        public void BuildNodeCluster(Vector2Int startIndex, List<Vector2Int> clusterList, HashSet<Vector2Int> clusterSet)
        {
            if (clusterList == null || clusterSet == null)
                return;

            if (!gridNodeDict.TryGetValue(startIndex, out GridNodeData startNode) || !startNode.isValid)
                return;

            Queue<Vector2Int> queue = new Queue<Vector2Int>();
            queue.Enqueue(startIndex);
            clusterSet.Add(startIndex);

            while (queue.Count > 0)
            {
                Vector2Int current = queue.Dequeue();
                clusterList.Add(current);

                foreach (Vector2Int offset in NeighborOffsets)
                {
                    Vector2Int neighbor = current + offset;
                    if (clusterSet.Contains(neighbor))
                        continue;

                    if (!gridNodeDict.TryGetValue(neighbor, out GridNodeData neighborNode))
                        continue;

                    if (!neighborNode.isValid)
                        continue;

                    clusterSet.Add(neighbor);
                    queue.Enqueue(neighbor);
                }
            }
        }

        private TrainCar FindClosestTrainInCluster(Vector2Int startIndex, HashSet<Vector2Int> clusterSet)
        {
            if (clusterSet == null || clusterSet.Count == 0)
                return null;

            Queue<Vector2Int> queue = new Queue<Vector2Int>();
            HashSet<Vector2Int> visited = new HashSet<Vector2Int>();

            if (!clusterSet.Contains(startIndex))
                return null;

            queue.Enqueue(startIndex);
            visited.Add(startIndex);

            while (queue.Count > 0)
            {
                Vector2Int current = queue.Dequeue();
                TrainCar occupant = GetTrainCarAt(current);
                if (occupant != null)
                {
                    return occupant;
                }

                foreach (Vector2Int offset in NeighborOffsets)
                {
                    Vector2Int neighbor = current + offset;
                    if (!clusterSet.Contains(neighbor) || visited.Contains(neighbor))
                        continue;

                    visited.Add(neighbor);
                    queue.Enqueue(neighbor);
                }
            }
            return null;
        }

        public List<Vector2Int> GetOrderedEmptyNodesWithinCluster(Vector2Int startIndex, HashSet<Vector2Int> clusterSet, IReadOnlyList<TrainCar> sourceCluster = null, Vector2Int? referenceTrainPosition = null)
        {
            List<Vector2Int> ordered = new List<Vector2Int>();
            if (clusterSet == null || clusterSet.Count == 0 || !clusterSet.Contains(startIndex))
                return ordered;

            HashSet<Vector2Int> sourceTrainPositions = new HashSet<Vector2Int>();
            if (sourceCluster != null)
            {
                foreach (TrainCar train in sourceCluster)
                {
                    if (train != null)
                    {
                        sourceTrainPositions.Add(train.CurrentGridPosition);
                    }
                }
            }

            bool IsNodeEmpty(Vector2Int pos)
            {
                if (sourceTrainPositions.Contains(pos))
                    return true;
                return !IsCellOccupied(pos);
            }

            bool targetIsOccupied = IsCellOccupied(startIndex);
            Dictionary<Vector2Int, int> distanceFromStart = new Dictionary<Vector2Int, int>();
            
            if (targetIsOccupied)
            {
                foreach (Vector2Int offset in NeighborOffsets)
                {
                    Vector2Int neighbor = startIndex + offset;
                    if (clusterSet.Contains(neighbor) && IsNodeEmpty(neighbor))
                    {
                        ordered.Add(neighbor);
                    }
                }
            }
            else
            {
                Queue<Vector2Int> queue = new Queue<Vector2Int>();
                HashSet<Vector2Int> visited = new HashSet<Vector2Int>();
                
                ordered.Add(startIndex);
                queue.Enqueue(startIndex);
                visited.Add(startIndex);
                distanceFromStart[startIndex] = 0;

                while (queue.Count > 0)
                {
                    Vector2Int current = queue.Dequeue();
                    int currentDistance = distanceFromStart[current];
                    
                    foreach (Vector2Int offset in NeighborOffsets)
                    {
                        Vector2Int neighbor = current + offset;
                        if (!clusterSet.Contains(neighbor) || visited.Contains(neighbor))
                            continue;

                        if (IsNodeEmpty(neighbor))
                        {
                            ordered.Add(neighbor);
                            visited.Add(neighbor);
                            queue.Enqueue(neighbor);
                            distanceFromStart[neighbor] = currentDistance + 1;
                        }
                        else
                        {
                            TrainCar blockingTrain = GetTrainCarAt(neighbor);
                        }
                    }
                }
            }

            if (referenceTrainPosition.HasValue && ordered.Count > 0)
            {
                Vector2Int trainPos = referenceTrainPosition.Value;
                ordered.Sort((a, b) =>
                {
                    int distA = Mathf.Abs(a.x - trainPos.x) + Mathf.Abs(a.y - trainPos.y);
                    int distB = Mathf.Abs(b.x - trainPos.x) + Mathf.Abs(b.y - trainPos.y);
                    return distB.CompareTo(distA);
                });
            }
            else if (ordered.Count > 0)
            {
                ordered.Sort((a, b) =>
                {
                    int distA = distanceFromStart.ContainsKey(a) ? distanceFromStart[a] : int.MaxValue;
                    int distB = distanceFromStart.ContainsKey(b) ? distanceFromStart[b] : int.MaxValue;
                    return distA.CompareTo(distB);
                });
            }
            return ordered;
        }

#if false
#endif

        private List<Vector2Int> BuildContiguousEmptySegment(
            Vector2Int startIndex,
            List<Vector2Int> candidateNodes,
            HashSet<Vector2Int> clusterSet)
        {
            List<Vector2Int> segment = new List<Vector2Int>();
            if (candidateNodes == null || candidateNodes.Count == 0)
                return segment;

            HashSet<Vector2Int> candidateSet = new HashSet<Vector2Int>(candidateNodes);
            HashSet<Vector2Int> visited = new HashSet<Vector2Int>();
            Queue<Vector2Int> queue = new Queue<Vector2Int>();

            if (!candidateSet.Contains(startIndex))
                return segment;

            queue.Enqueue(startIndex);
            visited.Add(startIndex);

            while (queue.Count > 0)
            {
                Vector2Int current = queue.Dequeue();
                if (!IsCellOccupied(current))
                {
                    segment.Add(current);
                }

                foreach (Vector2Int offset in NeighborOffsets)
                {
                    Vector2Int neighbor = current + offset;
                    if (!clusterSet.Contains(neighbor))
                        continue;
                    if (!candidateSet.Contains(neighbor))
                        continue;
                    if (visited.Contains(neighbor))
                        continue;

                    visited.Add(neighbor);
                    queue.Enqueue(neighbor);
                }
            }

            segment.Sort((a, b) =>
            {
                int distA = Mathf.Abs(a.x - startIndex.x) + Mathf.Abs(a.y - startIndex.y);
                int distB = Mathf.Abs(b.x - startIndex.x) + Mathf.Abs(b.y - startIndex.y);
                return distA.CompareTo(distB);
            });

            return segment;
        }

        private List<Vector2Int> BuildSequentialPushNodes(
            Vector2Int targetIndex,
            IReadOnlyList<TrainCar> sourceCluster,
            Vector2Int referenceTrainPosition,
            int requiredCount,
            HashSet<Vector2Int> clusterSet)
        {
            List<Vector2Int> pushNodes = new List<Vector2Int>();
            if (sourceCluster == null || sourceCluster.Count == 0 || requiredCount <= 0)
                return pushNodes;

            HashSet<TrainCar> sourceSet = new HashSet<TrainCar>(sourceCluster);
            HashSet<Vector2Int> visited = new HashSet<Vector2Int>();
            Queue<Vector2Int> queue = new Queue<Vector2Int>();

            queue.Enqueue(targetIndex);
            visited.Add(targetIndex);

            while (queue.Count > 0 && pushNodes.Count < requiredCount)
            {
                Vector2Int current = queue.Dequeue();

                foreach (Vector2Int offset in NeighborOffsets)
                {
                    Vector2Int neighbor = current + offset;
                    if (!clusterSet.Contains(neighbor))
                        continue;
                    if (visited.Contains(neighbor))
                        continue;

                    TrainCar occupant = GetTrainCarAt(neighbor);
                    if (occupant == null || !sourceSet.Contains(occupant))
                        continue;

                    visited.Add(neighbor);
                    pushNodes.Add(neighbor);
                    queue.Enqueue(neighbor);

                    if (pushNodes.Count >= requiredCount)
                        break;
                }
            }

            pushNodes.Sort((a, b) =>
            {
                int distA = Mathf.Abs(a.x - referenceTrainPosition.x) + Mathf.Abs(a.y - referenceTrainPosition.y);
                int distB = Mathf.Abs(b.x - referenceTrainPosition.x) + Mathf.Abs(b.y - referenceTrainPosition.y);
                return distA.CompareTo(distB);
            });

            return pushNodes;
        }

    }
}

