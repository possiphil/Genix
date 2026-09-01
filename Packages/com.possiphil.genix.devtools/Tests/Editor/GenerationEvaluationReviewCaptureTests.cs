using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Security.Cryptography;
using Genix.Editor.Evaluation;
using Genix.Tests.Framework;
using NUnit.Framework;
using UnityEngine;

namespace Genix.Tests
{
    [Category(GenixTestCategories.Full)]
    [Category(GenixTestCategories.Integration)]
    [Category(GenixTestCategories.WorkflowArea)]
    public sealed class GenerationEvaluationReviewCaptureTests
    {
        [TestCase(false, -1f, -0.72f, 1f, 0f, 1f, 0f)]
        [TestCase(true, 0f, -1f, 0f, 0f, 0f, 1f)]
        [TestCase(true, -1f, 0f, 0f, 0f, 1f, 0f)]
        [TestCase(true, 0f, 0f, -1f, 0f, 1f, 0f)]
        public void CalculatedReviewCameraFacesBoundsCenter(
            bool orthographic,
            float lookX,
            float lookY,
            float lookZ,
            float upX,
            float upY,
            float upZ)
        {
            Bounds bounds = new(new Vector3(4f, 3f, -2f), new Vector3(12f, 5f, 8f));
            GenerationEvaluationReviewCaptureService.ReviewViewDefinition definition = new(
                "test",
                orthographic,
                new Vector3(lookX, lookY, lookZ),
                new Vector3(upX, upY, upZ));

            GenerationEvaluationReviewCaptureService.ReviewCameraPose pose =
                GenerationEvaluationReviewCaptureService.CalculateCameraPose(bounds, definition, 16f / 9f);

            Vector3 directionToCenter = (bounds.center - pose.Position).normalized;
            Vector3 cameraForward = pose.Rotation * Vector3.forward;
            Assert.That(Vector3.Dot(directionToCenter, cameraForward), Is.GreaterThan(0.999f));
            Assert.That(pose.FarClipPlane, Is.GreaterThan(Vector3.Distance(pose.Position, bounds.center)));
            Assert.That(pose.OrthographicSize, orthographic ? Is.GreaterThan(0f) : Is.EqualTo(0f));
        }

        [Test]
        public void PerspectiveOverviewContainsEveryBoundsCorner()
        {
            Bounds bounds = new(new Vector3(-0.5f, 5.5f, -0.5f), new Vector3(40f, 12f, 40f));
            GenerationEvaluationReviewCaptureService.ReviewViewDefinition definition = new(
                "overview",
                false,
                new Vector3(-1f, -0.72f, 1f),
                Vector3.up);

            const float aspect = 16f / 9f;
            GenerationEvaluationReviewCaptureService.ReviewCameraPose pose =
                GenerationEvaluationReviewCaptureService.CalculateCameraPose(bounds, definition, aspect);
            Quaternion inverseRotation = Quaternion.Inverse(pose.Rotation);
            float verticalTangent = Mathf.Tan(pose.FieldOfView * 0.5f * Mathf.Deg2Rad);
            float horizontalTangent = verticalTangent * aspect;
            float largestViewportExtent = 0f;

            foreach (Vector3 corner in GetBoundsCorners(bounds))
            {
                Vector3 cameraSpace = inverseRotation * (corner - pose.Position);
                Assert.That(cameraSpace.z, Is.GreaterThan(0f));
                largestViewportExtent = Mathf.Max(
                    largestViewportExtent,
                    Mathf.Abs(cameraSpace.x) / (cameraSpace.z * horizontalTangent),
                    Mathf.Abs(cameraSpace.y) / (cameraSpace.z * verticalTangent));
            }

            Assert.That(largestViewportExtent, Is.LessThanOrEqualTo(1f));
            Assert.That(definition.IsOverview, Is.True);
        }

        [Test]
        public void SideViewKeepsTargetWidthButCentersGeneratedHeight()
        {
            Bounds targetBounds = new(new Vector3(1f, 4f, 2f), new Vector3(12f, 8f, 10f));
            Bounds generatedBounds = new(new Vector3(0f, 0.5f, 0f), new Vector3(8f, 1f, 6f));
            GenerationEvaluationReviewCaptureService.ReviewViewDefinition side = new(
                "side-x",
                true,
                Vector3.left,
                Vector3.up);

            Bounds framed = GenerationEvaluationReviewCaptureService.GetViewFramingBounds(
                targetBounds,
                generatedBounds,
                side);

            Assert.That(framed.center.y, Is.EqualTo(generatedBounds.center.y));
            Assert.That(framed.size.y, Is.EqualTo(generatedBounds.size.y));
            Assert.That(framed.center.x, Is.EqualTo(targetBounds.center.x));
            Assert.That(framed.center.z, Is.EqualTo(targetBounds.center.z));
            Assert.That(framed.size.x, Is.EqualTo(targetBounds.size.x));
            Assert.That(framed.size.z, Is.EqualTo(targetBounds.size.z));
        }

        private static IEnumerable<Vector3> GetBoundsCorners(Bounds bounds)
        {
            for (int x = -1; x <= 1; x += 2)
            {
                for (int y = -1; y <= 1; y += 2)
                {
                    for (int z = -1; z <= 1; z += 2)
                    {
                        yield return bounds.center + Vector3.Scale(
                            bounds.extents,
                            new Vector3(x, y, z));
                    }
                }
            }
        }

        private static string ComputeFileSha256(string path) => ComputeSha256(File.ReadAllBytes(path));

        private static string ComputeSha256(byte[] bytes)
        {
            using SHA256 sha256 = SHA256.Create();
            return BitConverter.ToString(sha256.ComputeHash(bytes))
                .Replace("-", string.Empty)
                .ToLower(CultureInfo.InvariantCulture);
        }
    }
}
