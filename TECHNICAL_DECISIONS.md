# Technical Decisions Register

Record decisions here before major implementation. Include date, owner, options considered, reason, consequences, and migration cost.

| Decision | Status | Owner | Notes |
|---|---|---|---|
| Unity version | Open | Parent | Inspect existing project first. |
| Render pipeline (URP/HDRP) | Open | Parent + Materials/VFX | Choose based on target hardware and visual requirements. |
| Target platform and minimum specs | Open | User | Drives lighting, VFX, streaming, texture and LOD budgets. |
| Third-person camera design | Open | Gameplay + Level Design | Prototype distance, shoulder offset, rotation, zoom, collision, lock-on, and occlusion. |
| Blender ↔ Unity export standard | Open | 3D Modeler | Define units, axes, scale, naming, FBX settings, materials. |
| Asset naming and folder conventions | Open | Parent | Apply consistently. |
| World streaming approach | Open | Gameplay Engineer | Defer until region prototype establishes scale. |
| Version control / large files | Open | Parent | Decide Git LFS or equivalent for large binary assets. |
| Unity MCP provider | Open | User + Parent | Detect existing setup before adding one. |
| Blender automation method | Open | User + Parent | Start with bpy scripts; add one MCP bridge if needed. |

## Provisional performance principles
- Define texture resolution tiers rather than using maximum resolution everywhere.
- Use LODs for repeated or distant geometry where useful.
- Limit transparent particle overdraw and full-screen effects.
- Use GPU instancing or batching for repeated environment assets where appropriate.
- Establish per-region budgets for visible lights, shadow casters, particles, decals, and materials.
- Profile a representative worst-case combat/weather scene early.

## 15 December 2026 — Visual target
Owner is the project director. The approved Embermere illustrations set a hyperrealistic, high-definition target. Keep the existing URP project and revise assets in stages. Review close and distant results and profile representative shots before accepting optimizations. Earlier prototype geometry may still need replacement. Reverting the art direction would require a new reference review and coordinated asset changes.
