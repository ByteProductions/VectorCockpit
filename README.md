# Vector Cockpit

Vector Cockpit turns a second screen into a customizable instrument panel for Star Citizen. It uses the official Star Citizen SDK to show live readings and give you one-tap access to ship controls while you fly.

The dashboard is designed for the 2560 × 720 CORSAIR XENEON EDGE touchscreen. You can also use a mouse and resize the window to fit any Windows display.

**[Download for Windows x64](https://github.com/ByteProductions/VectorCockpit/releases/latest)** · [User guide](GUIDE.md) · [Controls and limitations](CONTROL-AUDIT.md) · [Build from source](GUIDE.md#build-from-source)

![Vector Cockpit flight display with simulated telemetry](docs/vector-flight.png)

## Features

- **Live telemetry** — Monitor speed, fuel, hull, shield faces and suit vitals across 16 screens.
- **Automatic switching** — Follow the pilot seat, turret, ground vehicle or on-foot view as you move.
- **Custom layouts** — Move, resize or hide panels and save separate control layouts for each ship.
- **Multi-function displays (MFDs)** — Choose four instruments from 19 options, including power management, weapons and landing.
- **Touch controls** — Call ATC, toggle gear and VTOL, adjust power priorities or launch countermeasures when available.
- **Ship alerts** — Watch for incoming missiles, low hull and proximity warnings, with optional spoken alerts.
- **[Mining and refining](GUIDE.md#refinery-manager)** — Compare mining heads, estimate fracture power and track refinery timers and costs.
- **[Blueprints](GUIDE.md#blueprint-catalog)** — Search cached recipes, check off materials and see what you still need to mine.

## Quick start

1. Extract the **VectorCockpit** ZIP and run **VectorCockpit.exe**. Try **Demo** before connecting. The app requires [Microsoft Edge WebView2](https://developer.microsoft.com/microsoft-edge/webview2/).
2. In Star Citizen, open **Options → Comms, FOIP, VR & Head Tracking**. Enable **Game Telemetry**, set **Local Services Access** to **Local Only** and enter the universe.
3. Tap **Demo**, paste your telemetry passphrase and tap **Connect**. Look for **Live**.

Leave **Enable game buttons** unchecked for read-only use. To send commands, enable **Game Telemetry Actions** in Star Citizen and review the [single-tap actions and keyboard settings](GUIDE.md#remember-game-buttons). **Remember on this PC** saves your connection and button preference for the next session.

## Ways to use Vector Cockpit

### Keep your favorite instruments in view

Keep **Flight** on the touchscreen and put **Power management** on another monitor. Right-click a tab or instrument name to open it in a separate window. On touch, tap an MFD display name and select **Open in a separate window**. The extra window stays on that instrument even when the main dashboard switches to **On Foot**.

### From approach to touchdown

Open **Landing** to see radar height, descent rate and gear state together. Once you're down, tap **Service** to check hull damage, fuel and countermeasures. The checklist helps you decide what to request in the game's maintenance app. Check ammunition and missile counts in game.

### Plan a mining run around a blueprint

Open **Blueprints → Catalog → Update database**, pick a recipe and tap **Review & track**. Save it to see missing ingredients as mining targets. Enter a rock's mass and resistance to compare mining heads, then log a refinery order. A **Refinery ready** badge appears on every open dashboard when the timer expires. After collection, mark the material gathered to update your recipe.

## What comes from the game?

Live readings and available commands depend on your ship, seat and game patch. **Actions → Inspect game** shows what your current session exposes. For example, the SDK reports whether ship systems are powered. Check the in-game MFD for exact power allocation.

Ship diagrams are approximate. Mining scans, inventory progress and refinery orders use your entries. Vector Cockpit never captures the game screen.

## Privacy and support

Game data and settings stay on your PC. Optional blueprint downloads and mission lookups contact Star Citizen Wiki. [See what gets saved](GUIDE.md#privacy-and-support).

[Get help](https://github.com/ByteProductions/VectorCockpit/issues) · [Report a security issue privately](https://github.com/ByteProductions/VectorCockpit/security/advisories/new). Never post your passphrase or game logs.

## License

Original work uses [Zero-Clause BSD](LICENSE). The [CIG SDK terms](sdk/LICENSE) and [notice](sdk/NOTICE) apply separately. Star Citizen integrations must remain free and noncommercial unless RSI gives written permission.

Vector Cockpit is independent and unofficial. Neither RSI nor Cloud Imperium Games endorses or supports it.
