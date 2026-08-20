using System.Collections.Generic;
using System.Collections;
using System.Linq;
using UnityEngine;
using TrainSort.Level;
using TrainSort.Train;
using TrainSort.Train.SpecialTrains;
using Duc;

namespace TrainSort.Core
{
    public partial class GridTapHandler
    {
        private Dictionary<Vector2Int, List<Vector2Int>> cachedHighlightedPaths;

        private HashSet<Vector2Int> transferringClusterKeys = new HashSet<Vector2Int>();
        
        private Vector2Int GetClusterKey(HashSet<Vector2Int> cluster)
        {
            Vector2Int key = new Vector2Int(int.MaxValue, int.MaxValue);
            foreach (var p in cluster)
            {
                if (p.x < key.x || (p.x == key.x && p.y < key.y))
                    key = p;
            }
            return key;
        }

        private IEnumerator HandleFullClusterTunnelSequence(List<TrainCar> trainsInCluster, HashSet<Vector2Int> nodeClusterSet, Vector2Int clusterKey)
        {
            yield return StartCoroutine(PlayFullTrainAnimationThenMove(trainsInCluster, nodeClusterSet));
            transferringClusterKeys.Remove(clusterKey);
        }

        private void HandleNodeTap(GridNodeData node)
        {
            VibrationManager.Medium();
            if (isTrainMoving)
            {
                return;
            }

            if (selectionManager == null)
                return;
            selectionManager.SelectNode(node);

            if (!selectionManager.HasSelectedTrain)
                return;

            TrainCar selTrain = selectionManager.SelectedTrain;
            if (selTrain == null)
                return;

            var highlighted = GetCachedHighlightedPath(node.index);
            if (highlighted == null || highlighted.Count == 0)
            {
                if (trainGrid != null)
                    HighlightPathsToValidTargets(selTrain);

                highlighted = GetCachedHighlightedPath(node.index);
            }

            // only highlight node if it's a valid destination (has a path to it)
            if (highlighted != null && highlighted.Count > 0)
            {
                trainGrid?.HighlightDestinationNode(node.index);
            }
            else
            {
                trainGrid?.ClearDestinationHighlight();
            }

            if (!node.isValid)
            {
                TriggerCannotMoveAnimation(selTrain);
                trainGrid?.ShowInvalidNodeFeedback(node.index);
                return;
            }

            if (IsNodeReservedByOther(node.index, selTrain.TrainID))
            {
                TriggerCannotMoveAnimation(selTrain);
                trainGrid?.ShowInvalidNodeFeedback(node.index);
                return;
            }

            if (trainGrid != null && trainGrid.IsCellOccupied(node.index))
            {
                TrainCar occ = trainGrid.GetTrainCarAt(node.index);
                if (occ != null && occ.TrainID != selTrain.TrainID)
                {
                    IReadOnlyList<TrainCar> selectedCluster = selectionManager?.SelectedTrainCluster;
                    bool isInCluster = selectedCluster != null && selectedCluster.Contains(occ);
                    
                    if (!isInCluster)
                    {
                        TriggerCannotMoveAnimation(selTrain);
                        trainGrid?.ShowInvalidNodeFeedback(node.index);
                        return;
                    }
                }
            }

            TryMoveSelectedTrainToNode(node);
        }

        private void HandleTrainSelection(TrainCar trainCar)
        {
            VibrationManager.Medium();
            if (isTrainMoving)
            {
                return;
            }

            if (selectionManager == null)
                return;

            if (IsHammerModeActive)
            {
                if (HandleHammerTrainSelection(trainCar))
                    return;
            }

            if (trainCar != null && trainCar.ShouldDisablePathfinding)
            {
                TriggerCannotMoveAnimation(trainCar);
                SpecialTrainBehaviorManager.Instance?.HandleBlockedTap(trainCar);
                return;
            }

            if (TimeManager.Instance != null && !TimeManager.Instance.IsRunning && TimeManager.Instance.TimeLimit > 0f)
            {
                TimeManager.Instance.StartTimer();
            }

            if (selectionManager.SelectedTrain == trainCar)
            {
                ClearSelection();
            }
            else
            {
                if (trainGrid != null)
                    TryHandleFullClusterTunnelFromTap(trainCar);

                // Force invalidate cache ngay lập tức
                InvalidateHighlightCache();
                selectionManager.SelectTrain(trainCar);
                
                if (trainGrid != null)
                    HighlightPathsToValidTargets(trainCar);

                // Play train select sound
                if (AudioManager.Instance != null)
                {
                    AudioManager.Instance.PlaySFX("train_select");
                }
            }
        }

        private void ClearSelection()
        {
            selectionManager?.ClearTrainSelection();
            selectionManager?.ClearNodeSelection();
            trainGrid?.ClearPathVisualization();
            trainGrid?.ClearDestinationHighlight();
            InvalidateHighlightCache();
        }

        private void InvalidateHighlightCache()
        {
            ClearHighlightedPathCache();
            lastHighlightedClusterPositions.Clear();
        }

        private bool TryHandleFullClusterTunnelFromTap(TrainCar trainCar)
        {
            if (trainCar == null || trainGrid == null)
                return false;

            List<Vector2Int> nodeCluster = new List<Vector2Int>();
            HashSet<Vector2Int> nodeClusterSet = new HashSet<Vector2Int>();
            trainGrid.BuildNodeCluster(trainCar.CurrentGridPosition, nodeCluster, nodeClusterSet);

            if (nodeClusterSet.Count != 4)
                return false;

            if (!ValidateFullCluster(nodeClusterSet, trainCar))
                return false;

            List<TrainCar> trainsInCluster = GetTrainsInCluster(nodeClusterSet, trainCar);
            
            if (trainsInCluster.Count != 4)
                return false;

            Vector2Int clusterKey = GetClusterKey(nodeClusterSet);
            // if this cluster is already transferring, don't start another transfer for it
            if (transferringClusterKeys.Contains(clusterKey))
                return false;

            // mark and start wrapper coroutine
            transferringClusterKeys.Add(clusterKey);
            PlayClusterNodeSparkle(nodeClusterSet);
            StartCoroutine(HandleFullClusterTunnelSequence(trainsInCluster, nodeClusterSet, clusterKey));
            return true;
        }

        private bool ValidateFullCluster(HashSet<Vector2Int> nodeClusterSet, TrainCar targetTrain)
        {
            int targetTrainID = targetTrain.TrainID;
            TrainCar[] allTrainsInScene = Object.FindObjectsOfType<TrainCar>();

            foreach (Vector2Int nodePos in nodeClusterSet)
            {
                TrainCar trainAtNode = trainGrid.GetTrainCarAt(nodePos);

                if (trainAtNode != null)
                {
                    if (trainAtNode.TrainID != targetTrainID || trainAtNode.ShouldDisablePathfinding)
                        return false;
                }
                else
                {
                    bool foundValidTrain = false;
                    foreach (TrainCar t in allTrainsInScene)
                    {
                        if (t != null &&
                            t.CurrentGridPosition == nodePos &&
                            t.TrainID == targetTrainID &&
                            !t.ShouldDisablePathfinding)
                        {
                            foundValidTrain = true;
                            break;
                        }
                    }
                    if (!foundValidTrain)
                        return false;
                }
            }
            return true;
        }

        private List<TrainCar> GetTrainsInCluster(HashSet<Vector2Int> nodeClusterSet, TrainCar targetTrain)
        {
            List<TrainCar> trainsInCluster = new List<TrainCar>();
            int targetTrainID = targetTrain.TrainID;
            TrainCar[] allTrainsInScene = Object.FindObjectsOfType<TrainCar>();

            foreach (Vector2Int nodePos in nodeClusterSet)
            {
                TrainCar trainAtNode = trainGrid.GetTrainCarAt(nodePos);

                if (trainAtNode != null)
                {
                    if (trainAtNode.TrainID == targetTrainID && !trainAtNode.ShouldDisablePathfinding)
                        trainsInCluster.Add(trainAtNode);
                }
                else
                {
                    foreach (TrainCar t in allTrainsInScene)
                    {
                        if (t != null &&
                            t.CurrentGridPosition == nodePos &&
                            t.TrainID == targetTrainID &&
                            !t.ShouldDisablePathfinding)
                        {
                            trainsInCluster.Add(t);
                            break;
                        }
                    }
                }
            }

            return trainsInCluster;
        }

        private void CacheHighlightedPaths(Dictionary<Vector2Int, List<Vector2Int>> paths)
        {
            if (paths == null || paths.Count == 0)
            {
                ClearHighlightedPathCache();
                return;
            }

            if (cachedHighlightedPaths == null)
                cachedHighlightedPaths = new Dictionary<Vector2Int, List<Vector2Int>>();
            else
                cachedHighlightedPaths.Clear();

            foreach (var kvp in paths)
            {
                List<Vector2Int> path = kvp.Value;
                if (path == null || path.Count == 0)
                    continue;

                cachedHighlightedPaths[kvp.Key] = new List<Vector2Int>(path);
            }

            if (cachedHighlightedPaths.Count == 0)
                cachedHighlightedPaths = null;
        }

        private void ClearHighlightedPathCache()
        {
            if (cachedHighlightedPaths != null)
            {
                cachedHighlightedPaths.Clear();
                cachedHighlightedPaths = null;
            }
        }

        private List<Vector2Int> GetCachedHighlightedPath(Vector2Int targetNode)
        {
            if (cachedHighlightedPaths == null)
                return null;

            if (cachedHighlightedPaths.TryGetValue(targetNode, out List<Vector2Int> path))
                return path;

            return null;
        }
    }
}
