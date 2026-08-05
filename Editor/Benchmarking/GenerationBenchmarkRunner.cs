using System;
using System.Collections.Generic;
using System.Linq;
using Genix.Areas;
using Genix.Assets;
using Genix.Editor.TargetAreas;
using UnityEditor;
using UnityEditor.Compilation;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Profiling;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace Genix.Editor.Benchmarking
{
    internal sealed class GenerationBenchmarkWorkItem
    {
        public int ScenarioIndex { get; set; }
        public GenerationBenchmarkScenario Scenario { get; set; }
        public BenchmarkCacheCondition CacheCondition { get; set; }
        public BenchmarkMeasurementKind Measurement { get; set; }
        public int ObjectCount { get; set; }
        public int Seed { get; set; }
        public int Repetition { get; set; }

        public string BlockKey => $"{ScenarioIndex}|{CacheCondition}|{Measurement}|{ObjectCount}";
        public string ResultKey => $"{ScenarioIndex}|{CacheCondition}|{ObjectCount}|{Seed}|{Repetition}";
    }

    /// <summary>Runs complete scene benchmark suites one synchronous generation at a time.</summary>
    [InitializeOnLoad]
    internal static class GenerationBenchmarkRunner
    {
        private enum RunnerState
        {
            Idle,
            LoadScene,
            SettleScene,
            Run,
            RestoreScene
        }

        private const string InterruptedSessionKey = "Genix.Benchmarks.Running";

        private static readonly Dictionary<string, string> PrimaryHashes = new();
        private static readonly List<GenerationBenchmarkWorkItem> WorkItems = new();
        private static readonly List<GenerationBenchmarkRunRecord> Records = new();

        private static RunnerState _state;
        private static GenerationBenchmarkSuite _suite;
        private static AssetCatalog _catalog;
        private static GenerationBenchmarkCampaignResult _campaign;
        private static int _workIndex;
        private static int _settleFramesRemaining;
        private static string _loadedScenarioPath = string.Empty;
        private static string _resolvedTargetId = string.Empty;
        private static string _originalScenePath = string.Empty;
        private static SceneSetup[] _originalSceneSetup = Array.Empty<SceneSetup>();
        private static string _currentBlockKey = string.Empty;
        private static IAreaSource _areaSource;
        private static IBenchmarkAreaResolver _areaResolver;
        private static GameObject _generatedParent;
        private static bool _cancelRequested;
        private static bool _profilingWasEnabled;
        private static bool _assembliesLocked;
        private static double _startedAt;
        private static string _status = "Ready";
        private static string _lastError = string.Empty;
        private static string _lastOutputDirectory = string.Empty;

        public static event Action Changed;

        public static bool IsRunning => _state != RunnerState.Idle;
        public static int CompletedRuns => Records.Count;
        public static int TotalRuns => WorkItems.Count;
        public static string Status => _status;
        public static string LastError => _lastError;
        public static string LastOutputDirectory => _lastOutputDirectory;
        public static IReadOnlyList<GenerationBenchmarkRunRecord> RunRecords => Records;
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

        private static GenerationBenchmarkCampaignResult CreateCampaign(GenerationBenchmarkSuite suite)
        {
            string suitePath = AssetDatabase.GetAssetPath(suite);
            return new GenerationBenchmarkCampaignResult
            {
                suiteName = suite.name,
                suiteAssetPath = suitePath,
                createdAtUtc = DateTime.UtcNow.ToString("O"),
                unityVersion = Application.unityVersion,
                operatingSystem = SystemInfo.operatingSystem,
                processor = SystemInfo.processorType,
                processorCount = SystemInfo.processorCount,
                systemMemoryMb = SystemInfo.systemMemorySize,
                graphicsDevice = SystemInfo.graphicsDeviceName,
                projectRevisionHash = string.IsNullOrWhiteSpace(suitePath)
                    ? string.Empty
                    : AssetDatabase.GetAssetDependencyHash(suitePath).ToString()
            };
        }
    }
}
