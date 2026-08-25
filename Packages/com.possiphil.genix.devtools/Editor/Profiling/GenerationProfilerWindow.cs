using System.Collections.Generic;
using System.Linq;
using Genix.Areas;
using Genix.Extensions;
using Genix.Placement;
using Genix.Profiling;
using UnityEditor;
using UnityEngine;

namespace Genix.Editor.Profiling
{
    /// <summary>Provides the generation profiler editor window.</summary>
    public sealed partial class GenerationProfilerWindow : EditorWindow
    {
        private const float SavedListHeight = 180f;

        private GenerationProfileReport _selectedReport;
        private Vector2 _currentScroll;
        private Vector2 _savedListScroll;
        private Vector2 _savedDetailsScroll;

        /// <summary>Opens or focuses the corresponding Genix editor window.</summary>
        [MenuItem("Tools/Genix Developer/Profiler", false, 10)]
        public static void Open()
        {
            GenerationProfilerWindow window = GetWindow<GenerationProfilerWindow>("Genix Profiler");
            window.Show();
            window.Focus();
        }

        private void OnEnable()
        {
            GenerationProfilerService.Changed += Repaint;
            GenerationProfileCatalogService.Refresh();
        }

        private void OnDisable()
        {
            GenerationProfilerService.Changed -= Repaint;
        }

        private void OnGUI()
        {
            DrawToolbar();

            EditorGUILayout.Space(6f);
            DrawCurrentProfile();

            EditorGUILayout.Space(8f);
            DrawSavedProfiles();
        }

        private void DrawToolbar()
        {
            using (new EditorGUILayout.HorizontalScope(EditorStyles.toolbar))
            {
                EditorGUI.BeginChangeCheck();
                bool captureRuns = GUILayout.Toggle(
                    GenerationProfilerService.ProfilingEnabled,
                    new GUIContent(
                        "Capture Runs",
                        "Instrument subsequent Generate, Re-Generate, and Preview Run operations until disabled. This adds measurement overhead."),
                    EditorStyles.toolbarButton,
                    GUILayout.Width(92f));
                if (EditorGUI.EndChangeCheck())
                    GenerationProfilerService.SetProfilingEnabled(captureRuns);

                GUILayout.Space(6f);

                using (new EditorGUI.DisabledScope(GenerationProfilerService.LastProfile == null))
                {
                    if (GUILayout.Button("Save Profile", EditorStyles.toolbarButton, GUILayout.Width(90f)))
                    {
                        _selectedReport = GenerationProfileReportSaver.Save(GenerationProfilerService.LastProfile);
                        GenerationProfileCatalogService.Refresh();
                    }

                    if (GUILayout.Button("Copy CSV", EditorStyles.toolbarButton, GUILayout.Width(80f)))
                        CopyCsv(GenerationProfilerService.LastProfile);

                    if (GUILayout.Button("Clear Current", EditorStyles.toolbarButton, GUILayout.Width(90f)))
                        GenerationProfilerService.ClearLastProfile();
                }

                GUILayout.FlexibleSpace();

                if (GUILayout.Button("Refresh", EditorStyles.toolbarButton, GUILayout.Width(70f)))
                    GenerationProfileCatalogService.Refresh();

                if (GUILayout.Button("Clear Saved", EditorStyles.toolbarButton, GUILayout.Width(90f)))
                    ClearSavedProfiles();
            }
        }

        private void DrawCurrentProfile()
        {
            EditorGUILayout.LabelField("Current Profile", EditorStyles.boldLabel);

            using (new EditorGUILayout.VerticalScope(EditorStyles.helpBox))
            {
                GenerationProfile profile = GenerationProfilerService.LastProfile;

                if (profile == null)
                    return;

                _currentScroll = EditorGUILayout.BeginScrollView(_currentScroll, GUILayout.MaxHeight(280f));
                DrawRunSummary(profile);
                DrawPhaseSummary(profile);
                DrawTargetProfiles(profile);
                EditorGUILayout.EndScrollView();
            }
        }

        private void DrawSavedProfiles()
        {
            GenerationProfileCatalog catalog = GenerationProfileCatalogService.GetOrCreate();
            List<GenerationProfileReport> reports = catalog.Reports
                .Where(report => report)
                .OrderByDescending(report => report.CreatedAt)
                .ToList();

            DrawSavedHeader(reports);

            using (new EditorGUILayout.VerticalScope(EditorStyles.helpBox, GUILayout.Height(SavedListHeight)))
            {
                _savedListScroll = EditorGUILayout.BeginScrollView(_savedListScroll);

                if (reports.Count == 0)
                {
                    GUILayout.Space(EditorGUIUtility.singleLineHeight);
                }
                else
                {
                    foreach (GenerationProfileReport report in reports)
                        DrawSavedProfileListItem(report);
                }

                EditorGUILayout.EndScrollView();
            }

            EditorGUILayout.Space(6f);
            DrawSelectedSavedProfile();
        }

        private void DrawSavedHeader(IReadOnlyList<GenerationProfileReport> reports)
        {
            using (new EditorGUILayout.HorizontalScope())
            {
                EditorGUILayout.LabelField($"Saved Profiles ({reports.Count})", EditorStyles.boldLabel);
                GUILayout.FlexibleSpace();

                using (new EditorGUI.DisabledScope(!_selectedReport))
                {
                    if (GUILayout.Button("Copy CSV", GUILayout.Width(80f)))
                        CopyCsv(_selectedReport);

                    if (GUILayout.Button("Delete", GUILayout.Width(60f)))
                        DeleteSelectedReport();
                }
            }
        }

        private void DrawSavedProfileListItem(GenerationProfileReport report)
        {
            bool selected = report == _selectedReport;
            GUIStyle style = selected ? EditorStyles.helpBox : GUIStyle.none;

            using (new EditorGUILayout.VerticalScope(style))
            {
                if (GUILayout.Button(GetReportListTitle(report), EditorStyles.boldLabel))
                    SelectReport(report);

                EditorGUILayout.LabelField(GetReportListInfo(report), EditorStyles.miniLabel);
            }
        }

        private void DrawSelectedSavedProfile()
        {
            if (!_selectedReport)
                return;

            using (new EditorGUILayout.VerticalScope(EditorStyles.helpBox))
            {
                _savedDetailsScroll = EditorGUILayout.BeginScrollView(_savedDetailsScroll, GUILayout.MaxHeight(360f));
                DrawRunSummary(_selectedReport);
                DrawPhaseSummary(_selectedReport);
                DrawTargetProfiles(_selectedReport);
                EditorGUILayout.EndScrollView();
            }
        }

        private void SelectReport(GenerationProfileReport report)
        {
            _selectedReport = report;
            Selection.activeObject = report;
        }

        private void DeleteSelectedReport()
        {
            if (!_selectedReport)
                return;

            bool confirmed = EditorUtility.DisplayDialog(
                "Delete Profile",
                "Delete the selected profile report?\n\nThis cannot be undone.",
                "Delete",
                "Cancel");

            if (!confirmed)
                return;

            GenerationProfileReport report = _selectedReport;
            _selectedReport = null;
            GenerationProfileCatalogService.DeleteReport(report);
            Repaint();
        }

        private void ClearSavedProfiles()
        {
            bool confirmed = EditorUtility.DisplayDialog(
                "Clear Saved Profiles",
                "Delete all saved profile reports?\n\nThis cannot be undone.",
                "Clear",
                "Cancel");

            if (!confirmed)
                return;

            _selectedReport = null;
            GenerationProfileCatalogService.Clear();
            Repaint();
        }

        private static string GetReportListTitle(GenerationProfileReport report)
        {
            string createdAt = string.IsNullOrWhiteSpace(report.CreatedAt) ? "Unknown Time" : report.CreatedAt;
            string target = string.IsNullOrWhiteSpace(report.TargetName) ? "Unknown Target" : report.TargetName;
            return $"{createdAt} - {target}";
        }

        private static string GetReportListInfo(GenerationProfileReport report)
        {
            string planning = FormatMilliseconds(report.GetPhaseTime(GenerationProfilePhase.Planning));
            string unattributed = report.PlanningUnattributedMilliseconds > 0f
                ? $"    Unattributed: {FormatMilliseconds(report.PlanningUnattributedMilliseconds)}"
                : string.Empty;

            return $"Total: {FormatMilliseconds(report.GetPhaseTime(GenerationProfilePhase.Total))}    Candidates: {FormatMilliseconds(report.GetPhaseTime(GenerationProfilePhase.CandidateGeneration))}    Planning: {planning}{unattributed}    Placed: {report.PlacedObjectCount}/{report.RequestedObjectCount}    Seed: {report.RandomSeed}    Source: {report.CandidateSource}";
        }

        private static ProfileRuntimeView GetRuntimeProfile(GenerationProfile profile)
        {
            return new ProfileRuntimeView(
                profile.PlanningUnattributedMilliseconds,
                profile.HasManagedRuntimeStats,
                profile.GarbageCollectionsGen0,
                profile.GarbageCollectionsGen1,
                profile.GarbageCollectionsGen2,
                profile.ManagedMemoryBeforeBytes,
                profile.ManagedMemoryAfterBytes);
        }

        private static ProfileRuntimeView GetRuntimeProfile(GenerationProfileReport report)
        {
            return new ProfileRuntimeView(
                report.PlanningUnattributedMilliseconds,
                report.HasManagedRuntimeStats,
                report.GarbageCollectionsGen0,
                report.GarbageCollectionsGen1,
                report.GarbageCollectionsGen2,
                report.ManagedMemoryBeforeBytes,
                report.ManagedMemoryAfterBytes);
        }

        private static string FormatMilliseconds(float milliseconds)
        {
            return milliseconds >= 1000f
                ? $"{milliseconds / 1000f:0.###} s"
                : $"{milliseconds:0.###} ms";
        }

        private static string FormatAverageMilliseconds(float milliseconds, int count) =>
            count > 0 ? FormatMilliseconds(milliseconds / count) : "-";

        private static string FormatBytes(long bytes) =>
            $"{BytesToMegabytes(bytes):0.###} MB";

        private static string FormatByteDelta(long bytes)
        {
            string sign = bytes > 0L ? "+" : string.Empty;
            return $"{sign}{BytesToMegabytes(bytes):0.###} MB";
        }

        private static double BytesToMegabytes(long bytes) =>
            bytes / (1024d * 1024d);

        private static string FormatRatio(int value, int total)
        {
            if (total <= 0)
                return "-";

            return $"{value}/{total} ({value / (float)total:P1})";
        }

        private static string FormatValidationStep(ValidationProfileStep step) =>
            step switch
            {
                ValidationProfileStep.Height => "Height",
                ValidationProfileStep.PlannedSpacing => "Planned Spacing",
                ValidationProfileStep.SurfaceFit => "Surface Fit",
                ValidationProfileStep.Footprint => "Footprint",
                ValidationProfileStep.Volume => "Volume",
                ValidationProfileStep.GeneratedOverlap => "Generated Overlap",
                ValidationProfileStep.FixedOverlap => "Fixed Overlap",
                ValidationProfileStep.FixedSpacing => "Fixed Spacing",
                ValidationProfileStep.GeneratedSceneSpacing => "Generated Scene Spacing",
                ValidationProfileStep.Relative => "Relative",
                ValidationProfileStep.Exclusion => "Exclusion Region",
                ValidationProfileStep.WallRelationship => "Wall Relationship",
                ValidationProfileStep.AssetSpacing => "Asset Spacing",
                ValidationProfileStep.Clearance => "Clearance",
                _ => step.ToString()
            };

        private static string FormatPlanningStep(PlanningProfileStep step) =>
            step switch
            {
                PlanningProfileStep.UsableTargetSelection => "Usable Target Selection",
                PlanningProfileStep.TargetSelection => "Target Selection",
                PlanningProfileStep.AssetCatalog => "Asset Catalog",
                PlanningProfileStep.AssetOrder => "Asset Order",
                PlanningProfileStep.AssetPruning => "Asset Pruning",
                PlanningProfileStep.CandidateIteration => "Candidate Iteration",
                PlanningProfileStep.CandidateBuild => "Candidate Build",
                PlanningProfileStep.CandidateValidation => "Candidate Validation",
                PlanningProfileStep.DiagnosticsRecording => "Diagnostics Recording",
                PlanningProfileStep.ObjectNaming => "Object Naming",
                PlanningProfileStep.PlanRecording => "Plan Recording",
                PlanningProfileStep.TargetBudgetRecording => "Target Budget Recording",
                _ => step.ToString()
            };

        private static string FormatAreaBuildStep(AreaBuildProfileStep step) =>
            step switch
            {
                AreaBuildProfileStep.SubspaceResolve => "Subspace Resolve",
                AreaBuildProfileStep.LiveCacheStore => "Live Cache Store",
                AreaBuildProfileStep.VoxelMaskBuild => "Voxel Mask Build",
                AreaBuildProfileStep.VoxelScan => "Voxel Scan",
                AreaBuildProfileStep.SurfaceExtraction => "Surface Extraction",
                AreaBuildProfileStep.SurfaceRegionBuild => "Surface Region Build",
                AreaBuildProfileStep.WallExtraction => "Wall Extraction",
                AreaBuildProfileStep.WallRegionBuild => "Wall Region Build",
                AreaBuildProfileStep.OccupancyBuild => "Occupancy Build",
                AreaBuildProfileStep.SceneIndex => "Scene Index",
                AreaBuildProfileStep.AreaCacheLookup => "Area Cache Lookup",
                AreaBuildProfileStep.AreaCacheStore => "Area Cache Store",
                _ => step.ToString()
            };

        private static string FormatAreaBuildStep(string step)
        {
            if (System.Enum.TryParse(step, out AreaBuildProfileStep parsed))
                return FormatAreaBuildStep(parsed);

            return string.IsNullOrWhiteSpace(step) ? "Unknown" : step;
        }

        private static string FormatPlanningStep(string step)
        {
            if (System.Enum.TryParse(step, out PlanningProfileStep parsed))
                return FormatPlanningStep(parsed);

            return string.IsNullOrWhiteSpace(step) ? "Unknown" : step;
        }

        private static string FormatValidationStep(string step)
        {
            if (System.Enum.TryParse(step, out ValidationProfileStep parsed))
                return FormatValidationStep(parsed);

            return string.IsNullOrWhiteSpace(step) ? "Unknown" : step;
        }

        private static string ShortenRunId(string runId)
        {
            if (string.IsNullOrEmpty(runId))
                return "-";

            return runId.Length <= 8 ? runId : runId.Substring(0, 8);
        }

        private readonly struct RejectionView
        {
            public string Reason { get; }
            public int Count { get; }

            public RejectionView(string reason, int count)
            {
                Reason = reason;
                Count = count;
            }
        }

        private readonly struct ValidationStepView
        {
            public string Step { get; }
            public float Milliseconds { get; }
            public int Calls { get; }

            public ValidationStepView(string step, float milliseconds, int calls)
            {
                Step = step;
                Milliseconds = milliseconds;
                Calls = calls;
            }
        }

        private readonly struct AreaBuildStepView
        {
            public string Step { get; }
            public float Milliseconds { get; }
            public int Calls { get; }

            public AreaBuildStepView(string step, float milliseconds, int calls)
            {
                Step = step;
                Milliseconds = milliseconds;
                Calls = calls;
            }
        }

        private readonly struct PlanningStepView
        {
            public string Step { get; }
            public float Milliseconds { get; }
            public int Calls { get; }

            public PlanningStepView(string step, float milliseconds, int calls)
            {
                Step = step;
                Milliseconds = milliseconds;
                Calls = calls;
            }
        }

        private readonly struct ProfileRuntimeView
        {
            public float PlanningUnattributedMilliseconds { get; }
            public bool HasManagedRuntimeStats { get; }
            public int GarbageCollectionsGen0 { get; }
            public int GarbageCollectionsGen1 { get; }
            public int GarbageCollectionsGen2 { get; }
            public long ManagedMemoryBeforeBytes { get; }
            public long ManagedMemoryAfterBytes { get; }
            public long ManagedMemoryDeltaBytes => ManagedMemoryAfterBytes - ManagedMemoryBeforeBytes;

            public ProfileRuntimeView(
                float planningUnattributedMilliseconds,
                bool hasManagedRuntimeStats,
                int garbageCollectionsGen0,
                int garbageCollectionsGen1,
                int garbageCollectionsGen2,
                long managedMemoryBeforeBytes,
                long managedMemoryAfterBytes)
            {
                PlanningUnattributedMilliseconds = Mathf.Max(0f, planningUnattributedMilliseconds);
                HasManagedRuntimeStats = hasManagedRuntimeStats;
                GarbageCollectionsGen0 = Mathf.Max(0, garbageCollectionsGen0);
                GarbageCollectionsGen1 = Mathf.Max(0, garbageCollectionsGen1);
                GarbageCollectionsGen2 = Mathf.Max(0, garbageCollectionsGen2);
                ManagedMemoryBeforeBytes = managedMemoryBeforeBytes;
                ManagedMemoryAfterBytes = managedMemoryAfterBytes;
            }
        }

        private readonly struct TargetCsvData
        {
            public string PlacementType { get; }
            public float SeedGenerationMilliseconds { get; }
            public float SamplingMilliseconds { get; }
            public float ProjectionMilliseconds { get; }
            public float RaycastMilliseconds { get; }
            public float ValidationMilliseconds { get; }
            public int RawSamples { get; }
            public int CandidateSeeds { get; }
            public int TestedSeeds { get; }
            public int ProjectionAttempts { get; }
            public int ProjectionHits { get; }
            public int RaycastCalls { get; }
            public int RaycastHits { get; }
            public int AssetAttempts { get; }
            public int AcceptedAttempts { get; }
            public int RejectedAttempts { get; }
            public IEnumerable<ValidationStepView> ValidationSteps { get; }
            public IEnumerable<RejectionView> Rejections { get; }

            public TargetCsvData(
                string placementType,
                float seedGenerationMilliseconds,
                float samplingMilliseconds,
                float projectionMilliseconds,
                float raycastMilliseconds,
                float validationMilliseconds,
                int rawSamples,
                int candidateSeeds,
                int testedSeeds,
                int projectionAttempts,
                int projectionHits,
                int raycastCalls,
                int raycastHits,
                int assetAttempts,
                int acceptedAttempts,
                int rejectedAttempts,
                IEnumerable<ValidationStepView> validationSteps,
                IEnumerable<RejectionView> rejections)
            {
                PlacementType = placementType;
                SeedGenerationMilliseconds = seedGenerationMilliseconds;
                SamplingMilliseconds = samplingMilliseconds;
                ProjectionMilliseconds = projectionMilliseconds;
                RaycastMilliseconds = raycastMilliseconds;
                ValidationMilliseconds = validationMilliseconds;
                RawSamples = rawSamples;
                CandidateSeeds = candidateSeeds;
                TestedSeeds = testedSeeds;
                ProjectionAttempts = projectionAttempts;
                ProjectionHits = projectionHits;
                RaycastCalls = raycastCalls;
                RaycastHits = raycastHits;
                AssetAttempts = assetAttempts;
                AcceptedAttempts = acceptedAttempts;
                RejectedAttempts = rejectedAttempts;
                ValidationSteps = validationSteps ?? Enumerable.Empty<ValidationStepView>();
                Rejections = rejections ?? Enumerable.Empty<RejectionView>();
            }
        }
    }
}
