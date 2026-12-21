# Vector Cockpit

A Windows touchscreen dashboard for Star Citizen. Keep your flight instruments on a second display, open individual MFDs in their own windows and switch screens automatically as you change seats.

**[Download for Windows x64](https://github.com/ByteProductions/VectorCockpit/releases/latest)** · [User guide](GUIDE.md) · [Supported controls and telemetry](CONTROL-AUDIT.md) · [Privacy](#privacy-and-support)

![Vector Cockpit showing the Flight screen with simulated ship and pilot readings](docs/vector-flight.png)

Vector Cockpit is an independent, unofficial project. Neither RSI nor Cloud Imperium Games endorses or supports it.

## Quick start

1. Download the **VectorCockpit** ZIP from [Releases](https://github.com/ByteProductions/VectorCockpit/releases/latest). Extract the entire folder and open **VectorCockpit.exe**. The portable build includes .NET 10 and requires [Microsoft Edge WebView2 Runtime](https://developer.microsoft.com/microsoft-edge/webview2/).
2. Try **Demo** with simulated readings. The dashboard fills a secondary 2560 × 720 display such as the CORSAIR XENEON EDGE. On other displays, move the window and tap the expand icon.
3. In Star Citizen, open **Options → Comms, FOIP, VR & Head Tracking**. Enable **Game Telemetry**, set **Local Services Access** to **Local Only** and enter the universe.
4. Tap **Demo** in Vector Cockpit. Paste the game telemetry passphrase and tap **Connect**. The indicator changes to **Live** when data arrives. Keep the passphrase private.

**Game buttons are optional.** For read-only use, leave **Enable game buttons** unchecked. To use touch controls, enable **Game Telemetry Actions** in Star Citizen and **Enable game buttons** in the dashboard. Review [keyboard fallbacks](GUIDE.md#countermeasure-keys) before enabling them. A single tap can cut thrust or switch off shields.

## Explore the dashboard

| Screen | What you can do |
| --- | --- |
| [Flight and Ground](GUIDE.md#flight-controls) | Monitor speed, fuel, hull and shields. Call ATC, check landing gear and review service needs. |
| [MFD](GUIDE.md#mfd-power-management) | Choose four displays from 19 instruments. Adjust power priorities and open individual instruments on another monitor. |
| [On Foot](GUIDE.md#on-foot-and-local-history) | Watch vitals, suit readings and environmental warnings. Opt into local equipment and injury history. |
| [Mining and refinery](GUIDE.md#refinery-manager) | Compare mining heads, estimate fracture power and track refinery orders and costs. |
| [Blueprints](GUIDE.md#blueprint-catalog) | Download a searchable catalog, correct recipes and turn missing materials into mining targets. |

Use **Edit panels** to move, resize or hide instruments. Right-click a tab to open it in a separate window. On a touchscreen, choose **Screens → Open in a separate window**. See the [customization guide](GUIDE.md#make-it-yours).

Available data and commands vary by ship, seat and game patch. A dash indicates an unavailable reading. Live power switches show on/off state. Check the in-game MFD for numeric power allocation. Ship schematics and mining calculations are approximate.

## Privacy and support

- **Game connection.** Telemetry stays on your device over `127.0.0.1:2942`. The app does not capture the game screen, upload logs or write game files. The optional LIVE log reader keeps summaries in memory during the connection.
- **Local storage.** Layouts, planner entries, cached recipes and preferences stay in `%LOCALAPPDATA%\EdgeSystems` for compatibility with earlier builds. **Remember on this PC** protects the passphrase with Windows DPAPI for your account. Use **Forget link** to remove it. To reset all settings, close the app and move that folder aside. Keep backups private.
- **Optional downloads.** Updating blueprints or looking up missions contacts [Star Citizen Wiki](https://api.star-citizen.wiki/blueprints). The service sees your IP address and the requested page number or public blueprint ID. Searches and tracked recipes stay local.

For help or general privacy questions, contact ByteProductions through [GitHub Issues](https://github.com/ByteProductions/VectorCockpit/issues). Issues are public. Leave out credentials, logs and personal information. [Report security concerns privately](https://github.com/ByteProductions/VectorCockpit/security/advisories/new).

## Build from source

Use Windows x64 with the .NET 10 SDK and WebView2. Run these commands from the repository root with an empty publish directory.

```powershell
dotnet run -c Release --project tests
dotnet publish VectorCockpit.csproj -c Release -r win-x64 --self-contained true -p:DebugType=None -p:DebugSymbols=false -o dist/VectorCockpit
```

The tests use a loopback game simulator and an isolated WebView2 profile. Set `EDGE_CHECK_WIKI=1` to include the optional live catalog check.

## License

The original code, interface and artwork use the [Zero-Clause BSD license](LICENSE). You may use, modify and redistribute this work without an attribution requirement.

The unmodified [CIG SDK schemas](sdk/SDK_VERSION.md) are subject to [RSI’s developer terms](sdk/LICENSE). Keep the [required notice](sdk/NOTICE) and SDK license with every copy. Star Citizen integrations must remain free and noncommercial unless RSI gives prior written permission. Third-party dependencies retain their own licenses.
