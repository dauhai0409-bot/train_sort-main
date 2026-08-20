using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using System.Linq;
using TrainSort.Level;
using TrainSort.Train;
using TrainSort.Train.SpecialTrains;
using Duc;

namespace TrainSort.Core
{
    public partial class GridTapHandler
    {
        private IEnumerator MoveTrainAlongPath(
            TrainCar train,
            List<Vector2Int> path,
            GridNodeData finalTargetNode,
            bool clearSelectionOnComplete = true,
            IReadOnlyList<TrainCar> clusterTrains = null,
            bool triggerMovementAnimation = true)
        {
            if (path == null || path.Count < 2)
            {
                yield break;
            }

            if (finalTargetNode != null && !path.Contains(finalTargetNode.index))
            {
                // intentionally empty (existing logic)
            }

            if (path.Count == 1 && path[0] == train.CurrentGridPosition)
            {
                yield break;
            }

            bool movementAnimationPlaying = false;
            if (triggerMovementAnimation && train != null)
            {
                train.StopTapAnimation();
                train.PlayMovementAnimation();
                movementAnimationPlaying = true;
            }

            bool abortedEarly = false;
            string abortReason = string.Empty;

            try
            {
                for (int i = 1; i < path.Count; i++)
                {
                    Vector2Int nextPos = path[i];
                    Vector2Int previousPos = path[i - 1];
                    GridNodeData nextNode = trainGrid.GetNodeData(nextPos);

                    if (nextNode == null)
                    {
                        abortedEarly = true;
                        abortReason = $"Next node null at step {i}, pos={nextPos}";
                        break;
                    }

                    bool isFinalStep = (i == path.Count - 1);
                    bool isTunnelTarget =
                        isFinalStep &&
                        finalTargetNode != null &&
                        finalTargetNode.trackType == TrackType.Tunnel &&
                        finalTargetNode.isTrackNode;

                    if (isFinalStep)
                    {
                        if (!nextNode.isValid && !isTunnelTarget)
                        {
                            abortedEarly = true;
                            abortReason = $"Final node invalid and not tunnel at pos={nextPos}";
                            break;
                        }
                    }
                    else
                    {
                        if (!nextNode.isTrackNode)
                        {
                            abortedEarly = true;
                            abortReason = $"Intermediate node not track pos={nextPos}";
                            break;
                        }

                        if (trainGrid.IsCellOccupied(nextPos))
                        {
                            TrainCar blockingTrain = trainGrid.GetTrainCarAt(nextPos);

                            bool isClusterTrain =
                                clusterTrains != null &&
                                blockingTrain != null &&
                                clusterTrains.Contains(blockingTrain);

                            // Cho phép xuyên qua train khác (không phải cluster train)
                            // Chỉ abort nếu là train khác trong cluster
                            if (!isClusterTrain && blockingTrain != null && blockingTrain != train)
                            {
                                // Cho phép xuyên qua, không abort
                                yield return null;
                            }
                            else if (isClusterTrain && blockingTrain != null && blockingTrain != train)
                            {
                                int waitCount = 0;
                                int maxWaitFrames = 10;

                                while (trainGrid.IsCellOccupied(nextPos) && waitCount < maxWaitFrames)
                                {
                                    blockingTrain = trainGrid.GetTrainCarAt(nextPos);
                                    if (blockingTrain == null ||
                                        clusterTrains == null ||
                                        !clusterTrains.Contains(blockingTrain))
                                    {
                                        break;
                                    }

                                    waitCount++;
                                    yield return null;
                                }

                                if (trainGrid.IsCellOccupied(nextPos))
                                {
                                    blockingTrain = trainGrid.GetTrainCarAt(nextPos);
                                    if (blockingTrain != null &&
                                        clusterTrains != null &&
                                        clusterTrains.Contains(blockingTrain))
                                    {
                                        // still cluster → allowed
                                    }
                                    else
                                    {
                                        abortedEarly = true;
                                        abortReason = $"Blocked by foreign train at {nextPos}";
                                        break;
                                    }
                                }
                            }
                        }
                    }

                    UpdateTrainDirectionForStep(train, previousPos, nextPos);

                    if (trainGrid.IsCellOccupied(nextPos))
                    {
                        TrainCar blockingTrain = trainGrid.GetTrainCarAt(nextPos);

                        // === HEAD-ON PASS THROUGH FIX (SECOND CHECK) ===
                        if (blockingTrain != null &&
                            blockingTrain != train &&
                            train.IsMoving &&
                            blockingTrain.IsMoving)
                        {
                            Vector2Int myDir = nextPos - previousPos;
                            Vector2Int otherDir = blockingTrain.GetDirectionVector();

                            if (myDir + otherDir == Vector2Int.zero)
                            {
                                yield return null;
                                goto ContinueNextStep;
                            }
                        }
                        // ==============================================

                        bool isClusterTrain =
                            clusterTrains != null &&
                            blockingTrain != null &&
                            clusterTrains.Contains(blockingTrain);

                        if (isClusterTrain && blockingTrain != train)
                        {
                            int waitCount = 0;
                            int maxWaitFrames = 5;

                            while (trainGrid.IsCellOccupied(nextPos) && waitCount < maxWaitFrames)
                            {
                                blockingTrain = trainGrid.GetTrainCarAt(nextPos);
                                if (blockingTrain == null ||
                                    blockingTrain == train ||
                                    clusterTrains == null ||
                                    !clusterTrains.Contains(blockingTrain))
                                {
                                    break;
                                }

                                waitCount++;
                                yield return null;
                            }
                        }
                    }

                    TrainCar occupantBefore = trainGrid.GetTrainCarAt(nextPos);
                    bool success = trainGrid.PlaceTrainCar(
                        train,
                        nextPos,
                        allowInvalidTrackNode: !isFinalStep || isTunnelTarget);

                    if (!success)
                    {
                        TrainCar blockingTrain = trainGrid.GetTrainCarAt(nextPos);
                        bool isClusterTrain =
                            clusterTrains != null &&
                            blockingTrain != null &&
                            clusterTrains.Contains(blockingTrain);

                        // Nếu PlaceTrainCar thất bại nhưng blockingTrain không phải cluster train,
                        // thì cho phép xuyên qua (không retry)
                        if (!isClusterTrain && blockingTrain != null && blockingTrain != train)
                        {
                            // Xuyên qua train khác - không abort
                            yield return null;
                            continue;
                        }

                        if (isClusterTrain && blockingTrain != train)
                        {
                            yield return null;
                            yield return null;
                            success = trainGrid.PlaceTrainCar(
                                train,
                                nextPos,
                                allowInvalidTrackNode: !isFinalStep || isTunnelTarget);
                        }

                        if (!success)
                        {
                            abortedEarly = true;
                            abortReason =
                                $"PlaceTrainCar failed for {nextPos} " +
                                $"(blockingTrain={(blockingTrain != null ? blockingTrain.TrainID.ToString() : "null")}, " +
                                $"isClusterTrain={isClusterTrain})";
                            break;
                        }
                    }

                    yield return new WaitForSeconds(GetAnimationStepDelay());

                ContinueNextStep:
                    continue;
                }

                // ================== PUSH LOGIC (UNCHANGED) ==================
                if (finalTargetNode != null)
                {
                    Vector2Int currentPos = train.CurrentGridPosition;
                    List<Vector2Int> targetCluster = new List<Vector2Int>();
                    HashSet<Vector2Int> targetClusterSet = new HashSet<Vector2Int>();
                    trainGrid.BuildNodeCluster(finalTargetNode.index, targetCluster, targetClusterSet);

                    Vector2Int[] neighborOffsets = TrainGrid.GetNeighborOffsets();
                    HashSet<Vector2Int> visitedNodes = new HashSet<Vector2Int> { currentPos };

                    if (path != null)
                    {
                        foreach (Vector2Int pathNode in path)
                            visitedNodes.Add(pathNode);
                    }

                    bool isAtTunnelTarget =
                        currentPos == finalTargetNode.index &&
                        finalTargetNode.trackType == TrackType.Tunnel &&
                        finalTargetNode.isTrackNode;

                    bool continuePushing = !isAtTunnelTarget;

                    while (continuePushing)
                    {
                        continuePushing = false;
                        Vector2Int nextEmptyNode = Vector2Int.zero;
                        bool foundEmpty = false;

                        foreach (Vector2Int offset in neighborOffsets)
                        {
                            Vector2Int neighbor = currentPos + offset;
                            if (!targetClusterSet.Contains(neighbor) ||
                                visitedNodes.Contains(neighbor))
                                continue;

                            if (!trainGrid.IsCellOccupied(neighbor))
                            {
                                nextEmptyNode = neighbor;
                                foundEmpty = true;
                                break;
                            }
                        }

                        if (foundEmpty)
                        {
                            GridNodeData nextNode = trainGrid.GetNodeData(nextEmptyNode);
                            bool isTunnelTarget =
                                finalTargetNode != null &&
                                nextEmptyNode == finalTargetNode.index &&
                                finalTargetNode.trackType == TrackType.Tunnel &&
                                finalTargetNode.isTrackNode;

                            if (nextNode != null && (nextNode.isValid || isTunnelTarget))
                            {
                                UpdateTrainDirectionForStep(train, currentPos, nextEmptyNode);
                                bool moved = trainGrid.PlaceTrainCar(train, nextEmptyNode, isTunnelTarget);

                                if (moved)
                                {
                                    visitedNodes.Add(nextEmptyNode);
                                    currentPos = nextEmptyNode;
                                    yield return new WaitForSeconds(GetAnimationStepDelay());
                                    continuePushing = true;
                                }
                            }
                        }
                    }
                }
            }
            finally
            {
                if (movementAnimationPlaying && train != null)
                {
                    train.PlayStopMovementAnimation();
                }
            }

            if (abortedEarly)
            {
                Debug.LogWarning($"[CLUSTER MOVE] TrainID={train?.TrainID} aborted: {abortReason}");
            }

            if (finalTargetNode != null)
            {
                trainGrid.ClearDestinationHighlightForNode(finalTargetNode.index);
            }

            if (clearSelectionOnComplete)
            {
                selectionManager.SelectNode(finalTargetNode);
                selectionManager.ClearTrainSelection();
                trainGrid.ClearPathVisualization();
            }
        }

        private float GetAnimationStepDelay()
        {
            if (TrainAnimationManager.Instance != null)
            {
                return TrainAnimationManager.Instance.StepDelay;
            }

            return 0.1f;
        }

        private void UpdateTrainDirectionForStep(TrainCar train, Vector2Int from, Vector2Int to)
        {
            if (train == null)
                return;

            Vector2Int delta = to - from;
            if (delta == Vector2Int.zero)
                return;

            int newDirection;
            if (delta.x > 0)
            {
                newDirection = 1; // facing positive X
            }
            else if (delta.x < 0)
            {
                newDirection = 3; // facing negative X
            }
            else if (delta.y > 0)
            {
                newDirection = 0; // facing positive Z
            }
            else if (delta.y < 0)
            {
                newDirection = 2; // facing negative Z
            }
            else
            {
                return;
            }

            train.SetDirection(newDirection, true);
        }

        private IEnumerator MoveTrainAlongPathWithCallback(TrainCar train, List<Vector2Int> path, GridNodeData finalTargetNode, IReadOnlyList<TrainCar> clusterTrains, bool triggerMovementAnimation, Action onComplete)
        {
            yield return MoveTrainAlongPath(train, path, finalTargetNode, clearSelectionOnComplete: false, clusterTrains: clusterTrains, triggerMovementAnimation: triggerMovementAnimation);
            
            if (train != null)
            {
                bool reachedTunnel = finalTargetNode != null &&
                                     finalTargetNode.trackType == TrackType.Tunnel &&
                                     finalTargetNode.isTrackNode &&
                                     train.CurrentGridPosition == finalTargetNode.index;

                if (reachedTunnel)
                {
                    HandleSingleTrainTunnelArrival(train, finalTargetNode.index);
                    CheckAndMoveTrainsToTunnel();
                    onComplete?.Invoke();
                    yield break;
                }

                if (path != null && path.Count >= 2)
                {
                    SpecialTrainBehaviorManager.Instance?.OnMoveActionCompleted(train);
                }

                StartCoroutine(DelayedCheckTunnelAfterMovement());
            }
            
            onComplete?.Invoke();
        }

        private const float ClusterTrainStaggerDelay = 0f;

        private IEnumerator MoveTrainClusterAlongPaths(List<TrainCar> trains, List<List<Vector2Int>> paths, List<GridNodeData> destinationNodes, IReadOnlyList<TrainCar> clusterTrains = null, bool triggerTunnelCheckOnComplete = true)
        {
            if (trains == null || paths == null || destinationNodes == null)
            {
                isTrainMoving = false;
                yield break;
            }

            int count = Mathf.Min(trains.Count, Mathf.Min(paths.Count, destinationNodes.Count));

            if (count <= 0)
            {
                selectionManager?.ClearTrainSelection();
                trainGrid?.ClearPathVisualization();
                isTrainMoving = false;
                yield break;
            }

            for (int dbg = 0; dbg < count; dbg++)
            {
                TrainCar dbgTrain = trains[dbg];
                List<Vector2Int> dbgPath = paths[dbg];
                GridNodeData dbgDest = destinationNodes[dbg];
                string pathStr = dbgPath != null ? string.Join("->", dbgPath) : "null";
            }

            StartMovementAnimationsForTrains(trains);
            trainGrid?.ClearTrainSelectionHighlights();

            bool[] trainCompleted = new bool[count];

            for (int i = 0; i < count; i++)
            {
                int trainIndex = i;
                TrainCar train = trains[trainIndex];
                List<Vector2Int> path = paths[trainIndex];
                GridNodeData destinationNode = destinationNodes[trainIndex];

                if (train == null || path == null || destinationNode == null)
                {
                    trainCompleted[trainIndex] = true;
                    continue;
                }

                StartCoroutine(MoveTrainAlongPathWithCallback(train, path, destinationNode, clusterTrains, triggerMovementAnimation: false, () =>
                {
                    trainCompleted[trainIndex] = true;
                }));

                if (ClusterTrainStaggerDelay > 0f && i < count - 1)
                {
                    yield return new WaitForSeconds(ClusterTrainStaggerDelay);
                }
            }

            bool allCompleted = false;
            while (!allCompleted)
            {
                allCompleted = true;
                for (int i = 0; i < count; i++)
                {
                    if (!trainCompleted[i])
                    {
                        allCompleted = false;
                        break;
                    }
                }

                if (!allCompleted)
                {
                    yield return null;
                }
            }

            if (selectionManager != null && destinationNodes[count - 1] != null)
            {
                selectionManager.SelectNode(destinationNodes[count - 1]);
            }

            selectionManager?.ClearTrainSelection();
            trainGrid?.ClearPathVisualization();
            trainGrid?.ClearTrainSelectionHighlights();
            StopMovementAnimationsForTrains(trains);
            
            if (triggerTunnelCheckOnComplete)
            {                
                trainGrid?.ClearTrainSelectionHighlights();
                trainGrid?.ClearPathVisualization();
                
                CheckAndMoveTrainsToTunnel();
            }

            isTrainMoving = false;
        }

        private void StartMovementAnimationsForTrains(IEnumerable<TrainCar> trains)
        {
            foreach (TrainCar train in EnumerateUniqueTrains(trains))
            {
                train.StopTapAnimation();
                train.PlayMovementAnimation();
            }
        }

        private void StopMovementAnimationsForTrains(IEnumerable<TrainCar> trains)
        {
            foreach (TrainCar train in EnumerateUniqueTrains(trains))
            {
                train.PlayStopMovementAnimation();
            }
        }

        private IEnumerable<TrainCar> EnumerateUniqueTrains(IEnumerable<TrainCar> trains)
        {
            if (trains == null)
                yield break;

            HashSet<TrainCar> visited = new HashSet<TrainCar>();
            foreach (TrainCar train in trains)
            {
                if (train == null)
                    continue;

                if (!visited.Add(train))
                    continue;

                yield return train;
            }
        }

        private IEnumerator WaitForAllTrainAnimationsToComplete(List<TrainCar> trains)
        {
            if (trains == null || trains.Count == 0 || trainGrid == null)
            {
                yield break;
            }

            yield return null;
        }

        private void MovementDebugLog(string message, TrainCar contextTrain = null)
        {
            if (!enableMovementDebugLogs)
                return;

            string trainLabel = contextTrain != null
                ? $"Train[{contextTrain.name}] id={contextTrain.TrainID} pos={contextTrain.CurrentGridPosition}"
                : "Train[null]";
        }

        private void HandleSingleTrainTunnelArrival(TrainCar train, Vector2Int tunnelIndex)
        {
            if (trainGrid == null || train == null)
                return;

            TunnelArrivalEffect.PlayAt(trainGrid, tunnelIndex);

            trainGrid.RemoveTrainCar(train);
            train.gameObject.SetActive(false);

            UIManager.Instance?.OnTrainEnteredTunnel(1);

            List<TrainCar> singleTrainList = new List<TrainCar> { train };
            SpecialTrainBehaviorManager.Instance?.OnTunnelClusterDelivered(singleTrainList);

            if (AudioManager.Instance != null)
            {
                AudioManager.Instance.PlaySFX("tunnel_enter");
            }
            VibrationManager.Medium();

            selectionManager?.ClearTrainSelection();
            selectionManager?.ClearNodeSelection();
            trainGrid?.ClearPathVisualization();
            trainGrid?.ClearDestinationHighlightForNode(tunnelIndex);
        }
    }
}
