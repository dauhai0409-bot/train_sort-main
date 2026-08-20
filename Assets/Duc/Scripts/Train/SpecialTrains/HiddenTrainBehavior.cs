using System.Collections.Generic;
using UnityEngine;
using TrainSort.Data;
using TrainSort.Level;
using TrainSort.Train;
using TrainSort.Core;

namespace TrainSort.Train.SpecialTrains
{
    public class HiddenTrainBehavior : ISpecialTrainBehavior
    {
        #region Constants
        private const float HIDDEN_MATERIAL_ALPHA = 0.3f;
        #endregion

        #region Fields
        private TrainCar trainCar;
        private TrainGrid trainGrid;
        private Material hiddenMaterial;
        private Material originalMaterial;
        
        private bool isHidden = true;
        private bool wasBlocked = false;
        private int previousBlockingCount = 0;
        private bool justOpened = false;
        
        private static readonly Vector2Int[] NeighborOffsets = {
            Vector2Int.right, Vector2Int.left, Vector2Int.up, Vector2Int.down
        };
        #endregion

        #region Initialization
        public void Initialize(TrainCar trainCar, TrainTypeData trainTypeData)
        {
            ValidateInitialization(trainCar, trainTypeData);
            
            this.trainCar = trainCar;
            this.originalMaterial = trainTypeData?.trainMaterial;
            
            trainGrid = Object.FindObjectOfType<TrainGrid>();
            InitializeHiddenMaterial(trainTypeData);
            
            InitializeState();
            UpdateVisual();
        }

        private void ValidateInitialization(TrainCar trainCar, TrainTypeData trainTypeData)
        {
            
        }

        private void InitializeHiddenMaterial(TrainTypeData trainTypeData)
        {
            hiddenMaterial = trainTypeData?.hiddenMaterial;
            
            if (hiddenMaterial == null && originalMaterial != null)
            {
                hiddenMaterial = CreateDefaultHiddenMaterial(originalMaterial);
            }
        }

        private Material CreateDefaultHiddenMaterial(Material baseMaterial)
        {
            Material newMaterial = new Material(baseMaterial);
            Color hiddenColor = newMaterial.color;
            hiddenColor.a = HIDDEN_MATERIAL_ALPHA;
            newMaterial.color = hiddenColor;
            return newMaterial;
        }

        private void InitializeState()
        {
            isHidden = true;
            wasBlocked = CheckIfBlocked();
            previousBlockingCount = GetBlockingCount();
        }
        #endregion

        #region Public Interface
        public void UpdateBehavior()
        {
            UpdateHiddenState();
            ResetJustOpenedFlag();
        }

        public bool ShouldDisablePathfinding()
        {
            return isHidden || justOpened;
        }

        public Material GetCurrentMaterial(Material defaultMaterial)
        {
            if (isHidden && hiddenMaterial != null)
            {
                return hiddenMaterial;
            }
            return originalMaterial ?? defaultMaterial;
        }

        public void OnTrainMoved(Vector2Int newPosition)
        {
            UpdateHiddenState();
        }

        public void OnBlockedTap()
        {
            // Hidden trains do not react to taps while hidden.
        }
        #endregion

        #region Hidden State Management
        private void UpdateHiddenState()
        {
            if (!CanUpdateHiddenState())
                return;
            
            if (!isHidden)
                return;
            
            BlockingState currentState = GetCurrentBlockingState();
            
            if (ShouldUnhide(currentState))
            {
                UnhideTrain(currentState);
            }
            
            UpdateBlockingState(currentState);
        }

        private bool CanUpdateHiddenState()
        {
            return trainCar != null && trainGrid != null;
        }

        private bool ShouldUnhide(BlockingState currentState)
        {
            return isHidden && 
                   wasBlocked && 
                   (!currentState.isBlocked || currentState.blockingCount < previousBlockingCount);
        }

        private void UnhideTrain(BlockingState currentState)
        {
            isHidden = false;
            justOpened = true; 
            UpdateVisual();
            ClearSelectionIfThisTrainIsSelected();
            
            // Chạy particle proof khi hidden train được mở
            if (trainCar != null)
            {
                trainCar.PlayProofParticle();
            }

            // Play sound when hidden train is revealed
            if (AudioManager.Instance != null)
            {
                AudioManager.Instance.PlaySFX("hidden_open");
            }
        }

        private void UpdateBlockingState(BlockingState currentState)
        {
            wasBlocked = currentState.isBlocked;
            previousBlockingCount = currentState.blockingCount;
        }

        private void ResetJustOpenedFlag()
        {
            if (justOpened)
            {
                justOpened = false;
            }
        }
        #endregion

        #region Blocking Detection
        private struct BlockingState
        {
            public bool isBlocked;
            public int blockingCount;
            public List<Vector2Int> blockingNeighbors;
        }

        private BlockingState GetCurrentBlockingState()
        {
            Vector2Int trainPos = trainCar.CurrentGridPosition;
            HashSet<Vector2Int> nodeClusterSet = GetNodeClusterSet(trainPos);
            
            List<Vector2Int> blockingNeighbors = GetBlockingNeighbors(trainPos, nodeClusterSet);
            int blockingCount = blockingNeighbors.Count;
            bool isBlocked = blockingCount > 0;
            
            return new BlockingState
            {
                isBlocked = isBlocked,
                blockingCount = blockingCount,
                blockingNeighbors = blockingNeighbors
            };
        }

        private bool CheckIfBlocked()
        {
            return GetCurrentBlockingState().isBlocked;
        }

        private int GetBlockingCount()
        {
            return GetCurrentBlockingState().blockingCount;
        }

        private HashSet<Vector2Int> GetNodeClusterSet(Vector2Int trainPos)
        {
            List<Vector2Int> nodeCluster = new List<Vector2Int>();
            HashSet<Vector2Int> nodeClusterSet = new HashSet<Vector2Int>();
            trainGrid.BuildNodeCluster(trainPos, nodeCluster, nodeClusterSet);
            return nodeClusterSet;
        }

        private List<Vector2Int> GetBlockingNeighbors(Vector2Int trainPos, HashSet<Vector2Int> nodeClusterSet)
        {
            List<Vector2Int> blockingNeighbors = new List<Vector2Int>();
            
            foreach (Vector2Int offset in NeighborOffsets)
            {
                Vector2Int neighborPos = trainPos + offset;
                
                if (!nodeClusterSet.Contains(neighborPos))
                    continue;
                
                TrainCar neighborTrain = trainGrid.GetTrainCarAt(neighborPos);
                if (neighborTrain != null && neighborTrain != trainCar)
                {
                    blockingNeighbors.Add(neighborPos);
                }
            }
            
            return blockingNeighbors;
        }

        #endregion

        #region Visual Updates
        private void UpdateVisual()
        {
            if (trainCar == null)
                return;
            
            UpdateMaterial();
            UpdateQuestionMark();
        }

        private void UpdateMaterial()
        {
            Renderer renderer = trainCar.GetComponent<Renderer>();
            if (renderer == null)
                return;
            
            Material currentMaterial = GetCurrentMaterial(originalMaterial);
            if (currentMaterial != null)
            {
                renderer.material = currentMaterial;
            }
        }

        private void UpdateQuestionMark()
        {
            trainCar.SetQuestionMarkActive(isHidden);
        }
        #endregion

        #region Selection Management
        private void ClearSelectionIfThisTrainIsSelected()
        {
            if (trainCar == null)
                return;
            
            SelectionManager selectionManager = Object.FindObjectOfType<SelectionManager>();
            if (selectionManager == null)
                return;
            
            if (selectionManager.SelectedTrain == trainCar)
            {
                selectionManager.ClearTrainSelection();
                selectionManager.ClearNodeSelection();
            }
        }
        #endregion
    }
}
