using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Genix.Editor.Utilities;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Genix.Editor.Evaluation
{
    /// <summary>Runs thesis quality campaigns and supports systematic visual review of every saved result.</summary>
    public sealed class GenerationEvaluationWindow : EditorWindow
    {
        private const string SelectedSuiteKey = "Genix.Evaluations.SelectedSuite";
        private const string SelectedReportKey = "Genix.Evaluations.SelectedReport";
        private const float ScenarioListWidth = 250f;

        private GenerationEvaluationSuite _suite;
        private SerializedObject _serializedSuite;
        private GenerationEvaluationReport _report;
        private int _selectedScenario;
        private int _selectedRun;
        private Vector2 _scenarioScroll;
        private Vector2 _detailsScroll;
        private Vector2 _runScroll;
        private Vector2 _reportDetailsScroll;
        private bool _showSuiteSettings;
        private bool _showPlacedAssets = true;
        private bool _showScenarioCoverage = true;
        private EvaluationScenarioKind? _kindFilter;
        private string _validationMessage = string.Empty;

        [MenuItem("Tools/Genix/Evaluation", false, 32)]
        public static void Open()
        {
            GenerationEvaluationWindow window = GenixWindowDocking.Open<GenerationEvaluationWindow>("Genix Evaluation");
            window.minSize = new Vector2(820f, 560f);
        }

        private void OnEnable()
        {
            GenerationEvaluationRunner.Changed += HandleRunnerChanged;
            SetSuite(LoadRemembered<GenerationEvaluationSuite>(SelectedSuiteKey));
            SetReport(LoadRemembered<GenerationEvaluationReport>(SelectedReportKey));
        }

        private void OnDisable() => GenerationEvaluationRunner.Changed -= HandleRunnerChanged;

        private void DrawRunPanel()
        {
            int ready = _suite.Scenarios.Count(item => item is { Enabled: true, Ready: true });
            int pending = _suite.Scenarios.Count(item => item is { Ready: false });
            int totalRuns = ready * _suite.RunsPerScenario;
            int savedLayouts = _suite.Scenarios.Count(item =>
                                   item is { Enabled: true, Ready: true, SaveLayouts: true }) *
                               _suite.RunsPerScenario;

            using (new EditorGUILayout.VerticalScope(EditorStyles.helpBox))
            {
                using (new EditorGUILayout.HorizontalScope())
                {
                    using (new EditorGUI.DisabledScope(GenerationEvaluationRunner.IsRunning))
                    {
                        if (GUILayout.Button(
                                new GUIContent(
                                    "Run All",
                                    $"Runs all {ready} enabled and ready scenarios with {_suite.RunsPerScenario} deterministic seeds each ({totalRuns} runs total)."),
                                GUILayout.Height(30f),
                                GUILayout.Width(108f)))
                            StartEvaluation(false);
                        if (GUILayout.Button("Run Selected", GUILayout.Height(30f), GUILayout.Width(108f)))
                            StartEvaluation(true);
                        if (GUILayout.Button("Validate", GUILayout.Height(30f), GUILayout.Width(78f)))
                            ValidateSuite();
                    }

                    using (new EditorGUI.DisabledScope(!GenerationEvaluationRunner.IsRunning))
                    {
                        if (GUILayout.Button("Stop", GUILayout.Height(30f), GUILayout.Width(64f)))
                            GenerationEvaluationRunner.RequestStop();
                    }

                    GUILayout.FlexibleSpace();
                    GUILayout.Label(
                        $"Ready {ready}  |  Runs {totalRuns}  |  Layouts {savedLayouts}  |  Pending {pending}",
                        EditorStyles.miniLabel);
                }

                float progress = GenerationEvaluationRunner.TotalRuns > 0
                    ? GenerationEvaluationRunner.CompletedRuns / (float)GenerationEvaluationRunner.TotalRuns
                    : 0f;
                string progressLabel = GenerationEvaluationRunner.IsRunning
                    ? $"{GenerationEvaluationRunner.Status} | elapsed {FormatDuration(GenerationEvaluationRunner.ElapsedSeconds)} | ETA {FormatDuration(GenerationEvaluationRunner.EstimatedRemainingSeconds)}"
                    : GenerationEvaluationRunner.Status;
                EditorGUI.ProgressBar(EditorGUILayout.GetControlRect(false, 19f), progress, progressLabel);

                if (!string.IsNullOrWhiteSpace(_validationMessage))
                    EditorGUILayout.HelpBox(_validationMessage, MessageType.Error);
                if (!string.IsNullOrWhiteSpace(GenerationEvaluationRunner.LastError))
                    EditorGUILayout.HelpBox(GenerationEvaluationRunner.LastError, MessageType.Error);

                _showSuiteSettings = EditorGUILayout.Foldout(_showSuiteSettings, "Campaign Settings", true);
                if (_showSuiteSettings)
                {
                    using (new EditorGUI.DisabledScope(GenerationEvaluationRunner.IsRunning))
                    {
                        EditorGUILayout.PropertyField(
                            _serializedSuite.FindProperty("runsPerScenario"),
                            new GUIContent("Runs Per Scenario", "Independent fixed-seed observations per target scenario. The thesis suite uses 20."));
                        EditorGUILayout.PropertyField(
                            _serializedSuite.FindProperty("settleFrames"),
                            new GUIContent("Scene Settle Frames", "Editor frames allowed after opening a scene before generation begins."));
                        EditorGUILayout.PropertyField(
                            _serializedSuite.FindProperty("seeds"),
                            new GUIContent("Deterministic Seeds", "Shared seed sample used identically across all scenarios."),
                            true);
                    }
                }
            }
        }

        private void DrawScenarioList()
        {
            SerializedProperty scenarios = _serializedSuite.FindProperty("scenarios");
            using (new EditorGUILayout.VerticalScope(GUILayout.Width(ScenarioListWidth)))
            {
                EditorGUILayout.LabelField("Scenarios", EditorStyles.boldLabel);
                _scenarioScroll = EditorGUILayout.BeginScrollView(_scenarioScroll, EditorStyles.helpBox);

                for (int i = 0; i < scenarios.arraySize; i++)
                {
                    SerializedProperty scenario = scenarios.GetArrayElementAtIndex(i);
                    string name = scenario.FindPropertyRelative("displayName").stringValue;
                    bool enabled = scenario.FindPropertyRelative("enabled").boolValue;
                    bool ready = scenario.FindPropertyRelative("ready").boolValue;
                    string marker = !ready ? "[!]" : enabled ? "[x]" : "[ ]";
                    GUIStyle style = i == _selectedScenario ? EditorStyles.miniButtonMid : EditorStyles.miniButton;
                    if (GUILayout.Button($"{marker} {name}", style, GUILayout.Height(24f)))
                        _selectedScenario = i;
                }

                EditorGUILayout.EndScrollView();
            }
        }

        private void DrawScenarioDetails()
        {
            SerializedProperty scenarios = _serializedSuite.FindProperty("scenarios");
            using (new EditorGUILayout.VerticalScope(GUILayout.ExpandWidth(true)))
            {
                EditorGUILayout.LabelField("Configuration", EditorStyles.boldLabel);
                _detailsScroll = EditorGUILayout.BeginScrollView(_detailsScroll, EditorStyles.helpBox);

                if (scenarios.arraySize > 0)
                {
                    _selectedScenario = Mathf.Clamp(_selectedScenario, 0, scenarios.arraySize - 1);
                    SerializedProperty scenario = scenarios.GetArrayElementAtIndex(_selectedScenario);
                    using (new EditorGUI.DisabledScope(GenerationEvaluationRunner.IsRunning))
                    {
                        EditorGUILayout.PropertyField(scenario.FindPropertyRelative("enabled"));
                        EditorGUILayout.PropertyField(scenario.FindPropertyRelative("ready"), new GUIContent("Ready", "Only fully authored scenes should contribute final evaluation observations."));
                        EditorGUILayout.PropertyField(scenario.FindPropertyRelative("displayName"), new GUIContent("Name"));
                        EditorGUILayout.PropertyField(scenario.FindPropertyRelative("kind"));
                        EditorGUILayout.PropertyField(scenario.FindPropertyRelative("scene"));
                        EditorGUILayout.PropertyField(scenario.FindPropertyRelative("areaProviderId"), new GUIContent("Area Provider"));
                        EditorGUILayout.PropertyField(scenario.FindPropertyRelative("targetId"), new GUIContent("Target ID"));
                        EditorGUILayout.PropertyField(scenario.FindPropertyRelative("generationPreset"));
                        EditorGUILayout.PropertyField(scenario.FindPropertyRelative("checks"));
                        EditorGUILayout.PropertyField(scenario.FindPropertyRelative("minimumCompletionRatio"));
                        EditorGUILayout.PropertyField(
                            scenario.FindPropertyRelative("maximumCompletionRatio"),
                            new GUIContent("Maximum Completion Ratio", "Use a value below 100% only when the scenario intentionally verifies graceful best-effort behavior under insufficient capacity."));
                        EditorGUILayout.PropertyField(scenario.FindPropertyRelative("saveLayouts"), new GUIContent("Save Every Layout", "Persists each seed result for later visual review. Disabled for performance smoke scenes."));
                    }
                }

                EditorGUILayout.EndScrollView();
            }
        }

        private void DrawScenarioCoverage(IReadOnlyList<GenerationEvaluationRunRecord> runs, string scenario)
        {
            GenerationEvaluationRunRecord[] scenarioRuns = runs
                .Where(run => string.Equals(run.scenario, scenario, StringComparison.Ordinal))
                .ToArray();
            _showScenarioCoverage = EditorGUILayout.Foldout(
                _showScenarioCoverage,
                $"Scenario Coverage ({scenarioRuns.Length:N0} runs)",
                true);
            if (!_showScenarioCoverage)
                return;

            DrawCoverageGroup(
                "Assets",
                GenerationEvaluationCoverage.BuildAssetCoverage(scenarioRuns),
                "Occurrence across this scenario's seeds. Eligible assets with zero occurrences remain visible; this is evidence, not an automatic failure.");
            DrawCoverageGroup(
                "Supports",
                GenerationEvaluationCoverage.BuildSupportCoverage(scenarioRuns),
                "Semantic support kinds used across this scenario's seeds. Counts are tag occurrences and do not change the automatic verdict.");
        }

        private static void DrawCoverageGroup(
            string label,
            IReadOnlyList<GenerationEvaluationCoverageRecord> coverage,
            string tooltip)
        {
            EditorGUILayout.LabelField(new GUIContent(label, tooltip), EditorStyles.miniBoldLabel);
            if (coverage.Count == 0)
            {
                EditorGUILayout.LabelField("No coverage data recorded.", EditorStyles.miniLabel);
                return;
            }

            foreach (GenerationEvaluationCoverageRecord item in coverage)
            {
                using (new EditorGUILayout.HorizontalScope())
                {
                    EditorGUILayout.LabelField(
                        new GUIContent(item.name, $"{item.totalCount:N0} occurrences across {item.runsPresent:N0} of {item.totalRuns:N0} runs."),
                        EditorStyles.miniLabel);
                    EditorGUILayout.LabelField(
                        $"{item.runsPresent:N0}/{item.totalRuns:N0} | {item.totalCount:N0}",
                        EditorStyles.miniLabel,
                        GUILayout.Width(92f));
                }
            }
        }

        private void DrawAssetCounts(IReadOnlyCollection<GenerationEvaluationCountRecord> counts)
        {
            int total = counts?.Sum(count => count.count) ?? 0;
            int types = counts?.Count ?? 0;
            _showPlacedAssets = EditorGUILayout.Foldout(
                _showPlacedAssets,
                $"Placed Assets ({total:N0} objects, {types:N0} types)",
                true);
            if (!_showPlacedAssets)
                return;

            if (counts == null || counts.Count == 0)
            {
                EditorGUILayout.LabelField("No placed assets were recorded.", EditorStyles.miniLabel);
                return;
            }

            GenerationEvaluationCountRecord[] ordered = counts
                .OrderBy(count => count.name, StringComparer.OrdinalIgnoreCase)
                .ToArray();
            const int columns = 2;
            for (int index = 0; index < ordered.Length; index += columns)
            {
                using (new EditorGUILayout.HorizontalScope())
                {
                    for (int column = 0; column < columns; column++)
                    {
                        int itemIndex = index + column;
                        if (itemIndex >= ordered.Length)
                        {
                            GUILayout.FlexibleSpace();
                            continue;
                        }

                        GenerationEvaluationCountRecord count = ordered[itemIndex];
                        using (new EditorGUILayout.HorizontalScope(GUILayout.MinWidth(150f)))
                        {
                            EditorGUILayout.LabelField(
                                new GUIContent(count.name, $"{count.name}: {count.count:N0} placed"),
                                EditorStyles.miniLabel);
                            EditorGUILayout.LabelField(
                                count.count.ToString("N0"),
                                EditorStyles.miniLabel,
                                GUILayout.Width(34f));
                        }
                    }
                }
            }
        }

        private void StartEvaluation(bool selectedOnly)
        {
            _serializedSuite.ApplyModifiedProperties();
            _validationMessage = string.Empty;
            GenerationEvaluationRunner.Start(_suite, selectedOnly ? _selectedScenario : -1);
        }

        private void ValidateSuite()
        {
            _serializedSuite.ApplyModifiedProperties();
            _validationMessage = string.Join("\n", GenerationEvaluationRunner.Validate(_suite));
        }

        private void RefreshThesisSuite()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                return;

            try
            {
                SetSuite(ThesisEvaluationSuiteFactory.CreateOrRefresh(out _));
                _validationMessage = string.Empty;
            }
            catch (Exception exception)
            {
                _validationMessage = exception.Message;
            }
        }

        private void HandleRunnerChanged()
        {
            if (!GenerationEvaluationRunner.IsRunning && GenerationEvaluationRunner.LastReport)
                SetReport(GenerationEvaluationRunner.LastReport);
            Repaint();
        }

        private void SetSuite(GenerationEvaluationSuite suite)
        {
            _suite = suite;
            _serializedSuite = suite ? new SerializedObject(suite) : null;
            _selectedScenario = 0;
            Remember(SelectedSuiteKey, suite);
        }

        private void SetReport(GenerationEvaluationReport report)
        {
            _report = report;
            _selectedRun = 0;
            Remember(SelectedReportKey, report);
        }

        private void EnsureSerializedSuite()
        {
            if (_serializedSuite == null || _serializedSuite.targetObject != _suite)
                _serializedSuite = new SerializedObject(_suite);
            else
                _serializedSuite.Update();
        }

        private static void Remember(string key, UnityEngine.Object asset)
        {
            string path = asset ? AssetDatabase.GetAssetPath(asset) : string.Empty;
            if (string.IsNullOrWhiteSpace(path))
                EditorPrefs.DeleteKey(key);
            else
                EditorPrefs.SetString(key, AssetDatabase.AssetPathToGUID(path));
        }

        private static T LoadRemembered<T>(string key) where T : UnityEngine.Object
        {
            string path = AssetDatabase.GUIDToAssetPath(EditorPrefs.GetString(key, string.Empty));
            return AssetDatabase.LoadAssetAtPath<T>(path);
        }

        private static string FormatDuration(double seconds)
        {
            if (seconds <= 0d)
                return "--";
            TimeSpan duration = TimeSpan.FromSeconds(seconds);
            return duration.TotalHours >= 1d
                ? $"{(int)duration.TotalHours}:{duration.Minutes:00}:{duration.Seconds:00}"
                : $"{duration.Minutes:00}:{duration.Seconds:00}";
        }
    }
}
