# Agent guide

Read before changing code:

1. `.github/copilot-instructions.md`: architecture, CQRS, Blazor, code style, localization.
2. `DESIGN.md`: UI rules.
3. `.copilot/skills/*/SKILL.md`: task-specific guides.

## AI features

- Chat: `Silo.Modules.Ai/Pages/Agent`, `Features/ChatSessions`, model access through `ISiloAiClient`.
- Workflow designer: see `Docs/AiWorkflowDesigner.md`.

## Rules for workflow steps

- Keep `WorkflowDefinitionValidator` as the single rule set for UI and API.
- Never execute SQL or commands taken from model output inside a workflow step.
- A new step type needs: enum value, validator rule, executor branch, designer button and text resources.
- Keep `Microsoft.Agents.AI.Workflows` on the same version as `Microsoft.Agents.AI`.
- New API actions for the designer stay under `[PageAccess]` and take the user id from the token.
