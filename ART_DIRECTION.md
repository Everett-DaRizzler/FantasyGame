# Art Direction — Environment, Atmosphere, and Camera

## Core feeling
The world should make players want to stop moving and look around. It should feel expansive, beautiful, tactile, and atmospheric. A location can be peaceful and welcoming while still hinting at ancient danger or mystery.

## Camera
- Third-person perspective, not isometric.
- Preserve the player's connection to the character while allowing the environment to dominate the frame at scenic moments.
- Keep sky, cloud formations, distant mountains, and the horizon visible whenever the terrain and camera angle allow.
- Support both close exploration and broad landscape appreciation.
- Camera behavior must not compromise combat visibility or navigation.

## Landscape composition
- Use strong foreground, middle-ground, and background layers.
- Build memorable silhouettes: ridgelines, cliffs, peaks, tree lines, towers, bridges, and settlement clusters.
- Use winding rivers, lakes, paths, meadows, terraces, forests, and elevation changes to guide exploration.
- Create visual destinations that can be recognized from a distance.
- Use atmospheric perspective to make faraway terrain progressively softer, cooler, and less detailed.
- Avoid filling every space with objects. Preserve open views and breathing room.

## Natural environment palette
- Rich but controlled greens, varied foliage hues, cool mountain shadows, clear water, earth tones, and natural stone.
- The world should not be uniformly saturated. Use lighting, season, altitude, weather, and biome to create variation.
- Include warm human details such as windows, lanterns, smoke, paths, fences, gardens, and small settlements.

## Atmosphere and weather
- Daylight: convincing sky, cloud depth, sun direction, soft atmospheric haze, and readable shadows.
- Night: dark blue/teal sky, stars where appropriate, restrained moonlight, distant warm settlement lights, and carefully preserved silhouettes.
- Rain: visible depth and direction, surface impacts, wet material response, puddle formation, ripples, and localized splashes.
- Fog: use it to create depth and mood, not to hide poor composition.
- Weather should vary by region and should transition smoothly where technically appropriate.

## Water
- Lakes and rivers should feel integrated into terrain, with shorelines, depth/color variation, reflections, ripples, and appropriate foam or disturbance.
- Puddles should appear in plausible low points and respond to rain.
- Water should be visually rich without demanding expensive effects everywhere.

## Geometry and detail
- Aim for photographic realism. Use high-definition models, realistic anatomy, fine edge profiles, surface relief and scale-correct material response.
- Resolve detail across characters, architecture, props, terrain, water and vegetation. Match the amount of geometric and surface detail to the closest intended view.
- Check microdetail for aliasing, visible tiling and loss of definition during movement.
- Use modular kits where they improve reuse, but vary composition to avoid repetition.

## Region identity
Every region needs its own:
- Primary and secondary palette.
- Terrain and geological identity.
- Vegetation and settlement/architecture language.
- Signature landmark silhouette.
- Weather and time-of-day character.
- Soundscape direction.
- Distinctive VFX/material treatment.
- Emotional identity (peaceful, eerie, oppressive, wondrous, desolate, etc.).

## Reference use
See `ENVIRONMENT_REFERENCE_GUIDE.md` and `REFERENCE_BOARD/`. The supplied photographs are inspiration for landscape composition, lighting, atmosphere, and emotional tone. Do not reproduce exact buildings, villages, or geographic arrangements.

## Embermere visual acceptance

Use the approved stills in `REFERENCE_BOARD/Embermere/`. Compare the same location, time, weather and camera height. Keep individual objects legible against the landscape. Resolve worn edges, moisture, gravity, contact shadows, realistic proportions and small material variations. A high vertex count or a larger image alone cannot establish realism.

1. Capture the current scene before editing. Pick the closest reference and identify what breaks the illusion.
2. Fix the source geometry, material, placement, lighting or motion. Keep collision geometry invisible. Use distance variants and instancing only after checking transitions at gameplay speed.
3. Inspect close, gameplay and distant views at full output resolution. Check daylight, wet weather and night where relevant. Verify both stills and motion for animation or time-dependent effects. Revisit interaction and collision after changes.
4. Compare the result, correct visible defects and rerun the checks. Attach the evidence, hardware, limitations and unresolved differences to the handoff. Pending or failed checks stay open until independently verified.

The morning wharf and midnight wharf should read as the same place. Preserve subdued lanterns in dense fog, bright open birch woods, cold damp fir forests and snow above the cloud deck. Keep the traveler recognizable by a pale horsehair crest, weathered steel plates, linen cowl, blue sash and quilted skirt. The fishing town pairs steep slate gables and carved wood with sheltered amber lamps and shop signs along twin timber quays. The forest guardian should feel physically present among the wet rocks.
