# Testing

## What was run without a GPU (all pass)

Run: `dotnet run --project NEXUS.SelfTests`

* Graph: 12 nodes, 12 links, path through the firewall, no path when it is isolated, configurable workstation count.
* Packets: delivery, pool limit, different speeds, dropped when a link is cut.
* Threat life cycle: hidden -> active -> detected -> contained -> resolved. Isolate and restore rules, link
  reconnect, Core cannot be isolated, energy limits.
* Firewall on/off, secured link, overload, same result at 30 and 144 fps, same seed gives the same run.
* Bot playthroughs: missions 1, 2 and 3 can be won; mission 1 and 3 fail when the player does nothing.
* Save file round trip, broken save file.
* Pixel font data.

On top of that, the real app code (screens, HUD, picking, effects, renderer) was run against a fake OpenGL layer:
all screens drawn, a click on the Core selects it, keys 1/4/5/P/R/Esc work, pause freezes the simulation, all three
missions were won through the real UI loop, failure screen, resize, matrix stack balanced every frame, every
character drawn exists in the font. This checks logic and flow. It cannot check how things look.

Audio (headless): menu and game music are finite and never clip, game music gets fuller as intensity rises, mute and
volume 0 give silence, switching tracks is clean, all 22 effects are audible and end in silence, 500 effects fired at once
do not clip. A spectrogram and beat analysis of the rendered music confirmed the 112 BPM grid and the crash cymbal every
8 bars. Nobody has listened to it on speakers yet, so please do that (see below).

## What you must check on a real machine

Tick each item. Report anything that fails.

**Start**
- [ ] `dotnet run --project NEXUS` opens a 1600x900 window, no errors in the console
- [ ] `nexus.log` shows the OpenGL version and "Shader 'basic' compiled and linked"

**Visuals**
- [ ] Menu: logo with glitch, rotating rings, moving network dots, buttons slide in
- [ ] Mission select: 3 cards, mission 2 and 3 show LOCKED
- [ ] Game: dark grid background, 3 coloured zones, 12 nodes with distinct icons, labels readable
- [ ] Packets move along links, different colours and speeds, trails fade
- [ ] Text is sharp and nothing overlaps in any panel
- [ ] Resize and fullscreen (F11): picture is not stretched, mouse clicks still hit the right node

**Input**
- [ ] Click each node type: panel shows info, selection brackets appear
- [ ] Hover feedback on nodes, buttons and packets
- [ ] Keys 1 to 5, P, Esc, R, F, wheel, right drag
- [ ] Clicking in the network view next to a panel never selects through the panel

**Gameplay**
- [ ] Mission 1: objectives tick off, hint changes, firewall blocks red packets with a burst
- [ ] Mission 2: inspecting an amber packet marks it, DoS flood at about 1:00, securing the EXTERNAL link stops it
- [ ] Mission 3: a workstation turns amber, scan shows a red warning sign, isolate, restore, links return
- [ ] Do nothing in mission 1: mission fails with the result screen
- [ ] Result screen: stars, score counts up, buttons work, next mission unlocks
- [ ] Pause freezes everything, settings reachable from pause

**Sound**
- [ ] Music plays in the menu, changes to the game track when a mission starts
- [ ] More layers (drums, arpeggio, lead) come in when the threat level goes up
- [ ] Effects: click/hover on buttons, scan, alarm on detection, isolate, restore, firewall, objective, win, lose
- [ ] Settings: music and SFX volume change, M mutes, pausing lowers the music
- [ ] No crackling. If there is, tell me your headphones/speaker model and Windows version

**Robustness**
- [ ] Delete `save.json`: game still starts
- [ ] Let it run 10 minutes: frame rate stable (Settings > Show FPS)

## Laptops with two GPUs (Intel + NVIDIA)

Windows runs the game on the Intel GPU by default. To choose the GPU: Windows Settings > System > Display > Graphics >
add `NEXUS.exe` > Options > High performance (NVIDIA) or Power saving (Intel). Or NVIDIA Control Panel > Manage 3D
settings > Program Settings. If it works on one GPU and not the other, open `nexus.log` next to `NEXUS.exe`: the first
lines show which GPU and OpenGL version were used, and any OpenGL or shader messages follow.

## Common problems

| Symptom | Likely cause |
|---|---|
| Crash at start, "shader failed to compile" | Driver without GLSL 330. The log has the GLSL error text |
| Black window | Context not 3.3 core. Update the graphics driver |
| Everything very small or offset | Window DPI scaling. Report it, the mouse mapping assumes client size = logical size |
| Nothing selectable | Check `nexus.log` for errors in the update step |
