# Genix

Genix is a Unity Editor tool for procedural object placement in spatially described scenes. It
combines reusable asset definitions, designer-authored generation styles, and Space Foundation
System (SFS) area data to plan and apply placements on floors, walls, ceilings, support surfaces,
and inside open space.

The tool is intended for level designers and game developers who want to populate an environment
with controlled variation. Instead of placing every object by hand, a designer describes which
assets are eligible, where they may appear, and which spatial or semantic relationships must hold.
Genix samples possible positions, validates each attempt, and produces an inspectable placement
plan that can be previewed before it changes the scene.

Genix places prefabs supplied by the project. It does not generate meshes, materials, terrain, or
SFS data, and it does not replace the spatial backend. SFS describes the available space; Genix
decides which configured objects can be placed within it.

The corresponding Git URLs are:

```text
https://github.com/possiphil/Genix.git?path=/Packages/com.possiphil.genix
https://github.com/possiphil/Genix.git?path=/Packages/com.possiphil.genix.devtools
```

Both packages live on the same source branch. Their UPM manifests and one-way assembly dependency
provide the product boundary, so fixes do not need to be duplicated or merged between a designer
branch and a development branch.

Start with the designer [manual](Packages/com.possiphil.genix/Documentation~/index.md) or the optional
[DevTools manual](Packages/com.possiphil.genix.devtools/Documentation~/index.md).

Genix and Genix DevTools are available under the [MIT License](LICENSE.md).
