# Embermere — FantasyGame

This folder contains the project instructions, game/art direction, environment reference board, ten Codex subagent definitions, technical planning documents, and a first-region milestone plan.

## Working in this repository

Use the ten local roles and the high-definition review criteria in `ART_DIRECTION.md`. See [the play guide](Docs/Embermere.md). The original ZIP is an archived starter. Its bundled directions are superseded by the files here.

## Original installation notes
1. Extract this ZIP.
2. Copy the contents of this folder into the root of your existing game repository.
3. Review/merge `AGENTS.md` with any existing project instructions; do not blindly overwrite existing work.
4. Keep `.codex/agents/*.toml` inside the game repository for project-scoped agent definitions.
5. Keep `REFERENCE_BOARD/` in the repository. The Markdown guide refers to the images by relative path.
6. Start a fresh Codex session in the project and ask it to list the available agents and perform a read-only project audit.

## Included
- `.codex/agents/` — ten specialized subagent definitions.
- `AGENTS.md` — parent/project director instructions.
- `GAME_BIBLE.md` — game premise and core pillars.
- `ART_DIRECTION.md` — visual style, camera, landscapes, lighting, and atmosphere.
- `ENVIRONMENT_REFERENCE_GUIDE.md` — detailed interpretation of the three supplied reference photos.
- `REFERENCE_BOARD/` — the three original user-uploaded photographs.
- `TECHNICAL_DECISIONS.md` — open technical decisions.
- `PIPELINE_AND_HANDOFFS.md` — agent collaboration and production handoffs.
- `FIRST_MILESTONE.md` — vertical-slice roadmap.
- `README.md` — this guide.

## Important
These files define roles and instructions. They do not install Blender, Unity, MCP servers, packages, or grant operating-system permissions. Configure Blender and Unity integrations at the parent Codex session level, then verify them with low-risk read-only probes.
