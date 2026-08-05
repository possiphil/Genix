using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Genix.Editor.Benchmarking
{
    /// <summary>Configures, runs, and inspects reproducible Genix performance benchmark campaigns.</summary>
    public sealed class GenerationBenchmarkWindow : EditorWindow
    {
        private const string SelectedSuiteKey = "Genix.Benchmarks.SelectedSuite";
        private const float ScenarioListWidth = 230f;

        private GenerationBenchmarkSuite _suite;
        private SerializedObject _serializedSuite;
        private int _selectedScenario;
        private Vector2 _scenarioScroll;
        private Vector2 _detailsScroll;
        private Vector2 _resultsScroll;
        private bool _showCampaignSettings;
        private string _validationMessage = string.Empty;
        private MessageType _validationMessageType = MessageType.None;

        [MenuItem("Tools/Genix/Performance Benchmarks", false, 31)]
        public static void Open()
        {
            GenerationBenchmarkWindow window = GetWindow<GenerationBenchmarkWindow>("Genix Benchmarks");
            window.minSize = new Vector2(760f, 520f);
            window.Show();
        }

        private void OnEnable()
        {
            GenerationBenchmarkRunner.Changed += Repaint;
            string suiteGuid = EditorPrefs.GetString(SelectedSuiteKey, string.Empty);
            string path = AssetDatabase.GUIDToAssetPath(suiteGuid);
            SetSuite(AssetDatabase.LoadAssetAtPath<GenerationBenchmarkSuite>(path));
        }

        private void OnDisable()
        {
            GenerationBenchmarkRunner.Changed -= Repaint;
        }

        private void DrawToolbar()
        {
            using (new EditorGUILayout.HorizontalScope(EditorStyles.toolbar))
            {
                EditorGUI.BeginChangeCheck();
                GenerationBenchmarkSuite selected = (GenerationBenchmarkSuite)EditorGUILayout.ObjectField(
                    _suite,
                    typeof(GenerationBenchmarkSuite),
                    false,
                    GUILayout.MinWidth(220f));

                if (EditorGUI.EndChangeCheck())
                    SetSuite(selected);

                if (GUILayout.Button("Create Suite", EditorStyles.toolbarButton, GUILayout.Width(88f)))
                    CreateSuite();

                using (new EditorGUI.DisabledScope(!_suite || GenerationBenchmarkRunner.IsRunning))
                {
                    if (GUILayout.Button("Add Evaluation Scenes", EditorStyles.toolbarButton, GUILayout.Width(145f)))
                        AddEvaluationScenes();
                }

                GUILayout.FlexibleSpace();

                using (new EditorGUI.DisabledScope(string.IsNullOrWhiteSpace(GenerationBenchmarkRunner.LastOutputDirectory)))
                {
                    if (GUILayout.Button("Results", EditorStyles.toolbarButton, GUILayout.Width(62f)))
                        EditorUtility.RevealInFinder(GenerationBenchmarkRunner.LastOutputDirectory);
                }
            }
        }

        private void DrawRunPanel()
        {
            using (new EditorGUILayout.VerticalScope(EditorStyles.helpBox))
            {
                using (new EditorGUILayout.HorizontalScope())
                {
                    using (new EditorGUI.DisabledScope(GenerationBenchmarkRunner.IsRunning))
                    {
                        if (GUILayout.Button("Run Full Suite", GUILayout.Height(30f), GUILayout.MinWidth(150f)))
                            StartBenchmark(selectedOnly: false);

                        if (GUILayout.Button("Run Selected", GUILayout.Height(30f), GUILayout.Width(110f)))
                            StartBenchmark(selectedOnly: true);

                        if (GUILayout.Button("Validate", GUILayout.Height(30f), GUILayout.Width(82f)))
                            ValidateSuite();
                    }

                    using (new EditorGUI.DisabledScope(!GenerationBenchmarkRunner.IsRunning))
                    {
                        if (GUILayout.Button("Stop", GUILayout.Height(30f), GUILayout.Width(70f)))
                            GenerationBenchmarkRunner.RequestStop();
                    }

                    GUILayout.FlexibleSpace();
                    DrawGlobalSettings();
                }

                float progress = GenerationBenchmarkRunner.TotalRuns > 0
                    ? GenerationBenchmarkRunner.CompletedRuns / (float)GenerationBenchmarkRunner.TotalRuns
                    : 0f;
                string progressLabel = GenerationBenchmarkRunner.IsRunning
                    ? $"{GenerationBenchmarkRunner.Status} | elapsed {FormatDuration(GenerationBenchmarkRunner.ElapsedSeconds)} | ETA {FormatDuration(GenerationBenchmarkRunner.EstimatedRemainingSeconds)}"
                    : GenerationBenchmarkRunner.Status;
                EditorGUI.ProgressBar(EditorGUILayout.GetControlRect(false, 19f), progress, progressLabel);

                if (!string.IsNullOrWhiteSpace(_validationMessage))
                    EditorGUILayout.HelpBox(_validationMessage, _validationMessageType);
                if (!string.IsNullOrWhiteSpace(GenerationBenchmarkRunner.LastError))
                    EditorGUILayout.HelpBox(GenerationBenchmarkRunner.LastError, MessageType.Error);

                _showCampaignSettings = EditorGUILayout.Foldout(
                    _showCampaignSettings,
                    "Campaign Settings",
                    true);

                if (_showCampaignSettings)
                    DrawCampaignSettings();
            }
        }

        private void DrawGlobalSettings()
        {
            SerializedProperty cache = _serializedSuite.FindProperty("cacheConditions");
            SerializedProperty measurements = _serializedSuite.FindProperty("measurements");
            EditorGUILayout.PropertyField(cache, GUIContent.none, GUILayout.Width(115f));
            EditorGUILayout.PropertyField(measurements, GUIContent.none, GUILayout.Width(150f));
        }

        private void DrawCampaignSettings()
        {
            using (new EditorGUI.DisabledScope(GenerationBenchmarkRunner.IsRunning))
            {
                EditorGUILayout.PropertyField(
                    _serializedSuite.FindProperty("coldSeedCount"),
                    new GUIContent("Cold Seeds", "Measured seeds per object count with all Genix data caches cleared before every sample."));
                EditorGUILayout.PropertyField(
                    _serializedSuite.FindProperty("warmSeedCount"),
                    new GUIContent("Warm Seeds", "Measured seeds per object count after an unmeasured cache warm-up."));
                EditorGUILayout.PropertyField(
                    _serializedSuite.FindProperty("warmupRuns"),
                    new GUIContent("Code Warm-ups", "Unmeasured executions per block. Cold caches are cleared again after these runs."));
                EditorGUILayout.PropertyField(
                    _serializedSuite.FindProperty("repetitions"),
                    new GUIContent("Repetitions", "Repeated measurements per seed. Keep at one when many independent seeds are used."));
                EditorGUILayout.PropertyField(
                    _serializedSuite.FindProperty("settleFrames"),
                    new GUIContent("Scene Settle Frames", "Editor frames excluded from timing after opening each scene."));
                EditorGUILayout.PropertyField(
                    _serializedSuite.FindProperty("seeds"),
                    new GUIContent("Deterministic Seeds"),
                    true);
            }
        }

        private void DrawResults()
        {
            IReadOnlyList<GenerationBenchmarkRunRecord> records = GenerationBenchmarkRunner.RunRecords;

            if (records.Count == 0)
                return;

            EditorGUILayout.Space(5f);
            EditorGUILayout.LabelField("Latest Campaign", EditorStyles.boldLabel);
            int mismatches = records.Count(record =>
                record.measurement == BenchmarkMeasurementKind.Diagnostic.ToString() &&
                record.hasPrimaryReference &&
                !record.resultMatchesPrimary);
            int failures = records.Count(record => !record.succeeded);
            EditorGUILayout.LabelField(
                $"Runs {records.Count:N0} | Failures {failures:N0} | Primary/Diagnostic result mismatches {mismatches:N0}",
                EditorStyles.miniLabel);

            _resultsScroll = EditorGUILayout.BeginScrollView(_resultsScroll, EditorStyles.helpBox, GUILayout.Height(105f));

            foreach (GenerationBenchmarkRunRecord run in records
                         .Skip(Math.Max(0, records.Count - 20))
                         .Reverse())
            {
                EditorGUILayout.LabelField(
                    $"{run.scenario} | {run.cacheCondition} | {run.measurement} | {run.objectCount:N0} | seed {run.seed} | {run.elapsedMilliseconds:0.###} ms | {run.placedCount:N0} placed");
            }

            EditorGUILayout.EndScrollView();
        }

        private void StartBenchmark(bool selectedOnly)
        {
            _serializedSuite.ApplyModifiedProperties();
            _validationMessage = string.Empty;
            GenerationBenchmarkRunner.Start(_suite, selectedOnly ? _selectedScenario : -1);
        }

        private void ValidateSuite()
        {
            _serializedSuite.ApplyModifiedProperties();
            List<string> errors = GenerationBenchmarkRunner.Validate(_suite);
            _validationMessage = errors.Count == 0
                ? "Suite configuration is valid. Scene-local target IDs are resolved again when each scene is opened."
                : string.Join("\n", errors);
            _validationMessageType = errors.Count == 0 ? MessageType.Info : MessageType.Error;
        }

        private void CreateSuite()
        {
            const string root = "Assets/Genix";
            const string folder = "Assets/Genix/Benchmarks";
            EnsureFolder("Assets", "Genix");
            EnsureFolder(root, "Benchmarks");
            string path = AssetDatabase.GenerateUniqueAssetPath($"{folder}/ThesisPerformanceSuite.asset");
            GenerationBenchmarkSuite suite = CreateInstance<GenerationBenchmarkSuite>();
            AssetDatabase.CreateAsset(suite, path);
            AssetDatabase.SaveAssets();
            SetSuite(suite);
            Selection.activeObject = suite;
        }

        private void AddEvaluationScenes()
        {
            _serializedSuite.ApplyModifiedProperties();
            HashSet<SceneAsset> existing = _suite.Scenarios
                .Where(scenario => scenario?.Scene)
                .Select(scenario => scenario.Scene)
                .Aggregate(new HashSet<SceneAsset>(), (set, scene) =>
                {
                    set.Add(scene);
                    return set;
                });
            string[] guids = AssetDatabase.FindAssets("t:SceneAsset");
            List<SceneAsset> scenes = guids
                .Select(AssetDatabase.GUIDToAssetPath)
                .Where(path => path.IndexOf("/Evaluation/Scenes/Performance/", StringComparison.Ordinal) >= 0 ||
                               path.IndexOf("/Evaluation/Scenes/RealWorld/", StringComparison.Ordinal) >= 0)
                .Select(AssetDatabase.LoadAssetAtPath<SceneAsset>)
                .Where(scene => scene && !existing.Contains(scene))
                .OrderBy(scene => AssetDatabase.GetAssetPath(scene), StringComparer.OrdinalIgnoreCase)
                .ToList();

            Undo.RecordObject(_suite, "Added Evaluation Benchmark Scenes");

            foreach (SceneAsset scene in scenes)
                _suite.AddScenario(ObjectNames.NicifyVariableName(scene.name), scene);

            EditorUtility.SetDirty(_suite);
            EnsureSerializedSuite(force: true);
            _validationMessage = scenes.Count == 0
                ? "All Performance and RealWorld evaluation scenes are already present."
                : $"Added {scenes.Count} evaluation scenes. Assign a pool, style, and target for each scenario.";
            _validationMessageType = MessageType.Info;
        }

        private void SetSuite(GenerationBenchmarkSuite suite)
        {
            _suite = suite;
            _serializedSuite = suite ? new SerializedObject(suite) : null;
            _selectedScenario = 0;

            if (suite)
            {
                string path = AssetDatabase.GetAssetPath(suite);
                EditorPrefs.SetString(SelectedSuiteKey, AssetDatabase.AssetPathToGUID(path));
            }
            else
            {
                EditorPrefs.DeleteKey(SelectedSuiteKey);
            }
        }

        private void EnsureSerializedSuite(bool force = false)
        {
            if (force || _serializedSuite == null || _serializedSuite.targetObject != _suite)
                _serializedSuite = new SerializedObject(_suite);
            else
                _serializedSuite.Update();
        }

        private static void EnsureFolder(string parent, string child)
        {
            string path = $"{parent}/{child}";
            if (!AssetDatabase.IsValidFolder(path))
                AssetDatabase.CreateFolder(parent, child);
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
