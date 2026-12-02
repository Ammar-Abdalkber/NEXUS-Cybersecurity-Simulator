<div align="center">

# EPSILON (ε)

### NEXUS - Cybersecurity Network Defense Simulator

**Computer Graphics Project**

**Project Supervisor:** Dr Rehab Emad El-Din  
**Teaching Assistant (TA):** Dr Marco Edwer



[![C#](https://img.shields.io/badge/C%23-.NET%209-512BD4?style=for-the-badge&logo=dotnet&logoColor=white)](https://dotnet.microsoft.com/)
[![OpenGL](https://img.shields.io/badge/OpenGL-3.3-5586A4?style=for-the-badge&logo=opengl&logoColor=white)](https://www.opengl.org/)
[![OpenTK](https://img.shields.io/badge/OpenTK-4.8.2-333333?style=for-the-badge)](https://opentk.net/)
[![Platform](https://img.shields.io/badge/Platform-Windows-0078D4?style=for-the-badge&logo=windows&logoColor=white)](https://www.microsoft.com/windows)

---

**Think. Detect. Defend. Restore.**

[Overview](#overview) • [Problem Statement](#problem-statement) • [Our Solution](#our-solution) • [Key Features](#key-features) • [Graphics Concepts](#computer-graphics-concepts) • [Architecture](#project-architecture) • [Installation](#installation) • [Screenshots](#screenshots) • [Team EPSILON](#Team) • [Documentation](#documentation)

</div>


---

## Overview

NEXUS is an interactive 2D Cybersecurity Network Defense Simulator developed by **Team EPSILON (ε)** as a Computer Graphics academic project.

The project transforms cybersecurity network defense concepts into an interactive graphical experience. Players take the role of a Network Security Operator responsible for monitoring network activity, detecting suspicious behavior, containing simulated threats, and protecting critical infrastructure.

The simulation features a dynamic network environment where devices communicate through connections, data packets travel between nodes, and cyber threats challenge the network's integrity.

---

## Simulation Preview

<div align="center">

![NEXUS Simulation Demo](Screenshots/nexus-demo.gif)

</div>

---


## Problem Statement

Understanding network security concepts can be challenging when learning is limited to theoretical explanations and static diagrams.

Traditional learning materials do not always provide an interactive way to visualize:

- How network devices communicate.
- How data packets travel between connected devices.
- How suspicious traffic affects network infrastructure.
- How firewalls control network communication.
- How compromised devices can be isolated and restored.
- How different network defense mechanisms work together.

These limitations create a gap between theoretical cybersecurity knowledge and practical understanding.

## Our Solution

NEXUS addresses this gap through an interactive 2D network simulation environment.

The application provides a visual representation of network infrastructure and allows users to interact with network components and respond to simulated cybersecurity incidents.

The proposed solution includes:

- **Network Visualization:** A dynamic environment containing servers, routers, workstations, and network connections.
- **Traffic Simulation:** Animated data packets moving between connected devices.
- **Threat Detection:** Scanning network devices and identifying suspicious activity.
- **Firewall Management:** Controlling network traffic and blocking hostile simulated packets.
- **Threat Isolation:** Isolating compromised devices to prevent simulated threat propagation.
- **System Restoration:** Restoring devices and reconnecting them to the network.
- **Interactive Missions:** Progressive objectives that challenge users to protect the network.



## Key Features

| Feature | Description |
|---|---|
| Dynamic Network | Interactive network containing different device types and connections. |
| Packet Simulation | Animated data packets traveling across network links. |
| Threat Detection | Scan devices and investigate suspicious activity. |
| Firewall System | Block simulated hostile traffic. |
| Device Isolation | Isolate compromised network nodes. |
| System Restoration | Restore isolated devices and network connectivity. |
| Interactive Camera | Zoom and pan across the network environment. |
| Particle Effects | Dynamic visual effects and graphical feedback. |
| Mission System | Progressive objectives and gameplay challenges. |
| Audio System | Sound effects and background audio. |

## Computer Graphics Concepts

A central objective of NEXUS is the practical implementation of fundamental Computer Graphics concepts.

| Concept | Application |
|---|---|
| Graphics Primitives | Points, Lines, Line Strip, Line Loop, Triangles, Triangle Strip, Triangle Fan |
| Rendering Pipeline | OpenGL rendering pipeline |
| Vertex Shader | Vertex processing and transformations |
| Fragment Shader | Pixel color and visual output |
| VAO and VBO | Vertex attribute configuration and GPU data storage |
| 2D Transformations | Translation, Rotation, Scaling, Reflection, Shearing |
| Matrix Operations | Model, View, and Projection transformations |
| Animation | Delta Time-based animation |
| Particle Systems | Dynamic visual effects |
| Collision Detection | Detecting interactions between graphical objects |
| Camera System | Zooming and Panning |

**Rendering is implemented using OpenGL through OpenTK, without relying on a commercial game engine.**

## Missions

NEXUS provides three progressive missions.

| Mission | Name | Objective |
|---|---|---|
| 01 | First Line of Defense | Learn network operations, scan devices, and activate the firewall. |
| 02 | Suspicious Traffic | Investigate suspicious packets and defend the network against simulated attacks. |
| 03 | Compromised Node | Detect infection, isolate the compromised device, and restore network connectivity. |

## Screenshots

<div align="center">


### Main Menu
![Main Menu](Screenshots/main.png)

### Network Simulation
![Network Simulation](Screenshots/game1.png)

### Threat Detection
![Threat Detection](Screenshots/game2.png)

</div>

## Project Objectives

The project aims to demonstrate the practical application of Computer Graphics through an interactive simulation.

The main objectives are:

1. Apply fundamental graphics primitives and rendering techniques.
2. Implement 2D transformations and matrix operations.
3. Develop animated graphical objects and particle effects.
4. Implement interactive camera movement and user input.
5. Demonstrate collision detection and object interaction.
6. Integrate graphics programming with application logic.
7. Create an organized and maintainable software architecture.

## Technology Stack

| Technology | Purpose |
|---|---|
| C# | Main programming language |
| .NET 9 | Application framework |
| OpenTK 4.8.2 | OpenGL integration |
| OpenGL 3.3 Core | Graphics rendering |
| GLSL | Vertex and Fragment Shaders |
| NAudio 2.2.1 | Audio output |
| Git & GitHub | Version control and collaboration |

## Project Architecture

NEXUS follows a modular architecture separating the simulation logic from the graphics application.

```text
NEXUS/
│
├── NEXUS.sln
│
├── NEXUS/                  # Graphics Application
│   ├── Core/               # Window, scenes, application services
│   ├── Graphics/           # Renderer, shaders, transformations
│   ├── Input/              # Keyboard and mouse interaction
│   ├── UI/                 # Menus, HUD, panels and overlays
│   ├── Effects/            # Particles and visual effects
│   ├── Audio/              # Audio output
│   └── Assets/             # Icons and shaders
│
├── NEXUS.Logic/            # Simulation Engine
│   ├── Network/            # Nodes, links and packets
│   ├── Gameplay/           # Missions, objectives and scoring
│   ├── Threats/            # Simulated cybersecurity threats
│   └── Audio/              # Procedural audio engine
│
├── NEXUS.SelfTests/        # Automated tests
│
└── Documentation/          # Project documentation
```

### Why This Architecture?

The simulation logic is independent of OpenGL, allowing the network behavior and mission systems to be tested without requiring a GPU or graphics window.

## Installation

### Prerequisites

- Windows 10/11 recommended.
- .NET 9 SDK.
- Graphics driver supporting OpenGL 3.3 or later.

### Option 1 — Run from Source

Clone the repository:

```bash
git clone https://github.com/Ammar-Abdalkber/NEXUS-Cybersecurity-Simulator.git
```

Navigate to the project:

```bash
cd NEXUS-Cybersecurity-Simulator
```

Run the application:

```bash
dotnet run --project NEXUS -c Release
```

### Option 2 — Build a Standalone Windows Application

Run:

```text
Make_EXE.bat
```

The script generates a self-contained Windows application inside:

```text
NEXUS_App/
```

After building, launch `NEXUS.exe`.

### Run Automated Tests

```bash
dotnet run --project NEXUS.SelfTests
```

## Controls

| Key / Input | Action |
|---|---|
| Left Mouse Click | Select devices, inspect packets, interact with buttons |
| 1 | Scan selected node |
| 2 | Isolate selected node |
| 3 | Restore selected node |
| 4 | Toggle Firewall |
| 5 | Open node details |
| Mouse Wheel | Zoom |
| Right / Middle Mouse Drag | Pan |
| F | Reset camera |
| P / Esc | Pause / Resume |
| R | Restart mission |
| M | Mute / Unmute |
| F11 | Toggle Fullscreen |

## Team

The project was developed by a team of five members, combining graphics programming, simulation logic, interface design, and testing.

| Member | Name | Role & Responsibilities |
|---|---|---|
| 01 | **Ammar Abdelkabir** | **Team Leader & Lead Graphics Developer** — Project coordination, architecture decisions, OpenGL rendering, graphics integration, and final implementation. |
| 02 | Abdelrahman Rady | Network Simulation Developer — Network topology, nodes, connections, packet movement, and simulation logic. |
| 03 | Yahya Ashraf | UI/UX & Interaction Developer — User interface, menus, HUD, mouse and keyboard interactions, and user experience. |
| 04 | Mohammed Sameer | Gameplay & Testing Developer — Mission design, objectives, scoring system, gameplay mechanics, and testing. |
| 05 | Mustafa Shaban | Visual Effects & Documentation Developer — Particle effects, animations, audio integration, screenshots, and project documentation. |

## Academic Supervision

| Position | Name |
|---|---|
| Project Supervisor | Dr Rehab Emad El-Din |
| Teaching Assistant (TA) | Dr Marco Edwer |

## Documentation

Additional project materials are available in the `Documentation/` directory:

- Project Architecture
- Graphics Concepts
- Controls Guide
- Project Proposal
- Requirements Checklist
- Testing Documentation
- Presentation Guide
- Discussion & Question Bank

---

<div align="center">

# EPSILON (ε) × NEXUS

**Think. Detect. Defend. Restore.**

*Computer Graphics Academic Project*

</div>
