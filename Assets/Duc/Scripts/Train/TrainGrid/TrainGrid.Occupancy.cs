using System.Collections.Generic;
using UnityEngine;
using TrainSort.Level;

namespace TrainSort.Train
{
    public partial class TrainGrid
    {
        public GridNodeData GetNodeData(Vector2Int gridPos)
        {
            gridNodeDict.TryGetValue(gridPos, out GridNodeData node);
            return node;
        }

        public bool IsCellOccupied(Vector2Int gridPos)
        {
            return occupiedCells.ContainsKey(gridPos);
        }

        public TrainCar GetTrainCarAt(Vector2Int gridPos)
        {
            occupiedCells.TryGetValue(gridPos, out TrainCar trainCar);
            return trainCar;
        }

        public bool PlaceTrainCar(TrainCar trainCar, Vector2Int gridPos, bool allowInvalidTrackNode = false)
        {
            Debug.Log($"[SNAP] Train {trainCar.TrainID} PlaceTrainCar to {gridPos} frame={Time.frameCount}");
            Vector2Int from = trainCar.CurrentGridPosition;
            Vector2Int delta = gridPos - from;

            if (Mathf.Abs(delta.x) + Mathf.Abs(delta.y) > 1)
            {
                Debug.LogError(
                    $"[ILLEGAL MOVE] Train {trainCar.TrainID} teleport {from} -> {gridPos}"
                );
                return false;
            }

            if (!gridNodeDict.TryGetValue(gridPos, out GridNodeData nodeData))
                return false;

            if (!nodeData.isValid && !(allowInvalidTrackNode && nodeData.isTrackNode))
                return false;

            bool isTunnelNode = nodeData.trackType == TrackType.Tunnel && nodeData.isTrackNode;

            if (IsCellOccupied(gridPos))
            {
                TrainCar existingTrain = GetTrainCarAt(gridPos);
                if (existingTrain != null && existingTrain != trainCar)
                {
                    if (!isTunnelNode)
                        return false;

                    RemoveTrainCar(existingTrain);
                }
            }

            Vector2Int oldPos = trainCar.CurrentGridPosition;
            if (occupiedCells.ContainsKey(oldPos))
            {
                occupiedCells.Remove(oldPos);
                UpdateNodeVisual(oldPos);
            }

            occupiedCells[gridPos] = trainCar;
            UpdateNodeVisual(gridPos);

            Vector3 worldPos = GridToWorldPosition(gridPos);
            bool instantMove = !Application.isPlaying;
            trainCar.MoveToGridPosition(gridPos, worldPos, instantMove);

            Transform parentTransform = trainParent != null ? trainParent : transform;
            trainCar.transform.SetParent(parentTransform, true);

            SetTrackNode(gridPos, true);
            UpdateSelectedTrainHighlightPosition(trainCar, gridPos);

            return true;
        }

        public void RemoveTrainCar(TrainCar trainCar)
        {
            if (trainCar != null && occupiedCells.ContainsValue(trainCar))
            {
                Vector2Int pos = trainCar.CurrentGridPosition;
                occupiedCells.Remove(pos);
                UpdateNodeVisual(pos);
            }

            RemoveSelectedTrainHighlight(trainCar);
        }

        public List<Vector2Int> GetInvalidNodeIndices()
        {
            List<Vector2Int> invalidNodes = new List<Vector2Int>();
            foreach (var node in gridNodes)
            {
                if (!node.isValid)
                {
                    invalidNodes.Add(node.index);
                }
            }
            return invalidNodes;
        }

        public void ApplyInvalidNodes(IEnumerable<Vector2Int> invalidNodeIndices)
        {
            HashSet<Vector2Int> invalidSet = invalidNodeIndices != null ? new HashSet<Vector2Int>(invalidNodeIndices) : null;

            foreach (var node in gridNodes)
            {
                bool shouldBeInvalid = invalidSet != null && invalidSet.Contains(node.index);
                node.isValid = !shouldBeInvalid;
                UpdateNodeVisual(node.index);
            }
        }

        public bool SetNodeValidity(Vector2Int nodeIndex, bool isValid)
        {
            if (!gridNodeDict.TryGetValue(nodeIndex, out GridNodeData node))
                return false;

            if (node.isValid == isValid)
                return false;

            node.isValid = isValid;
            UpdateNodeVisual(nodeIndex);
            return true;
        }

        public bool? ToggleNodeValidity(Vector2Int nodeIndex)
        {
            if (!gridNodeDict.TryGetValue(nodeIndex, out GridNodeData node))
                return null;

            node.isValid = !node.isValid;
            UpdateNodeVisual(nodeIndex);
            return node.isValid;
        }

        public bool IsNodeAvailable(Vector2Int nodeIndex)
        {
            if (!IsValidGridPosition(nodeIndex))
                return false;

            if (IsCellOccupied(nodeIndex))
                return false;

            return true;
        }

        public bool IsTargetNodeAllowed(Vector2Int targetIndex, TrainCar referenceTrain)
        {
            if (referenceTrain == null || !gridNodeDict.ContainsKey(targetIndex))
                return false;

            if (IsCellOccupied(targetIndex))
                return false;

            bool hasAdjacentTrain = false;
            foreach (Vector2Int offset in NeighborOffsets)
            {
                Vector2Int neighborPos = targetIndex + offset;
                if (!gridNodeDict.ContainsKey(neighborPos))
                    continue;

                TrainCar neighborTrain = GetTrainCarAt(neighborPos);
                if (neighborTrain == null)
                    continue;

                hasAdjacentTrain = true;
                if (neighborTrain.TrainID == referenceTrain.TrainID)
                {
                    return true;
                }
            }
            return !hasAdjacentTrain;
        }
        
        public void ClearCell(Vector2Int pos)
        {
            TrainCar train = GetTrainCarAt(pos);
            if (train != null)
                RemoveTrainCar(train);
        }

        public void ShuffleAllTrains()
        {
            if (occupiedCells.Count <= 1) return;

            List<TrainCar> trains = new List<TrainCar>(occupiedCells.Values);
            List<Vector2Int> positions = new List<Vector2Int>(occupiedCells.Keys);

            System.Random rng = new System.Random();
            int n = positions.Count;
            while (n > 1)
            {
                n--;
                int k = rng.Next(n + 1);
                Vector2Int value = positions[k];
                positions[k] = positions[n];
                positions[n] = value;
            }

            occupiedCells.Clear();

            for (int i = 0; i < trains.Count; i++)
            {
                TrainCar train = trains[i];
                Vector2Int newPos = positions[i];

                occupiedCells[newPos] = train;
                UpdateNodeVisual(newPos);

                GridNodeData node = GetNodeData(newPos);
                if (node != null)
                {
                    int newDir = GetDefaultDirectionForTrack(node.trackType, train.Direction);
                    train.SetDirection(newDir, false);
                }

                Vector3 worldPos = GridToWorldPosition(newPos);
                train.PlayShuffleAnimation(newPos, worldPos, 0.5f); // Trượt nhanh hơn
                UpdateSelectedTrainHighlightPosition(train, newPos);
            }
        }

        private int GetDefaultDirectionForTrack(TrackType trackType, int currentDirection)
        {
            switch (trackType)
            {
                case TrackType.StraightHorizontal:
                case TrackType.T3Horizontal:
                    if (currentDirection == 1 || currentDirection == 3) return currentDirection;
                    return 1;
                case TrackType.StraightVertical:
                case TrackType.T3Vertical:
                    if (currentDirection == 0 || currentDirection == 2) return currentDirection;
                    return 0;
                case TrackType.TurnLeftUp:
                    if (currentDirection == 3 || currentDirection == 0) return currentDirection;
                    return 0;
                case TrackType.TurnRightUp:
                    if (currentDirection == 1 || currentDirection == 0) return currentDirection;
                    return 0;
                case TrackType.TurnLeftDown:
                    if (currentDirection == 3 || currentDirection == 2) return currentDirection;
                    return 2;
                case TrackType.TurnRightDown:
                    if (currentDirection == 1 || currentDirection == 2) return currentDirection;
                    return 2;
                default:
                    return currentDirection;
            }
        }
    }
}

