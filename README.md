# Cloud Climber

A C# / Unity 6.3 LTS platformer with 30 levels, generated art and music, local saves, and separate Windows and Android apps. The supplied project proposal is reference material; the latest gameplay requests take precedence.

## Play without Unity

- **Windows:** double-click `Play Cloud Climber.cmd` in this folder, or open `Builds/Windows/CloudClimber.exe`. Keep all files in the Windows folder together. F11 toggles full screen.
- **Share Windows:** copy `Builds/CloudClimber-Windows.zip`, extract it, then open `Windows/CloudClimber.exe`.
- **Android:** copy `Builds/Android/CloudClimber.apk` to an ARM64 Android phone and install it. This file is not for iPhone. Physical phone testing is still needed.
- **Preview controls:** Settings > Controls / preview mode offers Auto, Computer, or Phone. Auto selects keyboard on Windows and touch buttons on Android. The switch changes the controls, not the app's operating system format. Saves are local to each device.

## How to play

Use the **Help / How to play** button on the home page before starting.

- The character automatically walks right at the start. **A / Left arrow** turns left; **D / Right arrow** turns right. Release the key and the character keeps walking that way. Screen edges reverse the direction.
- **Space** jumps on a computer. On a phone, use the left/right direction buttons and **JUMP**. Keyboard controls also work while previewing Phone mode on a computer.
- **Escape** or the pause icon pauses. A moving cloud carries a standing character, in addition to their own walking motion.
- Normal jumps reach one cloud at a time. Reach the summit flag to unlock the next level. Choose a level lets you replay unlocked courses.
- The opening instructions appear on a solid announcement panel and disappear after the first direction or jump input.
- In airborne wind, **hold the desired direction** to resist with full steering. Releasing lets the stronger gust carry the character. Wind is shown as flowing ribbons, curls and leaves, without arrow particles.
- Lava rises slowly on its own and never follows jumps or the camera. Bats now have dark jagged wings, glowing angry eyes and small fangs; their collision rules are unchanged.

## Hearts and lightning

- Three rescue-heart slots appear at the top left. They begin **empty** on each run.
- Collect a **plus (+)** to fill one heart, up to three.
- Rescue pickups are now rare sky-heart treasures: at most one appears in only one third of courses. It is placed above an off-center point in the upper 35% of the climb, requiring a deliberate edge jump. Look for a gold halo, pink heart, white plus and orbiting sparkles. Hearts are no longer given near the start or every 18 platforms.
- Falling with a heart spends exactly one and returns you to the **last cloud successfully landed on**, with one second to recover and three seconds of hazard protection.
- If rising lava has submerged that rescue cloud, a heart rescue uses the nearest safe cloud within your already reached height instead. Lava contact itself still ends the run.
- A last landed cloud is restored for the one-second rescue recovery period if needed, so a rescue cannot place you on a missing platform. A restored breaking cloud breaks again after recovery, then returns three seconds later.
- Falling with no hearts means game over. For example, with one heart, the first fall rescues you and empties that heart; a second fall ends the run unless you collect another heart.
- A **lightning-bolt pickup** stores exactly one boosted jump. The next jump consumes it; later jumps immediately return to normal. Lightning does not stack and is lost on rescue.
- Characters look frightened/tearful while descending quickly and after a rescue; the game-over character cries too.

## Levels and atmosphere

- Course length ramps up: level 5 has 20 clouds, level 10 has 45, level 15 has 80, level 18 has 105, level 20 has 125, level 25 has 180, and level 30 has 245. From level 5, narrower clouds alternate across left/right routes instead of all overlapping the screen center. Normal vertical gaps remain reachable.
- Walking speed increases every level, with larger steps at **level 8** and **level 10**, continuing through level 30.
- Five six-level themes grow increasingly ominous: Daydream Meadows (1-6), The Fading Sun (7-12), Whispering Hollow (13-18), Stormveil Abyss (19-24), and The Last Ascent (25-30). Late skies have dark silhouettes, watchful eyes, and crimson haze.
- Moving clouds begin at level 6. They look like ordinary white clouds and have no arrows or labels.
- Breaking clouds begin at level 11. They look ordinary and break **on contact**, leaving a gap for **three seconds** before a still or moving replacement appears. A 0.12-second jump grace period and the existing input buffer allow a quick follow-up jump. Replacements keep their position and course index and never regenerate coins.
- Wind Zones begin gently at level 2: left/right drift, later upward wind, and occasional warned bursts or reversals. Medium wind starts at 8, bursts at 10, reversals at 20, and rare strong zones from 22. Calm sections separate them. The existing controls counter the wind; the hardest level-30 combinations still have reachable jumps. See [WIND-ZONES.md](WIND-ZONES.md).
- Red hot clouds begin at 21 and pulsing storm clouds at 26. Hot clouds allow 0.65 seconds to jump before damage. Storm clouds hurt while charged unless rescue protection is active.
- **Survival upgrade:** green spring clouds from level 2 launch automatically; blue ice clouds from level 3 make turning slippery. Edge-patrolling bats begin at level 4, and smoothly fading darkness bands begin at level 10. Lava starts rising after seven seconds in every course, with stronger pressure later. Lava ends the run even if hearts remain. See [SURVIVAL-UPGRADE.md](SURVIVAL-UPGRADE.md) for mechanics, balancing, and manual checks.
- The existing Help screen now has a **Survival guide** button. Existing movement, pause controls, character shop, accessory previews and explicit Buy buttons are retained.
- Coins appear on a minority of platforms, becoming sparser in later courses. Summit rewards are reduced to 8 + level/3 (rounded down).
- **Cloud Kiss:** a precise center landing on every third platform can earn one bonus coin when it sets a new precision height record. Returning to the same cloud cannot farm that reward.
- **Cloud combo:** consecutive coins collected less than four seconds apart award a three-coin reward from the third coin onward.

## Companions and dress-up

- Eighteen companions across three pages: Mochi, Peaches, Minty, Luna, Sunny, Cosmo, square Biscuit, triangle Pico, floppy-eared puppy Nimbo, kitten Clover, sky-blue puppy Cloudlet, frog Puddle, square robot Pixel, triangle fox Taffy, ghost Boo, square bear Honey, bunny Pippa, and winged Stella.
- Mochi is free. Other unlock prices, in the order above, are 80 / 140 / 220 / 320 / 480 / 180 / 260 / 550 / 600 / 360 / 420 / 650 / 720 / 800 / 880 / 960 / 1100 coins. More elaborate companions occupy the higher price tiers. Existing purchased characters stay unlocked without an additional charge.
- Each **owned** character has a **Dress up** button directly below Equip. Locked characters have no active Dress up button and cannot buy or display accessories.
- Dress up opens that character's live preview without changing your equipped character. Accessory ownership and all five outfit slots are saved **separately for each character**. Buying an item for Mochi does not give it to Peaches, even after Peaches is unlocked.
- Accessory variant prices: hats 45 / 110; shoes 35 / 85; necklaces 55 / 130; bracelets 30 / 70; glasses/shades 65 / 150 coins. None is free. An owned item can be removed and reequipped without paying again, on the character it was purchased for.
- Clicking an accessory tile **only previews it**. The large bottom button is **Buy** for an unowned selection, **Equip** for an owned selection, or **Equipped** when already active. Only this separate action button confirms the selected item. Previewing never spends coins, buys an item, or modifies the saved outfit. Selecting another item replaces the previous preview; leaving without confirming discards it. A smaller Back to companions button remains below Buy.
- Existing coins and unlocked companions are preserved when a save expands to the new roster. Formerly free shared accessories now require purchase; old shared outfit choices are cleared without deducting coins.
- **New Game** confirms before resetting coins, level unlocks, companions, accessory purchases, and outfit choices. It starts level 1 as Mochi. Sound, quality, and control preferences are preserved.
- Only buttons have hover effects, including Play game. Static labels keep their colors. Quit closes the standalone app or stops Editor Play mode.

## Edit and rebuild

Open this folder in Unity Hub using **Unity 6.3 LTS (6000.3.28f1)**. Wait for compilation, select **Cloud Climber > Open Game Scene**, then press Play. Keep Active Input Handling set to **Input Manager (Old)** or **Both**.

- **Cloud Climber > Build Windows** creates the executable and supporting files under `Builds/Windows`.
- **Cloud Climber > Build Android APK** creates `Builds/Android/CloudClimber.apk` using ARM64 IL2CPP. Android Build Support, OpenJDK, and Android SDK/NDK modules must be installed.
- An iPhone build requires Unity's iOS support and Xcode on macOS; no iPhone binary is supplied.

## Code and validation

- `Assets/Scripts/CloudClimber.Core.cs`: Unity-independent game rules, progression, purchases, save migration, pickups, damage, and rescue.
- `Assets/Scripts/CloudClimber.Survival.cs`: springs, ice steering, cloud return timers, darkness bands, flying enemies, and rising lava.
- `Assets/Scripts/CloudClimber.Wind.cs`: localized wind forces, generation, calm gaps, strengths, warned bursts and reversals.
- `Assets/Scripts/CloudClimberApp.cs`: Unity input, menus, rendering, audio, and persistence.
- `Assets/Scripts/CloudClimber.SurvivalView.cs`: generated survival art, circular visibility mask, bat/lava animation, and survival status/help.
- `Assets/Scripts/CloudClimber.WindView.cs`: direction particles, environmental warnings, and soft wind audio using the existing sound toggle.
- `Assets/Scripts/CloudClimber.Customization.cs`: generated heart/lightning symbols, companion accessories, Help, and dark scenery.
- `Assets/Editor/CloudClimberSetup.cs`: scene setup and build commands.
- `Tests/Run-Checks.ps1`: standalone C# verification; alternatively use .NET SDK 8+ with `dotnet run --project Tests/CloudClimber.Tests.csproj`.

**51,110 rule checks pass**, including the original survival, collision, movement, purchases and save regressions, plus wind generation/progression, force caps, counter-steering, calm/exit recovery, timed bursts/reversals, direction visuals, screen containment and spring/ice combinations. These checks do not replace complete course playthroughs or physical phone testing.

Unity build logs are in `Tests/WindowsBuild.log` and `Tests/AndroidBuild.log`. Startup logs check for runtime exceptions; they do not establish that every UI interaction or device behavior has been manually verified.

The Wind Zones update compiles in Unity 6000.3.28f1. A short standalone Windows level-2 check confirmed weak-wind visuals, readable labels, and spring-coil rendering without reported runtime or GUI errors. Matching build logs and artifacts are in `Tests` and `Builds`. See WIND-ZONES.md and SURVIVAL-UPGRADE.md for file lists and remaining manual checks. Automated rule tests do not establish that every gameplay interaction has been manually verified on a physical device.
