using Genix.Sampling;
using UnityEngine;

namespace Genix.Styles
{
    public static class StyleSettingsUtility
    {
        public static void ClearUnusedSettings(ref StyleSettings settings)
        {
            switch (settings.algorithm)
            {
                case SamplingAlgorithm.Grid:
                    settings.candidates = default;
                    settings.grid.jitterAmount = 0f;
                    settings.cluster = default;
                    settings.poisson = default;
                    break;

                case SamplingAlgorithm.JitteredGrid:
                    settings.candidates = default;
                    settings.cluster = default;
                    settings.poisson = default;
                    break;

                case SamplingAlgorithm.Random:
                    settings.grid = default;
                    settings.cluster = default;
                    settings.poisson = default;
                    break;

                case SamplingAlgorithm.Cluster:
                    settings.grid = default;
                    settings.poisson = default;
                    break;

                case SamplingAlgorithm.BridsonPoissonDisk:
                    settings.grid = default;
                    settings.cluster = default;
                    break;

                default:
                    throw new System.ArgumentOutOfRangeException(nameof(settings.algorithm), settings.algorithm, $"Can't clear algorithm: {settings.algorithm}");
            }
        }
    }
}