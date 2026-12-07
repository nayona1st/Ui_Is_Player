using _LumenLib.ServiceLocator;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.UIElements;
using UnityEngine;
using UnityEngine.UIElements;

namespace PSW._01.Code.BlockSystem.Editor
{
    [CustomEditor(typeof(BlockShape))]
    [CanEditMultipleObjects]
    public class BlockShapeEditor : UnityEditor.Editor
    {
        private const string ScriptPropName = "m_Script";
        private const string WallTypePropName = "wallType";
        private const string MovementAxisPropName = "movementAxis";
        private const string PivotPropName = "pivotCoordinate";
        private const string BlockDataPropName = "blockData";
        private const string WhatIsBlockPropName = "whatIsBlock";
        private const string SnapParticlePropName = "snapParticle";
        private const string InitCellUndoName = "Init Cell";

        private SerializedProperty _wallTypeProp;
        private SerializedProperty _movementAxisProp;
        private SerializedProperty _pivotProp;
        private SerializedProperty _blockDataProp;
        private SerializedProperty _snapParticleProp;

        private BlockSnapper _inspectorSnapper;
        private Button _initCellButton;
        private HelpBox _missingDataHelpBox;

        public override VisualElement CreateInspectorGUI()
        {
            _wallTypeProp = serializedObject.FindProperty(WallTypePropName);
            _movementAxisProp = serializedObject.FindProperty(MovementAxisPropName);
            _pivotProp = serializedObject.FindProperty(PivotPropName);
            _blockDataProp = serializedObject.FindProperty(BlockDataPropName);
            _snapParticleProp = serializedObject.FindProperty(SnapParticlePropName);
            _inspectorSnapper = Object.FindFirstObjectByType<BlockSnapper>(FindObjectsInactive.Include);

            var root = new VisualElement();

            // 스크립트 필드 (읽기 전용)
            var scriptField = new PropertyField(serializedObject.FindProperty(ScriptPropName));
            scriptField.SetEnabled(false);
            root.Add(scriptField);
            root.Add(new PropertyField(_wallTypeProp, "Wall Type"));
            root.Add(new IMGUIContainer(DrawWallSettings));

            // ── Data ──
            root.Add(CreateHeader("Block Data"));
            var blockDataField = new PropertyField(_blockDataProp, "Block Data")
            {
                tooltip = "이 블록 모양을 구성할 셀 정보(BlockDataSO)입니다."
            };
            root.Add(blockDataField);

            // ── Collision ──
            root.Add(CreateHeader("Collision"));
            root.Add(new PropertyField(serializedObject.FindProperty(WhatIsBlockPropName), "Obstacle Layers")
            {
                tooltip = "벽의 경로를 막는 Collider2D 레이어입니다. 해당 레이어의 트리거도 검사합니다."
            });

            // ── Particle ──
            root.Add(CreateHeader("Particle"));
            root.Add(new PropertyField(_snapParticleProp, "Snap Particle")
            {
                tooltip = "블록이 snap될 때 나오는 파티클입니다."
            });

            // ── Editor Tools ──
            root.Add(CreateHeader("Editor Tools"));

            _missingDataHelpBox = new HelpBox(
                "Block Data가 비어 있어 셀을 생성할 수 없습니다.", HelpBoxMessageType.Warning);
            root.Add(_missingDataHelpBox);

            _initCellButton = new Button(OnClickInitCell)
            {
                text = "Init Cell",
                tooltip = "기존 블록 셀과 목록을 정리하고 Block Data에 맞춰 다시 생성합니다.\n" +
                          "새 셀은 BlockSnapper의 셀 크기에 맞게 배치합니다."
            };
            _initCellButton.style.height = 26;
            _initCellButton.style.marginTop = 4;
            root.Add(_initCellButton);

            root.TrackPropertyValue(_blockDataProp, _ => RefreshToolState());
            RefreshToolState();

            return root;
        }

        private static Label CreateHeader(string text)
        {
            var header = new Label(text);
            header.style.unityFontStyleAndWeight = FontStyle.Bold;
            header.style.marginTop = 10;
            header.style.marginBottom = 2;
            header.style.paddingLeft = 3;
            header.style.paddingBottom = 2;
            header.style.borderBottomWidth = 1;
            header.style.borderBottomColor = new Color(0.5f, 0.5f, 0.5f, 0.4f);
            return header;
        }

        private void DrawWallSettings()
        {
            // 씬 전환·플레이 모드 종료 등으로 대상이 파괴된 뒤에도 인스펙터가 한두 프레임 더 그려질 수 있다.
            if (IsTargetDestroyed()) return;

            serializedObject.UpdateIfRequiredOrScript();
            if (_wallTypeProp.hasMultipleDifferentValues) return;

            if (_wallTypeProp.enumValueIndex == (int)WallType.Moving)
            {
                EditorGUILayout.PropertyField(_movementAxisProp);
                serializedObject.ApplyModifiedProperties();
                return;
            }

            Vector2 cellSize = _inspectorSnapper != null ? _inspectorSnapper.GetCellSize() : Vector2.one;
            var choices = GetPivotChoices((BlockShape)target, cellSize);
            for (int i = 1; i < targets.Length; i++)
            {
                choices.IntersectWith(GetPivotChoices((BlockShape)targets[i], cellSize));
            }


            var coordinates = new List<Vector2Int>(choices);
            coordinates.Sort((a, b) => a.y == b.y ? a.x.CompareTo(b.x) : a.y.CompareTo(b.y));
            int current = coordinates.IndexOf(_pivotProp.vector2IntValue);

            var rect = EditorGUILayout.GetControlRect();
            var label = EditorGUI.BeginProperty(rect, new GUIContent("Pivot Cell"), _pivotProp);
            using (new EditorGUI.DisabledScope(coordinates.Count == 0))
            {
                EditorGUI.BeginChangeCheck();
                int chosen = EditorGUI.Popup(rect, label.text, current, coordinates.ConvertAll(c => c.ToString()).ToArray());
                if (EditorGUI.EndChangeCheck() && chosen >= 0)
                {
                    _pivotProp.vector2IntValue = coordinates[chosen];
                    serializedObject.ApplyModifiedProperties();
                }
            }
            EditorGUI.EndProperty();

            if (coordinates.Count == 0)
                EditorGUILayout.HelpBox("선택한 벽에 회전축으로 지정할 수 있는 공통 셀이 없습니다.", MessageType.Warning);
            else if (!_pivotProp.hasMultipleDifferentValues && !choices.Contains(_pivotProp.vector2IntValue))
                EditorGUILayout.HelpBox($"축 셀 {_pivotProp.vector2IntValue}이 현재 벽에 없습니다. Pivot Cell에서 다시 선택하세요.", MessageType.Warning);
        }

        private static HashSet<Vector2Int> GetPivotChoices(BlockShape shape, Vector2 cellSize)
        {
            var choices = new HashSet<Vector2Int>();
            foreach (var placed in shape.GetPlacedPivotCells(cellSize))
            {
                choices.Add(placed.coordinate);
            }

            if (shape.BuildsCellsFromData)
            {
                foreach (var entry in shape.BlockData.cells)
                {
                    if (entry.cellPrefab != null && entry.cellPrefab.TryGetComponent<Collider2D>(out _))
                        choices.Add(Vector2Int.RoundToInt(entry.cellPos));
                }
            }

            return choices;
        }

        private void RefreshToolState()
        {
            if (_initCellButton == null || IsTargetDestroyed()) return;

            serializedObject.UpdateIfRequiredOrScript();
            bool hasData = _blockDataProp.hasMultipleDifferentValues || _blockDataProp.objectReferenceValue != null;

            _initCellButton.SetEnabled(hasData);
            _missingDataHelpBox.style.display = hasData ? DisplayStyle.None : DisplayStyle.Flex;
        }

        private bool IsTargetDestroyed()
        {
            return target == null || serializedObject.targetObject == null;
        }

        private void OnClickInitCell()
        {
            serializedObject.ApplyModifiedProperties();

            // Play 모드: ServiceLocator에 등록된 BlockSnapper / Edit 모드: 씬에서 직접 탐색
            if (!ServiceLocator.TryGet(out BlockSnapper snapper))
                snapper = Object.FindFirstObjectByType<BlockSnapper>(FindObjectsInactive.Include);

            if (snapper == null || snapper.GetComponent<Grid>() == null)
            {
                Debug.LogWarning("[BlockShapeEditor] 열린 씬에서 Grid가 붙은 BlockSnapper를 찾지 못해 InitCell()을 호출할 수 없습니다. " +
                                 "(셀 크기를 BlockSnapper의 Grid에서 가져옵니다)");
                return;
            }

            Vector2 cellSize = snapper.GetCellSize();
            bool recordUndo = !Application.isPlaying;
            int undoGroup = 0;

            if (recordUndo)
            {
                Undo.IncrementCurrentGroup();
                Undo.SetCurrentGroupName(InitCellUndoName);
                undoGroup = Undo.GetCurrentGroup();
            }

            try
            {
                foreach (Object t in targets)
                {
                    if (t is BlockShape shape)
                        TryRebuildCells(shape, cellSize, recordUndo);
                }
            }
            finally
            {
                if (recordUndo) Undo.CollapseUndoOperations(undoGroup);
            }
        }

        private static void TryRebuildCells(BlockShape shape, Vector2 cellSize, bool recordUndo)
        {
            if (EditorUtility.IsPersistent(shape))
            {
                Debug.LogWarning("프리팹 모드에서 프리팹을 열어야 셀을 초기화할 수 있습니다.", shape);
                return;
            }

            var data = shape.BlockData;
            if (data == null || data.cells == null) return;
            foreach (var cell in data.cells)
            {
                if (cell.cellPrefab == null) return;
            }

            var oldCells = new List<GameObject>();
            foreach (Transform child in shape.transform)
            {
                if (child.TryGetComponent<BlockCell>(out _) && !child.TryGetComponent<BlockShape>(out _))
                    oldCells.Add(child.gameObject);
            }

            if (recordUndo)
            {
                if (!RemoveCellsWithUndo(shape, oldCells)) return;
            }
            else
            {
                foreach (var oldCell in oldCells)
                {
                    oldCell.SetActive(false);
                    Object.Destroy(oldCell);
                }
            }

            var newCells = new List<BlockCell>(data.cells.Length + 1);
            if (shape.TryGetComponent<BlockCell>(out var rootCell))
                newCells.Add(rootCell);

            foreach (var cell in data.cells)
            {
                var newCell = shape.CreateCell(cell, cellSize);
                if (recordUndo) Undo.RegisterCreatedObjectUndo(newCell.gameObject, InitCellUndoName);
                newCells.Add(newCell);
            }

            shape.SetCells(newCells);
            if (recordUndo && PrefabUtility.IsPartOfPrefabInstance(shape))
                PrefabUtility.RecordPrefabInstancePropertyModifications(shape);
        }

        private static bool RemoveCellsWithUndo(BlockShape shape, IReadOnlyList<GameObject> oldCells)
        {
            var prefabRoot = PrefabUtility.GetOutermostPrefabInstanceRoot(shape.gameObject);
            foreach (var oldCell in oldCells)
            {
                if (prefabRoot == null ||
                    PrefabUtility.GetOutermostPrefabInstanceRoot(oldCell) != prefabRoot ||
                    PrefabUtility.IsAddedGameObjectOverride(oldCell)) continue;

                Debug.LogWarning("상속받은 셀은 원본 프리팹을 프리팹 모드에서 열어 다시 만들어야 합니다.", shape);
                return false;
            }

            Undo.RegisterCompleteObjectUndo(shape, InitCellUndoName);
            foreach (var oldCell in oldCells)
            {
                Undo.DestroyObjectImmediate(oldCell);
            }

            return true;
        }
    }
}
