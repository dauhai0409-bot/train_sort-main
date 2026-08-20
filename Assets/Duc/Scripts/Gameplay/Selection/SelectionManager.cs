using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using TrainSort.Train;
using TrainSort.Level;

namespace TrainSort.Core
{
    public class SelectionManager : MonoBehaviour
    {
        [SerializeField] private TrainGrid trainGrid;

        public TrainCar SelectedTrain { get; private set; }
        public GridNodeData SelectedNode { get; private set; }
        public IReadOnlyList<Vector2Int> SelectedNodeCluster => selectedNodeCluster;
        public IReadOnlyList<TrainCar> SelectedTrainCluster => selectedTrainCluster;

        public bool HasSelectedTrain => SelectedTrain != null;

        private readonly List<Vector2Int> selectedNodeCluster = new List<Vector2Int>();
        private readonly List<TrainCar> selectedTrainCluster = new List<TrainCar>();

        public void AttachTrainGrid(TrainGrid grid)
        {
            trainGrid = grid;
        }

        public void SelectTrain(TrainCar car)
        {
            if (car == null)
            {
                ClearTrainSelection();
                return;
            }
            
            StopCurrentTapAnimations();
            
            SelectedTrain = car;
            selectedNodeCluster.Clear();
            selectedTrainCluster.Clear();

            if (trainGrid != null)
            {
                List<Vector2Int> nodeCluster = new List<Vector2Int>();
                List<TrainCar> trainCluster = new List<TrainCar>();
                trainGrid.GetNodeAndTrainClusters(car, nodeCluster, trainCluster);

                selectedTrainCluster.AddRange(trainCluster);

                selectedNodeCluster.AddRange(nodeCluster);

                HighlightVisibleTrainNodes(selectedTrainCluster);

                GridNodeData currentNode = trainGrid.GetNodeData(car.CurrentGridPosition);
                SelectNode(currentNode);
            }
            else
            {
                selectedTrainCluster.Add(car);
            }
            
            ApplyTapAnimationState(selectedTrainCluster, true);
        }

        public void SelectNode(GridNodeData node)
        {
            SelectedNode = node;

            if (trainGrid == null)
                return;

            if (node != null)
            {
                trainGrid.SetSelectedNode(node.index);
            }
            else
            {
                trainGrid.ClearSelectedNode();
            }
        }

        public void ClearTrainSelection()
        {
            StopCurrentTapAnimations();
            
            SelectedTrain = null;
            selectedNodeCluster.Clear();
            selectedTrainCluster.Clear();

            if (trainGrid != null)
            {
                trainGrid.ClearTrainSelectionHighlights();
                trainGrid.ClearDestinationHighlight();
            }
        }

        public void ClearNodeSelection()
        {
            SelectedNode = null;
            trainGrid?.ClearSelectedNode();
        }

        public void ClearAllSelections()
        {
            ClearTrainSelection();
            ClearNodeSelection();
        }

        private void StopCurrentTapAnimations()
        {
            if (selectedTrainCluster.Count > 0)
            {
                ApplyTapAnimationState(selectedTrainCluster, false);
                return;
            }

            if (SelectedTrain != null)
            {
                SelectedTrain.StopTapAnimation();
            }
        }

        private void ApplyTapAnimationState(IEnumerable<TrainCar> trains, bool isActive)
        {
            if (trains == null)
                return;

            foreach (TrainCar train in trains)
            {
                if (train == null)
                    continue;

                if (train.ShouldDisablePathfinding)
                    continue;

                if (isActive)
                {
                    train.StartTapAnimation();
                }
                else
                {
                    train.StopTapAnimation();
                }
            }
        }

        private void HighlightVisibleTrainNodes(IEnumerable<TrainCar> trains)
        {
            if (trainGrid == null)
                return;

            List<TrainCar> visibleTrains = trains?
                .Where(t => t != null && !t.ShouldDisablePathfinding)
                .ToList();

            if (visibleTrains == null || visibleTrains.Count == 0)
            {
                trainGrid.HighlightTrainSelectionNodes(null);
                return;
            }

            trainGrid.HighlightTrainSelectionNodes(visibleTrains);
        }

    }
}

