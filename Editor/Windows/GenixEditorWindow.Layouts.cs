using System;
using System.Linq;
using Genix.Areas;
using Genix.Core;
using Genix.Editor.Layouts;
using Genix.Extensions;
using Genix.Layouts;
using UnityEditor;
using UnityEngine;

namespace Genix.Editor.Windows
{
    public sealed partial class GenixEditorWindow
    {

        private static GUIStyle GetLayoutHeaderButtonStyle()
        {
            return new GUIStyle(GUI.skin.button)
            {
                alignment = TextAnchor.MiddleCenter,
                padding = new RectOffset(4, 4, 0, 0)
            };
        }

        private static void DrawLayoutDesignerMetadata(SavedLayout layout)
        {
            EditorGUI.BeginChangeCheck();

            string displayName;
            bool favorite = layout.Favorite;
            bool locked = layout.Locked;

            using (new EditorGUILayout.HorizontalScope())
            {
                displayName = EditorGUILayout.TextField("Name", layout.DisplayName);

                if (GUILayout.Button(GetFavoriteContent(layout.Favorite), GetLayoutIconButtonStyle(), GUILayout.Width(24f)))
                    favorite = !favorite;

                if (GUILayout.Button(GetLockContent(layout.Locked), GetLayoutIconButtonStyle(), GUILayout.Width(24f)))
                    locked = !locked;
            }

            string notes = EditorGUILayout.TextField("Notes", layout.Notes);

            if (!EditorGUI.EndChangeCheck())
                return;

            Undo.RecordObject(layout, "Edited Genix Layout");
            layout.SetDesignerMetadata(displayName, notes, favorite, locked);
            EditorUtility.SetDirty(layout);
            AssetDatabase.SaveAssets();
        }

        private static GUIContent GetFavoriteContent(bool favorite)
        {
            return new GUIContent(favorite ? "★" : "☆", favorite ? "Remove favorite" : "Mark as favorite");
        }

        private static GUIContent GetLockContent(bool locked)
        {
            return new GUIContent(GetLayoutLockIcon(locked), locked ? "Unlock layout" : "Lock layout");
        }

        private static GUIStyle GetLayoutIconButtonStyle()
        {
            return new GUIStyle(EditorStyles.miniButton)
            {
                alignment = TextAnchor.MiddleCenter,
                padding = new RectOffset(0, 0, 0, 0),
                fontSize = 13
            };
        }

        private static Texture2D GetLayoutLockIcon(bool locked)
        {
            if (locked)
                return _lockedLayoutIcon ? _lockedLayoutIcon : _lockedLayoutIcon = CreateLayoutLockIcon(true);

            return _unlockedLayoutIcon ? _unlockedLayoutIcon : _unlockedLayoutIcon = CreateLayoutLockIcon(false);
        }

        private static Texture2D CreateLayoutLockIcon(bool locked)
        {
            const int size = 16;
            Texture2D texture = new(size, size, TextureFormat.RGBA32, false)
            {
                hideFlags = HideFlags.HideAndDontSave,
                filterMode = FilterMode.Point
            };

            Color clear = new(0f, 0f, 0f, 0f);
            Color color = EditorGUIUtility.isProSkin
                ? new Color(0.82f, 0.82f, 0.82f, 1f)
                : new Color(0.18f, 0.18f, 0.18f, 1f);

            for (int x = 0; x < size; x++)
            {
                for (int y = 0; y < size; y++)
                    texture.SetPixel(x, y, clear);
            }

            if (locked)
                DrawFilledRect(texture, 4, 2, 11, 8, color);
            else
                DrawRectOutline(texture, 4, 2, 11, 8, color);

            DrawLine(texture, 5, 8, 5, 11, color);

            if (locked)
            {
                DrawLine(texture, 10, 8, 10, 11, color);
                DrawLine(texture, 5, 12, 10, 12, color);
            }
            else
            {
                DrawLine(texture, 5, 12, 10, 12, color);
                DrawLine(texture, 10, 11, 10, 12, color);
            }

            texture.Apply();
            return texture;
        }

        private static void DrawFilledRect(Texture2D texture, int minX, int minY, int maxX, int maxY, Color color)
        {
            for (int x = minX; x <= maxX; x++)
            {
                for (int y = minY; y <= maxY; y++)
                    texture.SetPixel(x, y, color);
            }
        }

        private static void DrawRectOutline(Texture2D texture, int minX, int minY, int maxX, int maxY, Color color)
        {
            DrawLine(texture, minX, minY, maxX, minY, color);
            DrawLine(texture, minX, maxY, maxX, maxY, color);
            DrawLine(texture, minX, minY, minX, maxY, color);
            DrawLine(texture, maxX, minY, maxX, maxY, color);
        }

        private static void DrawLine(Texture2D texture, int x0, int y0, int x1, int y1, Color color)
        {
            int dx = Math.Abs(x1 - x0);
            int dy = Math.Abs(y1 - y0);
            int sx = x0 < x1 ? 1 : -1;
            int sy = y0 < y1 ? 1 : -1;
            int error = dx - dy;

            while (true)
            {
                texture.SetPixel(x0, y0, color);

                if (x0 == x1 && y0 == y1)
                    return;

                int doubledError = error * 2;

                if (doubledError > -dy)
                {
                    error -= dy;
                    x0 += sx;
                }

                if (doubledError < dx)
                {
                    error += dx;
                    y0 += sy;
                }
            }
        }

        private SavedLayout[] GetLayoutsForSelectedArea(IAreaSource areaSource)
        {
            if (areaSource == null)
                return Array.Empty<SavedLayout>();

            return _generatedLayouts
                .Where(layout => LayoutWorkflow.MatchesArea(layout, areaSource))
                .ToArray();
        }

        private static string GetLayoutMetaLabel(SavedLayout layout)
        {
            string poolName = layout.AssetPool ? layout.AssetPool.name : "No Asset Pool";
            string styleName = string.IsNullOrWhiteSpace(layout.StyleName) ? "No Style" : layout.StyleName;
            string targets = layout.GenerationMode == GenerationMode.TargetPlacement
                ? $" | {GetPlacementTargetLabel(layout.PlacementTargets)} | {layout.TargetDistributionMode.ToDisplayName()}{GetLayoutWeightLabel(layout)}"
                : string.Empty;
            Vector3 size = layout.Bounds.size;
            string boundsSize = $" | Bounds {size.x:0.##} x {size.y:0.##} x {size.z:0.##}";

            return $"{layout.ObjectCount} objects | {layout.GenerationMode.ToDisplayName()}{targets}{boundsSize} | {poolName} | {styleName} | {layout.CreatedAt}";
        }

        private static string GetLayoutWeightLabel(SavedLayout layout)
        {
            if (layout.TargetDistributionMode != TargetDistributionMode.Weighted)
                return string.Empty;

            TargetDistributionWeights weights = layout.TargetDistributionWeights;
            return $" ({weights.Floor}/{weights.Wall}/{weights.Ceiling}/{weights.InsideSpace})";
        }

        private static string GetLayoutAssetSummary(SavedLayout layout)
        {
            if (layout.AssetSummaries == null || layout.AssetSummaries.Count == 0)
                return string.Empty;

            const int maxShown = 4;

            string[] labels = layout.AssetSummaries
                .Take(maxShown)
                .Select(summary => $"{summary.AssetName} x{summary.Count}")
                .ToArray();

            int remaining = layout.AssetSummaries.Count - labels.Length;

            return remaining > 0
                ? $"{string.Join(", ", labels)} +{remaining} more"
                : string.Join(", ", labels);
        }

    }
}
