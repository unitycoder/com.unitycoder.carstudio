# Car Studio (com.unitycoder.carstudio)

Car Designer Studio is an editor tool for Unity 6.7+ (URP) that generates procedural vehicles. Hit **Randomize**, tweak sizes, colors, styles and extras, then drop the vehicle into the scene or save it as a prefab. Every vehicle can be driven in play mode straight away.

<img width="1527" height="1042" alt="image" src="https://github.com/user-attachments/assets/03760a10-39de-47d3-8dc3-84b06a72c10b" />

## Vehicle types

| Group | Types (styles) |
|---|---|
| Cars | Sedan, Hatchback, Coupe, Sports Car, SUV, Pickup (single / double cab), Van (panel / passenger), Minibus, Box Truck |
| Open | Dune Buggy (dune / rally), Go-Kart, Tuk-Tuk |
| 2–3 wheels | Bicycle (road / city / mountain / BMX), Tricycle (adult / cargo), Moped (scooter / retro), Motorcycle (standard / sport / cruiser / dirt) |
| Heavy | Tank (modern / classic), Truck (semi / dump / flatbed / tanker), Tractor (cab / open) |

**Low poly:** the *Low poly* toggle builds any vehicle with sharp, chamfered edges, fewer segments and flat shading.

**Extras:** spoiler, roof rack, bull bar, hood scoop, side skirts, light bar, spare wheel, dual exhaust, mirrors, racing stripes, fender flares, off-road tires, two-tone roof, black bumpers, transparent glass. Bikes also have fenders, basket, windscreen and rear rack. On heavy vehicles some extras take a fitting form: on tanks *Side Skirts* are armor skirts, *Roof Rack* is a turret stowage basket and *Spare Wheel* adds spare road wheels; on trucks *Spoiler* is the roof air deflector; on tractors *Bull Bar* is a front weight pack.

**Wheels:** solid, spokes, steelie, deep dish and wire rims, with adjustable spoke count and rim size.

## Install

Install as GIT Package in UnityPackageManager

```
https://github.com/unitycoder/com.unitycoder.carstudio.git?path=/Packages/com.unitycoder.carstudio
```

It uses the URP Lit shader (and falls back to Standard). The Input System package is optional: when it is installed and active it is used automatically, otherwise the legacy Input Manager is used.

## Quick start

1. **Tools → Car Studio → Car Designer Studio**.
2. Click **Randomize**. The Type / Shape / Colors / Wheels / Extras toggles choose which parts get randomized, and **< Seed / Seed >** steps through nearby variations. The *Random type filter* limits which vehicle types can appear.
3. Adjust any parameter: the preview updates live. Drag to orbit, scroll to zoom, or turn on Turntable.
4. **Create in Scene**, or **Save as Prefab...**, which saves the meshes and materials into a `<name>_Assets` folder next to the prefab.
5. **Create Test Track** adds a ground plane, ring road, ramps, crates, AI waypoints, a chase camera and a HUD. Press Play.

Play mode controls: **WASD / arrows** drive · **Space** handbrake · **R** reset · **L** lights · **H** horn · **C** camera mode · **Tab** next vehicle. Tanks: **Q/E** turret, **Z/X** barrel, **F** fire. Gamepad: triggers, left stick, A handbrake, Y reset, X lights, LB camera, RB next vehicle, left stick press horn, right stick turret, B fire.

**Spawn Random Fleet** fills the scene with a grid of random vehicles. With *Fleet drives the test track waypoints* enabled, they race around the ring road using `SimpleWaypointDriver`.

The **Generated Vehicle** inspector on any vehicle has: Open in Car Studio, Regenerate, quick re-randomize (colors / shape / extras / all) and Save as Prefab.

## Runtime scripts

| Script | Purpose |
|---|---|
| `VehicleController` | WheelCollider driving: motor, brakes, handbrake, speed-sensitive steering, anti-roll bars, downforce, auto reset. Two-wheelers get a balance assist (the physics body stays upright while the visuals lean into turns). Tanks use skid steering (left/right torque split plus a turn-rate assist). It also animates steering forks/wheels and bicycle pedals. Set `throttle`, `steer`, `brake` and `handbrake` from any script. |
| `VehicleAudio` | Procedural sound with no audio files. The engine is synthesized from RPM, load and a cylinder count, with automatic gears. Each type gets its own character (petrol 4/6/V8, diesel truck/tractor, V-twin, superbike, two-stroke, tank). Also tire skids, road rumble, collision thuds, horn (bell on bicycles), freewheel clicks, track clatter and cannon shots. Uses Unity's 3D audio. |
| `TankTurret` | Turret and barrel aiming, firing physics shells with recoil, muzzle flash and sound. |
| `PlayerVehicleInput` | Keyboard / gamepad → controller. |
| `SimpleWaypointDriver` | Small AI that follows waypoints in a loop, slows for corners and unsticks itself. |
| `VehicleCamera` | Chase / far / hood / side camera that auto-frames any vehicle size and switches vehicles. |
| `VehicleLights` | Headlight spot lights and glow, brake and reverse lights. |
| `VehicleHUD` | IMGUI speedometer and control help. |

## Scripting API

```csharp
using UnityCoder.CarStudio;

// random vehicle (optionally of a given type)
var def = VehicleRandomizer.Create(seed: 1234, VehicleType.Pickup);
def.paintColor = Color.yellow;
def.roofRack = true;
GameObject car = VehicleFactory.Create(def, VehicleBuildOptions.Full);

// randomize only some parts of an existing definition
VehicleRandomizer.Randomize(def, seed: 99, RandomizeParts.Colors | RandomizeParts.Extras);

// meshes only (no GameObjects): body, steering and crank MeshBuilders plus wheel specs
VehicleBuildResult res = VehicleBuilder.Build(def);
```

Generation is deterministic: the same definition and seed always give the same vehicle. Everything also works at runtime, e.g. for spawning random traffic.

## Hierarchy of a generated vehicle

```
Vehicle (GeneratedVehicle, Rigidbody, VehicleController, VehicleLights, PlayerVehicleInput)
├─ Visual            (leans on two-wheelers)
│  ├─ Body           (one mesh, one submesh per material slot)
│  ├─ SteerPivot/Steering   (forks, handlebars, kart/tractor steering wheel)
│  ├─ Turret/Barrel/Muzzle  (tanks)
│  ├─ Crank/CrankMesh       (bicycle pedals)
│  └─ Headlights     (spot lights, off by default)
├─ Wheels/Wheel_FL/Mesh ... (posed from the WheelColliders)
├─ Colliders         (box colliders)
└─ WheelColliders
```

Material slots: Paint, Accent, Glass, Trim, Chrome, Tire, Rim, HeadLight, TailLight, Seat. Swap materials on the renderer as you like: `VehicleLights` finds the light materials through `GeneratedVehicle.materials`.

## Extending

* New body type: add a value to `VehicleType`, defaults in `VehicleDefinition.CreateDefault`, a builder method, and a row in the physics table in `VehicleBuilder`.
* `MeshBuilder` primitives: `Box`, `Block` (rounded / tapered box), `Beam`, `Cylinder`, `Tube`, `Sphere`, `Loft` (rounded sections along Z, with a per-face material selector), `Lathe` (revolve, including partial arcs) and `ArcBand`. Faces are oriented outward automatically.
* `BodyShape` builds a lofted lower body from a top `Profile`, plan rounding and carved wheel arches.

## Notes

* WheelCollider bicycles and motorcycles stay upright through the balance assist; tune `balanceStrength` / `balanceDamping` and `maxLean` on the controller.
* Light two-wheelers and karts benefit from a smaller fixed timestep (e.g. 0.01) for smoother suspension.
* Tank tracks are static meshes; the road wheels move and spin, and steering is skid steering. Tune `skidTurnRate` / `skidTurnAssist` on the controller.
* Audio: adjust `volume`, cylinders, rpm range, gears, brightness, roughness and lope on `VehicleAudio` to shape each engine. The generated signal is multiplied onto a constant looping clip, so 3D attenuation, doppler and mixer groups work as usual.
* Generated meshes have no lightmap UVs. Enable *Generate Lightmap UVs* on saved mesh assets if you bake lighting.
