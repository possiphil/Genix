using System;

namespace Genix.Core
{
    public static class GenerationPreflight
    {

        private static bool IsValidRelativePlacementRequest(GenerationRequest request, out string error)
        {
            if (request.RelativePlacement.Source == RelativePlacementSource.SelectedObjects &&
                request.RelativePlacement.SelectedTransforms.Count == 0)
            {
                error = "Relative Placement could not start because Selected Objects is active, but no scene objects are selected.";
                return false;
            }

            if (request.RelativePlacement.Radius <= 0f)
            {
                error = $"Relative Placement could not start because the radius must be greater than zero. Current radius: {request.RelativePlacement.Radius}.";
                return false;
            }

            error = null;
            return true;
        }
    }
}
