# Architecture

## Two projects

* `NEXUS.Logic` has no OpenGL. It holds the data and the rules.
* `NEXUS` is the OpenTK app. It draws that data and sends the player's commands back.

This gives a clean split between network data, simulation, gameplay, rendering, input, UI and effects,
and lets us test the rules without a window.

## Data flow

```
Mouse / keyboard
   -> InputManager (virtual 1600x900 coordinates)
   -> InteractionManager / GameplayScreen
   -> GameController  (commands: select, scan, isolate, ...)
   -> SimulationManager.Update(dt)
        TimedActions -> ThreatManager -> PacketManager -> ambient traffic -> firewalls -> nodes -> energy
   -> Mission.Update(dt)      objectives, scripted threats, win/fail
   -> events: log, ScoreManager, Mission.OnEvent, EffectsManager
   -> Render: background -> network (through Camera2D) -> effects -> HUD
```

Rendering only reads state. Nothing in a `Draw` method changes the simulation.

## Main classes

| Area | Classes |
|---|---|
| Network | `NetworkGraph`, `NetworkNode`, `NetworkConnection`, `NetworkFactory` |
| Simulation | `SimulationManager`, `PacketManager` (pool of 256), `Packet`, `ThreatManager`, `Threat`, `NetworkEvent` |
| Gameplay | `GameController`, `Mission` + `Mission01..03`, `Objective`, `ScoreManager`, `ProgressStore` |
| Graphics | `Renderer` (batching, VAO/VBO), `Shader`, `PrimitiveRenderer`, `ShapeRenderer`, `TextRenderer`, `Transform` / `MatrixStack` / `SceneNode`, `Camera2D`, `NetworkSceneRenderer`, `BackgroundRenderer` |
| UI | `SceneManager`, `Screen` classes, `Hud`, panels, `Button`, `Ui` |
| Effects | `ParticleSystem`, `EffectsManager` |

## Audio

`NEXUS.Logic/Audio` is a small real-time synthesizer with no platform code: `AudioEngine.Render(buffer, offset, frames)`
fills stereo float samples. Building blocks: polyBLEP oscillators, a state-variable filter, ping-pong delay, Freeverb-style
reverb (`Dsp.cs`), instruments (`Instruments.cs`), a 16th-note step sequencer with two tracks (`MusicTracks.cs`) and
synthesised effects (`Sfx.cs`). The game track mixes layers according to an intensity value (0..1) taken from the
threat level, and the kick ducks the pad (side-chain feel). `NEXUS/Audio/AudioOutput.cs` sends the samples to the
sound card with NAudio on its own thread. Game code only calls `AudioService.Play(Sfx.X)` or sets the track and
intensity, so audio failures never affect the game.

## Rules in short

* Scan takes 2.5 s, costs 5 energy, reveals hidden threats and node info.
* Isolate disables every link of a node and contains its threats. The Core cannot be isolated.
  Isolating a clean node costs points.
* Restore needs an isolated (or offline) node, takes 5 s, repairs it and reconnects links whose other end is healthy.
  The Core can be restored in an emergency when compromised (8 s, 25 energy).
* The firewall blocks hostile packets when they touch its shield circle. Each block adds load. At 100 it
  overloads for 7 s. Toggling it resets it. It costs 0.5 energy per second while on.
* A secured link blocks hostile packets entering it.
* Energy regenerates 2 per second, up to 100.
* External attacks are waves of threat packets. If one reaches its target the threat starts.
  Internal threats start on a timer. Malware spreads to a neighbour unless blocked by a firewall or a secured link.

## Render details

* One shader, one VAO, one streaming VBO, created once. Per draw we upload vertices with `BufferData`.
* Triangles, lines and points with the same model matrix are merged into one draw call.
* Virtual screen is 1600x900. The viewport is letterboxed so nothing is stretched. Mouse positions are
  converted back with `UiLayout.WindowToVirtual`.
* `Camera2D.View = Translate(-camera) * Scale(zoom) * Translate(viewport centre)`.
* Text is a 5x7 bitmap font stored as data and drawn as merged rectangles.

## Choice of OpenGL version

3.3 core: it has everything we need (VAO, VBO, GLSL 330) and runs on almost every laptop.
No fixed-function calls (`glBegin`, matrix stack) are used.
