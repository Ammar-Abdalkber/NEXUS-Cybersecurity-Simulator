# Registration proposal

**Project title:** NEXUS - Cybersecurity Network Defense Simulator

**Team:** (names and IDs)

**Concept.** NEXUS is a 2D interactive simulation written in C# with OpenTK and OpenGL 3.3. The player is a
network security operator who monitors a living network of servers, routers, a firewall and workstations,
detects simulated threats, isolates compromised nodes, restores them and keeps the core server alive.
All threats and traffic are fictional and local.

**Objectives.**
1. Show the OpenGL pipeline in practice: VAO/VBO, vertex and fragment shaders, vertex colours.
2. Use the seven primitive types and reusable line, circle and ellipse functions.
3. Use translation, rotation, scaling, reflection and shearing through matrices in the vertex shader.
4. Animate everything with deltaTime and give the user real control (selection, scan, isolate, restore, firewall).
5. Add bonus features: hierarchical animation, particles, collision detection, dashboard, missions and scoring,
   transitions, zoom and pan.

**Scene.** Twelve nodes in three security zones (external, DMZ, internal), animated links, moving data
packets of four types, a firewall that blocks hostile packets, glow, particles and a cyber-style interface.

**Scope limits.** No game engine, no networking, no real security tools, no sound in the first version.
