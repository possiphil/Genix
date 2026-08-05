using System;
using System.Collections.Generic;
using System.Linq;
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
}
