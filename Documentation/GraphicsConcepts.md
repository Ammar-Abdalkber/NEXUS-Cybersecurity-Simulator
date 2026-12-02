# Graphics concepts (for the discussion)

Each item: what it is, where it is in the code.

**Rendering pipeline.** Vertices go to the vertex shader (positions are transformed), then the GPU assembles
primitives and rasterises them into fragments, then the fragment shader gives each fragment a colour, then blending
writes it to the screen. Our shaders: `Assets/Shaders/basic.vert` and `basic.frag`.

**VAO / VBO.** The VBO is a GPU buffer holding vertices (`Renderer`: `GL.GenBuffer`, `BufferData`). The VAO remembers
how to read that buffer: attribute 0 = position (2 floats), attribute 1 = colour (4 floats), stride 24 bytes.
We create them once and refill the VBO each draw.

**Vertex and vertex colour.** `Vertex` = x, y, r, g, b, a. The colour is interpolated between vertices, which is how
glows, gradients and fading trails are made (for example `ShapeRenderer.Glow`: opaque centre, transparent edge).

**Primitive types.** See the table in `RequirementsChecklist.md`.

**Circle and ellipse.** A triangle fan: centre vertex, then points `(cx + r cos a, cy + r sin a)` around the angle.
Ellipse uses `rx` and `ry`. Outlines use a line loop or a triangle strip between two radii.

**Uniforms.** Values the same for the whole draw call: matrices, point size, global alpha.

**Transformation matrices.** 4x4 matrices that move, rotate, scale, mirror or shear points. We use OpenTK's row-vector
convention, so a point is transformed as `v * Model * View * Projection`.

* Model: object space to world (node pulse, rotation, placement).
* View: world to screen (camera pan and zoom).
* Projection: orthographic, maps 0..1600 x 0..900 to clip space.

**Order matters.** `Scale * Translation` scales around the origin and then moves. `Translation * Scale` would also
move the object further away. Rotation about a point: `Translate(-p) * Rotate * Translate(p)`.

**Reflection.** Scale by -1 on an axis (`Transform.Reflection`). Used to mirror corner brackets.
**Shearing.** `x' = x + k*y` (`Transform.Shear`). Used for slanted bars.

**deltaTime.** The seconds since the previous frame. Movement is `speed * dt`, so speed is the same at 30 or 144 fps.
We clamp it to 0.1 s so a stall cannot cause a jump.

**Packet movement.** Each packet has a path (list of node ids), a segment index and a progress 0..1.
`progress += speed * dt / segmentLength` and `position = lerp(from, to, progress)`. Speed depends on the type
and has a random +-15%.

**Collision detection.** Circle-circle: `distance^2 <= (r1 + r2)^2`. Used when a hostile packet touches a firewall
shield. Point-in-circle is used for picking.

**Mouse picking.** Window pixels -> virtual coordinates (remove letterbox) -> world coordinates (`Camera2D.ScreenToWorld`,
the inverse of the view matrix) -> point-in-circle against each node and packet.

**Hierarchical animation.** `SceneNode` has a local transform and children. Drawing pushes the local matrix on the
`MatrixStack` (`local * parent`), so a child moves with its parent and adds its own motion.

**Particle system.** A pool of structs (position, velocity, life, size, colour). Each update: `pos += vel * dt`,
drag, `life -= dt`, swap-remove when dead. Alpha is `life / maxLife`. Drawn as round points with additive blending.

**Blending.** `src.rgb * src.a + dst.rgb * (1 - src.a)` for normal transparency. Additive (`One`) is used for glows.

**Update vs render.** Update changes state using dt. Render only reads state and issues draw calls.
