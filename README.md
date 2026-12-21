# Vector Cockpit

A customizable Star Citizen dashboard for Windows. Keep flight instruments, ship controls and suit vitals on a second screen. Designed for the CORSAIR XENEON EDGE, it also works in a regular window.

**[Download for Windows x64](https://github.com/ByteProductions/VectorCockpit/releases/latest)** · [User guide](GUIDE.md) · [Controls and limitations](CONTROL-AUDIT.md) · [Build from source](GUIDE.md#build-from-source)

![Vector Cockpit flight display with simulated telemetry](docs/vector-flight.png)

## Features

- **Live telemetry** — Monitor speed, fuel, hull, shield faces and suit vitals across 16 screens.
- **Automatic switching** — Follow the pilot seat, turret, ground vehicle or on-foot view as you move.
- **Custom layouts** — Move, resize or hide panels and save separate control layouts for each ship.
- **Multi-monitor MFDs** — Choose from 19 instruments. Right-click a tab or instrument to open it in its own window.
- **Touch controls** — Call ATC, toggle gear and VTOL, adjust power priorities or launch countermeasures when available.
- **Ship alerts** — Watch for incoming missiles, low hull and proximity warnings, with optional spoken alerts.
- **[Mining and refining](GUIDE.md#refinery-manager)** — Compare mining heads, estimate fracture power and track refinery timers and costs.
- **[Blueprints](GUIDE.md#blueprint-catalog)** — Search cached recipes, check off materials and see what you still need to mine.

## Quick start

1. Extract the **VectorCockpit** ZIP and run **VectorCockpit.exe**. Try **Demo** before connecting. The app requires [Microsoft Edge WebView2](https://developer.microsoft.com/microsoft-edge/webview2/).
2. In Star Citizen, open **Options → Comms, FOIP, VR & Head Tracking**. Enable **Game Telemetry**, set **Local Services Access** to **Local Only** and enter the universe.
3. Tap **Demo**, paste your telemetry passphrase and tap **Connect**. Look for **Live**.

Leave **Enable game buttons** unchecked for read-only use. Before enabling controls, review the [single-tap actions and keyboard settings](GUIDE.md#remember-game-buttons).

## Privacy and support

Game data and settings stay on your PC. Optional blueprint downloads and mission lookups contact Star Citizen Wiki. [See what gets saved](GUIDE.md#privacy-and-support).

[Get help](https://github.com/ByteProductions/VectorCockpit/issues) · [Report a security issue privately](https://github.com/ByteProductions/VectorCockpit/security/advisories/new). Never post your passphrase or game logs.

## License

Original work uses [Zero-Clause BSD](LICENSE). The [CIG SDK terms](sdk/LICENSE) and [notice](sdk/NOTICE) apply separately. Star Citizen integrations must remain free and noncommercial unless RSI gives written permission.

Vector Cockpit is independent and unofficial. Neither RSI nor Cloud Imperium Games endorses or supports it.
