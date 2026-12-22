# Vector Cockpit user guide

[Quick start](README.md#quick-start) · [Screen reference](#screens) · [Blueprints](#blueprint-catalog) · [Refinery](#refinery-manager) · [Customize the dashboard](#make-it-yours)

## Flight controls

Enabled toggles work with one tap, including shields, thrusters, weapons and main power. A tap can cut thrust or disable shields immediately. Eject, self-destruct and jettison still require confirmation.

**Vector** is the default Flight deck. Use **Grid** to see your editable panel layout and **Vector** to switch back. Editing panels opens the grid and saves changes there. Existing custom layouts open in Grid. Existing local profiles retain their layouts, planner and saved game link.

### Ground vehicles

Ground uses the Vector deck by default. The central display shows hull and individual shield faces when reported. The bottom row has power, engines, shields, weapons, lights, doors and locks. Tap **Grid** to use your editable panels. Existing custom layouts are preserved. Tap **Vector** to switch to the new deck.

With Auto on, the Ursa driver and passenger seats open Ground. The remote turret opens Weapons. Leaving the turret returns to Ground and standing up opens On Foot.

When the SDK omits vehicle data, Ground still shows the Ursa station, location, suit, environment, objective and available weapons. Dashes mean the game has not supplied a reading. **Toggle** sends one listed SDK action with game buttons enabled. The game may reject it for your seat. An accepted command does not confirm a change in vehicle state.

### Remember game buttons

1. Enable **Game Telemetry Actions** in Star Citizen.
2. Tap the connection status and leave the passphrase blank to reuse an existing link. For a new link, enter its passphrase and check **Remember on this PC**.
3. Check **Enable game buttons** and tap **Connect**. This one checkbox also saves your choice for the link.

After successful authentication, Vector Cockpit remembers permission for the saved link on this Windows account. On restart and reconnect it requests the current action list. No command runs until you tap a button. To return to read-only mode, uncheck **Enable game buttons** and reconnect. Replacing or forgetting the link clears the previous opt-in. Power and countermeasure keyboard fallbacks are on by default with game buttons. Uncheck either group under **Live** and tap **Connect** to save that preference across restarts.

Tap **Actions → Inspect game** to check the current action list and all 179 telemetry field paths. Inspection works in read-only mode. A cyan corner marks a tappable control. The Flight HUD has separate Decoy and Noise buttons. They require a reported pod, remaining charges and either a listed launch command or an enabled countermeasure key. See the [screen and command audit](CONTROL-AUDIT.md) for coverage and gaps.

### MFD power management

Open **MFD** and tap the name below a display to choose **Power management**. The default layout puts it in the second slot. Tap the plant or an enabled weapons, engines or shields column to switch it on or off. **−**, **+** and **Max** request a priority change for that system. **Reset priority** sends one reset request. Cooling, radar, life support, gravity and shield emitters are indicators.

**Live** lights the entire column when that system reports On. Check the in-game MFD for the actual allocation. The SDK reports switches, with no numeric levels or total output. **Demo** lets you try simulated bars and a sample total. Switching modes clears the simulation.

1. Enable game buttons. Listed actions work directly. The game can reject a command, and the HUD never retries it with a key.
2. For missing actions the [standard keyboard defaults](https://keybinds.io/games/star-citizen) are **F5** for weapons, **F6** for engines, **F7** for shields and **F8** to reset. Decrease uses Left Alt and Max shares the increase key. Those six actions require an SDK command or a dedicated single-tap binding in game. Tap **Power keys** on the main MFD to review assignments.
3. To disable power fallback, uncheck **Power priorities** in the connection dialog and tap **Connect**. SDK actions continue to work. The keyboard path checks for a spaceship seat, fresh power telemetry and a closed game menu. Keep the game in front and close chat.

### Countermeasure keys

If the game omits launch commands, check your own assignments in Star Citizen under **Options → Keybindings → Advanced Controls Customization**. Use a dedicated single key for each launch action. Avoid keys shared with another action in the same mode.

**H** launches a decoy burst and **J** deploys noise with the [standard keyboard layout](https://keybinds.io/games/star-citizen). Use **Live → Decoy and Noise key bindings** to change them. Uncheck **Decoy and Noise** and tap **Connect** to disable that fallback. Leaving a single field unassigned also persists.

At startup the app reads the standard LIVE installation’s `USER\Client\0\Profiles\default\actionmaps.xml` locally. It checks saved keyboard overrides, ignores joystick inputs and leaves detected conflicts, complex bindings and explicit unbinds blank. If the file is unavailable, the app labels the standard defaults. Saved dashboard choices take precedence. Restart the app after changing game bindings and check any manual selections.

One tap sends one unmodified key press and release through Windows. A listed SDK action takes priority. Rejection never retries as a key. No macros, sequences, repeats or automatic launches. The game must be in front, in game with menus closed, and reporting a seated character in a spaceship with charges. The app cannot reliably detect chat or key conflicts. A key sent is no guarantee the game accepted it. The key choices persist locally. Windows input is separate from the CIG SDK and has no verified endorsement by CIG.

### Ship warnings and controls

While seated, the footer shows the highest-priority ship warning. **Missile warning** and **Incoming missile** correspond to the game's minor and major MISL states. The SDK does not identify a separate lock or launch. **Projectile hit** comes from HIT. The HUD also warns at 25% hull or below and shows proximity alerts. Enable **Speak live ship warnings** in Display settings for local Windows speech from the main window only. Repeated alerts are rate limited.

A brief highlight marks a falling shield face or hull reading. Shield loss alone cannot tell you what caused it or the direction of fire. Quantum streaks appear during reported travel. These effects respect Windows reduced motion.

While seated, open **Controls → Shared layout** and copy the layout for the current ship. Use **Edit panels** to customize that copy. Returning to the same reported vehicle name selects it automatically. Other variants keep the shared layout until you create a copy for them. **Ship layout → Use shared layout** keeps the copy for later. No layout grants command or keyboard permission.

### Ship display and windows

The catalog contains 125 hull schematics. Several variants share a silhouette. The catalog includes concept vehicles. The Mk V Centaurus, Shiv and Tiburon have their own drawings, and both Stingray configurations use the broad flight pose.

Flight and the shield displays select an approximate 3D schematic from the [local hull catalog](ui/fleet.js) using the vehicle name reported by the game. The catalog groups related variants and alternative spellings. These drawings use original geometry and share components. They are not scale models. If no entry matches, the HUD shows **Diagram unavailable** and keeps the reported shield readings. No ship files are fetched or extracted.

**Follow** on Flight and MFD Ship Status responds to changes in compass heading, including turns in a hover. It estimates bank from turn rate and pitch from climb or descent relative to speed. Speed streaks and exhaust show motion and thrust. Tap **Follow** to switch to a fixed **Top** view. This preference is shared across windows. The SDK supplies no absolute pitch or roll, so a pure roll or a turn with no reported heading change cannot be reproduced. Landing levels the schematic. A dash for radar altitude means no usable range reading.

Tap **Service** on Flight or MFD for a read-only checklist of **Repair**, **Restock**, **Refuel Quantum** and **Refuel Hydrogen**. After 0.75 seconds of consistent landed readings, the button counts services to check. It flags integrity below 100%, each fuel at or below the configured threshold and one Restock if either Decoy or Noise is empty. Restock also covers ammunition and missiles. Check those in game because the SDK does not supply their counts. A clear badge does not mean all weapons are full. Percentages are rounded to whole numbers. Change the 25% default under **Display settings → Landing fuel reminder**. Missing readings show a dash and do not count. Request services and check availability and prices in the game's vehicle maintenance app. The checklist updates as telemetry changes. Choose **Ship service** in the MFD picker or the panel editor to keep it visible.

Some ships report zero fuel with engines off. The gauges show a dash for those readings and Service shows **Last known** when a previous level is available for the same seat and ship. Those values never trigger a low-fuel reminder. Positive readings still update with engines off, and zero counts as empty again with engines on.

Choose **Landing** in the MFD picker or panel editor for radar height, vertical speed and a 0–100 m height scale. **Gear up** appears when descending at or below 100 m with retracted gear and the ship reports it is airborne. The scale measures terrain below the ship. Gear, VTOL, lights and ATC use the same available actions as Flight. No action runs automatically.

Right-click a tab or choose **Screens → Open in a separate window** and tap a tab. Drag the new window to another monitor. Each tab can have one extra window. The main window keeps its tabs and controls the single shared connection. Other windows stay on their selected tab through seat changes. They share planner edits. Choose MFD slots in the main window for persistent changes. Pop-out slot changes are temporary. Closing the main window closes its pop-outs.

To keep **Power management** or another instrument on a second screen, tap any MFD display name, check **Open in a separate window**, then tap the instrument. With a mouse, right-click a display name or a choice in the picker. Each of the 19 instruments can have one independent window. Changing the original slot leaves the separate instrument in place. Its buttons use the main window's existing permissions.

Pop-outs remember their last position and size locally in `%LOCALAPPDATA%\EdgeSystems\panels.json`. Enable **Reopen pop-outs at launch** in Display settings to reopen visible tabs and instruments left open when the main window closed. Close a pop-out individually to leave it out of the next startup. A missing monitor falls back to a window on the primary display.

## On Foot and local history

**Personal systems** shows overall health and a pulse animation timed to the reported heart rate. The trend shows up to 30 seconds of actual readings. A missing or zero pulse stops the animation. Unsafe air appears red and a positive ambient radiation reading appears yellow. **Light**, **Wipe visor** and **Emotes** use the current SDK action list. The wheel shows up to eight emotes per page. Each selection requests one action, with no keyboard fallback. The SDK must report walking or EVA with menus closed.

To add history, open the connection dialog, check **Read my local LIVE Game.log**, then **Connect**. This option starts off and saves on this PC. Tap **Log** for **Equipment**, **Ships** or **Injuries**. To turn it off, uncheck the option and reconnect.

The reader uses only the current `Roberts Space Industries\StarCitizen\LIVE\Game.log` under Windows Program Files. It reads locally and checks the SDK player name against the login in the file. It never captures the game screen, writes game files, uploads entries or sends actions. It keeps recent summaries in memory during the connection. Disconnecting clears the display. Reconnecting can rebuild history from the current file.

Equipment entries show the last item class recorded for a slot. The list may be incomplete. Injury notifications may predate treatment. Ship entries include local control releases, route selection, related fuel estimates in unspecified units and arrivals. Some game builds omit events. History never overrides current SDK status or changes power readings.

## Screens

Health, oxygen, nutrition, hydration, hull, shields, fuel and boost turn yellow at 20–49% and red at 0–19%. Colors follow the displayed whole percentage. Missing readings stay neutral.

**Shields · NAV** shows a muted 0% when Navigation mode reports the shield system off, all reported faces are empty and the shield indicator has no fault. In SCM, depleted shields show red again. A shield fault keeps the normal warning colors in either mode.

Tap **Screens** for all 16 tabs, or use the arrows next to the screen name. **Auto on** follows on foot and EVA, piloting, driving, turret duty and mining. A previously saved **Auto off** setting stays off until you tap it. Manually selected views stay open until the next transition. Leave Auto off for a fixed view. The original layout remains in a separate settings key. An edited On Foot page is retained alongside the expanded preset.

| Screen | What works here | Limits |
|---|---|---|
| Flight, Ground, Systems | Vehicle state, instruments, route, countermeasures, power indicators, shields and alerts | Ship drawings are approximate. Power indicators do not allocate power. |
| On Foot | Whole-body health, pulse trend, environment, quick controls, emote wheel and objective | The suit is a schematic. Equipment and injury history require the optional log reader. |
| MFD | Four independent panels with 19 choices and individual windows. Tap the name at the bottom to choose a display, or the arrows to cycle. **Comms** offers reported ATC, loading, hail and docking controls. | No contacts or active call data. |
| Weapons, Alerts, Navigation | Weapon and preset readiness, individual shield faces, warning states, session events and quantum travel | Values depend on the vehicle and crew station |
| Contracts | Last reported objective and progress of the tracked contract | No catalog of every held mission or reward |
| Performance | Frame timing, network, server and video memory | Enable Game Telemetry Debug Info for these readings |
| Controls, Keybinds | Custom single-tap commands and a searchable local XML export viewer | Optional single keys for countermeasures and power priorities. No binding writes. |
| Mining | Tap **123** to enter RS, mass or resistance. Compare laser heads and gadgets. Tap an ore to prepare a refinery order. | Manual entry. No screen capture or inventory detection |
| Blueprints | Search cached recipes or add your own. Tap each material to mark it gathered. Outstanding materials become mining targets. | Local checklist with optional Star Citizen Wiki downloads |
| Social, Org | Local roster, squads and scheduled operations | No network, invites, shared positions, presence or online membership service |

Planner entries, including callsigns and operation details, save locally even while viewing sample telemetry. Use aliases and avoid sensitive details. Raw keybinding files stay in memory. Only the explicit overrides in an exported ActionMaps XML can be searched. Mining signatures are possible matches for multiples of a single ore using a [community reference](https://www.reddit.com/r/starcitizen/comments/1tshbaz/for_the_miners_rocks_and_signatures_full_breakdown/). The [community fracture model](https://rockbreaker.peacefroggaming.com/) is an estimate. Confirm both in game after patches.

### Blueprint catalog

Open **Blueprints → Catalog → Update database** to download the [Star Citizen Wiki blueprint list](https://api.star-citizen.wiki/blueprints). Check the patch and download date above the list. The community data can lag behind the game. An incomplete ingredient warning means the listed materials need checking. The previous catalog stays available if an update fails.

Search offline by item, type or material. Select a recipe to see quantities and crafting time. **Look up missions online** saves possible mission names for that blueprint and patch. Reward availability can vary. Tap **Review & track**, correct any details and tap **Save**. Use **+ Blueprint** for manual entry. Separate materials with commas, for example `Agricium x 0.36 SCU, Hadanite x 7`. Tap a tracked item's name to edit it. Updates leave saved recipes and progress alone.

The checklist tracks full ingredients. Mark each one gathered once you have enough. It does not read inventory, detect blueprint ownership or claim rewards.

### Refinery manager

On **Mining** or **Blueprints**, tap **+ Order** or tap a matching ore on the scan panel. Enter a station, material and remaining time. Tap **123** beside a number for the touch keypad. Tap **↗** to open the full manager. Orders run concurrently, with the earliest deadline first. A timer measures elapsed time since entry. Editing the remaining time resets its progress. Editing other details preserves the deadline.

Select a method and enter raw SCU to estimate output and processing fees. The nine presets use [SCMINER’s Star Citizen 5.0 examples](https://scminer.rocks/data/refineries), scaling the example processing fees linearly from a 32 SCU batch. Actual yields and fees can vary with ore, station and patch. Enter the terminal's **Quoted SCU** and **Quoted fee** to override either estimate, or use **Manual quote** without a preset. Sale price is per refined SCU. Estimated profit equals output times sale price minus the total processing fee and any other costs entered, including ore costs. Missing amounts appear as dashes.

The **Refinery ready** badge appears in the footer of every open dashboard window when a timer expires. Tap it to review orders without leaving your screen. Check the terminal before marking an order **Collected**. **History** keeps collected orders and lets you reopen them. When a material matches an outstanding blueprint ingredient by name, use **Mark gathered** in History after confirming you have enough. This updates the local checklist only. Orders and deadlines stay on this PC, including when the dashboard is closed. The app checks overdue timers at startup.

### Mining equipment

**Mining ship detection**. Flight offers a Mining shortcut in recognized mining ships. With Auto on, the SDK's mining operator mode takes priority over a generic gunner role. The [weapon list](sdk/sc/game/telemetry/v1/types.proto) may omit mining tools. If a single distinct known head name appears, **SDK list** identifies the source. This only identifies a reported name. It cannot verify an active hardpoint, fitted modules or modified output. Tap the head to inspect matches or override the estimate. Multiple matches require choosing a head. Saved choices are local to the ship model and, for the MOLE, the reported seat when available. Log references and stock equipment never select a head.

**Teach’s Special**. The [seven listed editions](https://starcitizen.tools/Teach%27s_special) use the corresponding Fortune, Golem, MOLE, Nomad, Reclaimer, Starfarer and Vulture schematics. Golem and MOLE editions keep separate mining head choices from standard models. The picker labels the [Golem’s Pitman](https://api.star-citizen.wiki/vehicles/bb95e327-e58c-402d-a408-caccb3824ed2) and Teach’s MOLE head mix as stock references when the SDK omits the head. Verify the installed equipment in game.

**Mining heads**. Select a stock head and enter the rock's raw resistance before any laser or gadget changes. The selection is saved locally. For a modified laser or a crew, choose **Manual** and enter combined effective power and adjusted resistance before gadgets. The calculation estimates the percentage of available power required, not an exact throttle setting. It assumes optimal distance and multiplies resistance by the head modifier and then at most one gadget modifier. The estimate uses [Outfliers head specifications](https://www.outflierssc.com/mining/mining-equipment) and [UEX gadget values](https://uexcorp.space/mining/components/). Check the current patch in game. Sabir reduces resistance by 50% and raises instability by 15%. OptiMax reduces resistance by 30% and narrows the optimal window by 30%. The recommendation considers fracture power only. An RS match alone cannot confirm the ore or its quantity.

## Make it yours

- Select **Edit panels**, then tap a panel to change its widget, label, size or position. The miniature grid lets you tap a starting cell. Gray cells are in use. Red indicates an invalid placement.
- Drag onto free space or swap two equal-sized panels. **Hide panel** keeps it in **+ Panel** on that tab. Tap **Done** after editing.
- For more space use the sliders icon → **+ New tab** → **Apply**, then select the new tab. Choose **Custom readings** for any four supported fields. Individual readings with a scale can use a number, dial or bar. Speed and G-force dials use visual reference scales of 1,400 m/s and 12 G. Numeric readings can exceed those scales.
- The sliders icon also controls the header name, font, accent, background and tab visibility, order and names. Layout changes save on this computer.
- For commands, enable **Game Telemetry Actions** in the game and **Enable game buttons** when connecting. Add a **Touch button** on **Controls** or another tab. Choose one action from the game's list. Read the command carefully before tapping. Each deliberate tap requests one action. The game can reject it. No macros or automated actions. Demo commands are simulated. Saved buttons only work when the connected game lists the same command. A hold duration is available for commands the game marks holdable.
- Keep Star Citizen in front while using the touchscreen. HUD buttons, command lists and pop-out panels block window activation and WebView keyboard focus during ordinary taps. Tapping a text field or picker, or editing panels, allows keyboard focus. Return to the game after typing.
- Vector Cockpit handles one finger per dashboard window and sends touchscreen contacts directly to the HUD. If a driver sends mouse clicks instead, the app treats them as mouse clicks.
- During a HUD touch, if Star Citizen is in front and already confines a hidden pointer to its window, Vector Cockpit holds the desktop pointer at that spot. Lifting your finger, losing contact, or starting text entry ends the hold. It also stops if you switch apps or after five seconds. This can briefly limit mouse movement during a hold.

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

### Browser demo

The [interactive demo](https://byteproductions.github.io/VectorCockpit/) runs on GitHub Pages. Six scenarios use simulated telemetry, a sample planner and fictional recipes. Buttons change the simulation. The demo has no game connection, passphrase field, file import or online catalog. All changes stay in memory until the page reloads.

To build the static site from the repository root, run `node demo/build.mjs` with a current version of Node.js. The builder uses only built-in modules and requires an empty output directory. It defaults to `dist/demo`. Serve that directory with a local HTTP server to test it. The public site serves only the generated files at the root of the separate `gh-pages` branch.
