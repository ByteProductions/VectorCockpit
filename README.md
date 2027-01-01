<h1 align="center"><img src="docs/vector-cockpit.svg" width="100%" alt="Vector Cockpit — Star Citizen telemetry and touch controls by ByteProductions"></h1>

<p align="center">
  <strong>New in v1.4.0 — A stream overlay that hides your star map, ship buttons on your phone or tablet and ship computer voices.</strong><br>
  We’re still adding features and refining the dashboard. <a href="https://github.com/ByteProductions/VectorCockpit/issues">Tell us what you’d like to see next.</a>
</p>

<p align="center">
  Keep the game on your main screen and your instruments within reach.<br>
  Built for the CORSAIR XENEON EDGE. Works with a mouse on any Windows display.
</p>

<p align="center">
  <a href="https://byteproductions.github.io/VectorCockpit/"><img src="docs/vector-demo.svg" width="194" alt="Try the demo in your browser"></a>
  <a href="https://github.com/ByteProductions/VectorCockpit/releases/latest"><img src="docs/vector-download.svg" width="292" alt="Download Vector Cockpit for Windows x64"></a><br>
  Browser demo · Free Windows app · Portable ZIP
</p>

<p align="center">
  <a href="#quick-start">Quick start</a> &nbsp; · &nbsp;
  <a href="#flight">Flight</a> &nbsp; · &nbsp;
  <a href="#ground">Ground</a> &nbsp; · &nbsp;
  <a href="#instruments">MFDs</a> &nbsp; · &nbsp;
  <a href="#phone-and-tablet">Phone</a> &nbsp; · &nbsp;
  <a href="#stream-overlay">Stream</a> &nbsp; · &nbsp;
  <a href="#on-foot">On Foot</a> &nbsp; · &nbsp;
  <a href="#mining-and-blueprints">Mining</a> &nbsp; · &nbsp;
  <a href="GUIDE.md">User guide</a>
</p>

![Flight HUD with a C1 Spirit, individual shield faces, fuel gauges and touch controls](docs/vector-flight.png)

<p align="center"><em>All screenshots use simulated readings. Select any screen for a full-size view.</em></p>

## Quick start

**[Try the interactive demo](https://byteproductions.github.io/VectorCockpit/)** in your browser. Launch a decoy, lower the landing gear or adjust power priorities. All readings and actions are simulated. No game, account or installation required. Refresh to reset your changes.

### Connect the Windows app

1. Download the [Windows x64 ZIP](https://github.com/ByteProductions/VectorCockpit/releases/latest), extract the entire folder and run **VectorCockpit.exe**. Try **Demo** with the game closed. The app requires [Microsoft Edge WebView2](https://developer.microsoft.com/microsoft-edge/webview2/).
2. In Star Citizen, open **Options → Comms, FOIP, VR & Head Tracking**. Enable **Game Telemetry**, set **Local Services Access** to **Local Only** and enter the universe.
3. In Vector Cockpit, tap **Demo**, paste your telemetry passphrase and tap **Connect**. Look for **Live**. **Remember on this PC** saves the connection and your button preference.

Leave **Enable game buttons** unchecked for read-only use. To send commands, enable **Game Telemetry Actions** in Star Citizen and review the [single-tap actions and keyboard settings](GUIDE.md#remember-game-buttons).

## Features

Vector Cockpit uses the official Star Citizen SDK to bring live readings to your second screen. Move, resize or hide panels across **16 screens**, then save a control layout for each ship you fly.

### Flight

- **In flight** — Watch each shield face around your ship's schematic. Turn on spoken alerts for incoming missiles, low hull and proximity warnings, in a female or male ship computer voice. **Terrain** and **Pull up** warn you when you are dropping toward the ground too fast.
- **Your ship's colors** — Ship screens take a color from the maker of the ship you are in. Pick your own color for each brand or [turn it off](GUIDE.md#make-it-yours).
- **On approach** — Call ATC, toggle VTOL and lower the gear when those commands are available. Open **Landing** to see radar height and descent rate together.
- **Before a jump** — See the target, spool and calibration as the drive aligns. Two rings around the ship fill as it gets ready.
- **After touchdown** — Tap **Service** to check repair, restock and fuel needs. Confirm ammunition and missile counts in game. Call ATC to leave and you are reminded of anything still due.

![Flight HUD in a simulated quantum jump at 16,800 km/s with distance and time to Hurston](docs/vector-quantum-jump.png)

During a jump, speed switches to km/s, worked out from the distance left. **Jump cut short** appears if you drop out well before the target. Heading works near planets and moons and shows a dash in open space.

![Ship wheel open on the Flight group with cruise, limiter, G-Safe and ESP around it](docs/vector-ship-wheel.png)

Tap the ship in the center of Flight to open the **ship wheel**. Pick a group, then an action. One tap sends one action, and only actions your current seat offers can be used.

### Ground

![Ground HUD with simulated Ursa Rover shield readings and seven touch controls](docs/vector-ground.png)

The [Ground HUD](GUIDE.md#ground-vehicles) puts power, engines, shields, weapons, lights, doors and locks within reach. With **Auto** on, the Ursa driver and passenger seats open Ground. Enter the remote turret to switch to Weapons.

The game can report your seat without sending vehicle readings. A dash means that reading is unavailable. **Toggle** sends one game command when enabled. Check the result in game if the dashboard has no status to show.

### Instruments

![Four MFDs showing ship status, simulated power allocation, flight settings and weapon readiness](docs/vector-mfd.png)

Choose four displays from **19 instruments**. Keep **Power management** open on one monitor and **Flight** on the touchscreen. When you leave the pilot seat, the extra window stays on power while the main dashboard follows you.

- **Mouse** — Right-click a screen or instrument name to give it a separate window.
- **Touch** — Tap the name, choose **Open in a separate window**, then pick the screen or instrument.

The power bars above show Demo values. In a live session you can see which systems are on and request [power priority changes](GUIDE.md#mfd-power-management). Check the in-game MFD for exact allocation.

### Phone and tablet

![Flight, On Foot and Mining on a phone with simulated readings](docs/vector-phone.png)

Show the dash on your own phone, tablet or second PC at home. Open **Settings → Phone or tablet**, scan the code and tap **Connect this device**. It can press the same ship buttons as your PC once **Enable game buttons** is on there. It is off until you switch it on. You can also [add it to the home screen](GUIDE.md#phone-tablet-or-second-pc).

### Stream overlay

![Stream overlay with a simulated C1 Spirit, hull, shields, speed and a hit alert over a dark background](docs/vector-stream.png)

Add Vector to your stream through an OBS **Browser** source: your ship with live shields, speed and alerts on a see-through background. Your location, destination, height and money are never sent to it. It can also cover the picture while your star map is open. Turn it on under **Settings → Stream overlay**. [See what viewers get](GUIDE.md#stream-overlay-for-obs).

### On Foot

![Suit display with low oxygen in yellow, an unsafe atmosphere in red and a logged arm injury](docs/vector-on-foot.png)

Leave your seat with **Auto** enabled and the dashboard switches to suit readings. Check oxygen and outside conditions before stepping out, follow your current objective, or tap to switch on your light, wipe your visor or pick from the emote wheel. Green, yellow and red show what needs attention first.

The optional [local log reader](GUIDE.md#on-foot-and-local-history) adds recent equipment changes, ship events, injury reports and the likely reason a jump stopped when the game records them.

### Mining and blueprints

![Mining calculator comparing a Helix I with Sabir and OptiMax alongside the refinery queue](docs/vector-mining.png)

In this example, the rock needs **131%** of the Helix I's available power. Adding a Sabir gadget brings the estimate down to **96%** but increases instability by **15%**. Enter the rock's mass and resistance to compare your own setup.

1. **Pick a recipe.** Open **Blueprints**, tap **↗** then **Update database**. Choose a recipe and tap **Review & track**. Save it to add missing materials to your shopping list and mining targets.
2. **Compare equipment.** Check possible ores by radar signature and compare [mining heads and gadgets](GUIDE.md#mining-equipment). Scan values are entered manually.
3. **Track the order.** Enter the refinery time and costs. A **Refinery ready** badge appears across your open windows when the timer expires. After collection, mark the material gathered in [History](GUIDE.md#refinery-manager).

## About Vector Cockpit

[ByteProductions](https://github.com/ByteProductions) builds Vector Cockpit as a free, independent Star Citizen companion. We use OpenAI Codex and Anthropic's Claude to help write and test the code.

**Open source.** The goal is a dashboard the community can learn from, change and share. Our code is [open source](LICENSE), so fork it, build your own version or send an improvement back. The CIG SDK it uses keeps its own terms, described under License below.

**Thanks.** Vector Cockpit was inspired by [Spooner Systems](https://systems.citizenspooner.com/), a great Star Citizen dashboard by CitizenSpooner. Give it a try too. Vector Cockpit is a separate project with its own code and artwork, and it isn't affiliated with Spooner Systems.

Ship diagrams and mining calculations are approximate. Available data and commands vary by ship, seat and game patch. In the Windows app, open **Actions → Inspect game** to see what your session exposes.

**Privacy.** Game data and settings stay on your PC, unless you turn on **Phone or tablet**. That sends readings to the devices you connect, and their button presses back, straight across your home network and never through the internet. Vector Cockpit never captures the game screen. Optional blueprint downloads and mission lookups contact Star Citizen Wiki. A launch check asks GitHub for the latest version, and you can turn it off. [See what gets saved](GUIDE.md#privacy-and-support).

**License.** Original work uses [Zero-Clause BSD](LICENSE). The [CIG SDK terms](sdk/LICENSE) and [notice](sdk/NOTICE) apply separately. The [voice clips](ui/voice/LICENSE.txt) are AI-generated with ElevenLabs and are not covered by the open source license. Star Citizen integrations must remain free and noncommercial unless RSI gives written permission. Neither RSI nor Cloud Imperium Games endorses or supports Vector Cockpit.

[Controls and limitations](CONTROL-AUDIT.md) · [Build from source](GUIDE.md#build-from-source) · [Get help](https://github.com/ByteProductions/VectorCockpit/issues) · [Report a security issue privately](https://github.com/ByteProductions/VectorCockpit/security/advisories/new)

Keep your passphrase and game logs private.
