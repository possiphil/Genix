# Designer interface guide

Genix keeps the normal authoring path visible and moves specialist controls behind contextual foldouts. The windows share Unity's selection, Inspector, Undo, object picker, and docking conventions, so a designer can move between Genix and the rest of the Editor without learning a separate interaction model.

## Common interaction model

- Open designer tools through **Tools > Genix**. Genix docks beside related tabs when possible and falls back to a consistent Genix tab group.
- **Advanced** is a shared presentation preference. It reveals specialist controls in Generator, Space Setup, and relevant Content tabs without changing or resetting hidden values.
- Bold section headers identify a responsibility, not a separate asset. Foldout headers reveal related advanced controls across the available width.
- A control's tooltip explains its effect, units, and important trade-offs. Validation messages appear near the affected workflow and state what needs to change.
- Names that cannot fit are shortened with an ellipsis. Hover the label or list row to read the complete value.
- Disabled actions remain visible when their position helps explain the workflow. Their tooltip states what is missing.
- Buttons ending in an ellipsis open a confirmation or another decision. Destructive actions require confirmation.
- Authoring operations participate in Unity Undo. One **Generate**, **Regenerate**, layout application, or multi-object authoring command is one Undo step.

## Generator

Open **Tools > Genix > Generator** for the main placement workflow.

1. Select a **Generation Preset** or keep **Custom**.
2. Select a **Target Area**, **Asset Pool**, object count, placement targets, and generation style.
3. Choose **Preview** to inspect a plan without instantiating prefabs, then **Apply Preview** to apply that exact plan. Choose **Generate** to add a new batch immediately.
4. Use **Regenerate** to replace all generated objects owned by the selected target area. It remains disabled until that area contains generated output.

The four primary actions use a stable two-column layout: Preview and Apply Preview form one workflow; Generate and Regenerate form the other. **More** contains infrequent commands such as saving a layout, clearing the last run, and deleting generated objects from the selected area.

In Advanced mode, preset editing actions appear in a reserved second row so the content below does not move when the mode changes. Advanced Settings are grouped as follows:

- **Surface Search** controls the spatial source, physical layers, voxel-boundary detail, and slope classification.
- **Distribution** controls allocation across placement targets and semantic support surfaces.
- **Global Proximity** keeps every placement near generated, selected, or scene objects.
- **Run and Reproducibility** contains partial-result policy, fixed seeds, and detailed diagnostics.

Support-distribution rules express either a whole-object count or its equivalent share. Editing one updates the other using nearest-integer rounding with halves rounded up. **All Unlisted Surfaces** is the remaining budget and therefore has no independent input.

