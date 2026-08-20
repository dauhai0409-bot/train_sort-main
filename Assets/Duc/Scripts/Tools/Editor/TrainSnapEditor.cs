using UnityEngine;
using UnityEditor;
using TrainSort.Train;
using TrainSort.Level;

namespace TrainSort.Tools.Editor
{
    /// <summary>
    /// Editor script để auto-snap trains vào nodes khi di chuyển trong Scene
    /// </summary>
    [CustomEditor(typeof(TrainCar))]
    [CanEditMultipleObjects]
    public class TrainSnapEditor : UnityEditor.Editor
    {
        private TrainGrid trainGrid;

        private void OnEnable()
        {
            trainGrid = FindObjectOfType<TrainGrid>();
        }

        private void OnSceneGUI()
        {
            TrainCar trainCar = (TrainCar)target;
            if (trainCar == null || trainGrid == null)
                return;

            EditorGUI.BeginChangeCheck();

            Vector3 pos = trainCar.transform.position;
            Quaternion rot = trainCar.transform.rotation;

            if (EditorGUI.EndChangeCheck())
            {
                SnapToNearestNode(trainCar);
            }
        }

        public override void OnInspectorGUI()
        {
            DrawDefaultInspector();

            if (trainGrid == null)
            {
                trainGrid = FindObjectOfType<TrainGrid>();
            }

            if (trainGrid != null && GUILayout.Button("Snap to Nearest Node"))
            {
                SnapToNearestNode((TrainCar)target);
            }
        }

        private void SnapToNearestNode(TrainCar trainCar)
        {
            if (trainGrid == null) return;

            Vector3 worldPos = trainCar.transform.position;
            Vector2Int gridPos = trainGrid.WorldToGridPosition(worldPos);
            GridNodeData node = trainGrid.GetNodeData(gridPos);

            // If not exact match, find nearest
            if (node == null || !node.isValid)
            {
                GridNodeData nearest = FindNearestValidNode(worldPos);
                if (nearest != null)
                {
                    node = nearest;
                    gridPos = node.index;
                }
            }

            if (node != null && node.isValid)
            {
                // Snap position
                Undo.RecordObject(trainCar.transform, "Snap Train To Node");
                trainCar.transform.position = node.worldPosition;

                // Get node GameObject and set parent
                GameObject nodeGameObject = trainGrid.GetNodeGameObject(gridPos);
                if (nodeGameObject != null)
                {
                    trainCar.transform.SetParent(nodeGameObject.transform);
                }

                // Update TrainCar grid position
                SerializedObject so = new SerializedObject(trainCar);
                so.FindProperty("currentGridPosition").vector2IntValue = gridPos;
                so.ApplyModifiedProperties();
                EditorUtility.SetDirty(trainCar);

                // Calculate direction from rotation
                float angle = trainCar.transform.eulerAngles.y;
                int dir = Mathf.RoundToInt(angle / 90f) % 4;
                so.FindProperty("direction").intValue = dir;
                so.ApplyModifiedProperties();
            }
        }

        private GridNodeData FindNearestValidNode(Vector3 worldPos)
        {
            GridNodeData nearest = null;
            float nearestDist = float.MaxValue;

            for (int row = 0; row < trainGrid.GridSize.y; row++)
            {
                for (int col = 0; col < trainGrid.GridSize.x; col++)
                {
                    Vector2Int index = new Vector2Int(col, row);
                    GridNodeData node = trainGrid.GetNodeData(index);
                    
                    if (node != null && node.isValid)
                    {
                        float dist = Vector3.Distance(worldPos, node.worldPosition);
                        if (dist < nearestDist)
                        {
                            nearestDist = dist;
                            nearest = node;
                        }
                    }
                }
            }

            // Only return if within reasonable distance
            float maxDist = Mathf.Max(trainGrid.XSpacing, trainGrid.ZSpacing) * 1.5f;
            return (nearestDist <= maxDist) ? nearest : null;
        }
    }
}
