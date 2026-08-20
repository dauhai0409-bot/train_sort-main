using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using TrainSort.Level;
using TrainSort.Train;
using TrainSort.Train.SpecialTrains;
using DG.Tweening;

namespace TrainSort.Core
{
    public partial class GridTapHandler
    {
        // ...existing fields and other partial methods...

        public IEnumerator DelayedCheckTunnelAfterMovement()
        {
            yield return new WaitForSeconds(0.2f);
            if (!tunnelTransferInProgress)
            {
                CheckAndMoveTrainsToTunnel();
            }
        }

        private IEnumerator DelayedCheckTunnelAfterClusterDelivery()
        {
            yield return new WaitForSeconds(0.3f);
            if (!tunnelTransferInProgress)
            {
                CheckAndMoveTrainsToTunnel();
            }
        }

        public void CheckAndMoveTrainsToTunnel()
        {
            if (trainGrid == null)
            {
                return;
            }

            if (tunnelTransferInProgress)
            {
                return;
            }

            HashSet<TrainCar> checkedTrains = new HashSet<TrainCar>();

            foreach (GridNodeData node in trainGrid.GridNodes)
            {
                if (node == null || !node.isValid)
                    continue;

                TrainCar train = trainGrid.GetTrainCarAt(node.index);
                if (train == null || checkedTrains.Contains(train))
                    continue;

                if (TryFindFullClusterForTrain(train, checkedTrains,
                    out List<TrainCar> trainsInCluster,
                    out HashSet<Vector2Int> nodeClusterSet))
                {
                    if (AudioManager.Instance != null)
                    {
                        AudioManager.Instance.PlaySFX("tunnel_complete");
                    }

                    PlayClusterNodeSparkle(nodeClusterSet);
                    StartCoroutine(PlayFullTrainAnimationThenMove(trainsInCluster, nodeClusterSet));
                    return;
                }
            }
        }

        // NEW HELPERS
        private bool IsRockTrain(TrainCar train)
        {
            if (train == null)
                return false;
            var behavior = SpecialTrainBehaviorManager.Instance?.GetBehavior(train);
            return behavior is TrainSort.Train.SpecialTrains.RockTrainBehavior;
        }

        private bool IsDeliverableForTunnel(TrainCar train, int requiredTrainID, HashSet<TrainCar> checkedTrains = null)
        {
            if (train == null)
                return false;
            if (train.TrainID != requiredTrainID)
                return false;
            if (checkedTrains != null && checkedTrains.Contains(train))
                return false;
            if (train.ShouldDisablePathfinding)
                return false;
            if (IsRockTrain(train))
                return false;
            return true;
        }

        private bool TryFindFullClusterForTrain(
            TrainCar rootTrain,
            HashSet<TrainCar> checkedTrains,
            out List<TrainCar> trainsInCluster,
            out HashSet<Vector2Int> nodeClusterSet)
        {
            trainsInCluster = new List<TrainCar>();
            nodeClusterSet = new HashSet<Vector2Int>();

            if (rootTrain == null || trainGrid == null)
            {
                return false;
            }

            List<Vector2Int> nodeCluster = new List<Vector2Int>();
            trainGrid.BuildNodeCluster(rootTrain.CurrentGridPosition, nodeCluster, nodeClusterSet);

            if (nodeClusterSet.Count != 4)
            {
                return false;
            }

            // If any Rock train exists in the node cluster, cluster is not deliverable
            foreach (var np in nodeClusterSet)
            {
                TrainCar tcheck = trainGrid.GetTrainCarAt(np);
                if (tcheck != null && IsRockTrain(tcheck))
                    return false;
            }

            int trainID = rootTrain.TrainID;
            int trainCount = 0;

            TrainCar[] allTrainsInScene = Object.FindObjectsOfType<TrainCar>();

            foreach (Vector2Int nodePos in nodeClusterSet)
            {
                TrainCar trainAtNode = trainGrid.GetTrainCarAt(nodePos);

                if (trainAtNode != null)
                {
                    bool isValid = IsDeliverableForTunnel(trainAtNode, trainID, checkedTrains);

                    if (isValid)
                    {
                        trainCount++;
                        trainsInCluster.Add(trainAtNode);
                        checkedTrains.Add(trainAtNode);
                    }
                }
                else
                {
                    TrainCar foundTrain = null;
                    foreach (TrainCar t in allTrainsInScene)
                    {
                        if (t == null || t.TrainID != trainID || (checkedTrains != null && checkedTrains.Contains(t)) || t.ShouldDisablePathfinding || IsRockTrain(t))
                            continue;

                        if (t.CurrentGridPosition == nodePos)
                        {
                            foundTrain = t;
                            break;
                        }
                    }

                    if (foundTrain != null)
                    {
                        trainCount++;
                        trainsInCluster.Add(foundTrain);
                        checkedTrains.Add(foundTrain);
                    }
                    else
                    {
                        TrainCar nearestTrain = null;
                        int minDistance = int.MaxValue;

                        foreach (TrainCar t in allTrainsInScene)
                        {
                            if (t == null || t.TrainID != trainID || (checkedTrains != null && checkedTrains.Contains(t)) || t.ShouldDisablePathfinding || IsRockTrain(t))
                                continue;

                            int distance = Mathf.Abs(t.CurrentGridPosition.x - nodePos.x) + Mathf.Abs(t.CurrentGridPosition.y - nodePos.y);
                            if (distance <= 1 && distance < minDistance)
                            {
                                minDistance = distance;
                                nearestTrain = t;
                            }
                        }

                        if (nearestTrain != null && minDistance <= 1)
                        {
                            trainCount++;
                            trainsInCluster.Add(nearestTrain);
                            checkedTrains.Add(nearestTrain);
                        }
                        else
                        {
                            // nothing matched for this node
                        }
                    }
                }
            }

            return trainCount == 4;
        }

        private List<Vector2Int> GetTunnelNodesOrderedByDistance(HashSet<Vector2Int> clusterNodes)
        {
            List<Vector2Int> tunnelNodes = new List<Vector2Int>();

            if (trainGrid == null || clusterNodes == null || clusterNodes.Count == 0)
            {
                return tunnelNodes;
            }

            int sumX = 0, sumY = 0;
            foreach (Vector2Int nodePos in clusterNodes)
            {
                sumX += nodePos.x;
                sumY += nodePos.y;
            }
            Vector2Int clusterCenter = new Vector2Int(sumX / clusterNodes.Count, sumY / clusterNodes.Count);

            foreach (GridNodeData node in trainGrid.GridNodes)
            {
                if (node == null)
                    continue;

                if (node.trackType == TrackType.Tunnel && node.isTrackNode)
                {
                    tunnelNodes.Add(node.index);
                }
            }

            tunnelNodes.Sort((a, b) =>
            {
                int distA = Mathf.Abs(a.x - clusterCenter.x) + Mathf.Abs(a.y - clusterCenter.y);
                int distB = Mathf.Abs(b.x - clusterCenter.x) + Mathf.Abs(b.y - clusterCenter.y);
                return distA.CompareTo(distB);
            });

            return tunnelNodes;
        }

        private IEnumerator PlayFullTrainAnimationThenMove(List<TrainCar> trains, HashSet<Vector2Int> clusterNodes)
        {
            if (trains == null || trains.Count != 4 || clusterNodes == null)
            {
                yield break;
            }

            // Safety: abort if any train in the provided cluster is a Rock train
            if (trains.Any(t => IsRockTrain(t)))
            {
                yield break;
            }

            if (tunnelTransferInProgress)
            {
                yield break;
            }

            bool canMove = false;
            List<Vector2Int> tunnelCandidates = GetTunnelNodesOrderedByDistance(clusterNodes);
            HashSet<Vector2Int> initialCleared = new HashSet<Vector2Int>();
            foreach (TrainCar train in trains)
            {
                if (train != null)
                {
                    initialCleared.Add(train.CurrentGridPosition);
                }
            }

            foreach (Vector2Int tunnelPos in tunnelCandidates)
            {
                GridNodeData tunnelNodeData = trainGrid.GetNodeData(tunnelPos);
                if (tunnelNodeData == null || tunnelNodeData.trackType != TrackType.Tunnel || !tunnelNodeData.isTrackNode)
                    continue;

                int validPathCount = 0;
                bool pathBlocked = false;

                foreach (TrainCar train in trains)
                {
                    if (train == null || !train.gameObject.activeSelf)
                        continue;

                    HashSet<Vector2Int> trainCleared = new HashSet<Vector2Int>(initialCleared);
                    List<Vector2Int> path = trainGrid.FindPathThroughTrackNodes(
                        train.CurrentGridPosition,
                        tunnelPos,
                        trainCleared,
                        new HashSet<Vector2Int>());

                    if (path != null && path.Count > 0)
                    {
                        bool pathIsClear = true;
                        for (int i = 1; i < path.Count; i++)
                        {
                            Vector2Int pathNode = path[i];
                            if (!initialCleared.Contains(pathNode) && trainGrid.IsCellOccupied(pathNode))
                            {
                                TrainCar blockingTrain = trainGrid.GetTrainCarAt(pathNode);
                                if (blockingTrain != null && !trains.Contains(blockingTrain))
                                {
                                    pathIsClear = false;
                                    pathBlocked = true;
                                    break;
                                }
                            }
                        }

                        if (pathIsClear)
                        {
                            validPathCount++;
                        }
                    }
                }

                if (validPathCount == trains.Count && !pathBlocked)
                {
                    canMove = true;
                    break;
                }
            }

            if (!canMove)
            {
                yield break;
            }

            tunnelTransferInProgress = true;

            float maxDuration = 0f;
            foreach (TrainCar train in trains)
            {
                if (train == null)
                    continue;

                train.StopTapAnimation();
                train.PlayStopMovementAnimation();

                float duration = train.PlayFullTrainAnimation();
                if (duration > maxDuration)
                {
                    maxDuration = duration;
                }
            }

            try
            {
                if (maxDuration > 0f)
                {
                    yield return new WaitForSeconds(maxDuration);
                }

                yield return MoveTrainsToTunnel(trains, clusterNodes, skipLock: true);
            }
            finally
            {
                tunnelTransferInProgress = false;
            }
        }

        private IEnumerator MoveTrainsToTunnel(List<TrainCar> trains, HashSet<Vector2Int> clusterNodes, bool skipLock = false)
        {
            if (trains == null || trains.Count != 4 || clusterNodes == null || trainGrid == null)
            {
                yield break;
            }

            // Safety: do not move clusters that contain any Rock train
            foreach (var t in trains)
            {
                if (IsRockTrain(t))
                    yield break;
            }

            bool acquiredLock = false;
            bool clusterDelivered = false;
            List<TrainCar> validTrains = new List<TrainCar>();

            if (!skipLock)
            {
                if (tunnelTransferInProgress)
                {
                    yield break;
                }

                tunnelTransferInProgress = true;
                acquiredLock = true;
            }

            try
            {
                List<Vector2Int> tunnelCandidates = GetTunnelNodesOrderedByDistance(clusterNodes);
                if (tunnelCandidates == null || tunnelCandidates.Count == 0)
                {
                    yield break;
                }

                HashSet<Vector2Int> initialCleared = new HashSet<Vector2Int>();
                foreach (TrainCar train in trains)
                {
                    if (train != null)
                    {
                        initialCleared.Add(train.CurrentGridPosition);
                    }
                }

                List<List<Vector2Int>> paths = null;
                List<GridNodeData> destinationNodes = null;
                Vector2Int chosenTunnelPos = Vector2Int.zero;
                GridNodeData chosenTunnelNodeData = null;

                foreach (Vector2Int tunnelPos in tunnelCandidates)
                {
                    GridNodeData tunnelNodeData = trainGrid.GetNodeData(tunnelPos);
                    if (tunnelNodeData == null || tunnelNodeData.trackType != TrackType.Tunnel || !tunnelNodeData.isTrackNode)
                    {
                        continue;
                    }

                    validTrains.Clear();
                    paths = new List<List<Vector2Int>>();
                    destinationNodes = new List<GridNodeData>();

                    for (int i = 0; i < trains.Count; i++)
                    {
                        TrainCar train = trains[i];
                        if (train == null || !train.gameObject.activeSelf)
                            continue;

                        HashSet<Vector2Int> trainCleared = new HashSet<Vector2Int>(initialCleared);
                        trainCleared.Add(train.CurrentGridPosition);

                        foreach (TrainCar validTrain in validTrains)
                        {
                            if (validTrain != null)
                            {
                                trainCleared.Add(validTrain.CurrentGridPosition);
                            }
                        }

                        List<Vector2Int> path = trainGrid.FindPathThroughTrackNodes(
                            train.CurrentGridPosition,
                            tunnelPos,
                            trainCleared,
                            new HashSet<Vector2Int>());

                        if (path != null && path.Count > 0)
                        {
                            if (!path.Contains(tunnelPos))
                            {
                                path.Add(tunnelPos);
                            }

                            validTrains.Add(train);
                            paths.Add(path);
                            destinationNodes.Add(tunnelNodeData);
                        }
                        else
                        {
                            trainCleared = new HashSet<Vector2Int>(initialCleared);
                            trainCleared.Add(train.CurrentGridPosition);

                            path = trainGrid.FindPathThroughTrackNodes(
                                train.CurrentGridPosition,
                                tunnelPos,
                                trainCleared,
                                new HashSet<Vector2Int>());

                            if (path != null && path.Count > 0)
                            {
                                if (!path.Contains(tunnelPos))
                                {
                                    path.Add(tunnelPos);
                                }
                                validTrains.Add(train);
                                paths.Add(path);
                                destinationNodes.Add(tunnelNodeData);
                            }
                        }
                    }

                    if (validTrains.Count == trains.Count)
                    {
                        bool allPathsClear = true;
                        HashSet<Vector2Int> allPathNodes = new HashSet<Vector2Int>(initialCleared);

                        for (int i = 0; i < paths.Count; i++)
                        {
                            List<Vector2Int> path = paths[i];
                            if (path == null || path.Count == 0)
                                continue;

                            for (int j = 1; j < path.Count; j++)
                            {
                                Vector2Int pathNode = path[j];
                                if (!initialCleared.Contains(pathNode))
                                {
                                    allPathNodes.Add(pathNode);
                                }
                            }
                        }

                        foreach (Vector2Int pathNode in allPathNodes)
                        {
                            if (trainGrid.IsCellOccupied(pathNode))
                            {
                                TrainCar blockingTrain = trainGrid.GetTrainCarAt(pathNode);
                                if (blockingTrain != null && !validTrains.Contains(blockingTrain))
                                {
                                    allPathsClear = false;
                                    break;
                                }
                            }
                        }

                        if (allPathsClear)
                        {
                            chosenTunnelPos = tunnelPos;
                            chosenTunnelNodeData = tunnelNodeData;
                            break;
                        }
                    }
                }

                if (chosenTunnelNodeData == null || paths == null || destinationNodes == null || validTrains.Count == 0)
                {
                    yield break;
                }

                foreach (TrainCar train in validTrains)
                {
                    if (train != null)
                    {
                        train.SetColliderEnabled(false);
                    }
                }

                yield return new WaitForSeconds(0.2f);

                yield return StartCoroutine(MoveTrainClusterAlongPaths(validTrains, paths, destinationNodes, trains, triggerTunnelCheckOnComplete: false));

                int trainsDeactivated = 0;
                foreach (TrainCar train in validTrains)
                {
                    if (train == null || !train.gameObject.activeSelf)
                        continue;

                    TunnelArrivalEffect.PlayAt(trainGrid, chosenTunnelPos);

                    trainGrid.RemoveTrainCar(train);
                    train.gameObject.SetActive(false);
                    trainsDeactivated++;
                }

                if (trainsDeactivated > 0 && UIManager.Instance != null)
                {
                    UIManager.Instance.OnTrainEnteredTunnel(trainsDeactivated);
                }

                clusterDelivered = trainsDeactivated > 0;

                if (clusterDelivered)
                {
                    if (AudioManager.Instance != null)
                    {
                        AudioManager.Instance.PlaySFX("tunnel_complete");
                    }
                }

                Dictionary<Vector2Int, Vector3> originalNodeScales = new Dictionary<Vector2Int, Vector3>();
                List<Tweener> nodeShrinkTweens = new List<Tweener>();
                const float nodeScaleDownDuration = 0.35f;

                foreach (Vector2Int nodePos in clusterNodes)
                {
                    if (nodePos == chosenTunnelPos)
                        continue;

                    GameObject nodeObj = trainGrid.GetNodeGameObject(nodePos);
                    if (nodeObj == null)
                        continue;

                    Transform nodeTransform = nodeObj.transform;
                    if (!originalNodeScales.ContainsKey(nodePos))
                    {
                        originalNodeScales[nodePos] = nodeTransform.localScale;
                    }

                    Tweener nodeTween = nodeTransform
                        .DOScale(Vector3.zero, nodeScaleDownDuration)
                        .SetEase(Ease.Linear);
                    nodeShrinkTweens.Add(nodeTween);
                }

                if (nodeShrinkTweens.Count > 0 && nodeScaleDownDuration > 0f)
                {
                    yield return new WaitForSeconds(nodeScaleDownDuration);
                }

                foreach (Vector2Int nodePos in clusterNodes)
                {
                    if (nodePos != chosenTunnelPos)
                    {
                        trainGrid.SetNodeValidity(nodePos, false);
                    }
                }

                foreach (var kvp in originalNodeScales)
                {
                    Vector2Int nodePos = kvp.Key;
                    GameObject nodeObj = trainGrid.GetNodeGameObject(nodePos);
                    if (nodeObj != null)
                    {
                        nodeObj.transform.localScale = kvp.Value;
                    }
                }

                selectionManager?.ClearTrainSelection();
                selectionManager?.ClearNodeSelection();
                trainGrid?.ClearPathVisualization();
                clusterDelivered = true;
            }
            finally
            {
                if (clusterDelivered)
                {
                    SpecialTrainBehaviorManager.Instance?.OnTunnelClusterDelivered(validTrains);
                }

                if (acquiredLock)
                {
                    tunnelTransferInProgress = false;
                }
                else if (skipLock)
                {
                    tunnelTransferInProgress = false;

                    if (clusterDelivered)
                    {
                        StartCoroutine(DelayedCheckTunnelAfterClusterDelivery());
                    }
                }
            }
        }

        private void PlayClusterNodeSparkle(IEnumerable<Vector2Int> clusterNodes)
        {
            if (trainGrid == null || clusterNodes == null)
                return;

            // If any node in the cluster contains a Rock train, skip sparkle effects.
            foreach (Vector2Int node in clusterNodes)
            {
                TrainCar t = trainGrid.GetTrainCarAt(node);
                if (t != null && IsRockTrain(t))
                {
                    return;
                }
            }

            foreach (Vector2Int node in clusterNodes)
            {
                trainGrid.PlayNodeParticle(node);
            }
        }

        // ...existing helper coroutine MoveTrainClusterAlongPaths and other methods referenced ...
    }
}
