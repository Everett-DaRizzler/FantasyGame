# Production Pipeline and Agent Handoffs

## Recommended folder structure
Adapt this to the existing repository; do not move existing files without approval.

```text
Project/
├── AGENTS.md
├── GAME_BIBLE.md
├── TECHNICAL_DECISIONS.md
├── PIPELINE_AND_HANDOFFS.md
├── .codex/
│   └── agents/
├── Docs/
│   ├── ArtBible/
│   ├── Regions/
│   ├── Characters/
│   ├── Quests/
│   ├── Systems/
│   ├── Decisions/
│   └── Handoffs/
├── ArtSource/
│   ├── Blender/
│   ├── Textures/
│   └── References/
└── UnityProject/
    └── Assets/
        ├── Art/
        ├── Characters/
        ├── Environment/
        ├── VFX/
        ├── Materials/
        ├── Animations/
        ├── Audio/
        ├── Prefabs/
        ├── Scenes/
        └── Scripts/
```

## Standard handoff template
Every agent-to-agent request should include:
- Request ID and priority.
- Requesting agent and receiving agent.
- Purpose and player-facing outcome.
- Required deliverables and exact destination paths.
- Scale, naming, format, technical constraints, and dependencies.
- Reference images or written visual description.
- Acceptance criteria.
- Deadline/order dependencies if relevant.
- Validation steps and known risks.

## Example: request a ruined watchtower
1. Level Designer defines location, footprint, sightlines, traversal, and gameplay purpose.
2. Environment Artist defines silhouette, materials, palette, modular pieces, and dressing.
3. 3D Modeler creates modular tower pieces and exports source/runtime assets.
4. Materials & Lighting Artist creates stone/wood materials and a lighting treatment.
5. VFX Artist adds region-appropriate wind, rain, mist, or embers if required.
6. Environment Artist assembles the location in Unity.
7. Level Designer validates navigation and encounter readability.
8. QA tests performance, collision, visibility, and asset integrity.

## Example: story-to-cutscene flow
1. Narrative Director writes the beat, character intent, dialogue, and canon constraints.
2. Quest Designer defines trigger, prerequisites, quest-state changes, and player control behavior.
3. Animator/Cinematics plans blocking, camera, animation, timeline events, and required props.
4. 3D Modeler creates only missing approved assets.
5. Gameplay Engineer wires triggers/state transitions.
6. QA tests skip/replay behavior, quest-state correctness, and transitions.

## Concurrency rule
Do not have two agents edit the same Unity scene, prefab, script, or Blender source file at once. Have one agent own integration and ask others for isolated assets/specifications.

## Visual review
Include the reference, matching before and after views, actual checks and remaining issues with each handoff. Ask the integration owner to capture a shared Unity run, then return it to the responsible agents for self-review. QA should repeat the most important checks independently.
