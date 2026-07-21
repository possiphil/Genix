using Genix.Areas;
using Genix.Assets;
using Genix.Styles;
using UnityEngine;

namespace Genix.Core
{
    public sealed class GenerationRequest
    {
        public IAreaSource AreaSource { get; }
        public AreaBuildSettings AreaBuildSettings { get; }
        public AssetPool AssetPool { get; }
        public int ObjectCount { get; }

        /// <summary>Gets placement targets.</summary>
        public PlacementTarget PlacementTargets { get; }
        public TargetDistributionMode TargetDistributionMode { get; }
        public TargetDistributionWeights TargetDistributionWeights { get; }
        public string StyleName { get; }
        public StyleSettings StyleSettings { get; }
        public RelativePlacementSettings RelativePlacement { get; }
        /// <summary>Indicates whether fixed seed.</summary>
        public bool UseFixedSeed { get; }
        /// <summary>Gets random seed.</summary>
        public int RandomSeed { get; }
        public bool BestEffort { get; }
        public bool DetailedDiagnostics { get; }

        /// <summary>Creates a generation request.</summary>
        /// <param name="areaSource">Provider for the target area's spatial representation.</param>
        /// <param name="assetPool">Pool from which compatible asset definitions are resolved.</param>
        /// <param name="objectCount">Requested number of accepted placements.</param>
        /// <param name="placementTargets">Allowed surface and volume target types.</param>
        /// <param name="targetDistributionMode">Policy for sharing placements among selected targets.</param>
        /// <param name="targetDistributionWeights">Relative target weights used by weighted distribution.</param>
        /// <param name="styleSettings">Sampling and spacing configuration.</param>
        /// <param name="areaBuildSettings">Surface-discovery and area-construction configuration.</param>
        /// <param name="relativePlacement">Optional proximity constraint relative to generated or scene objects.</param>
        /// <param name="styleName">Display name recorded in diagnostics and profiling.</param>
        /// <param name="useFixedSeed">Whether to use <paramref name="randomSeed"/> instead of creating a new seed.</param>
        /// <param name="randomSeed">Deterministic seed used when <paramref name="useFixedSeed"/> is true.</param>
        /// <param name="bestEffort">Whether a valid partial plan may be returned.</param>
        /// <param name="detailedDiagnostics">Whether per-attempt diagnostic geometry should be retained.</param>
        public GenerationRequest(
            IAreaSource areaSource,
            AssetPool assetPool,
            int objectCount,
            PlacementTarget placementTargets,
            TargetDistributionMode targetDistributionMode,
            TargetDistributionWeights targetDistributionWeights,
            StyleSettings styleSettings,
            AreaBuildSettings areaBuildSettings,
            RelativePlacementSettings relativePlacement = null,
            string styleName = "",
            bool useFixedSeed = false,
            int randomSeed = 0,
            bool bestEffort = true,
            bool detailedDiagnostics = false)
        {
            AreaSource = areaSource;
            AreaBuildSettings = areaBuildSettings;
            AssetPool = assetPool;
            ObjectCount = objectCount;
            PlacementTargets = placementTargets;
            TargetDistributionMode = targetDistributionMode;
            TargetDistributionWeights = targetDistributionWeights;
            StyleName = styleName;
            StyleSettings = styleSettings;
            RelativePlacement = relativePlacement ?? RelativePlacementSettings.Disabled;
            UseFixedSeed = useFixedSeed;
            RandomSeed = randomSeed;
            BestEffort = bestEffort;
            DetailedDiagnostics = detailedDiagnostics;
        }
    }
}
