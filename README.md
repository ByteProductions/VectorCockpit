<h1 align="center"><img src="docs/vector-cockpit.svg" width="100%" alt="Vector Cockpit — Star Citizen telemetry and touch controls by ByteProductions"></h1>

<p align="center">
  <strong>New in v1.1.0 — Ground HUD, Ursa seat detection and clearer NAV shield readings.</strong><br>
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

- **In flight** — Watch each shield face around your ship's schematic. Turn on spoken alerts for incoming missiles, low hull and proximity warnings.
- **On approach** — Call ATC, toggle VTOL and lower the gear when those commands are available. Open **Landing** to see radar height and descent rate together.
- **After touchdown** — Tap **Service** to check repair, restock and fuel needs. Confirm ammunition and missile counts in game.

### Ground

![Ground HUD with simulated Ursa Rover shield readings and seven touch controls](docs/vector-ground.png)

The [Ground HUD](GUIDE.md#ground-vehicles) puts power, engines, shields, weapons, lights, doors and locks within reach. With **Auto** on, the Ursa driver and passenger seats open Ground. Enter the remote turret to switch to Weapons.

The game can report your seat without sending vehicle readings. A dash means that reading is unavailable. **Toggle** sends one game command when enabled. Check the result in game if the dashboard has no status to show.

### Instruments

![Four MFDs showing ship status, simulated power allocation, flight settings and weapon readiness](docs/vector-mfd.png)

Choose four displays from **19 instruments**. Keep **Power management** open on one monitor and **Flight** on the touchscreen. When you leave the pilot seat, the extra window stays on power while the main dashboard follows you.

- **Mouse** — Right-click a tab or instrument name to give it a separate window.
- **Touch** — Tap an MFD name, choose **Open in a separate window**, then pick the instrument.

The power bars above show Demo values. In a live session you can see which systems are on and request [power priority changes](GUIDE.md#mfd-power-management). Check the in-game MFD for exact allocation.

### On Foot

![Suit display with pulse, oxygen, temperature, atmosphere and the current contract objective](docs/vector-on-foot.png)

Leave your seat with **Auto** enabled and the dashboard switches to suit readings. Check oxygen and outside conditions before stepping out, follow your current objective, or tap to switch on your light, wipe your visor or choose an emote.

The optional [local log reader](GUIDE.md#on-foot-and-local-history) adds recent equipment changes, ship events and injury reports when the game records them.

### Mining and blueprints

![Mining calculator comparing a Helix I with Sabir and OptiMax alongside the refinery queue](docs/vector-mining.png)

In this example, the rock needs **131%** of the Helix I's available power. Adding a Sabir gadget brings the estimate down to **96%** but increases instability by **15%**. Enter the rock's mass and resistance to compare your own setup.

1. **Pick a recipe.** Open **Blueprints → Catalog → Update database**, choose a recipe and tap **Review & track**. Save it to add missing materials to your mining targets.
2. **Compare equipment.** Check possible ores by radar signature and compare [mining heads and gadgets](GUIDE.md#mining-equipment). Scan values are entered manually.
3. **Track the order.** Enter the refinery time and costs. A **Refinery ready** badge appears across your open windows when the timer expires. After collection, mark the material gathered in [History](GUIDE.md#refinery-manager).

## About Vector Cockpit

[ByteProductions](https://github.com/ByteProductions) builds Vector Cockpit as a free, independent Star Citizen companion. We use OpenAI Codex to help write and test the code.

Ship diagrams and mining calculations are approximate. Available data and commands vary by ship, seat and game patch. In the Windows app, open **Actions → Inspect game** to see what your session exposes.

**Privacy.** Game data and settings stay on your PC. Vector Cockpit never captures the game screen. Optional blueprint downloads and mission lookups contact Star Citizen Wiki. [See what gets saved](GUIDE.md#privacy-and-support).

**License.** Original work uses [Zero-Clause BSD](LICENSE). The [CIG SDK terms](sdk/LICENSE) and [notice](sdk/NOTICE) apply separately. Star Citizen integrations must remain free and noncommercial unless RSI gives written permission. Neither RSI nor Cloud Imperium Games endorses or supports Vector Cockpit.

[Controls and limitations](CONTROL-AUDIT.md) · [Build from source](GUIDE.md#build-from-source) · [Get help](https://github.com/ByteProductions/VectorCockpit/issues) · [Report a security issue privately](https://github.com/ByteProductions/VectorCockpit/security/advisories/new)

Keep your passphrase and game logs private.
