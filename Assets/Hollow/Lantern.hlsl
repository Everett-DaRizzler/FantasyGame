#ifndef EMBERMERE_LANTERN_INCLUDED
#define EMBERMERE_LANTERN_INCLUDED
// Soften the visible wick as it shrinks on screen. Only the lamp's own
// emission changes. Scene lights, exposure and the fog pass stay independent.
float WickVisibility(float3 world)
{
    float3 offset = world - _WorldSpaceCameraPos;
    return .16 + .84 / (1.0 + .075 * dot(offset, offset));
}
#endif
