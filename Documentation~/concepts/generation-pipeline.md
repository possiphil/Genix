# Generation pipeline

## Data flow

1. `GenerationRequest` captures the designer's area, assets, target distribution, style, seed, and workflow settings.
2. `GenerationPreflight` rejects missing or contradictory input before expensive work begins.
3. `GenerationAssetFilter` resolves the asset pool and applies prefab, placement-type, and semantic-tag filters.
4. `GenerationContextFactory` asks the selected `IAreaSource` to build a `PlacementArea`, indexes existing scene objects, and creates the deterministic run context.
5. `CandidateSeedFactory` selects candidate providers for the active placement targets and style.
6. `PlacementSolver` evaluates candidate seeds against ordered assets.
7. `CandidateFactory` creates oriented attempts, including optional adaptive surface fitting.
8. `PlacementValidator` checks height, spacing, target containment, relative range, overlaps, support, and fixed-object clearance.
9. Accepted attempts enter `GenerationPlan`; rejected attempts update diagnostics and profiling.
10. `SceneGenerationService` applies an accepted plan through Unity's Undo-aware editor workflow.

