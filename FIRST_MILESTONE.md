# First Milestone — Starting Region Vertical Slice

## Phase 0: project audit
- Inspect Unity version, render pipeline, packages, input system, current scenes, existing code, and project conventions.
- Inspect Blender installation and current automation options.
- Detect existing Unity/Blender MCP integrations before recommending installation.
- Establish target platform and minimum performance expectations.
- Create an asset inventory and identify what already exists.

## Phase 1: lock the visual and technical target
- Create a small art bible using `ART_DIRECTION.md` and `REFERENCE_BOARD/`.
- Test the third-person camera with a high-definition player model and its invisible collision capsule.
- Test camera distance, shoulder offset, rotation, zoom, collision, wall occlusion, and scenic framing.
- Prototype one valley vista with visible sky, distant mountains, layered terrain, and a winding water feature.
- Prototype one wet stone surface, puddle, rain, fog, and representative lighting.
- Profile the result before scaling up.

## Phase 2: establish the region
- Define region boundary, settlement, main route, optional routes, landmark silhouettes, encounter spaces, and one interior/dungeon.
- Use the intended scale and high-definition assets to test third-person traversal, camera collision, navigation, combat space, and pacing.
- Preserve scenic viewpoints and ensure distant landmarks are visible and meaningful.

## Phase 3: prove the gameplay loop
- Player movement and third-person camera.
- One basic enemy and one tougher encounter.
- Core combat interaction.
- One NPC interaction.
- One main quest objective and one optional side quest.
- A reward or progression beat.
- Save/persistence decision.

## Phase 4: complete the high-definition art pass
- Build a modular asset kit.
- Create hero assets and region-specific props.
- Integrate finished materials, lighting, effects, animation and sound. Check them against the approved references.
- Integrate assets incrementally; avoid a giant end-of-phase import.

## Phase 5: validation
- Test traversal, combat readability, camera obstruction, and scenic framing in clear and adverse weather.
- Test quest states and scene transitions.
- Profile a worst-case scene with combat + rain + particles + shadows.
- Audit missing references, collision, LODs, texture memory, and build output.
- Capture before/after screenshots and record known limitations.

## Expansion gate
Do not begin producing many additional regions until the first region proves the art pipeline, gameplay loop, camera, asset workflow, performance target, and narrative/quest workflow.
