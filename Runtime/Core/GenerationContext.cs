using System.Collections.Generic;
using Genix.Areas;
using Genix.Assets;
using Genix.Placement;
using Genix.Styles;
using UnityEngine;

namespace Genix.Core
{
    public sealed class GenerationContext
    {
        public IAreaSource AreaSource { get; }
        public PlacementArea Area { get; }
        public AssetPool AssetPool { get; }
        public int Count { get; }

        public GenerationMode GenerationMode { get; }
        public PlacementTarget PlacementTargets { get; }
        public TargetDistributionMode TargetDistributionMode { get; }
        public TargetDistributionWeights TargetDistributionWeights { get; }
        public RelativePlacementSettings RelativePlacement { get; }
        public bool UseRandomSeed { get; }
        public int RandomSeed { get; }
        public bool BestEffort { get; }
        public GenerationRandom Random { get; }
        public GenerationPlan Plan { get; }
        internal IReadOnlyList<RelativeAnchor> SceneRelativeAnchors { get; }
        internal IReadOnlyList<RelativeAnchor> SelectedRelativeAnchors { get; }

        public Bounds TargetBounds => Area.WorldBounds;
        public Transform GeneratedParent { get; }
        public Transform FixedObjectRoot => AreaSource.ParentTransform;
        public StyleSettings StyleSettings { get; }
        public float CellSize => StyleSettings.grid.cellSize;
    }
}
