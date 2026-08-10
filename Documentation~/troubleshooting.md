# Troubleshooting

## No assets are placed

1. Confirm the asset pool contains assets with prefabs.
2. Confirm asset placement types match the selected placement targets.
3. Check semantic tags on both the target area and asset definitions.
4. For Floor, Wall, or Ceiling, confirm the collider layer is included in the matching surface-layer mask.
5. Inspect the top rejection reason in Diagnostics.

## Only boundary objects appear

Use **All Matching Surfaces** when placements should reach interior geometry or floors at arbitrary heights. Boundary modes intentionally restrict discovery to SFS-derived regions.

## Objects form an unexpected pattern

Check the style algorithm. Cluster sampling intentionally groups candidates. Grid and Jittered Grid preserve grid structure. Use Bridson Poisson Disk for even organic spacing and verify that its minimum distance is appropriate for the area size.

