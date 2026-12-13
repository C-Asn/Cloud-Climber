# Wind Zones

This adds localized environmental forces to the existing Unity 6 / C# fixed-step game. The old level-16 sinusoidal walking-speed modifier has been replaced, rather than stacked with the new system. Controls, menus, scoring, saves, platform layouts, ice friction, spring launches, enemies, lava, and cloud-return timers keep their existing roles.

## Progression

| Levels | Wind challenges |
| --- | --- |
| 1 | Calm tutorial course. |
| 2-7 | Occasional weak left/right winds, separated by long calm gaps. |
| 8-9 | Medium wind and the first upward zones. |
| 10-19 | Occasional warned bursts; more varied zone widths and heights. |
| 20-21 | Temporary, warned horizontal reversals. Some later zones overlap ice clouds. |
| 22-30 | Rare strong zones, plus the existing moving clouds, ice, bats, darkness and lava. Level 30 is the hardest combination; normal jump gaps remain reachable. |

Wind areas are generated roughly eight cloud rows apart. Early sections are 200 units high, middle sections reach 280-320, and late sections reach 320-360 where space permits. Strong sections are 190 units high. Height is shortened when necessary to preserve at least 112 units of calm. Strong zones remain rare and avoid dangerous landing pairs. Some later zones align with ice clouds. Longer, staggered courses require actual lateral movement through the gusts.

## Movement

- **Left/right:** add a strong, smoothly changing drift. Unassisted automatic walking drops to 20% authority in developed horizontal wind, making the character visibly sweep with it. **Hold A/D, an arrow key, or a phone direction button for full counter-steering.** Normal walking outside wind is unchanged.
- **Upward:** counteracts part of gravity while airborne, extending a jump and slowing a fall. It does not replace the launch velocity, repeatedly boost the player, or cancel gravity.
- **Ice:** keeps its gradual turning response. Wind applies at 80% while standing on ice, 55% on ordinary clouds, and fully in the air. It can sweep an unassisted character even before jumping.
- **Springs:** retain their automatic launch and air control. Wind can bend or extend the flight; the spring does not consume lightning.
- Leaving a zone or entering a calm area eases the wind back to zero. No global gravity, speed, friction, or jump constants are permanently changed.

Sideways target ceilings are 74 / 145 / 220 units/s, scaled to 50% / 60% / 68% of walking speed before events. Bursts are capped at 72% of walking speed, retaining at least 28% counter-steering for the wider routes. The challenge comes from sustained gusts, reduced unassisted authority, slippery surfaces and staggered landing positions. Horizontal wind eases at up to 180 units/s squared. Updraft acceleration remains 140 / 260 / 360, capped at 38% of gravity. Screen clamps remain active.

## Special events

Events arm when the player approaches within 160 vertical units of a zone, or enters an unarmed zone. They occur once per zone per run.

- **Burst:** a 1.5-second visible warning, then a one-second 1.5x target force, then normal strength. The actual applied force still ramps smoothly.
- **Reversal:** a 1.8-second visible warning, then two seconds of opposite horizontal wind, then the original direction. Updrafts are never reversed into downward wind.
- **Calm:** explicit gaps target zero force and let residual drift fade away. Reentering an old zone does not restart its event.

Game pause freezes zone/event time with the existing simulation loop. No wall-clock timers or coroutines change game physics while paused.

## Visuals and audio

Semi-transparent air ribbons, curling vortices, drifting leaves and boundary labels identify zones. Trails have no arrowheads. Left, right and upward gusts flow in their indicated direction. In an active horizontal zone, the visual direction follows the smoothed force during reversal. Strong areas and events have warning cards that remain readable during darkness. The existing menus and HUD layout are not redesigned.

A generated, soft filtered-noise loop changes volume with current wind strength. Brief event chimes signal bursts/reversals. Wind respects the existing sound-effects toggle, fades during pause and menus, and does not replace the lobby music. No new assets, packages or inspector wiring are required.

## Files

- Added `Assets/Scripts/CloudClimber.Wind.cs`: zone data, generation, strength caps, event timing, smooth forces and visual-direction sampling.
- Added `Assets/Scripts/CloudClimber.WindView.cs`: transparent world effects, warnings and generated wind audio.
- Modified `Assets/Scripts/CloudClimber.Core.cs`: generation/update hooks and additive horizontal/upward forces. Removed the old global wind speed variation.
- Modified `Assets/Scripts/CloudClimberApp.cs`: connects wind rendering, audio initialization/update and clip cleanup.
- Modified the shared `Line` renderer in `Assets/Scripts/CloudClimber.SurvivalView.cs` so wind streaks and spring coils remain correctly positioned and clipped inside the scaled game viewport. This changes drawing only.
- Added `Tests/WindChecks.cs`; extended `Tests/Program.cs`, `Tests/Run-Checks.ps1`, and `Tests/CloudClimber.Tests.csproj` to run wind tests alongside existing regressions.
- Added `Tests/Inspect-Wind.ps1` for a short unlocked-level-2 visual check; the capture helper now supports repeated screenshots in one process. The check does not buy items or unlock levels.
- Updated README and Windows gameplay instructions.

## Validation

The combined standalone C# suite passes **51,110 assertions**. Tests cover all generated wind bounds and calm gaps across levels 2-30, actual generation of all types/events and ice combinations, counter-steering, force/vertical caps, smooth onset/exit, event warnings/activation/end, one-time sound signals, visual-force direction, screen containment, and spring/ice compatibility. Existing survival, collision, purchases, accessory previews and save checks still pass.

Manual checks remain important: play complete late courses, listen to wind volume on actual speakers/phones, verify particle readability during darkness and on small screens, try multi-touch counter-steering while jumping, and assess whether the level-30 combinations feel fair. Automated reachability and force checks do not replace human difficulty testing.

The standalone Windows level-2 check confirmed readable weak-left wind labeling, correctly directed streaks, clipped particles, and correctly positioned spring coils. A normal right-direction input dismissed the existing opening announcement. No runtime or GUI errors were reported during this check.

The final Windows and ARM64 Android builds both completed successfully in Unity 6000.3.28f1. The executable, complete Windows ZIP and Android APK are updated in `Builds`.

The later gameplay-tuning build was checked again in standalone level 2: flowing curl trails replaced the arrow particles, labels remained readable, and no runtime/GUI errors were reported. Regression checks now also prove that wind can carry an unassisted airborne character, held controls can resist it, and lava rise is independent of altitude and camera position.

The course-length update adds 20 clouds at level 5, 45 at 10, 105 at 18, 125 at 20, 180 at 25, and 245 at 30. From level 5, alternating side routes remove the common center-column shortcut. Tests check static horizontal edge-to-edge reach against capped wind; moving clouds still require timing. The updated level-18 route was visually checked in the standalone Windows build without reported runtime or GUI errors. Full-course playthroughs and phone performance remain manual checks.
