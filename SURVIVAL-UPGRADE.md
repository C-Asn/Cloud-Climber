# Survival gameplay upgrade

This extends the existing Unity 6.3 / C# project. It uses the existing fixed 120 Hz simulation, custom one-way cloud collision, automatic walking with latched left/right controls, upward scrolling camera, heart rescue, menu system, generated graphics/audio, and local save format. No Rigidbody system, scene replacement, or UI redesign was introduced.

## Mechanics

| Feature | Behavior |
| --- | --- |
| Breaking clouds | Break in the landing tick. A gap stays open for three simulation seconds, then a still or moving cloud returns at the same location. A 0.12-second grace window and 0.16-second input buffer let a quick jump launch after breaking. Pause freezes the timer. |
| Springs | Occasional green clouds appear from level 2. Descending contact automatically launches at 1.55 times normal jump speed. A coil compression, sparkles, and spring chime mark activation. Rising contact cannot repeatedly activate it, and horizontal steering remains available. Collected lightning is preserved for the next manual jump. |
| Ice | Occasional light-blue clouds appear from level 3. Horizontal velocity changes gradually at 65 world units/s squared rather than instantly, so reversing direction produces sliding. Leaving the surface or jumping restores normal steering. |
| Darkness | Begins at level 10 in selected height bands, repeating every 14 cloud rows. Dark spans increase from three to five to six rows in later levels. Visibility fades in/out over about 1.33 seconds. A 270-unit circular light has a clear center and soft edge; the next landing options remain visible. The HUD and touch controls are drawn outside the darkness overlay. |
| Sky bats | Begin at level 4, with a target spacing of 12 rows, then 8 from level 12, then 6 from level 22. Bats patrol the sides with two mixed sine waves and a small vertical bob. They stay outside the central landing route and avoid gaps adjoining breaking, spring, hot, or thunder clouds. |
| Enemy damage | Spawning is deferred within 150 units of the player. A visible ! warning gives 0.8 seconds before collisions become harmful. Contact uses the original heart rescue/game-over behavior and three-second rescue protection. |
| Lava | Seven-second grace period, then slow, independent world-space rise. Speed depends only on level and a small elapsed-time increase; jumps, altitude, and camera movement never pull it upward. A fast climb can leave it off-screen until time, hesitation, or falling closes the gap. Contact ends the run even with hearts or protection. |

Normal jumps still cover all 112-unit vertical gaps: a spring is a bonus, never required to bridge an impossible gap. The starting cloud and summit remain ordinary safe clouds. Springs and ice replace only occasional ordinary clouds, preserving moving, breaking, hot, and storm mechanics elsewhere. Enemy centers remain in x=36..144 or 396..504; the central x=180..360 route is clear of their collision radius. Course objects and enemies are generated once and reused; there is no continuous unbounded spawning.

## Files

A heart normally returns the player to the last landed cloud. If lava has submerged that cloud after a high spring jump, rescue selects the nearest safe cloud within the player's already reached height. It never sends the player into lava or grants access above their reached height. Direct lava contact still ends the run.

- Modified `Assets/Scripts/CloudClimber.Core.cs`: added cloud types and timing fields, retained collision and movement architecture, and connected survival updates, landing responses, and damage checks.
- Added `Assets/Scripts/CloudClimber.Survival.cs`: separate beginner-readable rules for survival generation, enemies, ice velocity, darkness, lava, and returning clouds.
- Modified `Assets/Scripts/CloudClimberApp.cs`: draws new clouds and survival effects at the existing world/camera coordinates and routes the spring sound through the existing effects source.
- Added `Assets/Scripts/CloudClimber.SurvivalView.cs`: generated spring/ice art, bats, lava, radial darkness texture, status strip, and additional Help content.
- Modified `Assets/Scripts/CloudClimber.Customization.cs`: keeps the original Help content and adds a Survival guide toggle. Character customization and preview/Buy logic remain intact.
- Modified `Tests/Program.cs`, `Tests/Run-Checks.ps1`, and `Tests/CloudClimber.Tests.csproj`; added `Tests/SurvivalChecks.cs` for the new rules.
- Extended `Tests/Inspect-Wardrobe.ps1` with menu-only Survival guide navigation for the visual check. It does not start gameplay or spend coins.
- Updated README and Windows instructions for the new gameplay.

## Assets and dependencies

None to install. Art, animations, the visibility mask, and sound effects are generated in C#. Existing music and audio remain in use. No new packages, downloaded assets, prefabs, or inspector references are needed.

## Validation and manual playtesting

The standalone C# suite passes **17,573 assertions**. It checks every level's landing collisions and reachable vertical gaps, spring force/retrigger behavior, ice inertia and reset, darkness targets/transitions, enemy warning/spawn distance/central-route bounds/damage, continuous lava pressure and direct game over, three-second cloud returns, and the existing purchase/save/preview rules.

Run `Tests/Run-Checks.ps1`, or use a .NET 8 SDK with `dotnet run --project Tests/CloudClimber.Tests.csproj`.

Windows and Android builds completed successfully in Unity 6000.3.28f1. The standalone Windows application starts without reported runtime exceptions, and its Survival guide was visually checked through menu-only navigation. The Windows game, ZIP, and ARM64 Android APK have been refreshed in `Builds`.

Hands-on checks still needed on the actual target devices:

1. Play springs and ice using keyboard and simultaneous phone direction/jump touches; tune the slide strength and launch feel if needed.
2. Visit level 10+ dark bands and verify actual screen brightness, text readability, and reachable-platform visibility on the device display.
3. Check bat animation and warning timing while climbing; confirm rescue hearts and protection feel fair.
4. Climb quickly and confirm lava can fall out of view. Wait or make mistakes and confirm it approaches only at its independent slow speed. Confirm pausing freezes lava and cloud return timers.
5. Test broken-cloud gaps and returns, including a rescue onto the last broken cloud.
6. Play complete late courses with combined mechanics and tune difficulty; generated reachability checks do not prove human playthrough quality.
7. Test audio volume, Low/Medium/High performance, and app focus/pause/resume on a physical Android phone. No phone has been used for verification here.
