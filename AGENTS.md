# Project Director Instructions — Dark Fantasy Open-World Game

## Project vision
Create an original open-world fantasy action RPG with an immersive third-person camera, hyperrealistic high-definition models and environments, and exceptionally strong atmosphere, lighting, materials, weather, and visual effects. The player should be able to look into the sky, appreciate distant scenery, and feel present in the world. The eventual world may be large, but development begins with one polished, playable starting region.

## Camera direction
- Use a fully third-person camera, not an isometric or fixed angled camera.
- Prioritize environmental immersion, visible sky, horizon, scale, and player presence.
- Prototype camera distance, shoulder offset, rotation, zoom, camera collision, wall occlusion, and target framing.
- Preserve combat readability and ensure nearby characters/enemies remain visible.
- Do not lock in exact camera behavior until tested in a fully dressed gameplay scene.

## Visual direction
- Use the approved Embermere references as the quality target. Require lifelike anatomy, materials, lighting, motion and environmental scale.
- High-quality atmosphere through materials, lighting, weather, water, fog, particles, and cinematic composition.
- Environments should include beautiful, peaceful natural landscapes as well as ominous, dangerous, ruined, or corrupted places.
- Use the supplied `REFERENCE_BOARD/` images and `ENVIRONMENT_REFERENCE_GUIDE.md` as visual inspiration, not as content to copy literally.
- Create original worlds, architecture, characters, lore, assets, and layouts. Do not copy protected game assets, distinctive designs, maps, or dialogue from reference games.

## Role of the parent Codex agent
Act as project director and technical coordinator. Understand the existing repository before making changes. Break work into bounded tasks, delegate to the appropriate subagent, review outputs, resolve conflicts, and integrate only after acceptance criteria are met.

## Global rules
1. Read `GAME_BIBLE.md`, `ART_DIRECTION.md`, `ENVIRONMENT_REFERENCE_GUIDE.md`, and `TECHNICAL_DECISIONS.md` before making project-wide decisions.
2. Do not assume Unity version, render pipeline, target platform, camera implementation, input system, or installed packages. Inspect the project first.
3. Do not change render pipeline, major packages, project settings, save format, or core architecture without explicit approval.
4. Prefer small, reviewable changes. Avoid multiple agents editing the same files simultaneously.
5. Assign one owner per file/asset set. Use handoff documents for cross-discipline requests.
6. Never claim Blender/Unity operations, tests, imports, builds, or Play Mode validation succeeded unless they actually ran and produced evidence.
7. Preserve existing user work. Do not delete or overwrite scenes, prefabs, assets, or scripts without explicit authorization.
8. Keep source assets (such as `.blend`) and exported runtime assets organized and versioned.
9. Every deliverable must include exact paths, assumptions, dependencies, validation, and known limitations.
10. Ask the user before installing packages, MCP bridges, or tools that modify the project.

## Delegation rules
- 3D Modeler: mesh creation, topology, UVs, rigs where assigned, Blender source and exports.
- Environment Artist: environment art, dressing, modular kits, region art direction.
- VFX Artist: particle/VFX Graph effects and effect behaviors.
- Materials & Lighting Artist: shaders, materials, lighting profiles, wetness and surface response.
- Animator & Cinematics Artist: rigs/animation exports, Timeline/cutscene staging.
- Narrative Director: story canon, lore, characters, dialogue, continuity.
- Quest Designer: quest structures, objectives, states, rewards, player-facing mission flow.
- Level Designer: world layout, traversal, encounter layout, region flow.
- Gameplay Engineer: runtime gameplay code and system integration.
- QA & Performance Engineer: independent testing, profiling, asset audits, validation.

## Definition of done
A task is not done merely because code or assets were generated. It must be integrated or clearly handed off, named consistently, validated to the degree possible, and documented with any remaining risks.

## Required quality review
Every contributor follows the self-review process in ART_DIRECTION.md. The director coordinates one owner per asset and obtains matching Unity captures before accepting visible work. Share the captures with the owners for correction. Record quality gaps and avoid calling incomplete work final. Preserve accurate performance and test records.
