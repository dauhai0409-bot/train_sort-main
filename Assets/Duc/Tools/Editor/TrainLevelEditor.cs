using UnityEngine;
using UnityEditor;
using TrainSort.Train;
using TrainSort.Data;
using TrainSort.Level;
using TrainSort.Core;
using TrainSort.Train.SpecialTrains;
using System.Collections.Generic;

namespace TrainSort.Tools.Editor
{
    public class TrainLevelEditor : EditorWindow
    {
        private TrainGrid trainGrid;
        private LevelData currentLevelData;
        private GameObject trainPlaceholderPrefab;

        private Vector2Int gridSize = new Vector2Int(8, 8);
        private float xSpacing = 1f;
        private float zSpacing = 1f;
        private Vector3 gridOrigin = Vector3.zero;
        private CameraController cameraController;
        private float cameraSize = 12f;
        private const float minCameraSize = 2f;
        private const float maxCameraSize = 40f;

        private TimeManager timeManager;
        private float timeLimit = 60f;
        private const float minTimeLimit = 0f;
        private const float maxTimeLimit = 600f;

        private int selectedTrainID = 1;
        private int maxTrainID = 1;
        private int selectedDirection = 0;
        private TrainSpecialType selectedSpecialType = TrainSpecialType.Normal;
        private int selectedIceBreakCount = 0;
        private int selectedBombStepCount = 0;
        private OverlayDirection selectedQuestionMarkDirection = OverlayDirection.Up;
        private OverlayDirection selectedIceLabelDirection = OverlayDirection.Up;
        private OverlayDirection selectedLockOverlayDirection = OverlayDirection.Up;
        private OverlayDirection selectedBombLabelDirection = OverlayDirection.Up;

        private Dictionary<Vector2Int, GameObject> placedTrains = new Dictionary<Vector2Int, GameObject>();
        private List<TrainInitialPlacement> trainPlacements = new List<TrainInitialPlacement>();

        private Vector2 scrollPosition;
        private Vector2 nodeTableScroll;
        private Vector2 trackTableScroll;
        private Vector2 trainSpawnMatrixScroll;
        private bool isMatrixDragActive = false;
        private bool matrixDragTargetState = false;
        private bool isTrackMatrixDragActive = false;
        private bool trackMatrixDragTargetState = false;

        private const int matrixButtonSize = 24;
        private const int matrixSpacing = 4;

        [MenuItem("TrainSort/Train Level Editor")]
        public static void ShowWindow()
        {
            TrainLevelEditor window = GetWindow<TrainLevelEditor>("Train Level Editor");
            window.minSize = new Vector2(400, 600);
        }

        private void OnEnable()
        {
            SceneView.duringSceneGui += OnSceneGUI;
            trainGrid = FindObjectOfType<TrainGrid>();
            cameraController = FindObjectOfType<CameraController>();
            UpdateMaxTrainID();
            if (cameraController != null)
            {
                cameraSize = cameraController.ReadCameraSize();
            }
            timeManager = FindObjectOfType<TimeManager>();
            if (timeManager != null)
            {
                timeLimit = timeManager.ReadTimeLimit();
            }
        }

        private void OnDisable()
        {
            SceneView.duringSceneGui -= OnSceneGUI;
        }

        private void OnGUI()
        {
            UpdateMaxTrainID();
            scrollPosition = EditorGUILayout.BeginScrollView(scrollPosition);
            // ensure selectedTrainID stays within range
            selectedTrainID = Mathf.Clamp(selectedTrainID, 1, Mathf.Max(1, maxTrainID));
 
             EditorGUILayout.LabelField("Train Level Editor", EditorStyles.boldLabel);
             EditorGUILayout.Space();
 
             trainGrid = (TrainGrid)EditorGUILayout.ObjectField("Train Grid", trainGrid, typeof(TrainGrid), true);
             currentLevelData = (LevelData)EditorGUILayout.ObjectField("Level Data", currentLevelData, typeof(LevelData), false);
             trainPlaceholderPrefab = (GameObject)EditorGUILayout.ObjectField("Train Prefab", trainPlaceholderPrefab, typeof(GameObject), false);
             EditorGUILayout.Space();
 
             EditorGUILayout.LabelField("Grid Settings", EditorStyles.boldLabel);
             gridSize = EditorGUILayout.Vector2IntField("Grid Size", gridSize);
             xSpacing = EditorGUILayout.FloatField("X Spacing", xSpacing);
             zSpacing = EditorGUILayout.FloatField("Z Spacing", zSpacing);
             gridOrigin = EditorGUILayout.Vector3Field("Grid Origin", gridOrigin);
 
             EditorGUILayout.Space();
             EditorGUILayout.LabelField("Camera Settings", EditorStyles.boldLabel);
             cameraController = (CameraController)EditorGUILayout.ObjectField("Camera Controller", cameraController, typeof(CameraController), true);
             EditorGUI.BeginChangeCheck();
             float newCameraSize = EditorGUILayout.Slider("Camera Size", cameraSize, minCameraSize, maxCameraSize);
             if (EditorGUI.EndChangeCheck())
             {
                 cameraSize = newCameraSize;
                 if (cameraController != null)
                 {
                     cameraController.SetCameraSize(cameraSize);
                 }
             }
 
             using (new EditorGUI.DisabledScope(cameraController == null))
             {
                 if (GUILayout.Button("Sync Size From Camera"))
                 {
                     cameraSize = cameraController.ReadCameraSize();
                 }
             }
 
             EditorGUILayout.Space();
             EditorGUILayout.LabelField("Time Settings", EditorStyles.boldLabel);
             timeManager = (TimeManager)EditorGUILayout.ObjectField("Time Manager", timeManager, typeof(TimeManager), true);
             EditorGUI.BeginChangeCheck();
             float newTimeLimit = EditorGUILayout.Slider("Time Limit (seconds)", timeLimit, minTimeLimit, maxTimeLimit);
             if (EditorGUI.EndChangeCheck())
             {
                 timeLimit = newTimeLimit;
                 if (timeManager != null)
                 {
                     timeManager.SetTimeLimit(timeLimit);
                 }
             }
 
             EditorGUILayout.HelpBox("Đặt 0 để tắt timer cho level này.", MessageType.Info);
 
             using (new EditorGUI.DisabledScope(timeManager == null))
             {
                 if (GUILayout.Button("Sync Time From TimeManager"))
                 {
                     timeLimit = timeManager.ReadTimeLimit();
                 }
             }
             
             if (GUILayout.Button("Generate Grid", GUILayout.Height(30)))
             {
                 GenerateGrid();
             }
             EditorGUILayout.Space();
 
             EditorGUILayout.LabelField("Node Validity (Xanh = Valid, Đỏ = Invalid)", EditorStyles.boldLabel);
             EditorGUILayout.BeginHorizontal();
             if (GUILayout.Button("Clear All Invalid Nodes"))
             {
                 ClearInvalidNodes();
             }
             if (GUILayout.Button("Clear All Valid Nodes"))
             {
                 ClearValidNodes();
             }
             EditorGUILayout.EndHorizontal();
             DrawNodeValidityMatrix();
             EditorGUILayout.Space();
 
             EditorGUILayout.LabelField("Track Nodes (Xanh dương = Track, Xám = Không phải Track)", EditorStyles.boldLabel);
             DrawTrackMatrix();
             EditorGUILayout.Space();
 
             EditorGUILayout.LabelField("Train Spawn Matrix (Click để spawn/remove)", EditorStyles.boldLabel);
             EditorGUILayout.HelpBox("Chọn train ID & Direction ở mục bên dưới, sau đó click vào ô bất kỳ trong ma trận để spawn train vào node tương ứng (click lại để xóa).", MessageType.Info);
             DrawTrainSpawnMatrix();
             EditorGUILayout.Space();
 
             EditorGUILayout.LabelField("Train Placement", EditorStyles.boldLabel);
             selectedTrainID = EditorGUILayout.IntSlider("Train ID", selectedTrainID, 1, Mathf.Max(1, maxTrainID));
             selectedDirection = EditorGUILayout.IntSlider("Direction (0=Right, 1=Down, 2=Left, 3=Up)", selectedDirection, 0, 3);
             selectedSpecialType = (TrainSpecialType)EditorGUILayout.EnumPopup("Special Type", selectedSpecialType);
             EditorGUILayout.LabelField("Overlay Direction", EditorStyles.boldLabel);
 
             selectedQuestionMarkDirection =
                 (OverlayDirection)EditorGUILayout.EnumPopup(
                     "Question Mark",
                     selectedQuestionMarkDirection);
 
             selectedIceLabelDirection =
                 (OverlayDirection)EditorGUILayout.EnumPopup(
                     "Ice Count Label",
                     selectedIceLabelDirection);
 
             selectedLockOverlayDirection =
                 (OverlayDirection)EditorGUILayout.EnumPopup(
                     "Lock Overlay Direction",
                     selectedLockOverlayDirection);

             selectedBombLabelDirection =
                 (OverlayDirection)EditorGUILayout.EnumPopup(
                     "Bomb Label Direction",
                     selectedBombLabelDirection);
 
             EditorGUILayout.Space();
             if (selectedSpecialType == TrainSpecialType.Hidden)
             {
                 EditorGUILayout.HelpBox("Hidden Train: Ẩn khi bị chặn bởi 2 train bên cạnh hoặc ở rìa cluster và bị chặn bởi 1 train. Không thể chọn khi hidden.", MessageType.Info);
             }
             else if (selectedSpecialType == TrainSpecialType.Ice)
             {
                 EditorGUILayout.HelpBox("Ice Train: Bị đóng băng, không thể chọn/di chuyển cho đến khi phá băng đủ số lần hiển thị trên toa.", MessageType.Info);
                 selectedIceBreakCount = EditorGUILayout.IntField("Ice Break Count", selectedIceBreakCount);
                 selectedIceBreakCount = Mathf.Max(0, selectedIceBreakCount);
             }
             else if (selectedSpecialType == TrainSpecialType.BombStep)
             {
                 EditorGUILayout.HelpBox("Bomb Step Train: Có step đếm ngược mỗi khi Train di chuyển 1 lần, về 0 thì thua.", MessageType.Info);
                 selectedBombStepCount = EditorGUILayout.IntField("Bomb Step Count", selectedBombStepCount);
                 selectedBombStepCount = Mathf.Max(0, selectedBombStepCount);
             }
             EditorGUILayout.Space();
 
             EditorGUILayout.BeginHorizontal();
             if (GUILayout.Button("Scan Scene for Trains"))
             {
                 ScanSceneForTrains();
             }
             if (GUILayout.Button("Clear All Trains"))
             {
                 ClearAllTrains();
             }
             EditorGUILayout.EndHorizontal();
             EditorGUILayout.Space();
 
             int nonRockCount = CountNonRockTrainPlacements();
             EditorGUILayout.LabelField($"Trains: {nonRockCount}", EditorStyles.boldLabel);
             EditorGUILayout.Space();
 
             EditorGUILayout.LabelField("Save/Load", EditorStyles.boldLabel);
             EditorGUILayout.BeginHorizontal();
             if (GUILayout.Button("Save to LevelData", GUILayout.Height(30)))
             {
                 SaveToLevelData();
             }
             if (GUILayout.Button("Load from LevelData", GUILayout.Height(30)))
             {
                 LoadFromLevelData();
             }
             EditorGUILayout.EndHorizontal();
             EditorGUILayout.Space();
             
             if (GUILayout.Button("Load Test into Scene", GUILayout.Height(30)))
             {
                 LoadTestIntoScene();
             }
 
             EditorGUILayout.EndScrollView();
         }
 
        private void OnSceneGUI(SceneView sceneView)
        {
            if (trainGrid == null) return;
 
            Event e = Event.current;
            if (e.type == EventType.MouseDown && e.button == 0 && !e.alt)
            {
                Ray ray = HandleUtility.GUIPointToWorldRay(e.mousePosition);
                RaycastHit hit;
 
                if (Physics.Raycast(ray, out hit))
                {
                    Vector2Int gridPos = trainGrid.WorldToGridPosition(hit.point);
                    GridNodeData node = trainGrid.GetNodeData(gridPos);
 
                    if (node != null && node.isValid)
                    {
                        ToggleTrainAt(gridPos);
                        e.Use();
                    }
                }
            }
            DrawNodeHandles();
        }
 
        private void DrawNodeHandles()
        {
            if (trainGrid == null) return;
 
            var nodes = trainGrid.GridNodes;
            if (nodes == null) return;
 
            float handleSize = Mathf.Max(0.1f, Mathf.Min(trainGrid.XSpacing, trainGrid.ZSpacing) * 0.2f);
            Color validColor = new Color(0f, 0.9f, 0.2f, 0.35f);
            Color invalidColor = new Color(1f, 0.2f, 0.2f, 0.45f);
            Color trackColor = new Color(0.2f, 0.7f, 1f, 0.5f);
            Color occupiedColor = new Color(1f, 0.65f, 0f, 0.55f);
 
            foreach (var node in nodes)
            {
                if (node == null) continue;
 
                Vector3 position = node.worldPosition + Vector3.up * 0.02f;
                bool isOccupied = trainGrid.IsCellOccupied(node.index);
 
                Color handleColor = node.isValid ? validColor : invalidColor;
                if (isOccupied)
                    handleColor = occupiedColor;
                else if (node.isTrackNode && node.isValid)
                    handleColor = trackColor;
 
                Handles.color = handleColor;
                float buttonSize = handleSize * 1.35f;
                if (Handles.Button(position, Quaternion.identity, buttonSize, buttonSize * 1.1f, Handles.SphereHandleCap))
                {
                    bool targetState = !node.isValid;
                    if (Event.current.shift) targetState = true;
                    else if (Event.current.control || Event.current.command) targetState = false;
 
                    if (trainGrid.SetNodeValidity(node.index, targetState))
                    {
                        SyncInvalidNodesToLevelData();
                        SceneView.RepaintAll();
                        Repaint();
                    }
                    Event.current.Use();
                }
 
                Handles.color = Color.white;
                Handles.Label(position + Vector3.up * (handleSize * 1.5f), $"{node.index.x},{node.index.y}");
            }
        }
 
        private void DrawNodeValidityMatrix()
        {
            if (trainGrid == null)
            {
                EditorGUILayout.HelpBox("Assign a TrainGrid to edit node table.", MessageType.Warning);
                return;
            }
 
            var nodes = trainGrid.GridNodes;
            if (nodes == null)
            {
                EditorGUILayout.HelpBox("Grid nodes are not initialized.", MessageType.Warning);
                return;
            }
 
            float width = trainGrid.GridSize.x * (matrixButtonSize + matrixSpacing) + 80;
            float height = Mathf.Clamp(trainGrid.GridSize.y * (matrixButtonSize + matrixSpacing) + 60, 120, 360);
            Rect scrollRect = GUILayoutUtility.GetRect(width, height, GUILayout.ExpandWidth(true));
            Rect contentRect = new Rect(0, 0, trainGrid.GridSize.x * (matrixButtonSize + matrixSpacing) + 60,
                trainGrid.GridSize.y * (matrixButtonSize + matrixSpacing) + 20);
 
            nodeTableScroll = GUI.BeginScrollView(scrollRect, nodeTableScroll, contentRect);
 
            Event evt = Event.current;
            if (evt.type == EventType.MouseUp)
            {
                isMatrixDragActive = false;
            }
 
            for (int row = trainGrid.GridSize.y - 1; row >= 0; row--)
            {
                Rect rowLabelRect = new Rect(5, 5 + (trainGrid.GridSize.y - 1 - row) * (matrixButtonSize + matrixSpacing), 50, matrixButtonSize);
                GUI.Label(rowLabelRect, $"R{row}");
 
                for (int col = 0; col < trainGrid.GridSize.x; col++)
                {
                    Vector2Int index = new Vector2Int(col, row);
                    GridNodeData node = trainGrid.GetNodeData(index);
                    bool isValid = node != null && node.isValid;
 
                    Rect buttonRect = new Rect(
                        60 + col * (matrixButtonSize + matrixSpacing),
                        5 + (trainGrid.GridSize.y - 1 - row) * (matrixButtonSize + matrixSpacing),
                        matrixButtonSize,
                        matrixButtonSize);
 
                    Color prevColor = GUI.backgroundColor;
                    GUI.backgroundColor = isValid ? new Color(0.3f, 0.8f, 0.3f) : new Color(0.9f, 0.3f, 0.3f);
 
                    bool mouseOver = buttonRect.Contains(evt.mousePosition + nodeTableScroll);
 
                    if (GUI.Button(buttonRect, GUIContent.none))
                    {
                        bool newState = !isValid;
                        if (evt.shift) newState = true;
                        else if (evt.control || evt.command) newState = false;
 
                        if (trainGrid.SetNodeValidity(index, newState))
                        {
                            matrixDragTargetState = newState;
                            isMatrixDragActive = true;
                            SyncInvalidNodesToLevelData();
                            SceneView.RepaintAll();
                            Repaint();
                        }
                    }
                    else if (isMatrixDragActive && mouseOver && evt.type == EventType.MouseDrag)
                    {
                        if (trainGrid.SetNodeValidity(index, matrixDragTargetState))
                        {
                            SyncInvalidNodesToLevelData();
                            SceneView.RepaintAll();
                        }
                    }
 
                    GUI.backgroundColor = prevColor;
                }
            }
 
            GUI.EndScrollView();
        }
 
        private void DrawTrackMatrix()
        {
            if (trainGrid == null)
            {
                EditorGUILayout.HelpBox("Assign a TrainGrid to edit track nodes.", MessageType.Warning);
                return;
            }
 
            var nodes = trainGrid.GridNodes;
            if (nodes == null)
            {
                EditorGUILayout.HelpBox("Grid nodes are not initialized.", MessageType.Warning);
                return;
            }
 
            float width = trainGrid.GridSize.x * (matrixButtonSize + matrixSpacing) + 80;
            float height = Mathf.Clamp(trainGrid.GridSize.y * (matrixButtonSize + matrixSpacing) + 60, 120, 360);
            Rect scrollRect = GUILayoutUtility.GetRect(width, height, GUILayout.ExpandWidth(true));
            Rect contentRect = new Rect(0, 0, trainGrid.GridSize.x * (matrixButtonSize + matrixSpacing) + 60,
                trainGrid.GridSize.y * (matrixButtonSize + matrixSpacing) + 20);
 
            trackTableScroll = GUI.BeginScrollView(scrollRect, trackTableScroll, contentRect);
 
            Event evt = Event.current;
            if (evt.type == EventType.MouseUp)
            {
                isTrackMatrixDragActive = false;
            }
 
            for (int row = trainGrid.GridSize.y - 1; row >= 0; row--)
            {
                Rect rowLabelRect = new Rect(5, 5 + (trainGrid.GridSize.y - 1 - row) * (matrixButtonSize + matrixSpacing), 50, matrixButtonSize);
                GUI.Label(rowLabelRect, $"R{row}");
 
                for (int col = 0; col < trainGrid.GridSize.x; col++)
                {
                    Vector2Int index = new Vector2Int(col, row);
                    GridNodeData node = trainGrid.GetNodeData(index);
                    bool isTrack = node != null && node.isTrackNode;
 
                    Rect buttonRect = new Rect(
                        60 + col * (matrixButtonSize + matrixSpacing),
                        5 + (trainGrid.GridSize.y - 1 - row) * (matrixButtonSize + matrixSpacing),
                        matrixButtonSize,
                        matrixButtonSize);
 
                    Color prevColor = GUI.backgroundColor;
                    GUI.backgroundColor = isTrack ? new Color(0.2f, 0.7f, 1f) : new Color(0.5f, 0.5f, 0.5f);
 
                    bool mouseOver = buttonRect.Contains(evt.mousePosition + trackTableScroll);
 
                    if (GUI.Button(buttonRect, GUIContent.none))
                    {
                        bool newState = !isTrack;
                        if (evt.shift) newState = true;
                        else if (evt.control || evt.command) newState = false;
 
                        if (trainGrid.SetTrackNode(index, newState))
                        {
                            trackMatrixDragTargetState = newState;
                            isTrackMatrixDragActive = true;
                            SyncTrackNodesToLevelData();
                            SceneView.RepaintAll();
                            Repaint();
                        }
                    }
                    else if (isTrackMatrixDragActive && mouseOver && evt.type == EventType.MouseDrag)
                    {
                        if (trainGrid.SetTrackNode(index, trackMatrixDragTargetState))
                        {
                            SyncTrackNodesToLevelData();
                            SceneView.RepaintAll();
                        }
                    }
 
                    GUI.backgroundColor = prevColor;
                }
            }
            GUI.EndScrollView();
        }
 
        private void DrawTrainSpawnMatrix()
        {
            if (trainGrid == null)
            {
                EditorGUILayout.HelpBox("Assign a TrainGrid để chỉnh train spawn.", MessageType.Warning);
                return;
            }
 
            var nodes = trainGrid.GridNodes;
            if (nodes == null)
            {
                EditorGUILayout.HelpBox("Grid nodes are not initialized.", MessageType.Warning);
                return;
            }
 
            float width = trainGrid.GridSize.x * (matrixButtonSize + matrixSpacing) + 80;
            float height = Mathf.Clamp(trainGrid.GridSize.y * (matrixButtonSize + matrixSpacing) + 60, 120, 360);
            Rect scrollRect = GUILayoutUtility.GetRect(width, height, GUILayout.ExpandWidth(true));
            Rect contentRect = new Rect(0, 0, trainGrid.GridSize.x * (matrixButtonSize + matrixSpacing) + 60,
                trainGrid.GridSize.y * (matrixButtonSize + matrixSpacing) + 20);
 
            trainSpawnMatrixScroll = GUI.BeginScrollView(scrollRect, trainSpawnMatrixScroll, contentRect);
 
            Event evt = Event.current;
 
            for (int row = trainGrid.GridSize.y - 1; row >= 0; row--)
            {
                Rect rowLabelRect = new Rect(5, 5 + (trainGrid.GridSize.y - 1 - row) * (matrixButtonSize + matrixSpacing), 50, matrixButtonSize);
                GUI.Label(rowLabelRect, $"R{row}");
 
                for (int col = 0; col < trainGrid.GridSize.x; col++)
                {
                    Vector2Int index = new Vector2Int(col, row);
                    GridNodeData node = trainGrid.GetNodeData(index);
                    bool hasTrain = node != null && placedTrains.ContainsKey(index) && placedTrains[index] != null;
                    TrainInitialPlacement placement = FindTrainPlacement(index);
 
                    Rect buttonRect = new Rect(
                        60 + col * (matrixButtonSize + matrixSpacing),
                        5 + (trainGrid.GridSize.y - 1 - row) * (matrixButtonSize + matrixSpacing),
                        matrixButtonSize,
                        matrixButtonSize);
 
                    Color prevColor = GUI.backgroundColor;
                    if (node == null || !node.isValid)
                        GUI.backgroundColor = new Color(0.2f, 0.2f, 0.2f);
                    else
                        GUI.backgroundColor = hasTrain ? new Color(1f, 0.85f, 0.2f) : new Color(0.35f, 0.35f, 0.35f);
 
                    string label = hasTrain && placement != null ? placement.trainID.ToString() : string.Empty;
 
                    if (GUI.Button(buttonRect, label))
                    {
                        if (hasTrain)
                        {
                            RemoveTrainAt(index);
                        }
                        else
                        {
                            PlaceTrainAt(index);
                        }
 
                        SceneView.RepaintAll();
                        Repaint();
                    }
 
                    GUI.backgroundColor = prevColor;
                }
            }
 
            GUI.EndScrollView();
        }
 
        private TrainInitialPlacement FindTrainPlacement(Vector2Int gridPos)
        {
            for (int i = 0; i < trainPlacements.Count; i++)
            {
                if (trainPlacements[i] != null && trainPlacements[i].gridPosition == gridPos)
                {
                    return trainPlacements[i];
                }
            }
 
            return null;
        }
 
        private void SyncInvalidNodesToLevelData()
        {
            if (currentLevelData == null || trainGrid == null) return;
 
            SerializedObject so = new SerializedObject(currentLevelData);
            SerializedProperty invalidNodesProp = so.FindProperty("invalidNodeIndices");
            invalidNodesProp.ClearArray();
 
            List<Vector2Int> invalidNodes = trainGrid.GetInvalidNodeIndices();
            for (int i = 0; i < invalidNodes.Count; i++)
            {
                invalidNodesProp.InsertArrayElementAtIndex(i);
                invalidNodesProp.GetArrayElementAtIndex(i).vector2IntValue = invalidNodes[i];
            }
 
            so.ApplyModifiedProperties();
            EditorUtility.SetDirty(currentLevelData);
        }
 
        private void ClearInvalidNodes()
        {
            if (trainGrid == null)
                return;
 
            trainGrid.ApplyInvalidNodes(null);
            SyncInvalidNodesToLevelData();
            SceneView.RepaintAll();
            Repaint();
        }
 
        private void ClearValidNodes()
        {
            if (trainGrid == null)
                return;
 
            var nodes = trainGrid.GridNodes;
            if (nodes == null)
                return;
 
            foreach (var node in nodes)
            {
                if (node != null)
                {
                    trainGrid.SetNodeValidity(node.index, false);
                }
            }
 
            SyncInvalidNodesToLevelData();
            SceneView.RepaintAll();
            Repaint();
        }
 
        private void SyncTrackNodesToLevelData()
        {
            if (currentLevelData == null || trainGrid == null) return;
 
            SerializedObject so = new SerializedObject(currentLevelData);
            SerializedProperty trackNodesProp = so.FindProperty("trackNodeIndices");
            trackNodesProp.ClearArray();
 
            List<Vector2Int> trackNodes = trainGrid.GetTrackNodeIndices();
            for (int i = 0; i < trackNodes.Count; i++)
            {
                trackNodesProp.InsertArrayElementAtIndex(i);
                trackNodesProp.GetArrayElementAtIndex(i).vector2IntValue = trackNodes[i];
            }
 
            so.ApplyModifiedProperties();
            EditorUtility.SetDirty(currentLevelData);
        }
 
        private void GenerateGrid()
        {
            if (trainGrid == null)
            {
                EditorUtility.DisplayDialog("Error", "TrainGrid not found! Please assign TrainGrid in the editor.", "OK");
                return;
            }
 
            SerializedObject so = new SerializedObject(trainGrid);
            so.FindProperty("gridSize").vector2IntValue = gridSize;
            so.FindProperty("xSpacing").floatValue = xSpacing;
            so.FindProperty("zSpacing").floatValue = zSpacing;
            so.FindProperty("gridOrigin").vector3Value = gridOrigin;
            so.ApplyModifiedProperties();
 
            trainGrid.InitializeGrid();
 
            foreach (var kvp in placedTrains)
            {
                if (kvp.Value != null)
                    DestroyImmediate(kvp.Value);
            }
            placedTrains.Clear();
            trainPlacements.Clear();
 
            Repaint();
            EditorUtility.DisplayDialog("Success", $"Grid generated: {gridSize.x} × {gridSize.y}", "OK");
        }
 
        private void ToggleTrainAt(Vector2Int gridPos)
        {
            if (placedTrains.ContainsKey(gridPos))
            {
                RemoveTrainAt(gridPos);
            }
            else
            {
                PlaceTrainAt(gridPos);
            }
        }
 
        private void PlaceTrainAt(Vector2Int gridPos)
        {
            if (trainPlaceholderPrefab == null)
            {
                EditorUtility.DisplayDialog("Warning", "Train Prefab not assigned!", "OK");
                return;
            }
 
            if (placedTrains.ContainsKey(gridPos))
            {
                GameObject existingTrain = placedTrains[gridPos];
                if (existingTrain != null)
                    DestroyImmediate(existingTrain);
                placedTrains.Remove(gridPos);
                trainPlacements.RemoveAll(p => p.gridPosition == gridPos);
            }
 
            TrainCar[] existingTrains = FindObjectsOfType<TrainCar>();
            foreach (TrainCar train in existingTrains)
            {
                if (train != null && trainGrid != null)
                {
                    Vector2Int trainGridPos = trainGrid.WorldToGridPosition(train.transform.position);
                    if (trainGridPos == gridPos)
                    {
                        DestroyImmediate(train.gameObject);
                    }
                }
            }
 
            if (!trainGrid.IsValidGridPosition(gridPos))
            {
                return;
            }
 
            Vector3 worldPos = trainGrid.GridToWorldPosition(gridPos);
            GameObject nodeGameObject = trainGrid.GetNodeGameObject(gridPos);
            GameObject trainObj = PrefabUtility.InstantiatePrefab(trainPlaceholderPrefab) as GameObject;
            trainObj.transform.position = worldPos;
            trainObj.name = $"Train_{selectedTrainID}_{gridPos.x}_{gridPos.y}";
 
            if (nodeGameObject != null)
            {
                trainObj.transform.SetParent(nodeGameObject.transform);
            }
 
            float angle = selectedDirection * 90f;
            trainObj.transform.rotation = Quaternion.Euler(0, angle, 0);
 
            TrainCar trainCar = trainObj.GetComponent<TrainCar>();
            if (trainCar != null)
            {
                TrainTypeData trainType = GetTrainTypeDataFromDatabase(selectedTrainID);
                SerializedObject so = new SerializedObject(trainCar);
                so.FindProperty("currentGridPosition").vector2IntValue = gridPos;
                so.FindProperty("direction").intValue = selectedDirection;
                if (trainType != null)
                {
                    so.FindProperty("trainTypeData").objectReferenceValue = trainType;
                }
                so.ApplyModifiedProperties();
                
                trainCar.Initialize(trainType, gridPos, selectedDirection, selectedSpecialType);
                ApplyEditorIcePreview(trainCar);
                ApplyOverlayPreview(trainCar, selectedQuestionMarkDirection, selectedIceLabelDirection, selectedLockOverlayDirection);
                
                if (Application.isPlaying)
                {
                    if (selectedSpecialType == TrainSpecialType.Ice && selectedIceBreakCount > 0)
                    {
                        SpecialTrainBehaviorManager.Instance?.SetIceTrainCount(trainCar, selectedIceBreakCount);
                    }
                    if (selectedSpecialType == TrainSpecialType.BombStep && selectedBombStepCount > 0)
                    {
                        SpecialTrainBehaviorManager.Instance?.SetBombTrainStepCount(trainCar, selectedBombStepCount);
                    }
                }
                
                if (trainGrid != null)
                {
                    trainGrid.PlaceTrainCar(trainCar, gridPos);
                }
            }
 
            placedTrains[gridPos] = trainObj;
            int placementIceCount = selectedSpecialType == TrainSpecialType.Ice ? selectedIceBreakCount : 0;
            int placementBombCount = selectedSpecialType == TrainSpecialType.BombStep ? selectedBombStepCount : 0;
            TrainInitialPlacement placement = new TrainInitialPlacement(selectedTrainID, gridPos, selectedDirection, selectedSpecialType, placementIceCount, placementBombCount);
             
            placement.questionMarkDirection = selectedQuestionMarkDirection;
            placement.iceLabelDirection = selectedIceLabelDirection;
            placement.lockOverlayDirection = selectedLockOverlayDirection;
            placement.bombOverlayDirection = selectedBombLabelDirection;
            trainPlacements.Add(placement);
        }
 
        private void ApplyEditorIcePreview(TrainCar trainCar)
        {
            if (trainCar == null)
                return;
 
            if (selectedSpecialType == TrainSpecialType.Ice)
            {
                bool hasIce = selectedIceBreakCount > 0;
                trainCar.SetIceOverlayActive(hasIce);
                trainCar.SetIceCountText(selectedIceBreakCount);
            }
            else
            {
                trainCar.SetIceOverlayActive(false);
                trainCar.SetIceCountText(0);
            }

            if (selectedSpecialType == TrainSpecialType.BombStep)
            {
                bool hasBomb = selectedBombStepCount > 0;
                trainCar.SetBombOverlayActive(hasBomb);
                trainCar.SetBombCountText(selectedBombStepCount);
            }
            else
            {
                trainCar.SetBombOverlayActive(false);
                trainCar.SetBombCountText(0);
            }
        }
 
        private void RemoveTrainAt(Vector2Int gridPos)
        {
            if (placedTrains.ContainsKey(gridPos))
            {
                GameObject trainObj = placedTrains[gridPos];
                DestroyImmediate(trainObj);
                placedTrains.Remove(gridPos);
                trainPlacements.RemoveAll(p => p.gridPosition == gridPos);
            }
        }
 
        private void ClearAllTrains()
        {
            foreach (var kvp in placedTrains)
            {
                if (kvp.Value != null)
                    DestroyImmediate(kvp.Value);
            }
            placedTrains.Clear();
            trainPlacements.Clear();
 
            TrainCar[] allTrains = FindObjectsOfType<TrainCar>();
            foreach (TrainCar train in allTrains)
            {
                if (train != null && train.gameObject != null)
                    DestroyImmediate(train.gameObject);
            }
        }
 
        private void ScanSceneForTrains()
        {
            Dictionary<Vector2Int, TrainInitialPlacement> existingPlacementData = new Dictionary<Vector2Int, TrainInitialPlacement>();
            foreach (var placement in trainPlacements)
            {
                existingPlacementData[placement.gridPosition] = placement;
            }

            placedTrains.Clear();
            trainPlacements.Clear();

            TrainCar[] trains = FindObjectsOfType<TrainCar>();
            
            foreach (TrainCar train in trains)
            {
                if (trainGrid == null) continue;

                Vector2Int gridPos = trainGrid.WorldToGridPosition(train.transform.position);
                GridNodeData node = trainGrid.GetNodeData(gridPos);

                if (node != null && node.isValid)
                {
                    train.transform.position = node.worldPosition;

                    GameObject nodeGameObject = trainGrid.GetNodeGameObject(gridPos);
                    if (nodeGameObject != null)
                    {
                        train.transform.SetParent(nodeGameObject.transform);
                    }

                    int trainID = train.TrainID > 0 ? train.TrainID : GetTrainID(train.gameObject);
                    int direction = train.Direction;
                    
                    TrainSpecialType specialType = TrainSpecialType.Normal;
                    int iceBreakCount = 0;
                    int bombStepCount = 0;
                    TrainInitialPlacement existingPlacement = null;
                    if (existingPlacementData.TryGetValue(gridPos, out existingPlacement))
                    {
                        specialType = existingPlacement.specialType;
                        iceBreakCount = existingPlacement.iceBreakCount;
                        bombStepCount = existingPlacement.bombStepCount;
                    }

                    SerializedObject so = new SerializedObject(train);
                    so.FindProperty("currentGridPosition").vector2IntValue = gridPos;
                    so.ApplyModifiedProperties();

                    trainGrid.PlaceTrainCar(train, gridPos);

                    placedTrains[gridPos] = train.gameObject;
                    TrainInitialPlacement placement = new TrainInitialPlacement(trainID, gridPos, direction, specialType, iceBreakCount, bombStepCount);
                    if (existingPlacement != null)
                    {
                        placement.questionMarkDirection = existingPlacement.questionMarkDirection;
                        placement.iceLabelDirection = existingPlacement.iceLabelDirection;
                        placement.lockOverlayDirection = existingPlacement.lockOverlayDirection;
                        placement.bombOverlayDirection = existingPlacement.bombOverlayDirection;
                    }
                    trainPlacements.Add(placement);
                }
            }

            EditorUtility.DisplayDialog("Scan Complete", $"Found {trainPlacements.Count} trains (including Rock trains)", "OK");
        }
 
        private int GetTrainID(GameObject trainObj)
        {
            TrainCar trainCar = trainObj.GetComponent<TrainCar>();
            if (trainCar != null && trainCar.TrainTypeData != null)
            {
                return trainCar.TrainTypeData.trainID;
            }
 
            SerializedObject so = new SerializedObject(trainObj);
            SerializedProperty trainTypeProp = so.FindProperty("trainTypeData");
            if (trainTypeProp != null && trainTypeProp.objectReferenceValue != null)
            {
                TrainTypeData trainType = trainTypeProp.objectReferenceValue as TrainTypeData;
                if (trainType != null)
                {
                    return trainType.trainID;
                }
            }
 
            return selectedTrainID;
        }
 
        private TrainTypeData GetTrainTypeDataFromDatabase(int trainID)
        {
            GameManager gm = FindObjectOfType<GameManager>();
            if (gm != null)
            {
                SerializedObject gmSO = new SerializedObject(gm);
                SerializedProperty trainTypeDatabaseProp = gmSO.FindProperty("trainTypeDatabase");
                if (trainTypeDatabaseProp != null && trainTypeDatabaseProp.isArray)
                {
                    for (int i = 0; i < trainTypeDatabaseProp.arraySize; i++)
                    {
                        SerializedProperty element = trainTypeDatabaseProp.GetArrayElementAtIndex(i);
                        TrainTypeData trainType = element.objectReferenceValue as TrainTypeData;
                        if (trainType != null && trainType.trainID == trainID)
                        {
                            return trainType;
                        }
                    }
                }
            }
 
            return null;
        }
 
        private void SaveToLevelData()
        {
            if (trainPlacements.Count == 0)
            {
                ScanSceneForTrains();
            }
 
            if (currentLevelData == null)
            {
                string path = EditorUtility.SaveFilePanelInProject("Save Level Data", "NewLevelData", "asset", "Save Level Data");
                if (string.IsNullOrEmpty(path))
                    return;
 
                currentLevelData = ScriptableObject.CreateInstance<LevelData>();
                AssetDatabase.CreateAsset(currentLevelData, path);
            }
 
            SerializedObject so = new SerializedObject(currentLevelData);
            so.FindProperty("levelName").stringValue = currentLevelData.name;
            so.FindProperty("gridSize").vector2IntValue = gridSize;
            so.FindProperty("cameraSize").floatValue = cameraSize;
            so.FindProperty("timeLimit").floatValue = timeLimit;
            
            SerializedProperty placementsProp = so.FindProperty("trainPlacements");
            placementsProp.ClearArray();
            for (int i = 0; i < trainPlacements.Count; i++)
            {
                placementsProp.InsertArrayElementAtIndex(i);
                SerializedProperty placement = placementsProp.GetArrayElementAtIndex(i);
                placement.FindPropertyRelative("trainID").intValue = trainPlacements[i].trainID;
                placement.FindPropertyRelative("gridPosition").vector2IntValue = trainPlacements[i].gridPosition;
                placement.FindPropertyRelative("direction").intValue = trainPlacements[i].direction;
                placement.FindPropertyRelative("specialType").enumValueIndex = (int)trainPlacements[i].specialType;
                placement.FindPropertyRelative("iceBreakCount").intValue = trainPlacements[i].iceBreakCount;
                placement.FindPropertyRelative("bombStepCount").intValue = trainPlacements[i].bombStepCount;
                placement.FindPropertyRelative("questionMarkDirection").enumValueIndex =
                    (int)trainPlacements[i].questionMarkDirection;
                placement.FindPropertyRelative("iceLabelDirection").enumValueIndex =
                    (int)trainPlacements[i].iceLabelDirection;
                placement.FindPropertyRelative("lockOverlayDirection").enumValueIndex =
                    (int)trainPlacements[i].lockOverlayDirection;
                placement.FindPropertyRelative("bombOverlayDirection").enumValueIndex =
                    (int)trainPlacements[i].bombOverlayDirection;
            }
 
            SerializedProperty invalidNodesProp = so.FindProperty("invalidNodeIndices");
            invalidNodesProp.ClearArray();
            if (trainGrid != null)
            {
                List<Vector2Int> invalidNodes = trainGrid.GetInvalidNodeIndices();
                for (int i = 0; i < invalidNodes.Count; i++)
                {
                    invalidNodesProp.InsertArrayElementAtIndex(i);
                    invalidNodesProp.GetArrayElementAtIndex(i).vector2IntValue = invalidNodes[i];
                }
            }
 
            SerializedProperty trackNodesProp = so.FindProperty("trackNodeIndices");
            trackNodesProp.ClearArray();
            if (trainGrid != null)
            {
                List<Vector2Int> trackNodes = trainGrid.GetTrackNodeIndices();
                for (int i = 0; i < trackNodes.Count; i++)
                {
                    trackNodesProp.InsertArrayElementAtIndex(i);
                    trackNodesProp.GetArrayElementAtIndex(i).vector2IntValue = trackNodes[i];
                }
            }
 
            so.ApplyModifiedProperties();
            EditorUtility.SetDirty(currentLevelData);
            AssetDatabase.SaveAssets();
            
            System.Text.StringBuilder sb = new System.Text.StringBuilder();
            for (int i = 0; i < trainPlacements.Count; i++)
            {
                if (i > 0) sb.Append(", ");
                sb.Append($"Pos{trainPlacements[i].gridPosition}={trainPlacements[i].specialType}");
            }
 
            EditorUtility.DisplayDialog("Success", $"Saved {trainPlacements.Count} trains to {currentLevelData.name}", "OK");
        }
 
        private void LoadFromLevelData()
        {
            if (currentLevelData == null)
            {
                EditorUtility.DisplayDialog("Error", "No LevelData assigned!", "OK");
                return;
            }
 
            ClearAllTrains();
            gridSize = currentLevelData.gridSize;
            cameraSize = currentLevelData.cameraSize;
            timeLimit = currentLevelData.timeLimit;
 
            if (trainGrid != null)
            {
                SerializedObject so = new SerializedObject(trainGrid);
                so.FindProperty("gridSize").vector2IntValue = gridSize;
                so.ApplyModifiedProperties();
                trainGrid.InitializeGrid();
                trainGrid.ApplyInvalidNodes(currentLevelData.invalidNodeIndices);
                trainGrid.ApplyTrackNodes(currentLevelData.trackNodeIndices);
            }
 
            if (cameraController != null)
            {
                cameraController.SetCameraSize(cameraSize);
            }
 
            if (timeManager != null)
            {
                timeManager.SetTimeLimit(timeLimit);
            }
 
            List<TrainInitialPlacement> placementsToLoad = new List<TrainInitialPlacement>(currentLevelData.trainPlacements);
            trainPlacements.Clear();
 
            foreach (var placement in placementsToLoad)
            {
                PlaceTrainAt(
                    placement.gridPosition,
                    placement.trainID,
                    placement.direction,
                    placement.specialType,
                    placement.iceBreakCount,
                    placement.bombStepCount,
                    placement.questionMarkDirection,
                    placement.iceLabelDirection,
                    placement.lockOverlayDirection,
                    placement.bombOverlayDirection);
                GameObject trainObj = placedTrains[placement.gridPosition];
                TrainCar trainCar = trainObj.GetComponent<TrainCar>();
 
                ApplyOverlayPreview(
                    trainCar,
                    placement.questionMarkDirection,
                    placement.iceLabelDirection,
                    placement.lockOverlayDirection,
                    placement.bombOverlayDirection);
            }
            
            Repaint();
            
            EditorApplication.delayCall += () =>
            {
                EditorUtility.DisplayDialog("Success", $"Loaded {placementsToLoad.Count} trains from {currentLevelData.name}", "OK");
            };
        }
 
        private void LoadTestIntoScene()
        {
            if (currentLevelData == null)
            {
                EditorUtility.DisplayDialog("Error", "No LevelData assigned! Please save first.", "OK");
                return;
            }
 
            GameManager gameManager = FindObjectOfType<GameManager>();
            if (gameManager == null)
            {
                GameObject gmObj = new GameObject("GameManager");
                gameManager = gmObj.AddComponent<GameManager>();
            }
 
            SerializedObject so = new SerializedObject(gameManager);
            so.FindProperty("currentLevelData").objectReferenceValue = currentLevelData;
            so.ApplyModifiedProperties();
 
            if (trainGrid == null)
            {
                trainGrid = FindObjectOfType<TrainGrid>();
            }
 
            if (trainGrid != null)
            {
                gridSize = currentLevelData.gridSize;
                SerializedObject gridSO = new SerializedObject(trainGrid);
                gridSO.FindProperty("gridSize").vector2IntValue = gridSize;
                gridSO.ApplyModifiedProperties();
                trainGrid.InitializeGrid();
                trainGrid.ApplyInvalidNodes(currentLevelData.invalidNodeIndices);
                trainGrid.ApplyTrackNodes(currentLevelData.trackNodeIndices);
            }
 
            EditorUtility.DisplayDialog("Success", "Level loaded into scene! Press Play to test.", "OK");
        }
 
        private void PlaceTrainAt(Vector2Int gridPos, int trainID, int direction)
        {
            selectedTrainID = trainID;
            selectedDirection = direction;
            PlaceTrainAt(gridPos);
        }
        
        private void PlaceTrainAt(Vector2Int gridPos, int trainID, int direction, TrainSpecialType specialType)
        {
            PlaceTrainAt(gridPos, trainID, direction, specialType, 0, 0, OverlayDirection.Up, OverlayDirection.Up, OverlayDirection.Up, OverlayDirection.Up);
        }
        
        private void PlaceTrainAt(Vector2Int gridPos, int trainID, int direction, TrainSpecialType specialType, int iceBreakCount)
        {
            PlaceTrainAt(gridPos, trainID, direction, specialType, iceBreakCount, 0, OverlayDirection.Up, OverlayDirection.Up, OverlayDirection.Up, OverlayDirection.Up);
        }

        private void PlaceTrainAt(
            Vector2Int gridPos,
            int trainID,
            int direction,
            TrainSpecialType specialType,
            int iceBreakCount,
            int bombStepCount,
            OverlayDirection questionDir,
            OverlayDirection iceDir,
            OverlayDirection lockDir,
            OverlayDirection bombDir)
        {
            selectedTrainID = trainID;
            selectedDirection = direction;
            selectedSpecialType = specialType;
            selectedIceBreakCount = Mathf.Max(0, iceBreakCount);
            selectedBombStepCount = Mathf.Max(0, bombStepCount);
            selectedQuestionMarkDirection = questionDir;
            selectedIceLabelDirection = iceDir;
            selectedLockOverlayDirection = lockDir;
            selectedBombLabelDirection = bombDir;
            PlaceTrainAt(gridPos);
        }
 
        private void ApplyOverlayPreview(
            TrainCar trainCar,
            OverlayDirection questionDir,
            OverlayDirection iceDir,
            OverlayDirection lockDir,
            OverlayDirection bombDir = OverlayDirection.Up)
        {
            if (trainCar == null) return;
 
            if (trainCar.QuestionMarkObject != null)
            {
                Quaternion baseRot = Quaternion.Euler(trainCar.QuestionMarkBaseEuler);
 
                trainCar.QuestionMarkObject.transform.localRotation = baseRot * Quaternion.Euler(0f, 0f, -(int)questionDir * 90f);
            }
 
            if (trainCar.IceCountLabel != null)
            {
                Quaternion baseRot = Quaternion.Euler(trainCar.IceLabelBaseEuler);
 
                trainCar.IceCountLabel.transform.localRotation = baseRot * Quaternion.Euler(0f, 0f, -(int)iceDir * 90f);
            }
 
            if (trainCar.LockOverlayObject != null)
            {
                Quaternion baseRot = Quaternion.Euler(trainCar.LockOverlayBaseEuler);
 
                trainCar.LockOverlayObject.transform.localRotation = baseRot * Quaternion.Euler(0f, -(int)lockDir * 90f, 0f);
            }

            if (trainCar.BombCountLabel != null)
            {
                Quaternion baseRot = Quaternion.Euler(trainCar.BombLabelBaseEuler);

                trainCar.BombCountLabel.transform.localRotation = baseRot * Quaternion.Euler(0f, 0f, -(int)bombDir * 90f);
            }
        }

        private void UpdateMaxTrainID()
        {
            int dbMax = GetMaxTrainIDFromDatabase();
            maxTrainID = Mathf.Max(1, dbMax);
        }

        private int GetMaxTrainIDFromDatabase()
        {
            GameManager gm = FindObjectOfType<GameManager>();
            if (gm == null) return 1;

            SerializedObject gmSO = new SerializedObject(gm);
            SerializedProperty trainTypeDatabaseProp = gmSO.FindProperty("trainTypeDatabase");
            if (trainTypeDatabaseProp == null || !trainTypeDatabaseProp.isArray || trainTypeDatabaseProp.arraySize == 0) return 1;

            int max = 1;
            for (int i = 0; i < trainTypeDatabaseProp.arraySize; i++)
            {
                SerializedProperty element = trainTypeDatabaseProp.GetArrayElementAtIndex(i);
                TrainTypeData trainType = element.objectReferenceValue as TrainTypeData;
                if (trainType != null && trainType.trainID > max)
                    max = trainType.trainID;
            }
            return max;
        }

        private int CountNonRockTrainPlacements()
        {
        	int c = 0;
        	for (int i = 0; i < trainPlacements.Count; i++)
        	{
        		var p = trainPlacements[i];
        		if (p != null && p.specialType != TrainSpecialType.Rock) c++;
        	}
        	return c;
        }
    }
}