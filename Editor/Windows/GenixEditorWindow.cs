using System;
using System.Collections.Generic;
using System.Linq;
using Genix.Editor.Diagnostics;
using Genix.Editor.Drawers;
using Genix.Editor.Layouts;
using Genix.Editor.Infrastructure;
using Genix.Editor.TargetAreas;
using Genix.Editor.Utilities;
using Genix.Areas;
using Genix.Assets;
using Genix.Core;
using Genix.Extensions;
using Genix.Layouts;
using Genix.Styles;
using UnityEditor;
using UnityEditorInternal;
using UnityEngine;

namespace Genix.Editor.Windows
{
    public sealed partial class GenixEditorWindow : EditorWindow
    {
        private const string DefaultPlacementSurfaceLayerName = "Placement Surface";
        private const string PlacementSurfaceLayerCreatedKey = "Genix.PlacementSurfaceLayerCreated";
        private const string PlacementSurfaceMaskKey = "Genix.PlacementSurfaceLayerMask";
        private const string RelativeSceneLayersKey = "Genix.Relative.SceneLayers";
        private const string FloorSurfaceAngleKey = "Genix.SurfaceClassification.FloorAngleDegrees";
        private const string CeilingSurfaceAngleKey = "Genix.SurfaceClassification.CeilingAngleDegrees";
        private const string LegacyFloorNormalYThresholdKey = "Genix.SurfaceClassification.FloorNormalYThreshold";
        private const string LegacyCeilingNormalYThresholdKey = "Genix.SurfaceClassification.CeilingNormalYThreshold";
        private const string UseGenerationSeedKey = "Genix.Generation.UseSeed";
        private const string GenerationSeedKey = "Genix.Generation.Seed";
        private const string BestEffortKey = "Genix.Generation.BestEffort";
        private const float DefaultSurfaceAngleDegrees = 60f;

        private readonly TargetAreaSelectorHost _targetAreaSelector = new();

        private AreaDecompositionMode _areaDecompositionMode = AreaDecompositionMode.Fast;
        private bool _usePlacementSurfaceCheck = true;
        private LayerMask _placementSurfaceLayers;
        private bool _placementSurfaceMaskLoaded;
        private float _floorSurfaceAngleDegrees = DefaultSurfaceAngleDegrees;
        private float _ceilingSurfaceAngleDegrees = DefaultSurfaceAngleDegrees;
        private bool _surfaceClassificationSettingsLoaded;

        private AssetPool _assetPool;

        private GenerationMode _generationMode = GenerationMode.TargetPlacement;
        private PlacementTarget _placementTargets = PlacementTarget.All;
        private TargetDistributionMode _targetDistributionMode = TargetDistributionMode.Random;
        private TargetDistributionWeights _targetDistributionWeights = TargetDistributionWeights.Default;
        private RelativePlacementSource _relativeSource = RelativePlacementSource.None;
        private LayerMask _relativeSceneLayers = ~0;

        private StylePreset _selectedStylePreset;

        private int _objectCount = 5;
        private bool _useGenerationSeed;
        private int _generationSeed = 12345;
        private bool _bestEffort = true;
        private float _relativeRadius = 2f;

        private readonly StylePreview _stylePreviewDrawer = new();

        private const string DefaultStylePresetName = "Natural";
        private const string DefaultAssetPoolName = "Default Pool";

        private StylePreset[] _stylePresets = Array.Empty<StylePreset>();
        private string[] _stylePresetOptions = Array.Empty<string>();

        private AssetPool[] _assetPools = Array.Empty<AssetPool>();
        private string[] _assetPoolOptions = Array.Empty<string>();

        private readonly DiagnosticsPanel _diagnosticsPanelDrawer = new();
        private SavedLayout[] _generatedLayouts = Array.Empty<SavedLayout>();
        private bool _showGeneratedLayouts = true;
        private static Texture2D _lockedLayoutIcon;
        private static Texture2D _unlockedLayoutIcon;

        private Vector2 _scrollPosition;

        private IAreaSource CreateAreaSource()
        {
            return _targetAreaSelector.CreateAreaSource();
        }

    }
}
