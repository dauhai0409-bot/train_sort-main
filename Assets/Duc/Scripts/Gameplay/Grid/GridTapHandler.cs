using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;
using TrainSort.Train;
using TrainSort.Level;
using TrainSort.Core;
using DG.Tweening;

namespace TrainSort.Core
{
    public partial class GridTapHandler : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private Camera mainCamera;
        [SerializeField] private TrainGrid trainGrid;
        [SerializeField] private SelectionManager selectionManager;

        [Header("Layer Settings")]
        [SerializeField] private LayerMask gridLayerMask = -1;
        [SerializeField] private LayerMask trainLayerMask = -1;
        [Header("Raycast Settings")]
        [SerializeField] private bool usePlaneFallback = true;
        
        [SerializeField] private Vector3 planeNormal = Vector3.up;

        [Header("Debug")]
        [SerializeField] private bool enableMovementDebugLogs = false;

        [Header("State")]
        [SerializeField] private bool isTrainMoving = false; 
        private bool tunnelTransferInProgress = false;

        private HashSet<TrainCar> movingTrains = new HashSet<TrainCar>();
        private Dictionary<TrainCar, HashSet<Vector2Int>> movingTrainPlannedPositions = new Dictionary<TrainCar, HashSet<Vector2Int>>();

        public bool IsTrainMoving => movingTrains != null && movingTrains.Count > 0;

        private readonly List<TrainCar> singleTrainHighlightBuffer = new List<TrainCar>(1);

        private Dictionary<Vector2Int, TrainCar> reservedNodeOwners = new Dictionary<Vector2Int, TrainCar>();

        private IEnumerator ClusterMovementWrapper(
            List<TrainCar> assignedTrains,
            List<List<Vector2Int>> clusterPaths,
            List<GridNodeData> destinationNodeData,
            List<TrainCar> trainsToAssign)
        {
            if (assignedTrains != null)
            {
                for (int i = 0; i < assignedTrains.Count; i++)
                {
                    var t = assignedTrains[i];
                    if (t != null)
                    {
                        movingTrains.Add(t);
                        // store planned positions if clusterPaths provided and aligned
                        if (clusterPaths != null && i < clusterPaths.Count && clusterPaths[i] != null)
                        {
                            movingTrainPlannedPositions[t] = new HashSet<Vector2Int>(clusterPaths[i]);
                        }
                        else
                        {
                            // fallback: ensure current pos present
                            movingTrainPlannedPositions[t] = new HashSet<Vector2Int> { t.CurrentGridPosition };
                        }
                    }
                }
            }
            isTrainMoving = movingTrains.Count > 0;

            yield return StartCoroutine(MoveTrainClusterAlongPaths(assignedTrains, clusterPaths, destinationNodeData, trainsToAssign));

            if (assignedTrains != null)
            {
                foreach (var t in assignedTrains)
                {
                    if (t != null)
                    {
                        movingTrains.Remove(t);
                        movingTrainPlannedPositions.Remove(t);
                    }
                }
            }
            isTrainMoving = movingTrains.Count > 0;

            ClearReservationsForTrains(assignedTrains);
        }

        private void Awake()
        {
            if (mainCamera == null)
            {
                mainCamera = Camera.main;
            }

            if (trainGrid == null)
            {
                trainGrid = FindObjectOfType<TrainGrid>();
            }

            if (selectionManager == null)
            {
                selectionManager = FindObjectOfType<SelectionManager>();
                if (selectionManager == null)
                {
                    selectionManager = gameObject.AddComponent<SelectionManager>();
                }
            }

            if (selectionManager != null && trainGrid != null)
            {
                selectionManager.AttachTrainGrid(trainGrid);
            }
        }

        private void OnValidate()
        {
            if (selectionManager != null && trainGrid != null)
            {
                selectionManager.AttachTrainGrid(trainGrid);
            }
        }

        public void HandleTap(Vector2 screenPosition)
        {
            if (mainCamera == null || trainGrid == null)
            {
                return;
            }

            Ray ray = mainCamera.ScreenPointToRay(screenPosition);

            TrainCar hitTrain = TryRaycastTrain(ray);
            if (hitTrain != null)
            {
                HandleTrainSelection(hitTrain);
                return;
            }

            if (!TryGetWorldHit(ray, out Vector3 worldHitPoint))
            {
                selectionManager?.ClearAllSelections();
                return;
            }

            GridNodeData node = trainGrid.GetNodeFromTapPosition(worldHitPoint);
            if (node == null)
            {
                selectionManager?.ClearNodeSelection();
                return;
            }

            HandleNodeTap(node);
        }

        private void ReserveNodesForTrain(TrainCar train, IEnumerable<Vector2Int> nodes)
        {
            if (train == null || nodes == null)
                return;
            foreach (var n in nodes)
            {
                if (!reservedNodeOwners.ContainsKey(n))
                    reservedNodeOwners[n] = train;
            }
        }

        private void ClearReservationsForTrain(TrainCar train)
        {
            if (train == null || reservedNodeOwners.Count == 0)
                return;
            var keys = new List<Vector2Int>();
            foreach (var kvp in reservedNodeOwners)
            {
                if (kvp.Value == train)
                    keys.Add(kvp.Key);
            }
            foreach (var k in keys)
                reservedNodeOwners.Remove(k);
        }

        private void ClearReservationsForTrains(IEnumerable<TrainCar> trains)
        {
            if (trains == null) return;
            foreach (var t in trains)
                ClearReservationsForTrain(t);
        }

        private void ClearAllReservations()
        {
            reservedNodeOwners.Clear();
        }

        private bool IsNodeReservedByOther(Vector2Int pos, int trainID)
        {
            if (reservedNodeOwners.TryGetValue(pos, out TrainCar owner))
            {
                return owner != null && owner.TrainID != trainID;
            }
            return false;
        }

        private bool IsCellOccupiedConsideringReservation(Vector2Int pos, int trainID)
        {
            if (trainGrid != null && trainGrid.IsCellOccupied(pos))
            {
                TrainCar t = trainGrid.GetTrainCarAt(pos);
                if (t != null && t.TrainID == trainID)
                    return false; 
                return true;
            }
            if (IsNodeReservedByOther(pos, trainID))
                return true;
            return false;
        }

        private IEnumerator ClearReservationsAfterMovement(List<TrainCar> trains)
        {
            yield return new WaitUntil(() =>
            {
                if (trains == null || trains.Count == 0) return true;
                foreach (var t in trains)
                {
                    if (t != null && movingTrains.Contains(t))
                        return false;
                }
                return true;
            });

            ClearReservationsForTrains(trains);
        }
        private void ClearAllPathHighlighting()
        {
            trainGrid?.HighlightTrackNodes(null);
            InvalidateHighlightCache();
        }

        public void ForceRecalculateHighlight()
        {
            if (selectionManager?.SelectedTrain != null)
            {
                InvalidateHighlightCache();
                HighlightPathsToValidTargets(selectionManager.SelectedTrain);
            }
        }
    }
}
