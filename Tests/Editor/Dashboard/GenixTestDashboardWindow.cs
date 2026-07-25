using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.TestTools.TestRunner.Api;
using UnityEngine;

namespace Genix.Tests.Dashboard
{
    /// <summary>Developer-facing test overview backed by Unity's standard TestRunnerApi.</summary>
    internal sealed class GenixTestDashboardWindow : EditorWindow
    {

        private const string PresetPreference = "Genix.Tests.DashboardPreset.v2";

        private readonly Dictionary<string, bool> _foldouts = new();

        [MenuItem("Tools/Genix/Test Dashboard")]
        private static void Open() => GetWindow<GenixTestDashboardWindow>("Genix Tests");

        private static void ExportResults()
        {
            string path = EditorUtility.SaveFilePanel(
                "Export Genix Test Results",
                string.Empty,
                $"genix-tests-{DateTime.Now:yyyyMMdd-HHmmss}.json",
                "json");

            if (string.IsNullOrWhiteSpace(path))
                return;

            File.WriteAllText(path, GenixTestDashboardState.instance.ToExportJson());
            EditorUtility.RevealInFinder(path);
        }
    }
}
