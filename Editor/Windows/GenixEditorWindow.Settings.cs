using System;
using Genix.Assets;
using Genix.Editor.Drawers;
using Genix.Editor.Infrastructure;
using Genix.Editor.Layouts;
using Genix.Editor.TargetAreas;
using Genix.Editor.Utilities;
using Genix.Placement;
using Genix.Styles;
using UnityEditor;
using UnityEditorInternal;
using UnityEngine;

namespace Genix.Editor.Windows
{
    public sealed partial class GenixEditorWindow
    {
        private void DrawStylePresetSection()
        {
            AssignDefaultStylePresetIfMissing();

            _selectedStylePreset = AssetDropdown.DrawStylePresetDropdownWithEditButton("Generation Style", _stylePresets, _stylePresetOptions, _selectedStylePreset);
            if (!_selectedStylePreset)
            {
                EditorGUILayout.HelpBox("No generation style preset selected. Create or restore a preset named Natural to use it as the default.", MessageType.Warning);
                return;
            }

            _stylePreviewDrawer.Draw(_selectedStylePreset);
        }

        private void RefreshSelectableAssets()
        {
            _stylePresets = EditorAssets.LoadAssetsFromFolder<StylePreset>(ProjectContentPaths.StylePresets, CompareStylePresets);
            _stylePresetOptions = EditorAssets.CreateAssetOptions(_stylePresets);
            _assetPools = EditorAssets.LoadAssetsFromFolder<AssetPool>(ProjectContentPaths.AssetPools, CompareAssetPools);
            _assetPoolOptions = EditorAssets.CreateAssetOptions(_assetPools);
            RefreshTargetAreas();

            ValidateSelectedAssets();
        }

        private void RefreshGeneratedLayouts()
        {
            _generatedLayouts = LayoutWorkflow.LoadLayouts();
        }

        private void ValidateSelectedAssets()
        {
            if (_selectedStylePreset && !EditorAssets.ContainsAsset(_stylePresets, _selectedStylePreset))
                _selectedStylePreset = null;

            if (_assetPool && !EditorAssets.ContainsAsset(_assetPools, _assetPool))
                _assetPool = null;
        }

        private void AssignDefaultReferencesIfMissing()
        {
            AssignDefaultStylePresetIfMissing();
            AssignDefaultAssetPoolIfMissing();
        }

        private void AssignDefaultStylePresetIfMissing()
        {
            if (!_selectedStylePreset)
                _selectedStylePreset = FindDefaultStylePreset();
        }

        private void AssignDefaultAssetPoolIfMissing()
        {
            if (!_assetPool)
                _assetPool = FindDefaultAssetPool();
        }

        private StylePreset FindDefaultStylePreset()
        {
            return EditorAssets.LoadAssetAtPath<StylePreset>($"{ProjectContentPaths.StylePresets}/{DefaultStylePresetName}.asset");
        }

        private AssetPool FindDefaultAssetPool()
        {
            return EditorAssets.LoadAssetAtPath<AssetPool>($"{ProjectContentPaths.AssetPools}/{DefaultAssetPoolName}.asset");
        }

        private static int CompareStylePresets(StylePreset a, StylePreset b)
        {
            return string.Compare(a.name, b.name, StringComparison.OrdinalIgnoreCase);
        }

        private static int CompareAssetPools(AssetPool a, AssetPool b)
        {
            return string.Compare(a.name, b.name, StringComparison.OrdinalIgnoreCase);
        }

        private void RefreshTargetAreas()
        {
            _targetAreaSelector.Refresh();
        }
    }
}
