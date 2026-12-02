# Requirements checklist

Status meanings: **Implemented** = code is written. **Tested (headless)** = covered by `NEXUS.SelfTests` or the
headless UI run (see `Testing.md`). **Verify on GPU** = the drawing result must be looked at on a real machine.
Nothing is marked "Verified" here, because that needs a person to run the game and see it.

## Mandatory

| # | Requirement | Where | How it is demonstrated | Status |
|---|---|---|---|---|
| 1 | At least 4 primitive types | `Graphics/PrimitiveRenderer.cs`, see table below | All 7 types are on screen | Implemented, verify on GPU |
| 2 | Line, circle, ellipse functions | `Graphics/ShapeRenderer.cs`: `Line`, `Circle`, `Ellipse` | Connections, nodes, database cylinder | Implemented, verify on GPU |
| 3 | Vertex colours, vertex + fragment shader | `Graphics/Vertex.cs`, `Shader.cs`, `Assets/Shaders/basic.*` | Gradients, glows, fading trails | Implemented, verify on GPU |
| 4 | 4+ transformations in the vertex shader | `Graphics/Transform.cs`, `basic.vert` (`uModel * uView * uProjection`) | See table below | Implemented, matrix maths tested headless |
| 5 | deltaTime animation | `SimulationManager.Update`, `ParticleSystem.Update`, UI timers | Packets, pulses, rings, particles, scan | Tested (headless): timers give the same result at 30 and 144 fps |
| 6 | 3+ controls that change state | `Input/InteractionManager.cs`, `UI/GameplayScreen.cs` | Select, scan, isolate, restore, firewall, secure link, pause, restart, zoom | Tested (headless) |
| 7 | 6+ scene objects, 3+ at different speeds | `NetworkSceneRenderer*.cs`, `BackgroundRenderer.cs` | Table below | Implemented, verify on GPU |
| 8 | Classes and functions | Whole solution | See `Architecture.md` | Done |
| 9 | 2+ creative features | Table below | | Implemented |
| 10 | GitHub ready | `.gitignore`, `README.md`, folder layout | Commit history must come from the team | Partly (history is yours) |

### Primitive types (requirement 1)

| Primitive | Method | Used for |
|---|---|---|
| `GL_POINTS` | `PrimitiveRenderer.Points` | Background dust, particles, menu constellation |
| `GL_LINES` | `PrimitiveRenderer.Lines` | Grids, link core line, workstation scan lines, threat spikes |
| `GL_LINE_STRIP` | `LineStrip` | Packet trails, traffic chart |
| `GL_LINE_LOOP` | `LineLoop` | Node outlines (hexagon, shield, circle, ellipse loops) |
| `GL_TRIANGLES` | `Triangles` | Thick lines, rectangles, text, dashed rings |
| `GL_TRIANGLE_STRIP` | `TriangleStrip` | Rings and arcs (health ring), rounded outlines, chart fill |
| `GL_TRIANGLE_FAN` | `TriangleFan` | Filled circles, glows, hexagons, rounded panels, stars |

### Transformations (requirement 4)

All are matrices from `Transform.cs`, multiplied on the GPU. OpenTK uses row vectors, so `v * A * B` means A is
applied first.

| Transformation | Example |
|---|---|
| Translation | Node placement `Scale * Translation`; the whole background grid scrolls by a translation matrix |
| Rotation | Core inner triangle, router arrows, dashed rings, radar sweep |
| Scaling | Node pulse, selection brackets shrinking in |
| Reflection | `CornerBrackets` draws one bracket and mirrors it into the other three corners; mirrored chevrons next to nodes |
| Shearing | `SlantedBar`: slanted stripes in the top bar and menu |

Packet positions are computed on the CPU (they follow the links), but node, ring, grid and ornament motion
is done with matrices.

### Scene objects and speeds (requirement 7)

Core server (pulse 2.2 rad/s, orbiting satellites), firewall (rotating plates, 0.6 rad/s), router (arrows,
0.6 rad/s), database (storage bar), gateway (scan beam, 2 rad/s), external network (spinning globe),
packets (130 to 230 units/s depending on type), background grid (8 units/s), dust (6 to 18 units/s), scan band
(70 units/s), particles and shock waves.

### Creative features (requirement 9)

Firewall that overloads under attack, energy budget, hidden infections that spread, packet inspection
mini-game, glitch logo, radar scan, shock waves and particle bursts on every event, threat that can be stopped
by securing a link, bot-tested missions.

## Bonus

| Bonus | Status | Where |
|---|---|---|
| A. Hierarchical animation | Implemented | `SceneNode` in `Transform.cs`. Core satellites (orbit > satellite > moon), firewall plates (root > arm > plate > LED), scan radar (sweep > blip) |
| B. Particle system | Implemented | `Effects/ParticleSystem.cs`, `EffectsManager.cs` |
| C. Collision detection | Implemented, tested | `Collision.cs`. Point-in-circle for picking, circle-circle for packets hitting the firewall shield (`PacketManager.Update`) |
| D. Dashboard | Implemented | `UI/Hud.cs` `DrawDashboard`, values from the live simulation |
| E. Missions and scoring | Implemented, tested | `Gameplay/*`, result screen with stars |
| F. Smooth transitions | Implemented | `Core/SceneManager.cs` fades, entrance animations |
| G. Dynamic events | Implemented | `NetworkEvent`, `ThreatManager` |
| H. Zoom and pan | Implemented, maths tested | `Camera2D.cs`, `InteractionManager.cs` |
| I. Sound | Implemented, tested headless, listen on a real machine | `NEXUS.Logic/Audio/*` (synth, two music tracks, 22 effects), `NEXUS/Audio/AudioOutput.cs` (NAudio). Volume settings and mute |
