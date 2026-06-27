using System.Collections.Generic;
using System.Linq;
using Genix.Diagnostics;
using Genix.Sampling;
using UnityEditor;
using UnityEngine;

namespace Genix.Editor.Diagnostics
{
    public sealed class DiagnosticsPanel
    {
        private bool _showDiagnostics = true;
        private bool _showStyleSettings;
        private bool _showPlacedObjects;
        private bool _showRejectedObjects;
        private bool _showSceneViewOptions;

        private void DrawSceneViewOptions(GenerationDiagnostics diagnostics)
        {
            EditorGUILayout.Space(4f);

            _showSceneViewOptions = EditorGUILayout.Foldout(_showSceneViewOptions, "Scene View", true);

            if (!_showSceneViewOptions)
                return;

            bool isClustered = diagnostics.SamplingAlgorithm == SamplingAlgorithm.Cluster;
            bool isGridBased = diagnostics.SamplingAlgorithm is SamplingAlgorithm.Grid or SamplingAlgorithm.JitteredGrid;

            EditorGUI.BeginChangeCheck();

            using (new EditorGUI.IndentLevelScope())
            {
                DiagnosticsStore.ShowTargetBounds = EditorGUILayout.Toggle("Show Bounds", DiagnosticsStore.ShowTargetBounds);

                DiagnosticsStore.ShowGrid = isGridBased && EditorGUILayout.Toggle("Show Grid", DiagnosticsStore.ShowGrid);

                DiagnosticsStore.ShowCandidateSeeds = EditorGUILayout.Toggle("Show Candidates", DiagnosticsStore.ShowCandidateSeeds);
                DiagnosticsStore.ShowAcceptedCandidates = EditorGUILayout.Toggle("Show Accepted", DiagnosticsStore.ShowAcceptedCandidates);
                DiagnosticsStore.ShowRejectedCandidates = EditorGUILayout.Toggle("Show Rejected", DiagnosticsStore.ShowRejectedCandidates);

                DiagnosticsStore.ShowClusters = isClustered && EditorGUILayout.Toggle("Show Clusters", DiagnosticsStore.ShowClusters);
            }

            if (EditorGUI.EndChangeCheck())
                SceneView.RepaintAll();
        }
    }
}
