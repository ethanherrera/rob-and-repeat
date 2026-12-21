# Corner shop office with Robme D-90

Use this variant in place of the small-safe office. The 3.6 m square room has 30 modules and no stand. Place BackOfficeLarge at (4.08, 0, 4.90) in the proposed shop layout. Parent the existing SafeLarge resource at local (1.02, 0, 3.08) with identity rotation and unit scale. The safe stays separate for interaction. The store wall opening is preview-only.

From the art root run blender -b --factory-startup -P ArtSource/BackOfficeLarge/office.py. Put CornerShop.fbx and SafeLarge.fbx in Builds/BackOfficeLarge/Checks. Run blender -b --factory-startup -P ArtSource/BackOfficeLarge/preview.py -- --verify then repeat replacing --verify with Office LargeSafe SafeOpen Doorway Plan Cutaway and separately Scale. Run python3 ArtSource/BackOfficeLarge/boards.py with rsvg-convert installed.
