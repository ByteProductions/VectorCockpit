# Vector Cockpit user guide

[Quick start](README.md#quick-start) · [Screen reference](#screens) · [Blueprints](#blueprint-catalog) · [Refinery](#refinery-manager) · [Customize the dashboard](#make-it-yours)

## Flight controls

Enabled toggles work with one tap, including shields, thrusters, weapons and main power. A tap can cut thrust or disable shields immediately. Eject, self-destruct and jettison still require confirmation.

To choose the switches on the right of the Vector Flight deck, tap **Actions → Flight controls** or open **Settings → Screens**. Pick up to seven in the order you want, then **Apply**. **Defaults** restores Gear, VTOL, Lights, Coupled, Limiter, Cruise and ESP. A switch works only when your ship reports it and the current connection lists its command. Choosing a control never sends a command. Paired phones and tablets show the same controls, and change as soon as you tap **Apply** on the PC. The Gear warning on the Landing display still appears if you remove Gear.

**Vector** is the default Flight deck. Use **Grid** to see your editable panel layout and **Vector** to switch back. Editing panels opens the grid and saves changes there. Existing custom layouts open in Grid. Existing local profiles retain their layouts, planner and saved game link.

### Ground vehicles

Ground uses the Vector deck by default. The central display shows hull and individual shield faces when reported. The bottom row has power, engines, shields, weapons, lights, doors and locks. Tap **Grid** to use your editable panels. Existing custom layouts are preserved. Tap **Vector** to switch to the new deck.

With Auto on, the Ursa driver and passenger seats open Ground. The remote turret opens Weapons. Leaving the turret returns to Ground and standing up opens On Foot.

When the SDK omits vehicle data, Ground still shows the Ursa station, location, suit, environment, objective and available weapons. Dashes mean the game has not supplied a reading. **Toggle** sends one listed SDK action with game buttons enabled. The game may reject it for your seat. An accepted command does not confirm a change in vehicle state.

### Remember game buttons

1. Enable **Game Telemetry Actions** in Star Citizen.
2. Tap the connection status and leave the passphrase blank to reuse an existing link. For a new link, enter its passphrase and check **Remember on this PC**.
3. Check **Enable game buttons** and tap **Connect**. This one checkbox also saves your choice for the link.

After successful authentication, Vector Cockpit remembers permission for the saved link on this Windows account. On restart and reconnect it requests the current action list. No command runs until you tap a button. To return to read-only mode, uncheck **Enable game buttons** and reconnect. Replacing or forgetting the link clears the previous opt-in. Power and countermeasure keyboard fallbacks are on by default with game buttons. Uncheck either group under **Settings → Game keys** and tap **Save and reconnect** to save that preference across restarts.

Tap **Actions → Inspect game** to check the current action list and all 179 telemetry field paths. Inspection works in read-only mode. A cyan corner marks a tappable control. The Flight HUD has separate Decoy and Noise buttons. They require a reported pod, remaining charges and either a listed launch command or an enabled countermeasure key. See the [screen and command audit](CONTROL-AUDIT.md) for coverage and gaps.

### MFD power management

Open **MFD** and tap the name below a display to choose **Power management**. The default layout puts it in the second slot. Tap the plant or an enabled weapons, engines or shields column to switch it on or off. **−**, **+** and **Max** request a priority change for that system. **Reset priority** sends one reset request. Cooling, radar, life support, gravity and shield emitters are indicators.

**Live** lights the entire column when that system reports On. Check the in-game MFD for the actual allocation. The SDK reports switches, with no numeric levels or total output. **Demo** lets you try simulated bars and a sample total. Switching modes clears the simulation.

1. Enable game buttons. Listed actions work directly. The game can reject a command, and the HUD never retries it with a key.
2. For missing actions the [standard keyboard defaults](https://keybinds.io/games/star-citizen) are **F5** for weapons, **F6** for engines, **F7** for shields and **F8** to reset. Decrease uses Left Alt and Max shares the increase key. Those six actions require an SDK command or a dedicated single-tap binding in game. Tap **Power keys** on the main MFD to review assignments.
3. To disable power fallback, uncheck **Power priorities** under **Settings → Game keys** and tap **Save and reconnect**. SDK actions continue to work. The keyboard path checks for a spaceship seat, fresh power telemetry and a closed game menu. Keep the game in front and close chat.

### Countermeasure keys

If the game omits launch commands, check your own assignments in Star Citizen under **Options → Keybindings → Advanced Controls Customization**. Use a dedicated single key for each launch action. Avoid keys shared with another action in the same mode.

**H** launches a decoy burst and **J** deploys noise with the [standard keyboard layout](https://keybinds.io/games/star-citizen). Change them under **Settings → Game keys**. Uncheck **Decoy and Noise** and tap **Save and reconnect** to disable that fallback. Leaving a single field unassigned also persists.

At startup the app reads the standard LIVE installation’s `USER\Client\0\Profiles\default\actionmaps.xml` locally. It checks saved keyboard overrides, ignores joystick inputs and leaves detected conflicts, complex bindings and explicit unbinds blank. If the file is unavailable, the app labels the standard defaults. Saved dashboard choices take precedence. Restart the app after changing game bindings and check any manual selections.

One tap sends one unmodified key press and release through Windows. A listed SDK action takes priority. Rejection never retries as a key. No macros, sequences, repeats or automatic launches. The game must be in front, in game with menus closed, and reporting a seated character in a spaceship with charges. The app cannot reliably detect chat or key conflicts. A key sent is no guarantee the game accepted it. The key choices persist locally. Windows input is separate from the CIG SDK and has no verified endorsement by CIG.

### Ship warnings and controls

While seated, the footer shows the highest-priority ship warning. **Missile lock** and **Incoming missile** both come from the game's MISL light. A flashing major light shows as **Incoming missile** and stays until the light drops below major. Any other missile state shows as **Missile lock**, in red when the game calls it major. The SDK does not say which state is a lock and which is a launch, so treat a red **Missile lock** as a possible launch. The game can leave this light on with no missile near you. After a minute without a change, the large banner and red edge clear and the footer shows **Missile light still on**. The full warning returns if the light goes out and comes back, turns major or starts flashing again. A second missile that does not change the light cannot be told apart. **Projectile hit** comes from HIT. The HUD also warns at 25% hull or below and shows proximity alerts. **Shields down** appears when every reported face of a powered shield reaches zero. **Terrain** appears in flight when you are about ten seconds from the ground at your current descent rate, and **Pull up** at five seconds. Both need a descent faster than 20 m/s and measure only the ground directly below, not a hillside ahead. **Terrain** stays quiet once the gear is down or on its way, and **Pull up** still warns. **Boost low** appears below 25% and **Boost depleted** when the reserve is empty or the game locks boost until it refills. Both wait until the ship has shown a charge of 30% or more and stay quiet while landed or with engines off. **Oxygen low** appears below 20% where the game reports no breathable air, including on foot. Urgent warnings also appear in large text on the main window: a major missile warning while it is reported, others for four seconds. Turn off large text, the low altitude warning or the boost warning under **Settings → Warnings**. Enable **Speak live ship warnings** there to hear them from the main window only. Choose **Ship AI · Female**, **Ship AI · Male** or the **Windows voice**, and tap **Play a sample** to check the volume. The Ship AI clips are files in the app, so nothing is sent online. If a clip cannot play, the Windows voice takes over. Repeated alerts are rate limited.

Shield walls show the layout and charge the game reports. **360°** ships have one charge for every side, shown as one closed ring. **Front / back** ships have two walls and **Quadrant** ships have four with separate charges. Walls fade as charge drops and become a dashed outline at zero.

When a shield face loses charge, an amber ripple travels inward from that section of the ring. A falling hull reading highlights the hull gauge. Shield loss alone cannot tell you what caused it or the direction of fire. A major missile warning lights the edge of the display red. While a quantum drive aligns, two rings around the ship close with the reported spool (violet) and calibration (cyan). During a jump, one ring fills with the distance covered. Streaks appear during reported travel. The route line names each stage: **Spooling**, **Calibrating**, **Ready to jump**, **In quantum** and **Cooling down**. Calibration takes only a few seconds. During a jump the speed readouts switch to km/s, worked out from the distance left because the game's own speed stops updating. A dash means there is not enough data yet. If a jump stops well short of its target, **Jump cut short** appears for up to 12 seconds with the distance covered. The live readings do not give a reason. With the log reader on, it stays quiet when you cancelled, and shows **Possible interdiction** when the game mentions a jammer and gives no other reason. Treat it as a hint, because the game can repeat the reason from an earlier jump. The game names the target only while aligning or travelling, so a marker you are only aiming at is not shown. In NAV mode, the optional log reader can show the last route you selected before that, when the game writes it to the log. A jump switches the normal thrusters off, so **THR** shows as off instead of a fault until the jump ends. The game does not report a locked target or what you are looking at. The jump ring appears when the display saw the jump begin, and the route line shows **Arrived** for eight seconds after a completed jump. These effects respect Windows reduced motion.

While seated, open **Controls → Shared layout** and copy the layout for the current ship. Use **Edit panels** to customize that copy. Returning to the same reported vehicle name selects it automatically. Other variants keep the shared layout until you create a copy for them. **Ship layout → Use shared layout** keeps the copy for later. No layout grants command or keyboard permission.

### Ship wheel and emote wheel

Tap the ship drawing to open the **ship wheel**. **Tap for wheel** and small corner brackets mark the area. It works on Flight, Weapons, Alerts and MFD Ship Status in the main window while you are in a ship seat. **Follow** below the ship still changes the view. On foot, tap **Emotes** beside the suit to open the **emote wheel**.

1. Tap a group in the inner ring. This sends nothing to the game.
2. Tap an action in the outer ring. One tap sends one action.
3. Tap **Close** in the middle when you finish.

The ship wheel has Flight, Assists, Power, Weapons, Landing, Scan & QT, Seat mode, Industry and Emergency. **Lights** is first under Flight. It stays open so you can change several settings, and closes when you leave the seat. Switches show the state the game reports. A dim action is unavailable in the current state. Groups with no listed action are hidden. **Emergency** actions, hail, docking and loading area requests ask you to confirm. Actions outside the wheel remain in the **Actions** list.

The emote wheel has Greet, Signal, Celebrate, Taunt and Mood, and closes after each emote. New emotes from a game update appear under **More**. Both wheels need game buttons enabled when you connect.

Each group has its own color and each action its own icon. After you have used three different actions, a **Most used** group shows your top six. The counts stay on this PC, and Emergency actions are never included.

### Lock the buttons

Tap **Lock** at the top so a stray touch cannot press anything in the game. The padlock turns orange and game buttons turn dashed and dim. The lock covers every window: switches, touch buttons, both wheels, the Actions list and pop-outs. Phones and tablets have their own lock. Screens, settings and readings still work. To unlock, hold the padlock for about a second. The lock stays on after a restart until you unlock it. The button appears once game buttons are available.

### Contracts on any screen

Tap the page icon at the top to open your contracts beside the current screen. The panel covers the right side, stays open while you change screens and closes with **Close** or the same icon. It shows what the **Contracts** screen shows, so the full list still needs the optional log reader. Small phones use the **Contracts** screen instead.

### What the colors mean

| Color | Meaning |
|---|---|
| Green | Reported on, ready or at a good level |
| Yellow or orange | Caution, or a level below 50% |
| Red | Warning, or a level below 20% |
| Your accent color | Shields, controls and plain information |

Guns show their product name, such as **CF-337 Panther Repeater**, with their size. The list was checked against [Star Citizen Wiki](https://api.star-citizen.wiki) on 23 December 2026. A gun added later shows its maker and type until the list is updated.

The footer line sums up the reported warning lamps and levels, such as **Caution · Shields**. The game does not say why the weapon lamp is on, so the line adds what your guns report, such as **Weapons (all guns ready)** or **Weapons (1 blocked)**. **No faults reported** means the game sent none. It is not a promise that everything works. On Foot scales show where a reading sits. Green on **Core temp** marks the usual human range, because the game does not report its own limits.

### Ship display and windows

The catalog contains 125 hull schematics. Several variants share a silhouette. The catalog includes concept vehicles. The Mk V Centaurus, Shiv and Tiburon have their own drawings, and both Stingray configurations use the broad flight pose.

Flight and the shield displays select an approximate 3D schematic from the [local hull catalog](ui/fleet.js) using the vehicle name reported by the game. The catalog groups related variants and alternative spellings. These drawings use original geometry and share components. They are not scale models. If no entry matches, the HUD shows **Diagram unavailable** and keeps the reported shield readings. No ship files are fetched or extracted.

**Follow** on Flight and MFD Ship Status estimates bank from compass turns, including turns in a hover. In a ship, heading shows a dash away from planets and moons, because a compass has no north there. Turns do not bank the drawing until the game reports altitude again. Climbing, descending, accelerating, braking and boosting change the viewing angle. Light moves across the hull while the shield ring stays fixed. Nose angle comes from vertical speed and total speed, so it holds through a steady climb or dive above about 80 m/s. It is limited at low speed or with the gear down, where a vertical descent is usually lift thrust. The SDK supplies no absolute pitch or roll. The view cannot show a roll that you hold, a nose angle while stationary or a turn with no reported heading change. Bank eases back to level after a turn ends. Landing levels the schematic. The projector pad, light and moving scan line are decoration.

Red panels show how much hull is missing. At 58% hull, about 42% of the panels are red. The SDK gives one hull percentage, so the red panels do not show where you were hit. At 0% the drawing breaks into an outline. A dash for radar altitude means no usable range reading.

Tap **Follow** to switch to a fixed **Top** view. This preference is shared across windows. Demo mode cycles through simulated maneuvers in Follow unless Windows reduced motion is enabled.

Tap **Service** on Flight or MFD for a read-only checklist of **Repair**, **Restock**, **Refuel Quantum** and **Refuel Hydrogen**. After 0.75 seconds of consistent landed readings, the button counts services to check. It flags integrity below 100%, each fuel at or below the configured threshold and one Restock if either Decoy or Noise is empty. Restock also covers ammunition and missiles. Check those in game because the SDK does not supply their counts. A clear badge does not mean all weapons are full. Percentages are rounded to whole numbers. Change the 25% default under **Settings → Warnings → Landing fuel reminder**. Missing readings show a dash and do not count. Request services and check availability and prices in the game's vehicle maintenance app. The checklist updates as telemetry changes. When you call ATC from the dashboard while landed, the reply also lists what is still due, such as **Before you go: Repair, Restock**, and the chosen voice reminds you if spoken warnings are on. Calls made in game do not trigger it. Choose **Ship service** in the MFD picker or the panel editor to keep it visible.

Some ships report zero fuel with engines off. The gauges show a dash for those readings and Service shows **Last known** when a previous level is available for the same seat and ship. Those values never trigger a low-fuel reminder. Positive readings still update with engines off, and zero counts as empty again with engines on.

Choose **Landing** in the MFD picker or panel editor for radar height, vertical speed and a 0–100 m height scale. **Gear up** appears when descending at or below 100 m with retracted gear and the ship reports it is airborne. The scale measures terrain below the ship. Gear, VTOL, lights and ATC use the same available actions as Flight. No action runs automatically.

Right-click the screen name to give that screen its own window. You can also tap the screen name, check **Open in a separate window** and tap a screen. Drag the new window to another monitor. Each tab can have one extra window. The main window keeps its tabs and controls the single shared connection. Other windows stay on their selected tab through seat changes. They share planner edits. Choose MFD slots in the main window for persistent changes. Pop-out slot changes are temporary. Closing the main window closes its pop-outs.

To keep **Power management** or another instrument on a second screen, tap any MFD display name, check **Open in a separate window**, then tap the instrument. With a mouse, right-click a display name or a choice in the picker. Each of the 19 instruments can have one independent window. Changing the original slot leaves the separate instrument in place. Its buttons use the main window's existing permissions.

To keep several instruments in one window, tap any MFD display name, then **Group displays**. Tap 2 to 4 displays in the order you want and choose **Open window**. The layout adapts to wide, square and tall windows. Use the arrows or display names inside the group to change it. Changes save with that group. You can keep eight groups. **Remove** deletes a saved group and closes its window.

Pop-outs remember their last position and size locally in `%LOCALAPPDATA%\EdgeSystems\panels.json`. Enable **Reopen pop-outs at launch** under **Settings → Screens** to reopen visible tabs and instruments left open when the main window closed. Close a pop-out individually to leave it out of the next startup. A missing monitor falls back to a window on the primary display.

Tap the pin at the top of any window to keep it above other windows. The pin fills in while it is on. Each window remembers its own choice. Pinning the main window also keeps its pop-outs above it. The pin does not take focus from the game. It works with the game in borderless or windowed mode. Exclusive full screen can still cover it.

## On Foot and local history

**Personal systems** shows overall health and a pulse animation timed to the reported heart rate. The trend shows up to 30 seconds of actual readings. A missing or zero pulse stops the animation. Unsafe air appears red and a positive ambient radiation reading appears yellow. **Light**, **Wipe visor** and **Emotes** use the current SDK action list. The wheel sorts emotes into groups. Each selection requests one action, with no keyboard fallback. The SDK must report walking or EVA with menus closed.

To add history, open **Settings → Game link**, check **Read my local LIVE Game.log**, then tap **Connect** or **Save and reconnect**. This option starts off and saves on this PC. Tap **Log** for **Equipment**, **Ships** or **Injuries**. To turn it off, uncheck the option and reconnect. With the reader on, **Session events** also lists jumps, injuries and contracts.

The reader uses only the current `Roberts Space Industries\StarCitizen\LIVE\Game.log` under Windows Program Files. It reads locally and checks the SDK player name against the login in the file. It never captures the game screen, writes game files, uploads entries or sends actions. It keeps recent summaries in memory during the connection. Disconnecting clears the display. Reconnecting can rebuild history from the current file.

Equipment entries show the last item class recorded for a slot. The list may be incomplete. Injury notifications may predate treatment. Ship entries include local control releases, route selection, related fuel estimates in unspecified units and arrivals. Some game builds omit events. History never overrides current SDK status or changes power readings.

## Screens

Health, oxygen, nutrition, hydration, hull, shields, fuel and boost turn yellow at 20–49% and red at 0–19%. Colors follow the displayed whole percentage. Missing readings stay neutral.

**Shields · NAV** shows a muted 0% when Navigation mode reports the shield system off, all reported faces are empty and the shield indicator has no fault. In SCM, depleted shields show red again. A shield fault keeps the normal warning colors in either mode.

Tap the screen name at the top for all 16 screens, or use the arrows beside it. **Auto on** follows on foot and EVA, piloting, driving, turret duty and mining. A previously saved **Auto off** setting stays off until you tap it. Manually selected views stay open until the next transition. Leave Auto off for a fixed view. The original layout remains in a separate settings key. An edited On Foot page is retained alongside the expanded preset.

| Screen | What works here | Limits |
|---|---|---|
| Flight, Ground, Systems | Vehicle state, instruments, route, countermeasures, power indicators, shields and alerts | Ship drawings are approximate. Power indicators do not allocate power. |
| On Foot | Whole-body health, pulse trend, environment, quick controls, grouped emote wheel and objective | The suit is a schematic. Its pulse line follows the reported BPM and is not a medical trace. With the optional log reader, it marks the last recorded injury for each body part, carried long guns, sidearm and melee weapon, and names the item in hand. The log does not record treatment. Tap **Clear** after healing. |
| MFD | Four independent panels with 19 choices and individual windows. Tap the name at the bottom to choose a display, or the arrows to cycle. **Comms** offers reported ATC, loading, hail and docking controls. | No contacts or active call data. |
| Session events | One timeline of seats, deaths and respawns in plain words, newest first. Green is good news, blue is a new route or contract, yellow needs attention and red is serious. | Jumps, injuries and contracts need the log reader |
| Weapons, Alerts, Navigation | Weapon and preset readiness, individual shield faces, warning states, session events and quantum travel | Values depend on the vehicle and crew station |
| Contracts | Objective and progress of the tracked contract. With the log reader on, every contract accepted this session with its open objectives, then the last four that ended | The log can miss an ending, and contracts accepted before the game started appear only once an objective changes. Delivery counts and rewards are not shown |
| Performance | Frame timing, network, server name and speed, and video memory | Enable Game Telemetry Debug Info for these readings |
| Controls, Keybinds | Custom single-tap commands and a searchable local XML export viewer | Optional single keys for countermeasures and power priorities. No binding writes. |
| Mining | Tap **123** to enter RS, mass or resistance. The matched ore and break verdict appear in large type. A table lists what 1 to 6 rocks of each ore scan as, with blueprint targets first. Compare laser heads and gadgets. Tap an ore to prepare a refinery order. | Manual entry. No screen capture or inventory detection |
| Blueprints | Pick a tracked item or browse the catalog beside its recipe. Tap each material to mark it gathered. **Still to gather** adds up what is left across every tracked blueprint, and those ores become mining targets. | Local checklist with optional Star Citizen Wiki downloads |
| Social, Org | Local roster, squads and scheduled operations | No network, invites, shared positions, presence or online membership service |

Planner entries, including callsigns and operation details, save locally even while viewing sample telemetry. Use aliases and avoid sensitive details. Raw keybinding files stay in memory. Only the explicit overrides in an exported ActionMaps XML can be searched. RS values are a fixed list built into the app. They are not read from the game, and you type in the number your scanner shows. Mining signatures are possible matches for multiples of a single ore using a [community reference](https://www.reddit.com/r/starcitizen/comments/1tshbaz/for_the_miners_rocks_and_signatures_full_breakdown/). The [community fracture model](https://rockbreaker.peacefroggaming.com/) is an estimate. Confirm both in game after patches.

### Blueprint catalog

Open **Blueprints**, tap **↗**, then **Update database** to download the [Star Citizen Wiki blueprint list](https://api.star-citizen.wiki/blueprints). Check the patch and download date above the list. The community data can lag behind the game. An incomplete ingredient warning means the listed materials need checking. The previous catalog stays available if an update fails.

Tap **Catalog** on the Blueprints screen to search offline by item, type or material. A star marks items you already track. Select a recipe to see quantities and crafting time. In the full catalog (**↗**), **Look up missions online** saves possible mission names for that blueprint and patch. Reward availability can vary. Tap **Track this** (or **Review & track** in the full catalog), correct any details and tap **Save**. Use **+ Your own** for manual entry. Separate materials with commas, for example `Agricium x 0.36 SCU, Hadanite x 7`. Tap a tracked item's name to edit it. Updates leave saved recipes and progress alone.

The checklist tracks full ingredients. Mark each one gathered once you have enough. It does not read inventory, detect blueprint ownership or claim rewards.

### Refinery manager

On **Mining** or **Blueprints**, tap **+ Order** or tap a matching ore on the scan panel. Enter a station, material and remaining time. Tap **123** beside a number for the touch keypad. Tap **↗** to open the full manager. Orders run concurrently, with the earliest deadline first. A timer measures elapsed time since entry. Editing the remaining time resets its progress. Editing other details preserves the deadline.

Select a method and enter raw SCU to estimate output and processing fees. The nine presets use [SCMINER’s Star Citizen 5.0 examples](https://scminer.rocks/data/refineries), scaling the example processing fees linearly from a 32 SCU batch. Actual yields and fees can vary with ore, station and patch. Enter the terminal's **Quoted SCU** and **Quoted fee** to override either estimate, or use **Manual quote** without a preset. Sale price is per refined SCU. Estimated profit equals output times sale price minus the total processing fee and any other costs entered, including ore costs. Missing amounts appear as dashes.

The **Refinery ready** badge appears in the footer of every open dashboard window when a timer expires. Tap it to review orders without leaving your screen. Check the terminal before marking an order **Collected**. **History** keeps collected orders and lets you reopen them. When a material matches an outstanding blueprint ingredient by name, use **Mark gathered** in History after confirming you have enough. This updates the local checklist only. Orders and deadlines stay on this PC, including when the dashboard is closed. The app checks overdue timers at startup.

### Mining equipment

**Mining ship detection**. Flight offers a Mining shortcut in recognized mining ships. With Auto on, the SDK's mining operator mode takes priority over a generic gunner role. The [weapon list](sdk/sc/game/telemetry/v1/types.proto) may omit mining tools. If a single distinct known head name appears, **SDK list** identifies the source. This only identifies a reported name. It cannot verify an active hardpoint, fitted modules or modified output. Tap the head to inspect matches or override the estimate. Multiple matches require choosing a head. Saved choices are local to the ship model and, for the MOLE, the reported seat when available. Log references and stock equipment never select a head.

**Teach’s Special**. The [seven listed editions](https://starcitizen.tools/Teach%27s_special) use the corresponding Fortune, Golem, MOLE, Nomad, Reclaimer, Starfarer and Vulture schematics. Golem and MOLE editions keep separate mining head choices from standard models. The picker labels the [Golem’s Pitman](https://api.star-citizen.wiki/vehicles/bb95e327-e58c-402d-a408-caccb3824ed2) and Teach’s MOLE head mix as stock references when the SDK omits the head. Verify the installed equipment in game.

**Mining heads**. Select a stock head and enter the rock's raw resistance before any laser or gadget changes. The selection is saved locally. For a modified laser or a crew, choose **Manual** and enter combined effective power and adjusted resistance before gadgets. The calculation estimates the percentage of available power required, not an exact throttle setting. It assumes optimal distance and multiplies resistance by the head modifier and then at most one gadget modifier. The estimate uses [Outfliers head specifications](https://www.outflierssc.com/mining/mining-equipment) and [UEX gadget values](https://uexcorp.space/mining/components/). Check the current patch in game. Sabir reduces resistance by 50% and raises instability by 15%. OptiMax reduces resistance by 30% and narrows the optimal window by 30%. **Can break** means the laser needs 85% of its power or less. **Only just** means 86 to 100%. **Needs a gadget** means Sabir brings it within reach, and **Can't break** means even Sabir is not enough. The recommendation considers fracture power only. An RS match alone cannot confirm the ore or its quantity.

## Make it yours

- Select **Edit panels**, then tap a panel to change its widget, label, size or position. The miniature grid lets you tap a starting cell. Gray cells are in use. Red indicates an invalid placement.
- Drag onto free space or swap two equal-sized panels. **Hide panel** keeps it in **+ Panel** on that tab. Tap **Done** after editing.
- **Settings.** The sliders icon opens every setting in one window: Game link, Game keys, Look, Warnings, Screens, Phone or tablet, Stream overlay, and Updates. Tapping **Demo** or **Live** opens it at Game link. Changes save as you make them, except on Game link and Game keys, which start when you tap **Connect** or **Save and reconnect**.
- For more space open **Settings → Screens → + New tab**, then select the new tab. Choose **Custom readings** for any four supported fields. Individual readings with a scale can use a number, dial or bar. Speed and G-force dials use visual reference scales of 1,400 m/s and 12 G. Numeric readings can exceed those scales.
- For a 12-hour or 24-hour clock, open **Settings → Look** and set **Clock**. Log, injury and order times follow it.
- For easier reading, open **Settings → Look** and set **Text size** to 115% or 130%. Labels, lists and buttons grow in every window. Large readings such as speed and the header controls keep their size, and text in tight panels grows only as far as it fits.
- **Ship brand colors.** The Flight, MFD, Systems, Weapons and Navigation screens and their pop-outs take a color from the maker of the ship you are in, including the ship drawing. Turret seats count too, and Mining takes the color while you operate a mining laser. Other screens, on foot and ground vehicles, including their turrets, keep your accent color. Green, yellow, orange and red still mean good, low, caution and critical. The colors are our own picks because the game does not report its own, so while you sit in a ship you can change that brand's color under **Settings → Look**. Uncheck **Color ship screens by the ship's brand** to use your accent color everywhere.
- **Look** also sets the header name, font and colors, and **Default look** restores the original font, colors, brand colors and text size. **Screens** sets which tabs show, their order and their names. Layout changes save on this computer.
- For commands, enable **Game Telemetry Actions** in the game and **Enable game buttons** when connecting. Add a **Touch button** on **Controls** or another tab. Choose one action from the game's list. Read the command carefully before tapping. Each deliberate tap requests one action. The game can reject it. No macros or automated actions. Demo commands are simulated. Saved buttons only work when the connected game lists the same command. A hold duration is available for commands the game marks holdable.
- Keep Star Citizen in front while using the touchscreen. HUD buttons, command lists and pop-out panels block window activation and WebView keyboard focus during ordinary taps. Tapping a text field or picker, or editing panels, allows keyboard focus. Return to the game after typing.
- Vector Cockpit handles one finger per dashboard window and sends touchscreen contacts directly to the HUD. If a driver sends mouse clicks instead, the app treats them as mouse clicks.
- During a HUD touch, if Star Citizen is in front and already confines a hidden pointer to its window, Vector Cockpit holds the desktop pointer at that spot. Lifting your finger, losing contact, or starting text entry ends the hold. It also stops if you switch apps or after five seconds. This can briefly limit mouse movement during a hold.

## Phone, tablet or second PC

Show the dash in the browser of your own phone, tablet or second PC on the same home network, and press ship buttons from there. It is off until you switch it on.

1. Open **Settings → Phone or tablet** and turn on **Show the dash on my own devices**. If Windows asks about the firewall, allow **private networks**. Windows can ask again after you move to a new version.
2. Scan the code with the device's camera, then tap **Connect this device**. With no camera, open the address shown and type the code.
3. The device stays connected to that PC after a restart. Select **Remove** in the same place to shut it out at once.

### Add it to the home screen

An icon on the home screen opens the dash like its own app.

- **iPhone or iPad.** Scan the code. Before you connect, tap **Share → Add to Home Screen**, open the new icon and tap **Connect this device** there. Apple keeps the icon's sign-in separate from Safari, so an icon added later asks for a code once.
- **Android.** Connect first, then open the browser menu and tap **Add to Home screen**. Some browsers open the icon in a normal tab because a home address has no HTTPS. Use the full screen button at the top right in that case.

The icon points to your PC's address, so add it again if your router changes that address. A fixed address for the PC in your router settings prevents this.

### Good to know

- **Ship buttons.** A connected device can press the same game buttons as the PC: switches, touch buttons, both wheels and the Actions list. Turn on **Enable game buttons** on the PC first. That switch covers every device, so without it they only show readings. Your PC makes the same checks as for its own buttons, Emergency actions still ask you to confirm, and each tap is sent once and never repeated. Devices connected in an earlier version get buttons too. Select **Remove** for any that should not have them.
- **Lock.** The padlock on a device locks that device only. The padlock on the PC locks the PC's windows only.
- **Any screen size.** Panels arrange themselves for the device: two columns on an upright phone, four on an upright tablet and the desktop layout on wider screens. Turn the device and it rearranges. Text size, colors and the clock are set separately on each device.
- **Screens.** Flight, On Foot, Ground, MFD, Systems, Weapons, Navigation, Contracts, Alerts, Mining and Performance. Blueprints, Refinery, Keybinds, Social, Org and Controls stay on the PC.
- **No sound.** Spoken warnings always play on the PC. A phone or tablet shows the same warnings on screen and stays silent.
- **Lost link.** If the PC app closes or the Wi-Fi drops, the device clears its readings within about seven seconds and keeps trying to reconnect.
- **If it does not open:** check that both are on the same network, that it is not a guest network, and that Windows treats the network as private. If your router gives the PC a new address, scan a new code.
- Set the device's own screen timeout to stay on.

Codes work once, for up to five minutes, while that section is open. Up to ten devices can connect. The link is not encrypted, so someone already on your network could read it and press buttons as your device. Use it only on a network you trust.

## Stream overlay for OBS

Show your ship, shields, speed and alerts on your stream with a see-through overlay. It moves with your ship, flares on the side that is hit and fills its rings as you line up a jump. It is off until you switch it on.

1. Open **Settings → Stream overlay** and turn on **Show Vector on my stream**.
2. Tap **Copy link**. In OBS, add a **Browser** source, paste the link and set the size to 1920 x 1080.
3. Tap **Show a sample for 30 seconds** to place it without flying. Made-up numbers are marked **Sample** on the picture.

Under **Show viewers**, switch off any part you do not want: **Ship and shields**, **Speed and boost** or **Alerts**.

### Hide your star map

Vector can cover the stream while your star map is open. The cover says **Star map open**, and your ship and speed stay on top of it.

- It is on with the overlay. Switch it off under **Settings → Stream overlay → Star map**.
- Keep Vector at the top of the source list in OBS. The cover hides only what is below it, in scenes that include Vector.
- The game does not report that the map is open. Vector watches your star map key, normally **F2**, and **Esc**, only while the game is in front. It also covers when you use Vector's own **Star map** button.
- It cannot see a map opened another way, such as from the mobiGlas, with a joystick button or with a key combination. Use **Cover the stream now** for those.
- The map can show for a moment before the cover appears. Before you rely on it, make a short recording and look for the map.
- When Vector is not sure the map is closed, the cover stays. Tap **Stream covered · Clear** at the bottom of the dash.

### What viewers see

- **Sent:** ship type, maker, hull, shields, speed, boost, how the ship leans, jump progress, and alerts for hits, shields down, hull critical, missiles and jumps.
- **Never sent:** your location, destination, distance, arrival time, height, heading, contracts, money, CrimeStat, names, server or session log. Pull up, Terrain, Proximity and Oxygen warnings are left out because they hint at where you are.
- **Your game video is separate.** It can still show your location or chat, and viewers can hear any warning Vector speaks if OBS records its sound.
- The overlay fades out on foot, in a ground vehicle, or when readings stop.

### Good to know

- **Sound.** The overlay is silent. Vector's spoken warnings reach viewers through **Desktop Audio** in OBS, like any other program on your PC.
- **Delay.** Use **Stream Delay** in OBS under **Settings → Advanced**. It holds back picture and sound together.
- **Blank in OBS?** Start Vector, then press **Refresh** on the source. After that it returns by itself when Vector restarts.
- **New link** stops the old link at once. Use it if the link was shown on stream. The link works only on this PC.

## Privacy and support

- **Game connection.** Telemetry stays on your PC over `127.0.0.1:2942`, unless you turn on **Phone or tablet** to use it on your own devices at home. Readings and button presses go straight across your home network on port 2943, never through the internet, and leave out your passphrase. **Stream overlay** is also off by default. It gives OBS on the same PC a short list of readings on port 2944 and nothing else. The app does not capture the game screen, upload logs or write game files. The optional LIVE log reader keeps summaries in memory during the connection.
- **Local storage.** Layouts, planner entries, cached recipes and preferences stay in `%LOCALAPPDATA%\EdgeSystems` for compatibility with earlier builds. **Remember on this PC** protects the passphrase with Windows DPAPI for your account. Use **Forget link** to remove it. To reset all settings, close the app and move that folder aside. Keep backups private.
- **Update check.** At launch, and when you tap **Check now**, the app asks GitHub for the public Vector Cockpit release list. GitHub sees your IP address and the app name. No install ID, game data or usage is sent, and nothing is downloaded or installed by itself. Turn it off under **Settings → Updates → Check GitHub for a new version at launch**. The download total shown there is GitHub's own count of release ZIPs, not a count of people or active installs.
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

The [interactive demo](https://byteproductions.github.io/VectorCockpit/) runs on GitHub Pages. Seven scenarios use simulated telemetry, a sample planner and fictional recipes. Buttons change the simulation. The demo has no game connection, passphrase field, file import or online catalog. All changes stay in memory until the page reloads.

To build the static site from the repository root, run `node demo/build.mjs` with a current version of Node.js. The builder uses only built-in modules and requires an empty output directory. It defaults to `dist/demo`. Serve that directory with a local HTTP server to test it. The public site serves only the generated files at the root of the separate `gh-pages` branch.
