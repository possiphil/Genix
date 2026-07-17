using System.Collections.Generic;
using System.Linq;
using Genix.Placement;
using UnityEngine;

namespace Genix.Editor.Validation
{
    internal static class SceneSetupValidator
    {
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
