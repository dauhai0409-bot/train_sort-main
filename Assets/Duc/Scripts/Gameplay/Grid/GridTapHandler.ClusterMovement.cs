using System.Collections.Generic;
using UnityEngine;
using TrainSort.Level;
using TrainSort.Train;

namespace TrainSort.Core
{
    public partial class GridTapHandler
    {
        #region Cluster Movement Handlers
        private void HandleClusterMoveWithOriginalLogic(
            List<TrainCar> trainsToAssign,
            int maxTrainsToMove,
            HashSet<Vector2Int> initialCleared,
            List<Vector2Int> chainDestinations,
            HashSet<Vector2Int> targetClusterSet,
            out List<TrainCar> assignedTrains,
            out List<List<Vector2Int>> clusterPaths,
            out List<GridNodeData> destinationNodeData)
        {
            assignedTrains = new List<TrainCar>();
            clusterPaths = new List<List<Vector2Int>>();
            destinationNodeData = new List<GridNodeData>();
            HashSet<Vector2Int> reservedBlockedCells = new HashSet<Vector2Int>();

            for (int i = 0; i < maxTrainsToMove; i++)
            {
                TrainCar trainToMove = trainsToAssign[i];
                if (!CanTrainMove(trainToMove))
                    continue;

                Vector2Int destination = Vector2Int.zero;
                bool destinationFound = false;
                List<Vector2Int> precomputedPath = null;

                HashSet<Vector2Int> tempClearedForCheck = new HashSet<Vector2Int>(initialCleared);
                tempClearedForCheck.Add(trainToMove.CurrentGridPosition);
                foreach (TrainCar assignedTrain in assignedTrains)
                {
                    if (assignedTrain != null)
                        tempClearedForCheck.Add(assignedTrain.CurrentGridPosition);
                }

                foreach (Vector2Int emptyNode in chainDestinations)
                {
                    if (reservedBlockedCells.Contains(emptyNode) || emptyNode == trainToMove.CurrentGridPosition)
                        continue;

                    List<Vector2Int> testPath = trainGrid.FindPathThroughTrackNodes(
                        trainToMove.CurrentGridPosition,
                        emptyNode,
                        tempClearedForCheck,
                        reservedBlockedCells);

                    if (testPath != null && testPath.Count > 0)
                    {
                        destination = emptyNode;
                        destinationFound = true;
                        precomputedPath = testPath;
                        break;
                    }
                }

                if (!destinationFound || destination == Vector2Int.zero)
                    continue;

                if (reservedBlockedCells.Contains(destination) || destination == trainToMove.CurrentGridPosition)
                    continue;

                List<Vector2Int> path = precomputedPath;
                if (path == null)
                {
                    HashSet<Vector2Int> tempCleared = new HashSet<Vector2Int>(initialCleared);
                    tempCleared.Add(trainToMove.CurrentGridPosition);
                    foreach (TrainCar assignedTrain in assignedTrains)
                    {
                        if (assignedTrain != null)
                            tempCleared.Add(assignedTrain.CurrentGridPosition);
                    }

                    path = trainGrid.FindPathThroughTrackNodes(
                        trainToMove.CurrentGridPosition,
                        destination,
                        tempCleared,
                        reservedBlockedCells);
                }

                path = SanitizePathNoCycles(path);

                if (path != null && path.Count > 0)
                {
                    List<Vector2Int> cachedSharedPath = GetCachedHighlightedPath(destination);
                    Dictionary<Vector2Int, int> cachedIndexLookup = BuildSharedPathIndexLookup(cachedSharedPath);

                    if (enableMovementDebugLogs)
                    {
                        string pathStr = string.Join(" -> ", path);
                    }

                    path = MergePathWithSharedPath(path, cachedSharedPath, cachedIndexLookup, destination);

                    if (!path.Contains(destination))
                        path.Add(destination);
                    else if (path[path.Count - 1] != destination)
                    {
                        path.Remove(destination);
                        path.Add(destination);
                    }

                    GridNodeData destNodeData = trainGrid.GetNodeData(destination);
                    if (destNodeData == null)
                        continue;

                    assignedTrains.Add(trainToMove);
                    clusterPaths.Add(new List<Vector2Int>(path));
                    destinationNodeData.Add(destNodeData);
                    reservedBlockedCells.Add(destination);
                }
            }
        }

        private void HandleClusterMoveWithSharedPath(
            List<TrainCar> trainsToAssign,
            int maxTrainsToMove,
            List<Vector2Int> sharedAnchorPath,
            HashSet<Vector2Int> targetClusterSet,
            List<Vector2Int> chainDestinations,
            HashSet<Vector2Int> initialCleared,
            Vector2Int mainTarget,
            out List<TrainCar> assignedTrains,
            out List<List<Vector2Int>> clusterPaths,
            out List<GridNodeData> destinationNodeData)
        {
            assignedTrains = new List<TrainCar>();
            clusterPaths = new List<List<Vector2Int>>();
            destinationNodeData = new List<GridNodeData>();

            Dictionary<TrainCar, List<Vector2Int>> perTrainPaths = new Dictionary<TrainCar, List<Vector2Int>>();
            Dictionary<TrainCar, Vector2Int> perTrainDest = new Dictionary<TrainCar, Vector2Int>();

            List<Vector2Int> anchorPath = new List<Vector2Int>(sharedAnchorPath);
            Dictionary<TrainCar, int> trainStartOffset = new Dictionary<TrainCar, int>();

            int anchorCount = anchorPath.Count;
            if (anchorCount == 0)
                return;

            List<Vector2Int> availableDestinations = new List<Vector2Int>();
            availableDestinations.Add(mainTarget);
            foreach (Vector2Int node in chainDestinations)
            {
                if (node != mainTarget && !availableDestinations.Contains(node))
                    availableDestinations.Add(node);
            }

            for (int i = 0; i < maxTrainsToMove; i++)
            {
                TrainCar trainToMove = trainsToAssign[i];
                if (!CanTrainMove(trainToMove))
                    continue;

                HashSet<Vector2Int> tempCleared = new HashSet<Vector2Int>(initialCleared);
                tempCleared.Add(trainToMove.CurrentGridPosition);
                foreach (var kvp in perTrainPaths)
                {
                    TrainCar assigned = kvp.Key;
                    if (assigned != null)
                    {
                        List<Vector2Int> existingPath = kvp.Value;
                        foreach (Vector2Int node in existingPath)
                            tempCleared.Add(node);
                    }
                }

                List<Vector2Int> pathToAnchor = trainGrid.FindPathThroughTrackNodes(
                    trainToMove.CurrentGridPosition,
                    anchorPath[0],
                    tempCleared,
                    new HashSet<Vector2Int>());

                if (pathToAnchor == null || pathToAnchor.Count == 0)
                    continue;

                if (pathToAnchor[pathToAnchor.Count - 1] != anchorPath[0])
                    pathToAnchor.Add(anchorPath[0]);

                List<Vector2Int> path = new List<Vector2Int>(pathToAnchor);

                int assignedDestIndex = Mathf.Min(i, availableDestinations.Count - 1);
                Vector2Int assignedDestination = availableDestinations[assignedDestIndex];
                int destinationIndexInAnchor = anchorPath.IndexOf(assignedDestination);
                if (destinationIndexInAnchor < 0)
                {
                    anchorPath.Add(assignedDestination);
                    destinationIndexInAnchor = anchorPath.Count - 1;
                }

                for (int j = 1; j <= destinationIndexInAnchor; j++)
                {
                    Vector2Int node = anchorPath[j];
                    if (path[path.Count - 1] != node)
                        path.Add(node);
                }

                perTrainPaths[trainToMove] = path;
                perTrainDest[trainToMove] = assignedDestination;
                trainStartOffset[trainToMove] = destinationIndexInAnchor;
            }

            foreach (var kvp in perTrainPaths)
            {
                TrainCar trainCar = kvp.Key;
                List<Vector2Int> finalPath = SanitizePathNoCycles(kvp.Value);
                Vector2Int destination = perTrainDest[trainCar];
                GridNodeData destNodeData = trainGrid.GetNodeData(destination);
                if (destNodeData == null)
                    continue;

                assignedTrains.Add(trainCar);
                clusterPaths.Add(finalPath);
                destinationNodeData.Add(destNodeData);
            }
        }

        private List<Vector2Int> SanitizePathNoCycles(List<Vector2Int> path)
        {
            if (path == null || path.Count == 0)
                return path;

            List<Vector2Int> result = new List<Vector2Int>();
            HashSet<Vector2Int> seen = new HashSet<Vector2Int>();

            foreach (Vector2Int node in path)
            {
                if (seen.Contains(node))
                {
                    continue;
                }

                result.Add(node);
                seen.Add(node);
            }

            return result;
        }
        #endregion
    }
}

