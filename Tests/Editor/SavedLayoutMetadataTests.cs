using System;
using Genix.Core;
using Genix.Layouts;
using Genix.Tests.Framework;
using NUnit.Framework;
using UnityEngine;

namespace Genix.Tests
{
    [Category(GenixTestCategories.Quick)]
    [Category(GenixTestCategories.Full)]
    [Category(GenixTestCategories.LayoutsArea)]
    public sealed class SavedLayoutMetadataTests
    {
        private SavedLayout _layout;
        private GameObject _root;

        [TearDown]
        public void TearDown()
        {
            if (_layout)
                UnityEngine.Object.DestroyImmediate(_layout);
        }

        [Test]
        public void InitializeStoresSceneAndTargetAreaMetadata()
        {
            _layout = ScriptableObject.CreateInstance<SavedLayout>();

            _layout.Initialize(
                "Test Layout",
                null,
                "Bridge Scene",
                "Assets/Scenes/Bridge.unity",
                "North Room",
                "area-42",
                "Test Source",
                PlacementTarget.Floor,
                TargetDistributionMode.Random,
                TargetDistributionWeights.Default,
                null,
                "Natural",
                3,
                new Bounds(Vector3.zero, Vector3.one),
                "2026-07-31 16:00",
                Array.Empty<LayoutAssetSummary>());

            Assert.That(_layout.SceneName, Is.EqualTo("Bridge Scene"));
            Assert.That(_layout.ScenePath, Is.EqualTo("Assets/Scenes/Bridge.unity"));
            Assert.That(_layout.TargetAreaName, Is.EqualTo("North Room"));
            Assert.That(_layout.TargetAreaId, Is.EqualTo("area-42"));
        }
    }
}
