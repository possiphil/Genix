using System.Collections.Generic;
using Genix.Semantics;
using UnityEngine;

namespace Genix.Assets
{
    [CreateAssetMenu(menuName = "Genix/Assets/Asset Definition")]
    public sealed class AssetDefinition : ScriptableObject
    {
        [SerializeField] private GameObject prefab;
        [SerializeField] private List<SemanticTag> semanticTags = new();
        [SerializeField] private List<TagCategory> anyTagCategories = new();
        [SerializeField] private Vector3 boundsSize = new(1f, 1f, 1f);
    }
}
