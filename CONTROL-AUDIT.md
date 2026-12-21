# Vector Cockpit · Controls and telemetry

Vector Flight provides direct controls for the speed limiter, cruise and ESP when available. The Grid layout retains customizable controls. To restore SDK permissions on a saved link, see [Remember game buttons](GUIDE.md#remember-game-buttons).

Use **Actions → Inspect game** on a live connection. Search by command name or category, or switch to telemetry fields. Refresh after changing seats. Inspection requests the current list without triggering an action. A field can exist in the schema while its parent block is absent in the current frame. Repeated records use the first item for the presence check. A present proto3 scalar with no presence flag may hold a default value.

## Flight HUD

**Call ATC** sits beside **Flight Ready** in both layouts. One tap sends the game's `v_atc_request` when available. An accepted request does not confirm landing or takeoff clearance.

**Doors** toggles all doors and **Locks** toggles all door locks with one tap. Find them below Altitude in Vector or in Active Vehicle in Grid. Opened and unlocked appear in amber. A button stays disabled until the game reports its state and the connection allows its toggle.

**Checking** means Flight is waiting for consistent door readings after a screen, seat, vehicle or master mode change. The initial check takes at least half a second and sends no commands. **Open ?** means the game has reported open since entry without a confirmed closed reading. The SDK reports a single state for the ship and cannot identify an open door or ramp. **—** means no usable status is available.

After tapping **Locks**, an ellipsis marks a pending change. If telemetry still shows the same state after 2.5 seconds, a question mark marks that reading as unconfirmed. A later change clears the warning. The dashboard never guesses the new state or retries the toggle.

**Decoy** and **Noise** are in Active Vehicle, Weapons and the Countermeasures MFD. Flight shows one total per type. A cyan corner marks a control. Each launch requires charges, game buttons enabled, and either its exact launch action or the optional one-key mapping in [connection settings](GUIDE.md#countermeasure-keys). The game decides whether the request succeeds. Grey tiles show missing data, an empty pod, read-only access or an unlisted command.

**Flight status** offers gear, VTOL, coupled flight, lights and Flight Ready when available. Gear retraction is blocked while landed. **Power systems** toggles the plant, thrusters, weapons and shield generators with one tap. Cooling, sensors, life support, gravity and emitters are indicators here. The searchable Actions menu and configurable Controls page also expose game-listed commands without dedicated tiles.

## MFD power and configuration

The power display contains six vertical switch indicators, two auxiliary indicators and a main plant switch. An enabled switch uses its toggle if available, otherwise the listed explicit on/off action for the opposite of its reported state. Numeric power usage and capacity appear in Demo only. The SDK field [VehiclePowerState](sdk/sc/game/telemetry/v1/types.proto) contains nine booleans.

Priority commands use `v_engineering_assignment_{weapons,engine,shields}_{decrease,increase,max}` and `v_engineering_assignment_reset` when returned by the game. [Power keys](GUIDE.md#mfd-power-management) are optional for missing assignments. With game buttons on, missing SDK actions use single taps by default for increase and reset. Each keyboard group has a persistent opt-out. The foreground check and allowlist apply to all taps. No automatic repeats or retries.

The configuration display separates Flight, Weapons and HUD options. A cyan corner indicates an available control. The weapon list only labels membership in the reported preset.

## Screen coverage

| Screen | Vector Cockpit coverage | Gaps |
|---|---|---|
| On Foot | Heart rate, suit, environment, status, objective, events, flashlight, visor wipe and emote wheel. Optional local equipment and injury history. | No equipped models or confirmed current injury tiers. |
| Flight | Flight, Systems, Navigation, Weapons, Alerts, Controls, Actions and a landing service checklist | Some vehicles lack schematics, no verified station service availability, power allocation depends on the action list |
| Ground | Driving instruments, doors and locks, vitals and conditions | No vehicle-specific models |
| MFD | Four independently selectable displays with 19 choices including Landing, each available in its own window. Tabs and instruments share the connection and support placement and startup restoration. | Comms lists available actions only. No live contacts, target status or scanning data. |
| Social | Local crew and squad roster | No connected party, invites, friends, fleet, beacons or group finder |
| Org | Local operations and roster | No online membership, diplomacy, ranks or applications |
| Keybinds | Search exported XML overrides. Assign SDK actions in Controls. | No binding writes. Optional single keys for countermeasures and power priorities. |
| Mining | Touch RS lookup, 13 stock heads, manual power, fracture and gadget comparisons. Refinery queue, projected profit, completion reminders, history and blueprint checklists. | Manual orders. No OCR, live rock scan, cargo import or verified terminal transactions |
| Blueprints | Optional Wiki catalog, editable recipes, material progress and ore targets | No full mission, reputation or Wikelo database |
| Additional tools | Contracts shows the tracked objective. Performance uses game debug readings. Layout supports custom pages. | No full contract list, synced overlays, voice service or automatic updates |

## Commands

The [CIG StarDeck reference table](https://github.com/cig-oss/sc-stardeck-plugin/blob/main/actions.toml) contains 193 actions in 17 categories. The running game supplies Vector Cockpit with its own list through ListTriggerableActions. The plugin is unnecessary.

Other commands to check in the live list include the nine engineering priority adjustments described above and the following actions.

- `v_weapon_countermeasure_decoy_launch`
- `v_weapon_countermeasure_noise_launch`
- `v_engineering_assignment_reset`
- `v_auto_precision_mode_toggle`
- `v_mfd_quick_action_repair_all`

| Reference category | Actions | Holdable |
|---|---:|---:|
| lights_controller | 3 | 0 |
| player | 5 | 0 |
| player_choice | 1 | 0 |
| player_emotes | 34 | 0 |
| player_input_optical_tracking | 9 | 3 |
| seat_general | 26 | 0 |
| spaceship_docking | 1 | 0 |
| spaceship_general | 2 | 0 |
| spaceship_mining | 6 | 0 |
| spaceship_movement | 51 | 2 |
| spaceship_power | 12 | 0 |
| spaceship_quantum | 1 | 0 |
| spaceship_radar | 1 | 1 |
| spaceship_salvage | 16 | 0 |
| spaceship_scanning | 3 | 1 |
| spaceship_target_hailing | 1 | 0 |
| spaceship_weapons | 21 | 0 |

## Complete schema inventory

The [CIG v1 schema](https://github.com/cig-oss/starcitizen-sdk/blob/main/crates/sc-telemetry-proto/proto/sc/game/telemetry/v1/types.proto) has 179 distinct leaf paths under TelemetryStreamResponse. Array entries share a path. This includes diagnostic fields without a dedicated HUD tile. Countermeasure type and amount are readings, independent of launch support.

### header (2)

- `header.sequence`
- `header.game_time_unix_ms`

### vehicle (87)

- `vehicle.state.name`
- `vehicle.state.class_name`
- `vehicle.state.manufacturer`
- `vehicle.state.type`
- `vehicle.state.lights_enabled`
- `vehicle.state.doors.open_state`
- `vehicle.state.doors.lock_state`
- `vehicle.state.annunciators.pwr`
- `vehicle.state.annunciators.wpn`
- `vehicle.state.annunciators.thr`
- `vehicle.state.annunciators.shld`
- `vehicle.state.annunciators.cool`
- `vehicle.state.annunciators.qdrv`
- `vehicle.state.annunciators.radr`
- `vehicle.state.annunciators.prox`
- `vehicle.state.annunciators.hit`
- `vehicle.state.annunciators.misl`
- `vehicle.state.flight.state.is_landed`
- `vehicle.state.flight.state.gear`
- `vehicle.state.flight.state.vtol`
- `vehicle.state.flight.state.transformation`
- `vehicle.state.flight.settings.ifcs_coupled.enabled`
- `vehicle.state.flight.settings.ifcs_coupled.active`
- `vehicle.state.flight.settings.ifcs_esp.enabled`
- `vehicle.state.flight.settings.ifcs_esp.active`
- `vehicle.state.flight.settings.ifcs_gravity_compensation.enabled`
- `vehicle.state.flight.settings.ifcs_gravity_compensation.active`
- `vehicle.state.flight.settings.ifcs_g_safe.enabled`
- `vehicle.state.flight.settings.ifcs_g_safe.active`
- `vehicle.state.flight.settings.ifcs_cruise_mode.enabled`
- `vehicle.state.flight.settings.ifcs_cruise_mode.active`
- `vehicle.state.flight.settings.ifcs_spacebreak_enables_boost`
- `vehicle.state.flight.settings.ifcs_speed_limiter.enabled`
- `vehicle.state.flight.settings.ifcs_speed_limiter.active`
- `vehicle.state.flight.settings.ifcs_proximity_assist.enabled`
- `vehicle.state.flight.settings.ifcs_proximity_assist.active`
- `vehicle.state.flight.settings.ifcs_proximity_assist_landing.enabled`
- `vehicle.state.flight.settings.ifcs_proximity_assist_landing.active`
- `vehicle.state.flight.settings.ifcs_stability.enabled`
- `vehicle.state.flight.settings.ifcs_stability.active`
- `vehicle.state.flight.settings.ifcs_core.enabled`
- `vehicle.state.flight.settings.ifcs_core.active`
- `vehicle.state.flight.settings.advanced_hud_enabled_scm`
- `vehicle.state.flight.settings.advanced_hud_enabled_nav`
- `vehicle.state.flight.settings.advanced_hud_labels`
- `vehicle.state.flight.settings.course_prediction`
- `vehicle.state.flight.settings.ifcs_wind_compensation.enabled`
- `vehicle.state.flight.settings.ifcs_wind_compensation.active`
- `vehicle.state.flight.settings.ifcs_g_safe_disabled_by_boost`
- `vehicle.state.flight.settings.ifcs_command_behaviour.enabled`
- `vehicle.state.flight.settings.ifcs_command_behaviour.active`
- `vehicle.state.flight.settings.flight_light_amplification`
- `vehicle.state.flight.instruments.speed`
- `vehicle.state.flight.instruments.hydrogen_fuel`
- `vehicle.state.flight.instruments.quantum_fuel`
- `vehicle.state.flight.instruments.g_meter.current`
- `vehicle.state.flight.instruments.g_meter.max`
- `vehicle.state.flight.instruments.boost.engaged`
- `vehicle.state.flight.instruments.boost.output`
- `vehicle.state.flight.instruments.boost.reserves`
- `vehicle.state.flight.instruments.boost.critical`
- `vehicle.state.flight.instruments.altitude`
- `vehicle.state.flight.instruments.radar_altitude`
- `vehicle.state.flight.instruments.vertical_speed_indicator`
- `vehicle.state.flight.instruments.atmospheric_density`
- `vehicle.state.flight.instruments.heading`
- `vehicle.state.power.powerplants`
- `vehicle.state.power.engines`
- `vehicle.state.power.weapons`
- `vehicle.state.power.coolers`
- `vehicle.state.power.life_support`
- `vehicle.state.power.gravity_generators`
- `vehicle.state.power.sensors`
- `vehicle.state.power.shield_generators`
- `vehicle.state.power.shield_emitters`
- `vehicle.state.shields.level`
- `vehicle.state.shields.faces[]`
- `vehicle.state.health`
- `vehicle.state.master_mode.mode`
- `vehicle.state.master_mode.spooled`
- `vehicle.state.quantum_travel.state`
- `vehicle.state.quantum_travel.spool_ratio`
- `vehicle.state.quantum_travel.calibration_ratio`
- `vehicle.state.quantum_travel.destination.id`
- `vehicle.state.quantum_travel.destination.display_name`
- `vehicle.state.quantum_travel.eta_seconds`
- `vehicle.state.quantum_travel.remaining_distance_m`

### weapons (16)

- `weapons.settings.fallback_convergence_distance`
- `weapons.settings.magnified_ui`
- `weapons.settings.precision_lines`
- `weapons.settings.staggered_fire`
- `weapons.settings.use_lag_pips`
- `weapons.settings.use_single_pips`
- `weapons.settings.use_fading_pips`
- `weapons.settings.gimbals_locked`
- `weapons.preset_index`
- `weapons.preset_name`
- `weapons.weapons[].name`
- `weapons.weapons[].is_powered`
- `weapons.weapons[].ready_to_fire`
- `weapons.weapons[].contained_in_preset`
- `weapons.countermeasures[].type`
- `weapons.countermeasures[].amount`

### events (1)

- `events.events[].type`

### actor (37)

- `actor.vitals.health.current`
- `actor.vitals.health.max`
- `actor.vitals.oxygen.current`
- `actor.vitals.oxygen.max`
- `actor.vitals.hunger.current`
- `actor.vitals.hunger.max`
- `actor.vitals.thirst.current`
- `actor.vitals.thirst.max`
- `actor.vitals.body_temperature.current`
- `actor.vitals.body_temperature.max`
- `actor.vitals.heart_rate`
- `actor.vitals.gravity`
- `actor.vitals.pressure`
- `actor.vitals.intoxication_level`
- `actor.state.locomotion`
- `actor.state.crew_role`
- `actor.state.seat_name`
- `actor.state.uec_balance`
- `actor.state.operator_mode`
- `actor.state.location.hierarchy[].id`
- `actor.state.location.hierarchy[].display_name`
- `actor.state.location.jurisdiction.id`
- `actor.state.location.jurisdiction.display_name`
- `actor.state.location.armistice_zone`
- `actor.state.tracked_contract.revision`
- `actor.state.tracked_contract.details.contract_id`
- `actor.state.tracked_contract.details.title`
- `actor.state.tracked_contract.details.giver_name`
- `actor.state.tracked_contract.details.current_objective.text`
- `actor.state.tracked_contract.details.objectives_completed`
- `actor.state.tracked_contract.details.objectives_total`
- `actor.state.tracked_contract.details.ends_at_unix_ms`
- `actor.state.crime_stat`
- `actor.state.player_name`
- `actor.environment.external_temperature`
- `actor.environment.ambient_radiation_rate`
- `actor.environment.breathable_atmosphere`

### force_feedback (14)

- `force_feedback.angular.x.resistance`
- `force_feedback.angular.x.damping`
- `force_feedback.angular.y.resistance`
- `force_feedback.angular.y.damping`
- `force_feedback.angular.z.resistance`
- `force_feedback.angular.z.damping`
- `force_feedback.linear.x.resistance`
- `force_feedback.linear.x.damping`
- `force_feedback.linear.y.resistance`
- `force_feedback.linear.y.damping`
- `force_feedback.linear.z.resistance`
- `force_feedback.linear.z.damping`
- `force_feedback.gunfire`
- `force_feedback.stick_shaker`

### turret (1)

- `turret.light_amplification`

### game (21)

- `game.state`
- `game.menu_open`
- `game.game_mode`
- `game.debug.fps`
- `game.debug.frame_time_ms`
- `game.debug.main_thread_ms`
- `game.debug.render_thread_ms`
- `game.debug.gpu_ms`
- `game.debug.vram.used_mb`
- `game.debug.vram.budget_mb`
- `game.debug.network.ping_ms`
- `game.debug.network.packet_loss_percent`
- `game.debug.network.bits_per_second_in`
- `game.debug.network.bits_per_second_out`
- `game.debug.server.fps`
- `game.debug.server.min_frame_time_ms`
- `game.debug.server.max_frame_time_ms`
- `game.debug.server.hitch_count`
- `game.debug.universe_time_unix_ms`
- `game.debug.shard_id`
- `game.debug.shard_name`
