# Getting started

## Prerequisites

1. Open a Unity project that contains Genix and Space Foundation System.
2. Create or compute an SFS space and expose it through a target-area anchor.
3. Put physical placement surfaces on layers that can be selected in Genix.
4. Create Genix asset definitions and assign them to an asset pool.
5. Create or select a style preset.

## Create a first preview

1. Open **Tools > Genix > Generator**.
2. Select the SFS **Target Area**.
3. Keep **Surface Source** set to **All Matching Surfaces** for the general case.
4. Choose Floor, Wall, Ceiling, or Inside Space under **Placement Targets**.
5. Select an **Asset Pool** and **Style Preset**.
6. Set **Object Count** and choose **Preview Run**.
7. Inspect accepted positions and rejection summaries in Genix Diagnostics.
8. Choose **Apply Preview** to instantiate the exact accepted plan.

## Surface setup

Floor, wall, and ceiling assets require matching physical surfaces unless **SFS Boundaries** is selected. Assign those colliders to the corresponding Floor, Wall, or Ceiling layer masks. A surface is classified by its normal and the Floor/Ceiling Angle thresholds.

Inside Space assets use valid volume cells and do not require a surface collider. They still undergo height, volume, overlap, clearance, and relative-placement checks.

## Reproducible runs

Enable **Use Seed** to repeat the same random sequence while the request, scene, area data, and assets remain unchanged. A fixed seed also permits candidate-cache reuse. Changing geometry or relevant settings may invalidate other caches even when the seed remains fixed.

