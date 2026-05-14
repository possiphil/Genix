using System;
using System.Collections.Generic;
using UnityEngine;

namespace Genix.Core
{
    public enum GenerationMode
    {
        [InspectorName("Target Placement")] TargetPlacement
    }

    [Flags]
    public enum PlacementTarget
    {
        [InspectorName("None")] None = 0,
        [InspectorName("Floor")] Floor = 1 << 0,
        [InspectorName("Wall")] Wall = 1 << 1,
        [InspectorName("Ceiling")] Ceiling = 1 << 2,
        [InspectorName("Inside Space")] InsideSpace = 1 << 3,
        [InspectorName("Any")] All = Floor | Wall | Ceiling | InsideSpace
    }
}
