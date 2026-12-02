# NEXUS - Project report (2 to 3 pages)

Fill in the team table and add screenshots. The text below matches what the code does.

**1. Title.** NEXUS - Cybersecurity Network Defense Simulator

**2. Team.** | Name | ID | Contribution |

**3. Abstract.** NEXUS is an interactive 2D simulation built with C#, OpenTK and OpenGL 3.3 core. The player
protects a simulated network from fictional cyber threats by scanning, isolating and restoring nodes and by
controlling a firewall. The project demonstrates primitives, shaders, matrix transformations, deltaTime
animation and user interaction.

**4. Concept.** A network is a graph. Devices (nodes) exchange data packets over links. Threats start on some
nodes and slowly damage or spread. The player has limited energy and must find the threat before it reaches the
core server.

**5. Objectives.** Apply the course topics in a complete application and keep the code organised and explainable.

**6. Scene.** Twelve nodes (core server, database, firewall, router, gateway, cloud, external network, backup,
four workstations) in three zones. Animated links, packets, a rotating globe, orbiting satellites, a spinning
shield and scan radar. HUD with dashboard, node panel, actions, objectives and event log.

**7. Graphics implementation.** One shader program and one streaming VBO. Vertices carry position and colour.
The vertex shader computes `position * Model * View * Projection`. Draw calls with the same matrix are batched.
The 1600x900 virtual screen is letterboxed into the window.

**8. Primitive types.** Points (dust, particles), lines (grids, links), line strip (packet trails, traffic chart),
line loop (outlines), triangles (thick lines, text), triangle strip (rings, bars), triangle fan (circles, glows).

**9. Basic shapes.** `Line`, `Circle` and `Ellipse` in `ShapeRenderer`, plus arcs, rings, rounded rectangles, polygons.

**10. Vertex colours and shaders.** Colour is a vertex attribute, interpolated by the rasteriser. The fragment shader
multiplies alpha by a global fade value and rounds point sprites. Compile and link errors are reported with the GLSL log.

**11. Transformations.** Translation (node placement, scrolling grid), rotation (rings, arrows, radar), scaling
(pulse), reflection (mirrored corner brackets), shearing (slanted bars). Order: scale, rotate, translate.

**12. Animation.** Every continuous movement uses deltaTime. Packets move at 105 to 230 units per second.
The simulation gives the same results at 30 and 144 fps.

**13. Interaction.** Mouse picking (window -> virtual -> world -> circle test), click to select or inspect,
scan, isolate, restore, firewall, secure link, pause, restart, zoom, pan and keyboard shortcuts.

**14. Bonus features.** Hierarchical animation, particle system, collision detection, dashboard, missions with
score and stars, scene transitions, dynamic events, zoom and pan.

**15. Screenshots.** (menu, mission select, gameplay, scan, isolation, result)

**16. Contributions.** (per member)

**17. References.** OpenTK documentation (opentk.net). Khronos OpenGL reference pages. Course lecture notes.
