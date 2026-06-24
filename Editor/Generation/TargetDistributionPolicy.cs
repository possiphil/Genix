using System.Collections.Generic;
using System.Linq;
using Genix.Assets;
using Genix.Core;
using UnityEngine;

namespace Genix.Editor.Generation
{
    internal static class TargetDistributionPolicy
    {
        public static bool IsActive(GenerationContext context)
        {
            return context.GenerationMode == GenerationMode.TargetPlacement &&
                   context.TargetDistributionMode != TargetDistributionMode.Random;
        }

        public static PlacementTarget GetUsableTargets(
            GenerationContext context,
            IReadOnlyList<AssetDefinition> assets)
        {
            if (context.GenerationMode != GenerationMode.TargetPlacement)
                return PlacementTarget.Floor;

            PlacementTarget result = PlacementTarget.None;
            AddUsableTarget(context, assets, PlacementTarget.Floor, PlacementType.Floor, ref result);
            AddUsableTarget(context, assets, PlacementTarget.Wall, PlacementType.Wall, ref result);
            AddUsableTarget(context, assets, PlacementTarget.Ceiling, PlacementType.Ceiling, ref result);
            AddUsableTarget(context, assets, PlacementTarget.InsideSpace, PlacementType.InsideSpace, ref result);
            return result;
        }

        public static List<PlacementType> GetPlacementTypes(
            GenerationContext context,
            PlacementTarget usableTargets)
        {
            List<PlacementType> result = new();
            AddPlacementType(context, usableTargets, PlacementTarget.Floor, PlacementType.Floor, result);
            AddPlacementType(context, usableTargets, PlacementTarget.Wall, PlacementType.Wall, result);
            AddPlacementType(context, usableTargets, PlacementTarget.Ceiling, PlacementType.Ceiling, result);
            AddPlacementType(context, usableTargets, PlacementTarget.InsideSpace, PlacementType.InsideSpace, result);
            return result;
        }

        public static Dictionary<PlacementType, int> CreateTargets(
            GenerationContext context,
            IReadOnlyList<PlacementType> placementTypes)
        {
            Dictionary<PlacementType, int> targets = placementTypes
                .ToDictionary(type => type, _ => 0);

            if (placementTypes.Count == 0 || context.Count <= 0)
                return targets;

            List<WeightedTarget> weights = placementTypes
                .Select(type => new WeightedTarget(type, GetWeight(context, type)))
                .Where(weight => weight.Weight > 0)
                .ToList();
            int totalWeight = weights.Sum(weight => weight.Weight);

            if (totalWeight <= 0)
                return targets;

            List<TargetRemainder> remainders = new();
            int assigned = 0;

            foreach (WeightedTarget weight in weights)
            {
                float exact = context.Count * (weight.Weight / (float)totalWeight);
                int whole = Mathf.FloorToInt(exact);
                targets[weight.Type] = whole;
                assigned += whole;
                remainders.Add(new TargetRemainder(weight.Type, exact - whole, context.Random.Value));
            }

            foreach (TargetRemainder remainder in remainders
                         .OrderByDescending(value => value.Fraction)
                         .ThenByDescending(value => value.RandomTieBreaker)
                         .Take(Mathf.Max(0, context.Count - assigned)))
            {
                targets[remainder.Type]++;
            }

            return targets;
        }

        public static bool HasAssets(
            IReadOnlyList<AssetDefinition> assets,
            PlacementType placementType)
        {
            return assets.Any(asset => asset && asset.Prefab && asset.PlacementType == placementType);
        }

        private static void AddUsableTarget(
            GenerationContext context,
            IReadOnlyList<AssetDefinition> assets,
            PlacementTarget target,
            PlacementType placementType,
            ref PlacementTarget result)
        {
            if ((context.PlacementTargets & target) == 0 ||
                context.TargetDistributionMode == TargetDistributionMode.Weighted &&
                context.TargetDistributionWeights.GetWeight(target) <= 0 ||
                !HasAssets(assets, placementType))
            {
                return;
            }

            result |= target;
        }

        private static void AddPlacementType(
            GenerationContext context,
            PlacementTarget usableTargets,
            PlacementTarget target,
            PlacementType placementType,
            ICollection<PlacementType> result)
        {
            if ((usableTargets & target) == 0)
                return;

            if (context.TargetDistributionMode == TargetDistributionMode.Weighted &&
                context.TargetDistributionWeights.GetWeight(target) <= 0)
            {
                return;
            }

            result.Add(placementType);
        }

        private static int GetWeight(GenerationContext context, PlacementType type)
        {
            if (context.TargetDistributionMode == TargetDistributionMode.Balanced)
                return 1;

            PlacementTarget target = type switch
            {
                PlacementType.Floor => PlacementTarget.Floor,
                PlacementType.Wall => PlacementTarget.Wall,
                PlacementType.Ceiling => PlacementTarget.Ceiling,
                PlacementType.InsideSpace => PlacementTarget.InsideSpace,
                _ => PlacementTarget.None
            };
            return context.TargetDistributionWeights.GetWeight(target);
        }

        private readonly struct WeightedTarget
        {
            public PlacementType Type { get; }
            public int Weight { get; }

            public WeightedTarget(PlacementType type, int weight)
            {
                Type = type;
                Weight = weight;
            }
        }

        private readonly struct TargetRemainder
        {
            public PlacementType Type { get; }
            public float Fraction { get; }
            public float RandomTieBreaker { get; }

            public TargetRemainder(PlacementType type, float fraction, float randomTieBreaker)
            {
                Type = type;
                Fraction = fraction;
                RandomTieBreaker = randomTieBreaker;
            }
        }

        private readonly struct TargetOption
        {
            public PlacementType Type { get; }
            public int Remaining { get; }

            public TargetOption(PlacementType type, int remaining)
            {
                Type = type;
                Remaining = remaining;
            }
        }
    }
}
