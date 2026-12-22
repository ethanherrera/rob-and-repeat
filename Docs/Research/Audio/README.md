# Combat audio

**2026-12-21 · Audibility risk, listening check pending**

[Unity linear rolloff](https://docs.unity3d.com/6000.0/Documentation/ScriptReference/AudioSource-maxDistance.html)
reaches silence at maximum distance. [SpatialSound](../../../Assets/Robbery/SpatialSound.cs)
defaults to 8 m. [Cop shots](../../../Assets/Robbery/Store.Lethal.cs) use that
world route. A cop in the 12 m benchmark may be inaudible despite having
a clear shot. This is a code finding. No listening test was performed.

Compare gunfire at 5, 8, 12 and 25 m with music and effects at default levels.
Try a gunshot-specific falloff before sourcing another clip. Keep reloads
local and player hit feedback centered. Check two shooters, mute controls,
pause and results. Do not use audible distance to decide what NPCs perceive.
