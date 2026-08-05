using System;
using System.Collections.Generic;
using System.Linq;
using SpaceFoundationSystem;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace Genix.SpaceFoundation.Editor
{
    /// <summary>Creates voxel-aligned Space Foundation scenes and reusable location layouts.</summary>
    internal sealed class SfsAuthoringWindow : EditorWindow
    {
        private const int PreviewVolumeLimit = 500;
        private const float LabelWidth = 155f;

        [SerializeField] private SpaceFoundationSystem.SpaceFoundation _foundation;
        [SerializeField] private float _newFoundationVoxelSize = 1f;
        [SerializeField] private SfsAuthoringLayoutType _layoutType;
        [SerializeField] private SfsAuthoringSizeMode _sizeMode;
        [SerializeField] private SfsAuthoringCenterMode _centerMode;
        [SerializeField] private string _layoutName = "Location";
        [SerializeField] private Vector3 _manualCenter;
        [SerializeField] private Vector3 _worldSize = new(10f, 4f, 10f);
        [SerializeField] private Vector3Int _voxelCounts = new(10, 4, 10);
        [SerializeField] private Vector3Int _gridCounts = Vector3Int.one;
        [SerializeField] private Vector3Int _separatorCells = Vector3Int.one;
        [SerializeField] private bool _usePerAxisRoomSizes;
        [SerializeField] private List<int> _xRoomCells = new() { 10 };
        [SerializeField] private List<int> _yRoomCells = new() { 4 };
        [SerializeField] private List<int> _zRoomCells = new() { 10 };
        [SerializeField] private SfsFootprintTemplate _footprintTemplate;
        [SerializeField] private Vector2Int _footprintDimensions = new(4, 4);
        [SerializeField] private Vector2Int _footprintTileCells = new(4, 4);
        [SerializeField] private int _footprintHeightCells = 4;
        [SerializeField] private List<Vector2Int> _customFootprint = new();
        [SerializeField] private bool _automaticAnchorRange = true;
        [SerializeField] private float _anchorRangeOverride = 40f;
        [SerializeField] private bool _showAdvanced;
        [SerializeField] private bool _showValidation;
        [SerializeField] private bool _showPreview = true;

        private Vector2 _scroll;
        private SfsAuthoringPlan _plan;
        private string _planError = string.Empty;
        private List<SfsAuthoringValidationMessage> _sceneMessages = new();

        [MenuItem("Tools/Genix/SFS Authoring", false, 40)]
        public static void Open()
        {
            SfsAuthoringWindow window = GetWindow<SfsAuthoringWindow>("SFS Authoring");
            window.minSize = new Vector2(520f, 600f);
            window.Show();
        }

        private void DrawCenterFields()
        {
            _centerMode = (SfsAuthoringCenterMode)EditorGUILayout.EnumPopup(
                new GUIContent("Center Source", "Manual position, current Scene view pivot, or bounds of the selected objects."),
                _centerMode);

            if (_centerMode == SfsAuthoringCenterMode.Manual)
            {
                _manualCenter = EditorGUILayout.Vector3Field("Center", _manualCenter);
            }
            else
            {
                using (new EditorGUI.DisabledScope(true))
                    EditorGUILayout.Vector3Field("Resolved Center", ResolveCenter());
            }
        }

        private void DrawBoundedFields()
        {
            _sizeMode = (SfsAuthoringSizeMode)EditorGUILayout.EnumPopup(
                new GUIContent("Size Input", "World units round up to full cells; voxel counts specify exact free cells; Fit Selection uses selected geometry bounds."),
                _sizeMode);

            if (_sizeMode == SfsAuthoringSizeMode.WorldUnits)
                _worldSize = EditorGUILayout.Vector3Field("Requested Size", _worldSize);
            else if (_sizeMode == SfsAuthoringSizeMode.VoxelCounts)
                _voxelCounts = EditorGUILayout.Vector3IntField("Free Voxel Cells", _voxelCounts);
            else
                DrawSelectionBoundsStatus();
        }

        private void DrawGridFields()
        {
            _gridCounts = EditorGUILayout.Vector3IntField(
                new GUIContent("Grid Counts", "Number of locations on X, Y, and Z. For example, 1 x 2 x 1 creates two stacked locations."),
                _gridCounts);
            _separatorCells = EditorGUILayout.Vector3IntField(
                new GUIContent("Separator Cells", "Blocked voxel bands between neighbouring locations. One cell is the safe default."),
                _separatorCells);
            _usePerAxisRoomSizes = EditorGUILayout.Toggle(
                new GUIContent("Per-Axis Sizes", "Use a separate cell count for each X column, Y level, and Z row."),
                _usePerAxisRoomSizes);

            if (!_usePerAxisRoomSizes)
            {
                _sizeMode = (SfsAuthoringSizeMode)EditorGUILayout.EnumPopup(
                    new GUIContent("Room Size Input", "Uniform room size in world units or exact voxel counts."),
                    _sizeMode == SfsAuthoringSizeMode.FitSelection ? SfsAuthoringSizeMode.WorldUnits : _sizeMode);
                if (_sizeMode == SfsAuthoringSizeMode.WorldUnits)
                    _worldSize = EditorGUILayout.Vector3Field("Room Size", _worldSize);
                else
                    _voxelCounts = EditorGUILayout.Vector3IntField("Room Voxel Cells", _voxelCounts);
            }
            else
            {
                EditorGUILayout.HelpBox(
                    "Per-axis sizes keep every row and column aligned. Values are exact free voxel counts.",
                    MessageType.Info);
                DrawAxisList("X Column Cells", _xRoomCells, _gridCounts.x);
                DrawAxisList("Y Level Cells", _yRoomCells, _gridCounts.y);
                DrawAxisList("Z Row Cells", _zRoomCells, _gridCounts.z);
            }
        }

        private void DrawFootprintFields()
        {
            _footprintTemplate = (SfsFootprintTemplate)EditorGUILayout.EnumPopup(
                new GUIContent("Footprint", "Choose a connected horizontal shape. Custom supports an editable occupancy mask."),
                _footprintTemplate);
            _footprintDimensions = EditorGUILayout.Vector2IntField(
                new GUIContent("Module Grid", "Width and depth of the footprint mask in modules."),
                _footprintDimensions);
            _footprintTileCells = EditorGUILayout.Vector2IntField(
                new GUIContent("Cells Per Module", "Free voxel cells represented by each occupied footprint module."),
                _footprintTileCells);
            _footprintHeightCells = EditorGUILayout.IntField(
                new GUIContent("Height Cells", "Free vertical voxel cells in the location."),
                _footprintHeightCells);

            DrawFootprintMask();
        }

        private void DrawFootprintMask()
        {
            HashSet<Vector2Int> mask = ResolveFootprintMask();
            bool editable = _footprintTemplate == SfsFootprintTemplate.Custom;
            EditorGUILayout.LabelField(
                new GUIContent("Occupancy Mask", "X marks occupied modules. The final mask must be 4-neighbour connected."),
                EditorStyles.miniBoldLabel);

            int width = Mathf.Clamp(_footprintDimensions.x, 1, 16);
            int depth = Mathf.Clamp(_footprintDimensions.y, 1, 16);
            using (new EditorGUI.DisabledScope(!editable))
            {
                for (int z = depth - 1; z >= 0; z--)
                {
                    using (new EditorGUILayout.HorizontalScope())
                    {
                        GUILayout.Space(LabelWidth);
                        for (int x = 0; x < width; x++)
                        {
                            Vector2Int cell = new(x, z);
                            bool active = mask.Contains(cell);
                            bool next = GUILayout.Toggle(active, active ? "X" : ".", EditorStyles.miniButton, GUILayout.Width(24f));
                            if (editable && next != active)
                            {
                                if (next)
                                    AddCustomCell(cell);
                                else
                                    _customFootprint.Remove(cell);
                            }
                        }
                        GUILayout.FlexibleSpace();
                    }
                }
            }

            if (_footprintDimensions.x > 16 || _footprintDimensions.y > 16)
                EditorGUILayout.HelpBox("The editor displays the first 16 x 16 modules; the planner supports up to 64 x 64.", MessageType.Info);
        }

        private static void DrawAxisList(string label, IList<int> values, int count)
        {
            count = Mathf.Max(1, count);
            EditorGUILayout.LabelField(label, EditorStyles.miniBoldLabel);
            for (int i = 0; i < count; i++)
            {
                using (new EditorGUILayout.HorizontalScope())
                {
                    GUILayout.Space(16f);
                    values[i] = EditorGUILayout.IntField($"{i + 1}", values[i]);
                }
            }
        }

        private void DrawSelectionBoundsStatus()
        {
            if (TryGetSelectionBounds(out Bounds bounds))
            {
                using (new EditorGUI.DisabledScope(true))
                {
                    EditorGUILayout.Vector3Field("Selection Center", bounds.center);
                    EditorGUILayout.Vector3Field("Selection Size", bounds.size);
                }
            }
            else
            {
                EditorGUILayout.HelpBox("Select an object with a Renderer or Collider to fit a location.", MessageType.Warning);
            }
        }

        private void DrawPlanSummary()
        {
            EditorGUILayout.LabelField("Preview", EditorStyles.boldLabel);
            using (new EditorGUILayout.VerticalScope(EditorStyles.helpBox))
            {
                if (_plan == null)
                {
                    EditorGUILayout.HelpBox(_planError, MessageType.Error);
                    return;
                }

                EditorGUILayout.LabelField("Locations", _plan.LocationCount.ToString());
                EditorGUILayout.LabelField("Delimiters", _plan.Delimiters.Count.ToString());
                EditorGUILayout.LabelField("Anchors", _plan.Anchors.Count.ToString());
                EditorGUILayout.Vector3Field("Requested Center", _plan.RequestedCenter);
                EditorGUILayout.Vector3Field("Actual Center", _plan.ActualCenter);
                EditorGUILayout.Vector3Field("Requested Size", _plan.RequestedSize);
                EditorGUILayout.Vector3Field("Actual Voxel Size", _plan.ActualSize);

                float centerDelta = Vector3.Distance(_plan.RequestedCenter, _plan.ActualCenter);
                if (centerDelta > 0.0001f)
                {
                    EditorGUILayout.HelpBox(
                        $"Center snapped by {centerDelta:0.###} world units to align with the SFS voxel grid.",
                        MessageType.Info);
                }

                if (_plan.InteriorVolumes.Count > PreviewVolumeLimit)
                {
                    EditorGUILayout.HelpBox(
                        $"Scene preview is limited to {PreviewVolumeLimit} of {_plan.InteriorVolumes.Count} interior volumes; creation is not limited.",
                        MessageType.Info);
                }
            }
        }

        private void DrawValidation()
        {
            _showValidation = EditorGUILayout.Foldout(_showValidation, "Scene Validation", true);
            if (!_showValidation)
                return;

            using (new EditorGUILayout.VerticalScope(EditorStyles.helpBox))
            {
                if (GUILayout.Button("Validate Scene"))
                    _sceneMessages = SfsAuthoringValidator.ValidateScene(_foundation);

                foreach (SfsAuthoringValidationMessage message in _sceneMessages)
                    EditorGUILayout.HelpBox(message.Text, message.Type);
            }
        }

        private Vector3 ResolveCenter()
        {
            if (_centerMode == SfsAuthoringCenterMode.SceneViewPivot && SceneView.lastActiveSceneView)
                return SceneView.lastActiveSceneView.pivot;
            if (_centerMode == SfsAuthoringCenterMode.SelectionBounds && TryGetSelectionBounds(out Bounds bounds))
                return bounds.center;
            return _manualCenter;
        }

        private HashSet<Vector2Int> ResolveFootprintMask()
        {
            return SfsAuthoringPlanner.CreateFootprintMask(
                _footprintTemplate,
                _footprintDimensions,
                _customFootprint);
        }

        private void DrawScenePreview(SceneView sceneView)
        {
            if (!_showPreview || _plan == null)
                return;

            CompareFunction previousZTest = Handles.zTest;
            Handles.zTest = CompareFunction.LessEqual;

            Handles.color = new Color(0.2f, 0.85f, 0.55f, 0.8f);
            foreach (SfsAuthoringCellVolume interior in _plan.InteriorVolumes.Take(PreviewVolumeLimit))
            {
                Bounds bounds = interior.ToWorldBounds(_plan.VoxelSize);
                Handles.DrawWireCube(bounds.center, bounds.size);
            }

            Handles.color = new Color(1f, 0.55f, 0.18f, 0.9f);
            foreach (SfsAuthoringCellVolume delimiter in _plan.Delimiters.Take(PreviewVolumeLimit))
            {
                Bounds bounds = delimiter.ToWorldBounds(_plan.VoxelSize);
                Handles.DrawWireCube(bounds.center, bounds.size);
            }

            Handles.color = new Color(0.2f, 0.65f, 1f, 1f);
            float anchorSize = HandleUtility.GetHandleSize(_plan.ActualCenter) * 0.08f;
            foreach (SfsAuthoringAnchorPlan anchor in _plan.Anchors.Take(PreviewVolumeLimit))
                Handles.SphereHandleCap(0, anchor.ToWorldPosition(_plan.VoxelSize), Quaternion.identity, anchorSize, EventType.Repaint);

            Handles.zTest = previousZTest;
        }

        private static bool TryGetSelectionBounds(out Bounds bounds)
        {
            bounds = default;
            bool found = false;
            foreach (GameObject selected in Selection.gameObjects)
            {
                foreach (Renderer renderer in selected.GetComponentsInChildren<Renderer>())
                    Encapsulate(renderer.bounds, ref bounds, ref found);
                foreach (Collider collider in selected.GetComponentsInChildren<Collider>())
                    Encapsulate(collider.bounds, ref bounds, ref found);
            }

            return found;
        }

        private static void Encapsulate(Bounds value, ref Bounds result, ref bool found)
        {
            if (!found)
            {
                result = value;
                found = true;
            }
            else
            {
                result.Encapsulate(value);
            }
        }

        private static void ResizeList(List<int> values, int count, int fallback)
        {
            count = Mathf.Max(1, count);
            while (values.Count < count)
                values.Add(Mathf.Max(1, values.Count > 0 ? values[^1] : fallback));
            while (values.Count > count)
                values.RemoveAt(values.Count - 1);
            for (int i = 0; i < values.Count; i++)
                values[i] = Mathf.Max(1, values[i]);
        }

        private static void CopyList(IReadOnlyList<int> source, List<int> target)
        {
            target.Clear();
            for (int i = 0; i < source.Count; i++)
                target.Add(source[i]);
        }

        private void AddCustomCell(Vector2Int cell)
        {
            if (!_customFootprint.Contains(cell))
                _customFootprint.Add(cell);
        }

        private static Vector3 Max(Vector3 value, float minimum) =>
            new(Mathf.Max(minimum, value.x), Mathf.Max(minimum, value.y), Mathf.Max(minimum, value.z));

        private static Vector3Int Max(Vector3Int value, int minimum) =>
            new(Mathf.Max(minimum, value.x), Mathf.Max(minimum, value.y), Mathf.Max(minimum, value.z));

        private static string GetLayoutTooltip(SfsAuthoringLayoutType layoutType)
        {
            return layoutType switch
            {
                SfsAuthoringLayoutType.BoundedLocation => "One closed, rectangular location with one anchor.",
                SfsAuthoringLayoutType.LocationGrid => "Aligned adjacent or stacked locations with shared separator bands.",
                SfsAuthoringLayoutType.FootprintLocation => "One connected non-rectangular location from a horizontal occupancy mask.",
                _ => string.Empty
            };
        }
    }
}
