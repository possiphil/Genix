using System;
using System.Collections.Generic;
using System.IO;
using Genix.Core;
using Genix.Editor.Generation;
using Genix.Editor.Infrastructure;
using Genix.Editor.Utilities;
using UnityEditor;
using UnityEngine;

namespace Genix.Editor.Windows
{
    public sealed partial class GenixEditorWindow
    {

        private GenerationPreset _selectedGenerationPreset;
        private GenerationPreset _defaultGenerationPreset;
        private GenerationPreset[] _generationPresets = Array.Empty<GenerationPreset>();
        private string[] _generationPresetOptions = { "Custom" };

        private void RefreshGenerationPresets()
        {
            List<GenerationPreset> presets = AssetFileService.FindAssets<GenerationPreset>("Assets");
            presets.Sort(CompareGenerationPresets);
            _generationPresets = presets.ToArray();
            _generationPresetOptions = new string[_generationPresets.Length + 1];
            _generationPresetOptions[0] = "Custom";

            for (int i = 0; i < _generationPresets.Length; i++)
                _generationPresetOptions[i + 1] = _generationPresets[i].name;

            _defaultGenerationPreset = GenerationPresetPreferences.GetDefault();
        }

        private GenerationPresetSettings CaptureGenerationPresetSettings()
        {
            return new GenerationPresetSettings(
                _assetPool,
                _selectedStylePreset,
                _objectCount,
                _placementTargets,
                _targetDistributionMode,
                _targetDistributionWeights,
                _areaDecompositionMode,
                _surfaceDiscoveryMode,
                _floorSurfaceLayers,
                _wallSurfaceLayers,
                _ceilingSurfaceLayers,
                _floorSurfaceAngleDegrees,
                _ceilingSurfaceAngleDegrees,
                _relativeSource,
                _relativeRadius,
                _relativeSceneLayers,
                _useGenerationSeed,
                _generationSeed,
                _bestEffort);
        }

        private void ApplyGenerationPreset(GenerationPreset preset)
        {
            if (!preset)
                return;

            GenerationPresetSettings settings = preset.Settings;
            _assetPool = settings.AssetPool;
            _selectedStylePreset = settings.StylePreset;
            _objectCount = settings.ObjectCount;
            _placementTargets = settings.PlacementTargets;
            _targetDistributionMode = settings.TargetDistributionMode;
            _targetDistributionWeights = settings.TargetDistributionWeights;
            _areaDecompositionMode = settings.AreaDecompositionMode;
            _surfaceDiscoveryMode = settings.SurfaceDiscoveryMode;
            _floorSurfaceLayers = settings.FloorSurfaceLayers;
            _wallSurfaceLayers = settings.WallSurfaceLayers;
            _ceilingSurfaceLayers = settings.CeilingSurfaceLayers;
            _floorSurfaceAngleDegrees = settings.FloorSurfaceAngleDegrees;
            _ceilingSurfaceAngleDegrees = settings.CeilingSurfaceAngleDegrees;
            _relativeSource = settings.RelativePlacementSource;
            _relativeRadius = settings.RelativeRadius;
            _relativeSceneLayers = settings.RelativeSceneLayers;
            _useGenerationSeed = settings.UseFixedSeed;
            _generationSeed = settings.RandomSeed;
            _bestEffort = settings.BestEffort;

            PersistGenerationPresetEditorPreferences();
            GenerationWorkflow.ClearPreviewPlan();
            _lastSceneSetupReport = null;
            Repaint();
        }

        private void PersistGenerationPresetEditorPreferences()
        {
            EditorPrefs.SetInt(SurfaceDiscoveryModeKey, (int)_surfaceDiscoveryMode);
            EditorPrefs.SetInt(FloorSurfaceMaskKey, _floorSurfaceLayers.value);
            EditorPrefs.SetInt(WallSurfaceMaskKey, _wallSurfaceLayers.value);
            EditorPrefs.SetInt(CeilingSurfaceMaskKey, _ceilingSurfaceLayers.value);
            EditorPrefs.SetFloat(FloorSurfaceAngleKey, _floorSurfaceAngleDegrees);
            EditorPrefs.SetFloat(CeilingSurfaceAngleKey, _ceilingSurfaceAngleDegrees);
            EditorPrefs.SetInt(RelativeSceneLayersKey, _relativeSceneLayers.value);
            EditorPrefs.SetBool(UseGenerationSeedKey, _useGenerationSeed);
            EditorPrefs.SetInt(GenerationSeedKey, _generationSeed);
            EditorPrefs.SetBool(BestEffortKey, _bestEffort);
        }

        private void SaveGenerationPresetAsNew()
        {
            EditorGui.ClearTextFieldFocus();
            AssetFileService.EnsureFolder(ProjectContentPaths.GenerationPresets);

            string suggestedName = _selectedGenerationPreset
                ? _selectedGenerationPreset.name
                : "Generation Preset";
            string path = EditorUtility.SaveFilePanelInProject(
                "Save Genix Generation Preset",
                suggestedName,
                "asset",
                "Choose where to save the reusable Genix generation settings.",
                ProjectContentPaths.GenerationPresets);

            if (string.IsNullOrEmpty(path))
                return;

            GenerationPreset preset = CreateInstance<GenerationPreset>();
            preset.Apply(CaptureGenerationPresetSettings());
            AssetDatabase.CreateAsset(preset, path);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            RefreshGenerationPresets();
            _selectedGenerationPreset = preset;
            Debug.Log($"Created Genix generation preset '{Path.GetFileNameWithoutExtension(path)}'.");
        }

        private void UpdateSelectedGenerationPreset()
        {
            if (!_selectedGenerationPreset)
                return;

            EditorGui.ClearTextFieldFocus();
            Undo.RecordObject(_selectedGenerationPreset, "Update Genix Generation Preset");
            _selectedGenerationPreset.Apply(CaptureGenerationPresetSettings());
            EditorUtility.SetDirty(_selectedGenerationPreset);
            AssetDatabase.SaveAssets();
            Debug.Log($"Updated Genix generation preset '{_selectedGenerationPreset.name}'.");
        }

        private void SetSelectedGenerationPresetAsDefault(bool useAsDefault)
        {
            if (useAsDefault && _selectedGenerationPreset)
            {
                GenerationPresetPreferences.SetDefault(_selectedGenerationPreset);
                _defaultGenerationPreset = _selectedGenerationPreset;
                return;
            }

            GenerationPresetPreferences.ClearDefault();
            _defaultGenerationPreset = null;
        }

        private static int CompareGenerationPresets(GenerationPreset a, GenerationPreset b) =>
            string.Compare(a.name, b.name, StringComparison.OrdinalIgnoreCase);
    }
}
