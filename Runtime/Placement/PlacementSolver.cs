using System;
using System.Collections.Generic;
using System.Linq;
using Genix.Assets;
using Genix.Core;
using Genix.Diagnostics;

namespace Genix.Placement
{
    public static class PlacementSolver
    {
        public static void ClearCandidateCache()
        {
            CandidateSeedCache.Clear();
        }

        public static CandidatePool CreateCandidatePool(
            GenerationContext context,
            IDiagnosticsSink diagnostics = null,
            PlacementTarget? targets = null)
        {
            diagnostics ??= NullDiagnosticsSink.Instance;
            return new CandidatePool(CandidateSeedFactory.Create(context, diagnostics, targets));
        }

        public static Dictionary<PlacementType, CandidatePool> CreateCandidatePoolsByPlacementType(
            GenerationContext context,
            IDiagnosticsSink diagnostics = null,
            PlacementTarget? targets = null)
        {
            diagnostics ??= NullDiagnosticsSink.Instance;
            return CandidateSeedFactory.Create(context, diagnostics, targets)
                .GroupBy(seed => seed.PlacementType)
                .ToDictionary(group => group.Key, group => new CandidatePool(group.ToList()));
        }
    }
}
