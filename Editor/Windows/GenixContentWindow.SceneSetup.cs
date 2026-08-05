using System;
using System.Collections.Generic;
using System.Linq;
using Genix.Core;
using Genix.Editor.SceneConfiguration;
using Genix.Extensions;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Genix.Editor.Windows
{
    public sealed partial class GenixContentWindow
    {
        private enum SceneSetupTypeFilter
        {
            All,
            Surfaces,
            ExclusionRegions
        }

        private const float SceneSetupMinimumTableWidth = 600f;
        private readonly List<SceneSetupObjectEntry> _sceneSetupEntries = new();
        private Vector2 _sceneSetupScroll;
        private string _sceneSetupSearch = string.Empty;
        private SceneSetupTypeFilter _sceneSetupTypeFilter;
        private bool _sceneSetupIssuesOnly;
        private bool _sceneSetupDirty = true;

        private static void DrawSceneSetupHeader(Rect rowRect)
        {
            EditorGUI.DrawRect(rowRect, EditorGUIUtility.isProSkin
                ? new Color(0.16f, 0.16f, 0.16f)
                : new Color(0.78f, 0.78f, 0.78f));

            SceneSetupColumns columns = new(rowRect);
            EditorGUI.LabelField(columns.Object, "Object", EditorStyles.miniBoldLabel);
            EditorGUI.LabelField(columns.Layer, "Layer", EditorStyles.miniBoldLabel);
            EditorGUI.LabelField(columns.Tags, "Surface Tags", EditorStyles.miniBoldLabel);
            EditorGUI.LabelField(columns.Capacity, new GUIContent("Cap.", "Maximum placements supported by this surface."), EditorStyles.miniBoldLabel);
            EditorGUI.LabelField(columns.Forward, new GUIContent("Fwd", "Whether this surface provides a preferred forward direction."), EditorStyles.miniBoldLabel);
            EditorGUI.LabelField(columns.Status, new GUIContent("", "Validation status. Select the row for the complete message."), EditorStyles.miniBoldLabel);
        }

        private static void DrawUnavailableSceneSetupFields(SceneSetupColumns columns)
        {
            EditorGUI.LabelField(columns.Layer, "-", EditorStyles.centeredGreyMiniLabel);
            EditorGUI.LabelField(columns.Tags, "Collider-free", EditorStyles.centeredGreyMiniLabel);
            EditorGUI.LabelField(columns.Capacity, "-", EditorStyles.centeredGreyMiniLabel);
            EditorGUI.LabelField(columns.Forward, "-", EditorStyles.centeredGreyMiniLabel);
        }

        private static bool HasSceneSetupIssue(
            SceneSetupObjectEntry entry,
            LayerMask configuredLayers) =>
            GetSceneSetupStatus(entry, configuredLayers, out _) != "Ready";

        private static string GetSceneSetupStatus(
            SceneSetupObjectEntry entry,
            LayerMask configuredLayers,
            out MessageType messageType)
        {
            messageType = MessageType.None;

            if (!entry.GameObject.activeInHierarchy)
            {
                messageType = MessageType.Warning;
                return "Inactive";
            }

            if (entry.Type == SceneSetupObjectType.ExclusionRegion)
            {
                if (!entry.ExclusionRegion || !entry.ExclusionRegion.enabled)
                {
                    messageType = MessageType.Warning;
                    return "Disabled";
                }

                if (entry.ExclusionRegion.AffectedTargets == PlacementTarget.None)
                {
                    messageType = MessageType.Warning;
                    return "No affected targets";
                }

                return "Ready";
            }

            if (!entry.SurfaceCollider)
            {
                messageType = MessageType.Warning;
                return "No collider";
            }

            if (!entry.SurfaceCollider.enabled)
            {
                messageType = MessageType.Warning;
                return "Collider disabled";
            }

            if ((configuredLayers.value & (1 << entry.GameObject.layer)) == 0)
            {
                messageType = MessageType.Warning;
                return "Layer not sampled";
            }

            if (!entry.SurfaceDescriptor)
            {
                messageType = MessageType.Info;
                return "No semantic descriptor";
            }

            if (entry.SurfaceDescriptor.LimitCapacity && entry.SurfaceDescriptor.MaxCapacity == 0)
            {
                messageType = MessageType.Warning;
                return "Capacity blocks placement";
            }

            return "Ready";
        }

        private static GUIContent GetSceneSetupStatusContent(string status, MessageType messageType)
        {
            string iconName = messageType switch
            {
                MessageType.Warning => "console.warnicon.sml",
                MessageType.Error => "console.erroricon.sml",
                MessageType.Info => "console.infoicon.sml",
                _ => "TestPassed"
            };
            GUIContent icon = EditorGUIUtility.IconContent(iconName);
            return new GUIContent(string.Empty, icon.image, status);
        }

        private void MarkSceneObjectChanged(Component component)
        {
            EditorUtility.SetDirty(component);
            EditorSceneManager.MarkSceneDirty(component.gameObject.scene);
            Repaint();
        }

        private void MarkSceneSetupDirty()
        {
            _sceneSetupDirty = true;
            Repaint();
        }

        private readonly struct SceneSetupColumns
        {
            public Rect Object { get; }
            public Rect Layer { get; }
            public Rect Tags { get; }
            public Rect Capacity { get; }
            public Rect Forward { get; }
            public Rect Status { get; }

            public SceneSetupColumns(Rect row)
            {
                const float gap = 4f;
                float x = row.x + 2f;
                float height = row.height - 2f;
                float y = row.y + 1f;

                float compactWidth = 38f + gap + 38f + gap + 26f;
                float flexibleWidth = Mathf.Max(180f, row.width - compactWidth - gap * 4f);
                float objectWidth = Mathf.Clamp(flexibleWidth * 0.38f, 150f, 220f);
                float layerWidth = Mathf.Clamp(flexibleWidth * 0.24f, 105f, 135f);

                Object = Take(ref x, y, objectWidth, height, gap);
                Layer = Take(ref x, y, layerWidth, height, gap);
                Tags = Take(ref x, y, Mathf.Max(120f, row.xMax - x - compactWidth - gap - 2f), height, gap);
                Capacity = Take(ref x, y, 38f, height, gap);
                Forward = Take(ref x, y, 38f, height, gap);
                Status = new Rect(x, y, 26f, height);
            }

            private static Rect Take(
                ref float x,
                float y,
                float width,
                float height,
                float gap)
            {
                Rect rect = new(x, y, width, height);
                x += width + gap;
                return rect;
            }
        }
    }
}
