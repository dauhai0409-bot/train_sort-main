using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using TrainSort.Train;
using TrainSort.Level;

namespace TrainSort.Core
{
    public partial class GridTapHandler
    {
        #region Raycast Utilities
        private TrainCar TryRaycastTrain(Ray ray)
        {
            RaycastHit hit;
            int maskValue = trainLayerMask.value == 0 ? Physics.DefaultRaycastLayers : trainLayerMask.value;
            if (Physics.Raycast(ray, out hit, Mathf.Infinity, maskValue))
            {
                TrainCar trainCar = hit.collider.GetComponentInParent<TrainCar>();
                if (trainCar != null)
                    return trainCar;
            }
            return null;
        }

        private bool TryGetWorldHit(Ray ray, out Vector3 worldHitPoint)
        {
            worldHitPoint = Vector3.zero;
            RaycastHit hit;
            int maskValue = gridLayerMask.value == 0 ? Physics.DefaultRaycastLayers : gridLayerMask.value;
            if (Physics.Raycast(ray, out hit, Mathf.Infinity, maskValue))
            {
                worldHitPoint = hit.point;
                return true;
            }

            if (usePlaneFallback)
            {
                Plane gridPlane = new Plane(planeNormal, trainGrid.GridOrigin);
                float enter;
                if (gridPlane.Raycast(ray, out enter))
                {
                    worldHitPoint = ray.GetPoint(enter);
                    return true;
                }
            }
            return false;
        }
        #endregion

        #region Animation Utilities
        private void TriggerCannotMoveAnimation()
        {
            if (selectionManager == null)
                return;

            IReadOnlyList<TrainCar> cluster = selectionManager.SelectedTrainCluster;
            bool triggered = false;

            if (cluster != null && cluster.Count > 0)
            {
                foreach (TrainCar train in cluster)
                {
                    if (train == null)
                        continue;

                    train.PlayCannotMoveAnimation();
                    triggered = true;
                }
            }

            if (!triggered)
                selectionManager.SelectedTrain?.PlayCannotMoveAnimation();

            if (AudioManager.Instance != null)
            {
                AudioManager.Instance.PlaySFX("train_cannot_move");
            }
        }

        private void TriggerCannotMoveAnimation(TrainCar singleTrain)
        {
            if (singleTrain == null)
                return;

            singleTrain.PlayCannotMoveAnimation();

            if (AudioManager.Instance != null)
            {
                AudioManager.Instance.PlaySFX("train_cannot_move");
            }
        }
        #endregion

        #region Path Utilities
        private Dictionary<Vector2Int, int> BuildSharedPathIndexLookup(List<Vector2Int> sharedPath)
        {
            if (sharedPath == null || sharedPath.Count == 0)
                return null;

            Dictionary<Vector2Int, int> lookup = new Dictionary<Vector2Int, int>();
            for (int i = 0; i < sharedPath.Count; i++)
            {
                Vector2Int node = sharedPath[i];
                if (!lookup.ContainsKey(node))
                    lookup[node] = i;
            }

            return lookup;
        }

        private List<Vector2Int> BuildFallbackAnchorPath(TrainCar referenceTrain, Vector2Int targetPos, HashSet<Vector2Int> clearedCells)
        {
            if (referenceTrain == null || trainGrid == null)
                return null;

            HashSet<Vector2Int> tempCleared = new HashSet<Vector2Int>(clearedCells);
            tempCleared.Add(referenceTrain.CurrentGridPosition);

            List<Vector2Int> fallbackPath = trainGrid.FindPathThroughTrackNodes(
                referenceTrain.CurrentGridPosition,
                targetPos,
                tempCleared,
                new HashSet<Vector2Int>());

            if (fallbackPath != null && fallbackPath.Count > 0)
            {
                if (!fallbackPath.Contains(targetPos))
                    fallbackPath.Add(targetPos);
            }

            return fallbackPath;
        }

        private List<Vector2Int> MergePathWithSharedPath(
            List<Vector2Int> originalPath,
            List<Vector2Int> sharedPath,
            Dictionary<Vector2Int, int> sharedIndexLookup,
            Vector2Int destination)
        {

            if (originalPath == null || sharedPath == null || sharedIndexLookup == null)
                return originalPath;

            if (!sharedIndexLookup.ContainsKey(destination))
                return originalPath;

            int firstSharedIndexInPath = -1;
            int sharedPathStartIndex = -1;
            for (int i = 0; i < originalPath.Count; i++)
            {
                Vector2Int node = originalPath[i];
                if (sharedIndexLookup.TryGetValue(node, out int sharedIdx))
                {
                    firstSharedIndexInPath = i;
                    sharedPathStartIndex = sharedIdx;
                    break;
                }
            }

            if (firstSharedIndexInPath == -1)
            {
                return originalPath;
            }

            List<Vector2Int> mergedPath = new List<Vector2Int>();
            for (int i = 0; i <= firstSharedIndexInPath; i++)
            {
                Vector2Int node = originalPath[i];
                if (mergedPath.Count == 0 || mergedPath[mergedPath.Count - 1] != node)
                    mergedPath.Add(node);
            }

            for (int j = sharedPathStartIndex + 1; j < sharedPath.Count; j++)
            {
                Vector2Int node = sharedPath[j];
                if (mergedPath[mergedPath.Count - 1] == node)
                    continue;

                mergedPath.Add(node);
                if (node == destination)
                    break;
            }

            if (mergedPath[mergedPath.Count - 1] != destination)
            {
                return originalPath;
            }

            return mergedPath;
        }
        #endregion

        #region Train Filtering Utilities
        private List<TrainCar> FilterMovableTrains(List<TrainCar> sourceCluster)
        {
            return sourceCluster
                .Where(t => CanTrainMove(t))
                .ToList();
        }

        private bool CanTrainMove(TrainCar train)
        {
            return train != null && !train.ShouldDisablePathfinding;
        }
        #endregion

        #region Destination Utilities
        private int CountAvailableDestinationSlots(
            HashSet<Vector2Int> targetClusterSet,
            List<Vector2Int> emptyNodes,
            List<TrainCar> sourceCluster)
        {
            if (targetClusterSet == null || targetClusterSet.Count == 0)
                return 0;

            HashSet<Vector2Int> emptySet = emptyNodes != null
                ? new HashSet<Vector2Int>(emptyNodes)
                : new HashSet<Vector2Int>();

            HashSet<TrainCar> sourceSet = new HashSet<TrainCar>(sourceCluster ?? new List<TrainCar>());

            int slotCount = emptySet.Count;

            foreach (Vector2Int node in targetClusterSet)
            {
                if (emptySet.Contains(node))
                    continue;

                TrainCar occupant = trainGrid.GetTrainCarAt(node);
                if (occupant != null && sourceSet.Contains(occupant))
                    slotCount++;
            }

            return slotCount;
        }

        private List<Vector2Int> FilterDestinationsByReachability(
            List<Vector2Int> destinationNodes,
            HashSet<Vector2Int> reachableEmptyNodes,
            HashSet<Vector2Int> reachableSameIDTrainNodes = null)
        {
            if (destinationNodes == null || destinationNodes.Count == 0)
                return destinationNodes;

            List<Vector2Int> filtered = new List<Vector2Int>();
            foreach (Vector2Int node in destinationNodes)
            {
                bool isReachableEmpty = reachableEmptyNodes != null && reachableEmptyNodes.Contains(node);
                bool isReachableTrain = reachableSameIDTrainNodes != null && reachableSameIDTrainNodes.Contains(node);

                if (isReachableEmpty || isReachableTrain)
                    filtered.Add(node);
            }

            return filtered.Count > 0 ? filtered : destinationNodes;
        }
        #endregion
    }
}

