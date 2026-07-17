using System.Collections.Generic;
using System.Linq;
using Genix.Areas;
using Genix.Core;
using Genix.Placement;
using UnityEngine;

namespace Genix.Editor.Validation
{
    internal static class SceneSetupValidator
    {

        private static void ValidateArea(GenerationRequest request, SceneSetupReport report)
        {
            if (!request.AreaSource.TryBuildArea(request.AreaBuildSettings, out PlacementArea area, out string error))
            {
                report.AddError($"Target Area could not be built: {error}");
                return;
            }

            bool usesAllSurfaceSearch = request.AreaBuildSettings.UsesAllMatchingSurfaceSearch;

            if (!usesAllSurfaceSearch &&
                (request.PlacementTargets & PlacementTarget.Floor) != 0 &&
                area.FloorRegions.Count == 0)
            {
                report.AddWarning("Floor is selected, but the target area has no detected floor regions.");
            }

            if ((request.PlacementTargets & PlacementTarget.Wall) != 0 && area.WallRegions.Count == 0)
                report.AddWarning("Wall is selected, but the target area has no detected wall regions.");

            if (!usesAllSurfaceSearch &&
                (request.PlacementTargets & PlacementTarget.Ceiling) != 0 &&
                area.CeilingRegions.Count == 0)
            {
                report.AddWarning("Ceiling is selected, but the target area has no detected ceiling regions.");
            }

            if (((request.PlacementTargets & PlacementTarget.InsideSpace) != 0 ||
                 usesAllSurfaceSearch &&
                 (request.PlacementTargets & (PlacementTarget.Floor | PlacementTarget.Ceiling)) != 0) &&
                area.WorldBounds.size == Vector3.zero)
            {
                report.AddWarning("The selected target area bounds are empty.");
            }
        }
    }

    internal sealed class SceneSetupReport
    {
        private readonly List<SceneSetupIssue> _issues = new();

        public IReadOnlyList<SceneSetupIssue> Issues => _issues;
        public bool HasIssues => _issues.Count > 0;
        public bool HasErrors => _issues.Any(issue => issue.Severity == SceneSetupIssueSeverity.Error);

        public void AddInfo(string message) => Add(SceneSetupIssueSeverity.Info, message);
        public void AddWarning(string message) => Add(SceneSetupIssueSeverity.Warning, message);
        public void AddError(string message) => Add(SceneSetupIssueSeverity.Error, message);

        private void Add(SceneSetupIssueSeverity severity, string message)
        {
            if (!string.IsNullOrWhiteSpace(message))
                _issues.Add(new SceneSetupIssue(severity, message));
        }
    }

    internal readonly struct SceneSetupIssue
    {
        public SceneSetupIssueSeverity Severity { get; }
        public string Message { get; }

        public SceneSetupIssue(SceneSetupIssueSeverity severity, string message)
        {
            Severity = severity;
            Message = message;
        }
    }

    internal enum SceneSetupIssueSeverity
    {
        Info,
        Warning,
        Error
    }
}
