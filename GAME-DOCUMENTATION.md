# Cloud Climber: Project Documentation

This document describes the implemented project as reviewed on November 10, 2026. It distinguishes current behavior from possible future improvements.

## 1. Project overview

Cloud Climber is a single-player, two-dimensional vertical platform game developed in C# using Unity 6.3 LTS (6000.3.28f1). The player guides a cute companion upward across cloud platforms to reach a summit flag. Thirty courses combine jumping, directional control, collectible coins, customization, and environmental survival challenges.

The game begins with a welcoming pastel appearance and gradually introduces darker environments, longer courses, narrower routes, faster movement, and interacting hazards. Its challenge comes from timing jumps, choosing landing positions, managing wind, and continuing upward before rising lava catches the character.

Standalone Windows and ARM64 Android builds are supplied. Unity is required for development, but players do not need it to run a built game. The game uses local progress rather than accounts or online services.

## 2. Objectives and scope

The project aims to:

- Provide an accessible jumping game with keyboard and touch controls.
- Increase difficulty across 30 levels through course length, movement speed, and new mechanics.
- Reward precision, timely coin collection, and successful course completion.
- Encourage replay through unlockable companions and individually purchased accessories.
- Maintain readable feedback through expressions, animation, warnings, sound, and help screens.
- Support play outside the Unity Editor on Windows and Android.

The current scope is offline single-player play. It does not include multiplayer, online rankings, cloud saves, real-money purchases, or an iPhone build. Coins are earned within the game.

## 3. Main gameplay loop

1. Open the application and view the home page.
2. Read Help, adjust Settings, or visit the companion shop if desired.
3. Start a course or select an unlocked level.
4. Direct the automatically walking character and jump between clouds.
5. Collect optional coins, lightning boosts, and rare rescue hearts.
6. Avoid enemies, dangerous surfaces, falls, and rising lava.
7. Reach the summit to complete the course and unlock the next level.
8. Use earned coins to unlock companions and accessories, then continue or replay.

Level 30 is the final course. Its design is the hardest combination of the existing systems; it is not intentionally generated to be mathematically impossible.

## 4. Interface and navigation

| Screen or action | Purpose |
| --- | --- |
| Home / Play game | Starts gameplay from the menu. |
| Characters | Displays the companion roster, ownership, prices, and equipment actions. |
| Dress up | Opens the selected owned character's accessory preview and purchase screen. |
| Choose a level | Allows replay of unlocked courses. |
| Settings | Provides quality, audio, reduced-motion, and control-preview preferences. |
| Help / How to play | Explains movement, collectibles, and survival mechanics. |
| Pause | Suspends gameplay and allows continuation. |
| Result | Reports course completion or game over. |
| New Game | Requests confirmation before resetting adventure progress. |
| Quit | Closes the standalone game; in the Editor it stops Play mode. |

Only interactive buttons use hover feedback. Static headings and descriptive text retain their colors. An opening announcement panel explains the controls and disappears after the first direction or jump input.

New Game clears coins, unlocked levels, purchased companions, accessory purchases, and outfits. It starts level 1 with Mochi while preserving settings preferences.

## 5. Controls

| Action | Computer | Phone |
| --- | --- | --- |
| Turn left | A or Left Arrow | Left direction button |
| Turn right | D or Right Arrow | Right direction button |
| Jump | Space | JUMP button |
| Pause / continue | Escape or pause interface | Pause / continue interface |
| Toggle full screen | F11 | Not applicable |

The character initially walks right. Direction inputs change its walking direction, which remains selected after release. At the screen edges, the character reverses direction. The player can steer while airborne. In wind, holding a direction provides full steering authority; releasing allows gusts to influence automatic movement more strongly.

Settings offers Auto, Computer, and Phone preview modes. This changes the available controls, not the executable's operating-system format. Phone controls can be previewed with a mouse on Windows, and keyboard input remains available during that preview.

## 6. Level progression and environments

The game contains five themes, each covering six levels:

| Levels | Theme | Intended atmosphere |
| --- | --- | --- |
| 1–6 | Daydream Meadows | Bright, friendly introductory sky. |
| 7–12 | The Fading Sun | Muted sunset with increasing tension. |
| 13–18 | Whispering Hollow | Darker, mysterious surroundings. |
| 19–24 | Stormveil Abyss | Ominous storm atmosphere. |
| 25–30 | The Last Ascent | Dark silhouettes, watchful eyes, and crimson haze. |

Course length increases substantially:

| Level | Cloud count |
| --- | ---: |
| 1 | 12 |
| 5 | 20 |
| 10 | 45 |
| 15 | 80 |
| 18 | 105 |
| 20 | 125 |
| 25 | 180 |
| 30 | 245 |

For levels 1–5, the count is `10 + 2 × level`. After level 5, let `extra = level − 5`; the count is `20 + 4 × extra + floor(extra² / 5)`.

From level 5, clouds alternate across left and right routes instead of sharing a simple central path. Platform widths decrease with difficulty. Vertical row spacing remains 112 world units, and normal jumps are designed to cover ordinary gaps without requiring a boost. Moving platforms still require timing.

Walking speed increases with level, including larger increases at levels 8 and 10. This makes later courses demand quicker decisions as well as longer sustained play.

## 7. Cloud platforms

All platform types retain the cloud concept.

| Type | Introduction | Appearance and behavior |
| --- | --- | --- |
| Regular | Level 1 | Ordinary cloud supporting normal walking and jumping. |
| Spring | Level 2 | Green cloud with a spring design. Descending contact automatically launches the character at 1.55 times normal jump speed. Compression, sparkles, and a chime indicate activation. |
| Ice | Level 3 | Light-blue cloud. Gradual horizontal turning causes sliding; normal steering returns after leaving it. |
| Moving | Level 6 | Ordinary-looking cloud moving horizontally, without an arrow label. It carries a standing character along with their walking movement. |
| Breaking | Level 11 | Ordinary-looking cloud that collapses on contact. After three seconds, a still or moving replacement returns at the same course position. |
| Hot / Ember | Level 21 | Red hot cloud. The player has approximately 0.65 seconds to jump before damage. |
| Thunder | Level 26 | Pulsing storm cloud that causes damage while charged, unless rescue protection is active. |

Breaking clouds offer a 0.12-second jump grace period and work with the 0.16-second jump buffer, allowing a fast follow-up jump. Their replacement does not regenerate collected coins. Spring launches do not repeatedly trigger during upward contact and do not consume a stored lightning pickup.

## 8. Collectibles, rewards, and rescue

### Coins

Coins appear on selected clouds rather than every platform and are more sparse in later courses. An ordinary coin awards one coin. Consecutive coin pickups less than four seconds apart build a combo; from the third pickup onward, each qualifying pickup awards three coins in total.

Cloud Kiss awards one bonus coin for a precise center landing on every third platform when it advances the precision landing record. Repeated landings on the same cloud cannot farm this reward. Completing a level awards `8 + floor(level / 3)` coins. Run earnings are added to saved currency through the settlement system, which prevents duplicate banking.

### Lightning boost

A lightning-bolt pickup stores one boosted manual jump. The next manual jump consumes it, and subsequent jumps return to normal. Charges do not stack. A rescue clears the stored charge; a spring activation preserves it.

### Rare sky hearts

Three heart slots are displayed at the upper left, and each course begins with all slots empty. A rescue pickup adds one heart, subject to a maximum of three.

The current generation rule places at most one rescue pickup in only one third of courses: levels 1, 4, 7, 10, 13, 16, 19, 22, 25, and 28. It is a deterministic course treasure rather than a randomly rerolled drop on every attempt. Candidate locations are ordinary clouds in the upper 35% of the climb, excluding the summit. The pickup is positioned off-center above the cloud to encourage a deliberate collection jump.

Its appearance combines a gold halo, a pink heart, a white plus, and orbiting sparkles. It does not respawn after collection during the same run. Although the health system supports three slots, a normal course currently supplies at most one heart and starts with none; filling all three is therefore not normally possible in one run.

### Damage and game over

Falling below the visible play area or taking ordinary hazard/enemy damage consumes one available heart. The player returns to the last successfully landed cloud, receives one second of recovery and three seconds of hazard protection, and continues. A missing rescue cloud is restored when necessary. If lava has submerged that cloud, rescue attempts to use a safe cloud within the already reached height; if no safe rescue exists, the run ends.

Without a heart, ordinary damage or falling ends the run. Direct lava contact ends the run even when hearts or rescue protection remain. Hearts are temporary run resources, not persistent shop items. The character displays frightened or tearful expressions during rapid falling, rescue, and game over.

## 9. Survival challenges

### Flying enemies

Sky bats appear from level 4 and become more frequent later. They use mixed wave patterns and vertical bobbing, creating varied but bounded patrols. Their design includes jagged dark wings, glowing angry eyes, and fangs.

Spawn safeguards avoid immediate overlap with the player, and a visible warning lasts 0.8 seconds before an enemy becomes harmful. Enemy contact uses the existing heart-rescue/game-over system. Patrol generation avoids selected dangerous platform combinations, but complete course playtesting remains necessary to assess fairness.

### Darkness

Selected height sections become dark from level 10. A circular visibility region around the character preserves nearby landing information while distant platforms become harder to see. Transitions fade smoothly rather than switching instantly. Later dark sections are longer. The HUD and touch controls remain outside the darkness overlay.

### Rising lava

Each course provides a seven-second grace period before lava begins rising. Lava advances independently in world space at a speed based on level and elapsed time. It does not follow the player's jumps, height, or camera.

A fast climb can leave lava off-screen. Waiting or making mistakes allows it to approach again. Rendering uses the same world-to-screen conversion as the course, so the hazard remains correctly positioned as the view scrolls. Its animated orange-red appearance distinguishes it from the background.

## 10. Wind zones

Wind acts within visible areas of the course rather than permanently changing player physics. Flowing translucent ribbons, curls, and leaves communicate its direction while leaving platforms readable.

| Type | Effect |
| --- | --- |
| Left | Applies smooth leftward drift while preserving directional control. |
| Right | Applies smooth rightward drift while preserving directional control. |
| Upward | Counteracts part of gravity, extending ascent and slowing descent without eliminating gravity. |

Weak horizontal wind begins at level 2. Medium wind and upward zones begin at level 8. Bursts begin at level 10, reversals at level 20, and rare strong zones at level 22. Calm gaps separate zones.

In developed horizontal wind, unassisted automatic movement has reduced authority. Holding a direction restores full steering, allowing the player to counter the gust. Wind affects grounded movement at 55% on normal clouds and 80% on ice, and acts fully in the air. Updraft acceleration is capped at 38% of gravity. Leaving a zone eases the force back toward zero.

- **Wind burst:** a 1.5-second warning precedes a one-second increase in target strength, followed by a return to normal.
- **Wind reversal:** a 1.8-second warning precedes two seconds of reversed horizontal direction, then the original direction returns.
- **Calm zone:** wind targets zero, providing time to regain control.

Events occur once per zone per run. Updrafts do not reverse into downward winds. Forces change smoothly, screen boundaries remain enforced, and normal movement constants are not permanently modified. Springs and ice keep their own behavior while wind modifies the resulting movement. Soft generated wind audio varies with strength and respects the sound-effects setting.

## 11. Companions and customization

The roster contains 18 companions, with rounded, square, triangular, animal-inspired, robot, ghost, and winged designs. They are presented under the project's own names rather than as officially licensed cartoon characters. Their implemented differences are visual; the project does not define separate character ability classes.

| Companion | Unlock cost |
| --- | ---: |
| Mochi | Free |
| Peaches | 80 |
| Minty | 140 |
| Luna | 220 |
| Sunny | 320 |
| Cosmo | 480 |
| Biscuit | 180 |
| Pico | 260 |
| Nimbo | 550 |
| Clover | 600 |
| Cloudlet | 360 |
| Puddle | 420 |
| Pixel | 650 |
| Taffy | 720 |
| Boo | 800 |
| Honey | 880 |
| Pippa | 960 |
| Stella | 1,100 |

Owned companions show Dress up below Equip. Locked companions cannot purchase or display equipped accessories. Accessory ownership is stored separately for each companion.

| Category | First variant | Second variant |
| --- | ---: | ---: |
| Hats | 45 | 110 |
| Shoes | 35 | 85 |
| Necklaces | 55 | 130 |
| Bracelets | 30 | 70 |
| Glasses / shades | 65 | 150 |

Selecting an item only previews it. A separate Buy button confirms an unowned purchase; an owned item uses Equip. Leaving without confirmation discards the preview. Purchased items can be removed and reequipped on their owning companion without another payment.

## 12. Settings, sound, and presentation

Settings includes Low, Medium, and High visual quality; music and sound-effect toggles; reduced motion; and automatic/computer/phone control modes. Low quality targets 30 frames per second, while Medium and High target 60. These are targets, not guaranteed performance on every device.

The interface uses a portrait-oriented 540 × 960 logical canvas, scaled proportionally and centered on the display. Desktop windows can show side margins rather than stretching the game. Art, symbols, backgrounds, animations, and audio are generated in C#; no additional downloaded asset pack is required for these features.

## 13. Technical design

### Separation of responsibilities

The project separates Unity-independent game rules from Unity input, display, audio, and persistence. Partial classes divide related features across readable files while retaining shared state.

| File | Responsibility |
| --- | --- |
| `Assets/Scripts/CloudClimber.Core.cs` | Progress data, purchases, accessory previews, course generation, movement, jumping, collisions, rewards, and rescue. |
| `Assets/Scripts/CloudClimber.Survival.cs` | Spring/ice behavior, returning clouds, darkness, enemies, and lava rules. |
| `Assets/Scripts/CloudClimber.Wind.cs` | Wind generation, strength, smoothing, and special-event timing. |
| `Assets/Scripts/CloudClimberApp.cs` | Application initialization, screens, input, rendering, audio, saving, and simulation scheduling. |
| `Assets/Scripts/CloudClimber.Customization.cs` | Companion accessories, help, symbols, and supporting scenery. |
| `Assets/Scripts/CloudClimber.SurvivalView.cs` | Survival visuals, darkness mask, bat/lava animation, and help/status presentation. |
| `Assets/Scripts/CloudClimber.WindView.cs` | Wind ribbons, warnings, and generated audio. |
| `Assets/Editor/CloudClimberSetup.cs` | Scene setup and Windows/Android build commands. |
| `Tests/Program.cs`, `SurvivalChecks.cs`, `WindChecks.cs` | Standalone model verification and regression checks. |

### Simulation and collision

Unity's update loop collects keyboard/touch input and advances the model using a fixed 120 Hz timestep. Display frame rate is separate from simulation rate. The current movement model uses explicit position and velocity calculations rather than Rigidbody physics.

Normal gravity is 1,100 world units/s², normal jump speed is 620 units/s, and character collision radius is 21 units. Descending collision checks whether the character's bottom crossed an active cloud surface while horizontally overlapping it. This creates one-way platforms: characters can pass upward through clouds and land while falling. Moving-cloud displacement is added to a standing character's position.

The scrolling view follows upward progress through a model camera offset. It normally retains its highest position rather than scrolling down with a fall; rescue can reposition it. Lava position is independent of that offset.

### Game states and pause

An application page/state selects Home, Characters, Settings, Levels, Game, Pause, Result, NewGame, Help, or Wardrobe. Gameplay simulation runs only in Game. Pausing therefore freezes movement, lava, enemy updates, wind events, and cloud return timers. Losing application focus also pauses active gameplay.

### Course generation

Courses use seeded generation, providing repeatable layouts for each level. The model creates finite lists of clouds, pickups, enemies, and zones rather than continuously spawning an unlimited world. Generation and force checks aim to retain reachable routes; this is distinct from proving every combined course is easy or fair for human players.

## 14. Persistence

`Progress` stores currency, highest unlocked level, companion ownership, equipped companion, per-character accessory purchases/outfits, and settings. Unity serializes it to JSON and stores it under the PlayerPrefs key `CloudClimber.Save.v1`.

Loading repairs missing or out-of-range fields so older progress can work with expanded data. Invalid/unreadable save data falls back to a new progress object. Saving occurs through progression and preference actions and application lifecycle handling.

This is a local progress save, not a complete mid-jump session checkpoint. Run position, current wind event, and other live simulation details are not restored as an exact interrupted session. Windows and Android maintain separate device-local saves without automatic synchronization.

## 15. Running and building

### Windows player

Double-click `Play Cloud Climber.cmd`, or run `Builds/Windows/CloudClimber.exe`. Keep the executable and its supporting files together. To share the game, distribute `Builds/CloudClimber-Windows.zip`, extract it, and launch the executable inside the Windows folder.

### Android player

Install `Builds/Android/CloudClimber.apk` on a compatible ARM64 Android device. This APK is not a Windows executable or an iPhone application. Current Android configuration and artifact compatibility still require verification on the intended physical devices.

### Development

Open the project in Unity Hub with Unity 6.3 LTS 6000.3.28f1. Use **Cloud Climber > Open Game Scene** and enter Play mode. Input handling must support Input Manager (Old) or Both. The custom menu includes Build Windows and Build Android APK. Android building requires Android Build Support, OpenJDK, and SDK/NDK tools installed through Unity Hub; it uses ARM64 IL2CPP. An iPhone build would require a separate iOS build workflow and Xcode on macOS.

## 16. Verification and limitations

The most recently recorded combined standalone suite passed **51,110 rule checks**. This is an assertion/check count, not 51,110 unique test cases or complete game playthroughs. Coverage includes movement and collision rules, purchases and save handling, preview confirmation, rare-heart placement, rescue, platform returns, springs, ice, darkness, enemy safeguards, independent lava, wind progression, special events, force limits, and compatibility between mechanics.

Run `Tests/Run-Checks.ps1` to execute the standalone checks. With a suitable .NET SDK, the alternative is `dotnet run --project Tests/CloudClimber.Tests.csproj`.

Recorded Unity builds succeeded for Windows and ARM64 Android. Previous limited Windows startup and visual checks reported no runtime/GUI errors. These results do not establish complete manual verification of every menu, course, device, or combined hazard. This documentation review did not rerun the suite or builds.

Remaining manual work includes:

1. Complete early, middle, and late courses to assess difficulty, especially long level-30 combinations.
2. Verify physical-phone installation, performance, simultaneous direction/jump touches, focus changes, and pause/resume.
3. Assess dark-section visibility, wind warning readability, and audio levels on different displays and speakers.
4. Verify rescue, instant cloud collapse, timed replacement, and lava interactions during actual play.
5. Review the currency economy against the time needed to unlock higher-priced companions and accessories.

## 17. Distinctive features

Cloud Climber combines a friendly character-collection game with an increasingly ominous survival climb. Its distinguishing elements include hidden breaking clouds that return with a different behavior, rare off-center rescue treasures, direction-holding counter-steering in wind, temporary gust events, independent rising lava, and precision landing/coin-combo rewards. Per-companion accessory ownership and preview-before-purchase give the collected currency a clear customization purpose.

Possible future work includes more device playtesting, difficulty tuning based on player feedback, additional accessibility options, and optional new content. These are proposals, not claims about current functionality.
