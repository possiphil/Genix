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

