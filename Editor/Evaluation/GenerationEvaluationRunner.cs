using System;
using System.Collections.Generic;
using System.Linq;
using Genix.Areas;
using Genix.Editor.TargetAreas;
using Genix.Placement;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Genix.Editor.Evaluation
{
    internal sealed class GenerationEvaluationWorkItem
    {
        public int ScenarioIndex { get; set; }
        public int RunIndex { get; set; }
        public int Seed { get; set; }
        public GenerationEvaluationScenario Scenario { get; set; }
    }

    /// <summary>Runs reproducible quality evaluations through the production generation workflow.</summary>
    [InitializeOnLoad]
    internal static class GenerationEvaluationRunner
    {
        private enum RunnerState
        {
            Idle,
            LoadScene,
            SettleScene,
            Run,
            RestoreScene
        }

        private const string InterruptedSessionKey = "Genix.Evaluations.Running";
        private const string RunAllScope = "RunAll";
        private const string SelectedScenarioScope = "SelectedScenario";
        private static readonly List<GenerationEvaluationWorkItem> WorkItems = new();
        private static readonly List<GenerationEvaluationRunRecord> Records = new();

        private static RunnerState _state;
        private static GenerationEvaluationSuite _suite;
        private static GenerationEvaluationCampaignResult _campaign;
        private static int _workIndex;
        private static int _settleFramesRemaining;
        private static string _loadedScenePath = string.Empty;
        private static string _resolvedTargetId = string.Empty;
        private static string _originalScenePath = string.Empty;
        private static SceneSetup[] _originalSceneSetup = Array.Empty<SceneSetup>();
        private static IAreaSource _areaSource;
        private static IBenchmarkAreaResolver _areaResolver;
        private static bool _scenePrepared;
        private static bool _cancelRequested;
        private static bool _profilingWasEnabled;
        private static bool _assembliesLocked;
        private static double _startedAt;
        private static string _status = "Ready";
        private static string _lastError = string.Empty;
        private static string _lastOutputDirectory = string.Empty;
        private static GenerationEvaluationReport _lastReport;
        private static int _lastExpectedRunCount;
        private static bool _lastCampaignCompleted;
        private static bool _lastCampaignCancelled;
        private static string _lastRunScope = "Unknown";

        public static event Action Changed;
        public static bool IsRunning => _state != RunnerState.Idle;
        public static int CompletedRuns => Records.Count;
        public static int TotalRuns => WorkItems.Count;
        public static string Status => _status;
        public static string LastError => _lastError;
        public static string LastOutputDirectory => _lastOutputDirectory;
        public static GenerationEvaluationReport LastReport => _lastReport;
        public static int LastExpectedRunCount => _lastExpectedRunCount;
        public static bool LastCampaignCompleted => _lastCampaignCompleted;
        public static bool LastCampaignCancelled => _lastCampaignCancelled;
        public static string LastRunScope => _lastRunScope;
        public static IReadOnlyList<GenerationEvaluationRunRecord> RunRecords => Records;
        public static double ElapsedSeconds => IsRunning ? EditorApplication.timeSinceStartup - _startedAt : 0d;
        public static double EstimatedRemainingSeconds => Records.Count == 0
            ? 0d
            : Math.Max(0d, ElapsedSeconds / Records.Count * (WorkItems.Count - Records.Count));

        public static void RequestStop()
        {
            if (!IsRunning)
                return;

            _cancelRequested = true;
            _status = "Stopping after the current synchronous run";
            Changed?.Invoke();
        }

        private static GenerationEvaluationCampaignResult CreateCampaign(
            GenerationEvaluationSuite suite,
            int selectedScenario,
            int expectedRunCount)
        {
            string suitePath = AssetDatabase.GetAssetPath(suite);
            return new GenerationEvaluationCampaignResult
            {
                suiteName = suite.name,
                suiteAssetPath = suitePath,
                createdAtUtc = DateTime.UtcNow.ToString("O"),
                unityVersion = Application.unityVersion,
                operatingSystem = SystemInfo.operatingSystem,
                suiteDependencyHash = string.IsNullOrWhiteSpace(suitePath)
                    ? string.Empty
                    : AssetDatabase.GetAssetDependencyHash(suitePath).ToString(),
                runScope = selectedScenario >= 0 ? SelectedScenarioScope : RunAllScope,
                selectedScenarioIndex = selectedScenario,
                expectedRunCount = Mathf.Max(0, expectedRunCount),
                campaignCompleted = false,
                campaignCancelled = false
            };
        }
    }
}
