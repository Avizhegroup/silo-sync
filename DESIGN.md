# Design

The full design system is in `.github/ui-design-system.md`.

## Essentials

- Card layout (`card shadow-sm border-0`), Bootstrap spacing, RTL first.
- Telerik controls; `TelerikGrid` for lists; `TelerikLoaderContainer` for loading.
- Colors only through tokens in `Silo/wwwroot/styles/abstracts/colors.scss`.
- Strings from `TextResources`; no `@code` blocks.

## Workflow canvas

- SVG, because Telerik UI for Blazor 9.0 has no Diagram component. Positions are SVG attributes, not inline styles.
- Flow runs top to bottom; the canvas is `dir="ltr"` and node text is `dir="auto"`.
- Step outline: Start green, Agent navy, Condition orange, Output purple. Yes edges are green, No edges red.
- Every connection can also be made from the properties panel, without the pointer.
- Styles: `styles/pages/ai/workflow.scss`, scoped to `.page-ai-workflows`.
