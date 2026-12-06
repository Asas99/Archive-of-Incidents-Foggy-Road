# Shop convex security mirror

The original Capsule inside the Weathered Shield frame is the reflective inset.
Its mesh, collider, transform and frame are preserved. Its new material uses
smooth convex optical normals instead of the almost flat normals of the squashed capsule.

- Static fallback: ShopMirrorReflection.exr, a local 512 px HDR cubemap.
- Live: StationConvexMirror captures a local 256 px HDR cubemap while the gameplay
  Camera can see the front of the mirror and is within 22 metres.
- IndividualFaces time slicing spreads capture work across frames. Refresh requests
  are at least 0.35 seconds apart; a new request waits for the previous one to finish.
- Capture range is 32 metres, with 22 metre shadows. UI, distant mountains and the
  mirror inset itself are excluded. The inset alone uses previously unused layer 31;
  keep that layer excluded from its capture mask to avoid recursive reflections.
- The probe's influence volume is only 1 mm; other room materials retain their
  existing reflection setup. The mirror samples the cubemap explicitly.
- The assigned viewer is the actual gameplay camera named Camera under oyuncu.
  The project's disabled Main Camera is not the gameplay viewer.
- Baked and live cubemaps use their own HDR decode metadata. Keep this metadata
  in sync if rebaking or changing texture import settings.
- If the mirror is moved, update capturePosition and rebake the fallback from
  just in front of the inset. The original material and scene are backed up under
  Recovery/StationMirror_20261206.

Tools/ValidateStationMirror.cs runs in Play Mode. It verifies a temporary object
appears in the sampled live cubemap, disappears when removed, and that captures
stop out of view / outside range and resume on approach. It cleans up its objects
and restores the player camera and movement. Results are in the Recovery folder.
