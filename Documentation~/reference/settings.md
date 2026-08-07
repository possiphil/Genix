# Settings reference

## Generation presets

Generation presets are reusable assets stored under `Assets/Genix/Generation Presets` by default.
They capture the settings that define a generation request:

- Asset Pool, Generation Style, and Object Count
- Placement Targets, target distribution, and weighted shares
- Surface discovery, boundary decomposition, surface layers, and classification angles
- Relative-placement source, radius, and scene layers
- Use Seed, Seed, and Best Effort

**Save New** creates a preset from the current fields. **Update** writes current fields back to the
selected preset. **Reload** restores the asset. The `Custom` entry keeps the current fields without
binding them to an asset. A notice appears when bound settings differ from the selected preset.

**Default on Startup** stores the preset asset GUID per project and editor user, so moving or
renaming the asset does not break startup loading. Target Area, Profile Run, and Detailed
Diagnostics are not captured because they are scene- or run-specific.

