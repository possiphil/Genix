# SFS authoring

Genix includes an editor workflow for creating voxel-aligned Space Foundation System (SFS) inputs. Open it through **Tools > Genix > SFS Authoring**. Individual elements are also available from **GameObject > Genix > Space Foundation**.

## Basic elements

- **Space Foundation** creates the SFS configuration object. Its voxel size defines the spatial grid.
- **Anchor** creates a location seed and links it to the selected Foundation.
- **Box Delimiter** creates a collider-backed delimiter on the configured delimiter layer.
- **Convert Colliders** adds delimiter components and layer configuration to selected collider objects without duplicating existing components.

Anchors and delimiters must not be children of the `SpaceFoundation` GameObject. SFS clears that object's children before computing. The authoring commands therefore place such elements beside the Foundation when a Foundation hierarchy is used as their context.

