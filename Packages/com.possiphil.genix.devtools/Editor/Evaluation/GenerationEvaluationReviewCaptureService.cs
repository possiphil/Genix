using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace Genix.Editor.Evaluation
{
    /// <summary>Creates reproducible four-view image evidence for retained evaluation layouts.</summary>
    internal static class GenerationEvaluationReviewCaptureService
    {
        internal enum ReviewCaptureStatus
        {
            Missing,
            Valid,
            Invalid
        }

        internal const int ImageWidth = 1280;
        internal const int ImageHeight = 720;
        internal const int ContactSheetGap = 8;

        internal const int CurrentManifestSchemaVersion = 3;
        private const float FramingMargin = 1.18f;
        private const float OverviewContentPadding = 0.08f;
        private const int BackgroundColorThreshold = 3;
        private const float MinimumBoundsSize = 0.5f;
        private const string OutputRootName = "EvaluationReview";

        private static readonly ReviewViewDefinition[] ViewDefinitions =
        {
            new("overview", false, new Vector3(-1f, -0.72f, 1f), Vector3.up),
            new("top", true, Vector3.down, Vector3.forward),
            new("side-x", true, Vector3.left, Vector3.up),
            new("side-z", true, Vector3.back, Vector3.up)
        };

        private static bool HashesMatch(string left, string right) =>
            string.Equals(left?.Trim(), right?.Trim(), StringComparison.OrdinalIgnoreCase);

        internal static string Sanitize(string value)
        {
            string result = string.IsNullOrWhiteSpace(value) ? "Genix" : value.Trim();
            foreach (char invalid in Path.GetInvalidFileNameChars())
                result = result.Replace(invalid, '_');
            return result.Replace(' ', '_');
        }

        internal static string GetReportDirectory(string reportName) =>
            Path.Combine(GetProjectRoot(), OutputRootName, Sanitize(reportName));

        private static string GetProjectRoot() =>
            Directory.GetParent(Application.dataPath)?.FullName ?? Environment.CurrentDirectory;

        private static string ComputeFileSha256(string path) => ComputeSha256(File.ReadAllBytes(path));

        private static string ComputeSha256(byte[] bytes)
        {
            using SHA256 sha256 = SHA256.Create();
            return string.Concat(sha256.ComputeHash(bytes).Select(value => value.ToString("x2", CultureInfo.InvariantCulture)));
        }

        internal readonly struct ReviewViewDefinition
        {
            public string Key { get; }
            public bool Orthographic { get; }
            public Vector3 LookDirection { get; }
            public Vector3 Up { get; }
            public bool IsSideView => Key.StartsWith("side-", StringComparison.Ordinal);
            public bool IsOverview => string.Equals(Key, "overview", StringComparison.Ordinal);

            public ReviewViewDefinition(string key, bool orthographic, Vector3 lookDirection, Vector3 up)
            {
                Key = key;
                Orthographic = orthographic;
                LookDirection = lookDirection;
                Up = up;
            }
        }

        internal readonly struct ReviewCameraPose
        {
            public Vector3 Position { get; }
            public Quaternion Rotation { get; }
            public float OrthographicSize { get; }
            public float FarClipPlane { get; }
            public float FieldOfView { get; }

            public ReviewCameraPose(
                Vector3 position,
                Quaternion rotation,
                float orthographicSize,
                float farClipPlane,
                float fieldOfView = 35f)
            {
                Position = position;
                Rotation = rotation;
                OrthographicSize = orthographicSize;
                FarClipPlane = farClipPlane;
                FieldOfView = fieldOfView;
            }
        }

        [Serializable]
        private sealed class ReviewCaptureManifest
        {
            public int schemaVersion;
            public string reportAssetPath = string.Empty;
            public string reportName = string.Empty;
            public string campaignCreatedAtUtc = string.Empty;
            public string capturedAtUtc = string.Empty;
            public int runIndex;
            public string scenario = string.Empty;
            public string scenarioKind = string.Empty;
            public string scene = string.Empty;
            public string targetId = string.Empty;
            public int seed;
            public int requestedCount;
            public int placedCount;
            public string layoutAssetPath = string.Empty;
            public string layoutGuid = string.Empty;
            public string framingSource = string.Empty;
            public Vector3 framingBoundsCenter;
            public Vector3 framingBoundsSize;
            public int imageWidth;
            public int imageHeight;
            public string sceneRenderingScope = string.Empty;
            public string contactSheetFile = string.Empty;
            public string contactSheetSha256 = string.Empty;
            public string contactSheetOrder = string.Empty;
            public List<ReviewImageRecord> images = new();
        }

        [Serializable]
        private sealed class ReviewImageRecord
        {
            public string view = string.Empty;
            public string file = string.Empty;
            public string sha256 = string.Empty;
            public bool orthographic;
            public Vector3 cameraPosition;
            public Quaternion cameraRotation;
            public float orthographicSize;
            public float fieldOfView;
            public Rect viewportCrop;
            public string fixedSceneRendering = string.Empty;
        }
    }
}
