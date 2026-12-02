# Question bank

## OpenGL and shaders

**What is OpenGL?** A graphics API to send vertex data and shaders to the GPU and draw primitives. We use 3.3 core through OpenTK.

**What is the rendering pipeline?** Vertex data -> vertex shader -> primitive assembly -> rasterisation -> fragment shader -> blending -> framebuffer.

**VBO and VAO?** VBO stores vertices on the GPU. VAO stores how the attributes are laid out so one bind sets everything up (`Renderer` constructor).

**What is a vertex? A primitive?** A vertex is a point with attributes (here position and colour). A primitive is what the GPU builds from vertices: point, line, triangle, strip, fan, loop.

**What does the vertex shader do here?** Multiplies the position by model, view and projection and passes the colour on (`basic.vert`).

**And the fragment shader?** Outputs the final colour. It multiplies alpha by `uAlpha` and makes points round (`basic.frag`).

**Why shaders?** Modern OpenGL has no fixed pipeline. Shaders give full control and run in parallel on the GPU.

**What are uniforms?** Per-draw constants such as matrices. Set with `Shader.SetMatrix4/SetFloat/SetInt`.

**How do vertex colours work?** Each vertex has a colour. The rasteriser interpolates it across the primitive, so the glow circle goes from opaque in the centre to transparent at the edge.

## Transformations

**Translation, rotation, scaling?** Move, turn around the origin, resize around the origin.

**Reflection? Shearing?** Reflection is scale by -1 (mirror). Shear slants: `x' = x + k*y`.

**What is a transformation matrix?** A 4x4 matrix that encodes a transform. Multiplying matrices combines transforms.

**Why does order matter?** Matrix multiplication is not commutative. `Scale * Translation` scales then moves; the reverse would move first and scale the offset too.

**Which convention do you use?** OpenTK row vectors: `v * A * B` applies A first. The shader is written the same way.

## Animation and architecture

**What is deltaTime?** Time since the last frame. We use `x += speed * dt` so speed does not depend on the frame rate.

**How do packets move and why different speeds?** `progress += speed * dt / length`; `position = lerp(a, b, progress)`. The speed comes from the packet type with a small random factor.

**Update vs render?** Update changes the game state with dt. Render only reads state and draws.

**Why classes?** One job each: `PacketManager` moves packets, `ThreatManager` runs threats, `Renderer` talks to OpenGL, `Mission` decides win/lose.

**What does the Renderer do?** Owns shader, VAO and VBO, batches vertices, sets view/clip/blend state, draws.

**How does mouse picking work?** Window pixel -> virtual 1600x900 (undo letterbox) -> world (inverse of the camera view) -> `PointInCircle` on each node and packet (`InteractionManager`).

**Collision detection?** Circle-circle for packets touching the firewall shield. Point-in-circle for picking.

## Gameplay

**How is a node isolated?** All its links are set to Disabled, state = Isolated, its threats = Contained. Packets on those links are dropped next tick (`SimulationManager.Isolate`).

**How does scanning work?** A 2.5 s timed action. When it finishes the node is marked scanned and hidden threats on it become Detected.

**How is a threat simulated?** A `Threat` object with a type, severity and target. Internal ones start on a timer, external ones when a wave packet arrives. It drains health, may spread, and shows warnings after a delay.

**How is mission success decided?** Each `Mission` has objectives. Win when all required ones are complete. Fail when the Core is lost, network health collapses or time runs out.

## Practical exercises (with solutions)

1. **Make packets slower.** In `PacketManager.BaseSpeed` lower the numbers, e.g. Normal 130 -> 80.
2. **Change a packet colour.** `ColorPalette.ForPacket`: change `PacketType.Normal => Cyan` to `Green`.
3. **Add a node.** In `NetworkFactory.CreateStandard` add `g.AddNode("WS-E", NodeType.Workstation, new Vector2(550, 520), ZoneType.Dmz)` and `g.Connect(gw.Id, ws.Id)`.
4. **Add a connection.** `g.Connect(a.Id, b.Id)` in the factory. It appears automatically.
5. **Add a primitive use.** In `NetworkSceneRenderer.DrawNode` call `_s.Star(0, -r - 40, 8, 4, 5, t, ColorPalette.Gold)` to draw a spinning star (triangle fan).
6. **Change a transformation.** In `DrawNode` change the pulse `0.03f` to `0.1f` for a stronger pulse, or add `Transform.Shear(0.3f, 0)` to the pushed matrix.
7. **Add a keyboard control.** In `GameplayScreen.Update` add `if (input.KeyPressed(Keys.H)) _camera.Reset();`.
8. **Change a mission objective.** In `Mission01` change `ProtectSeconds` to 60.
9. **Add a particle effect.** In `EffectsManager.Handle` add a case, e.g. for `NodeSelected` call `Burst(pos, 12, 40, 100, 0.5f, 2.5f, ColorPalette.Cyan)`.
