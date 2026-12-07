# Changelog

## [1.1.0] - 2026-12-07
### Added
- Low poly option: chamfered edges, fewer segments, flat shading.
- New types: Tank (modern / classic) with tracks, rotating turret and barrel; Truck (semi / dump / flatbed / tanker); Tractor (cab / open).
- Skid steering in VehicleController; TankTurret script (aim, fire shells, recoil, muzzle flash).
- VehicleAudio: procedural engine, skid, road, impact, horn / bicycle bell, freewheel, track and cannon sounds.
- Horn (H), turret (Q/E, Z/X) and fire (F) inputs; tooltips on randomize controls.
### Changed
- Window is titled "Car Designer Studio" (menu: Tools > Car Studio > Car Designer Studio); removed the duplicate in-window title.

## [1.0.0] - 2026-12-07
### Added
- Car Studio editor window with live preview, seeded randomize (type / shape / colors / wheels / extras), type filter and per-category parameters.
- 16 procedural vehicle types with style variants, 5 rim styles and 20+ extras.
- Create in scene, update selected, save as prefab (meshes and materials saved as assets), copy/paste JSON definitions.
- Random fleet spawner and a test track (ring road, ramps, crates, AI waypoints, camera, HUD).
- Runtime scripts: VehicleController (WheelCollider, balance assist and lean for two-wheelers), PlayerVehicleInput (Input System or legacy), VehicleCamera, VehicleLights, VehicleHUD, SimpleWaypointDriver.
