using Genix.Areas;
using Genix.Assets;
using UnityEngine;

namespace Genix.Editor.TargetAreas
{
    /// <summary>Describes an editor integration that exposes target areas and location metadata to Genix.</summary>
    public interface ITargetAreaProvider
    {
        string Id { get; }
        string DisplayName { get; }
        int Priority { get; }

        ITargetAreaSelector CreateSelector();
        ILocationPanel CreateLocationPanel();
    }

    public interface ITargetAreaSelector
    {
        void Refresh();
        /// <summary>Draws the provider-specific target field with the supplied label and tooltip.</summary>
        void Draw(GUIContent label);
        /// <summary>Creates an area source for the current selection, or returns null when none is valid.</summary>
        IAreaSource CreateAreaSource();
    }

    public interface ILocationPanel
    {
        string Title { get; }
        void Draw(AssetCatalog catalog);
    }
}
