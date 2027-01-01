# AI workflow designer

Page `/ai/workflows`: draw a graph, save it, run it with a text input. Runs on Microsoft Agent Framework Workflows (`Microsoft.Agents.AI.Workflows`).

## Deploy

1. Restore and build, and rebuild the SCSS (`Site.scss`, then the minified `Site.min.css`).
2. Run `Silo.Domains/Scripts/Seed_AiWorkflow.sql` (tables and menu link).
3. Run the "AI workflow designer" block at the end of `Silo.Domains/Scripts/Seed_tbl_TextResources.sql`, then reload text resources or restart.
4. Grant the page to users on `/account/access`. Admins have it already.

## Steps

| Type | Behaviour | Outgoing edges |
|---|---|---|
| Start | Passes the run input on | 1 |
| Agent | Sends its instructions and the incoming text to the Silo AI API | 1 |
| Condition | Case-insensitive "contains" test; passes the text through | `yes` and `no`, to different steps |
| Output | Returns the incoming text | 0 |

Limits: 20 steps, 5 agent steps, 4000 characters per input or instruction, 5 minutes per run. No loops or parallel branches.

## Code

- Contracts and validation: `Silo.Application/Features/AiWorkflows`
- Handlers and execution: `Silo.Application.Api/Features/AiWorkflows`
- API: `AiWorkflowsController` (`[PageAccess("/ai/workflows")]`)
- UI: `Silo.Modules.Ai/Pages/Workflows`

## Security

- The API checks the page claim (or Admin role) and takes the user id from the token.
- Users see their own workflows and runs; Admins see all.
- SQL and search blocks in model output are removed and never executed.
- Run inputs and step texts are stored in `tbl_AiWorkflowRuns`.

## Not in the MVP

Streaming progress, checkpoints, human approval, loops, parallel branches, tool or database steps.
