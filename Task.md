# Duchy of Thorns: UI Rework

> **Changed after review:** the pixel-art textures looked too coarse, so the same style is now drawn as smooth SVGs. The pixel size, PNG and "coin and potion art is reused" notes below no longer apply; see "UI" in `README.md`.

Rebuild every menu and the in-game GUI in one pixel-art style, built in the Godot editor, with C# only where the game has to supply data. The phases give the order of work; all of them are implemented in one go.

## Why it looks bad now

- **No theme.** The project has no Theme resource, so most buttons, panels and sliders use Godot's default grey look. The rest is styled by overrides copied from node to node.
- **Compressed pixel art.** The two frames and three joystick textures are imported as VRAM compressed, which smears pixel art.
- **Mixed pixel sizes.** The joystick is a 1080 px circle scaled to 0.15, next to coins at 2x and a bow icon stretched to 2.5 x 3.
- **Nearest filtering on paintings.** The title backgrounds are drawn with the filter meant for pixel art.
- **Fixed positions.** The joysticks and weapon button sit at hard-coded coordinates, so they don't follow the screen edges on other aspect ratios.

## Style

Dark wood panels, iron edges, thorn vines on the corners, parchment-coloured text, and blood red and gold as accents. The existing battle paintings stay as title backgrounds, darkened so the menu stands out.

| Use | Colour |
|---|---|
| Outline | `#120d0b` |
| Panel, dark / light wood | `#2b1d14` / `#4a3222` |
| Iron edge | `#6b6a70` |
| Text | `#e8d8b0` |
| Gold accent | `#f7b92f` |
| Blood red (health, defeat, danger) | `#7c1616` |
| Thorn green (vines, victory) | `#3f6b3a` |

**Pixel size:** one art pixel is 2 x 2 at 1280 x 720, matching the coins today. That stays a whole number at 1080p (3) and 1440p (4). New PNGs are saved at this 2x size, because Godot's nine-patch styles can't scale their borders.

## Rules for the new UI

1. **Looks live in the theme.** Colours, fonts and styles go in `MainTheme.tres`. Scenes choose a theme type variation (such as `HeadingLabel`) instead of overriding styles. Spacing overrides on containers are fine.
2. **Layout uses anchors and containers**, never fixed screen coordinates.
3. **Animations are `AnimationPlayer` nodes.** Tweens are only for values known at runtime, such as counting up gold.
4. **Signals are connected in the editor**, straight to built-in methods (`show`, `hide`, `play`) when no logic is needed.
5. **C# only supplies data or calls game systems.** It never sets colours, sizes or positions.
6. **Shared structure is an inherited scene**, not a copy.

## Target structure

```
Scenes/UI/
  Theme/        MainTheme.tres
  Components/   ModalScreen, VolumeSlider, SafeArea
  Screens/      TitleScreen, SettingsScreen, PauseScreen, DeathScreen, AssaultOverScreen
  HUD/          GUI, HudButton, WeaponButton, PotionButton, CancelButton, PauseButton
  Popups/       DamagePopup, SaveGame
  Transitions/  PixelationTransition
Sprites/UI/
  Panels/  Buttons/  Bars/  Controls/  Icons/
```

Moved scenes and scripts keep their uids (`.uid` files move with them), and paths in other scenes are updated.

---

## Phase 1: Textures

Draw as individual PNGs, so each can be opened and edited in Aseprite. Import as Lossless, without mipmaps.

- [x] **Panels:** main panel with thorn corners, small plain panel for the HUD, divider line.
- [x] **Buttons:** normal, hover, pressed, disabled and focus frames.
- [x] **Bars:** bar frame, bar fill, slider track, slider grabber (normal and highlighted).
- [x] **Controls:** joystick base and tip, each normal and pressed; round HUD button, normal and pressed.
- [x] **Icons:** heart, fist, sword, spear, bow, magic, pause, cancel. The coin and potion art is reused.
- [x] **Paintings:** keep the files; set linear filtering on the node that shows them.

## Phase 2: Theme

- [x] Create `MainTheme.tres` and set it as the project theme (`gui/theme/custom`), so every scene gets it automatically.
- [x] Style `Button`, `Label`, `PanelContainer`, `HSlider`, `HSeparator`, `ProgressBar` and `VirtualJoystick`.
- [x] Add variations: `TitleLabel`, `HeadingLabel`, `VictoryLabel`, `DefeatLabel`, `NumberLabel`, `PopupLabel`, `HudPanel`, `HealthBar`.
- [x] MedievalSharp is the font everywhere, at 20 px or larger. Buttons are at least 64 px tall for touch.

## Phase 3: Shared components

- [x] **`ModalScreen.tscn`** (no script): dimmed background, centred panel, heading, divider, content column, click sound, and an opening fade that plays by itself. It always processes, so it works while the game is paused.
- [x] **`HudButton.tscn`** (no script): a `TouchScreenButton` with the round frame and an icon. Normal `Button` nodes only react to the first finger, so today the potion can't be used while moving.
- [x] **`SafeArea`**: a `MarginContainer` with a small script that keeps controls clear of the notch. Godot has no node for this.

## Phase 4: Menus

- [x] **Title:** painting that fills the screen without distortion, dark gradient, large title, button column on the left. Pick a random painting and load only that one. Today all 11 are loaded and the first is always shown.
- [x] **Settings:** inherits `ModalScreen`; one row per volume slider. It is placed inside the title and pause scenes in the editor and opened by a signal to `show`, which removes the code that creates it. The saved settings format is unchanged.
- [x] **Pause:** inherits `ModalScreen`; Resume, Load game, Settings, Main menu.
- [x] **Death:** inherits `ModalScreen`; Respawn, Load game, Main menu.
- [x] **Assault over:** inherits `ModalScreen`; a grid of Loot, Reward, Earned and Total with coin icons. The count-up appears to be frozen today because the screen pauses the game and itself; always processing fixes that.
- [x] Use the same capitalisation on all buttons ("Load game").

## Phase 5: In-game GUI

```
[heart ▓▓▓▓▓▓░░ 80/100]      [Start wave]            [pause]
[coin 1250]

                                              [potion]
   ( move )                          [cancel]     [weapon 12]
                                            ( attack )
```

- [x] **Joysticks:** replace the custom `Joystick` script with Godot's native `VirtualJoystick`, styled by the theme.
  - Movement triggers the existing `UP/DOWN/LEFT/RIGHT` actions, so touch and keyboard share one code path in `Player`.
  - Aiming uses new `AIM_*` actions. `pressed` and `released` start and deliver the attack, so holding without dragging still attacks.
  - Movement stays at full speed in any direction, as now.
  - `Player` no longer needs references to joystick nodes.
- [x] **Health:** themed bar with one "80/100" label and a hit flash in an `AnimationPlayer`. Set the bar's maximum from the player's stats; today it is always 100.
- [x] **Gold:** coin icon and number in a small panel. A new count-up stops the previous one.
- [x] **Weapon button:** shows the current weapon's icon, plus ammo for ranged weapons. The icon is a new exported field on `Weapon`, set in each weapon scene.
- [x] **Cancel button:** appears only while aiming; slide the thumb onto it to cancel. This replaces the invisible touch area over the quiver.
- [x] **Potion:** one `AnimatedSprite2D` with four animations instead of four stacked sprites. Still three doses of 50 health.
- [x] **Quiver:** remove it. It loads 188 textures into the GUI, and the game only ever plays its `Idle` animation.
- [x] Hide the GUI while the player is dead, so controls can't be pressed behind the death screen. Reset aiming if the GUI hides or the game pauses mid-drag.

## Phase 6: UI in the world

- [x] **Capture bar:** use a `TextureProgressBar` and set its tint per base. Today all bases share one style, so changing one base's colour changes the others.
- [x] **Save popup:** theme styles, same behaviour.
- [x] **Damage numbers:** use `PopupLabel`; the code only picks the damage or heal colour.
- [x] **Transition:** the shader never receives the screen image, so it can't pixelate anything. Fix that and its fixed 720 px offset, then use it between the title and the game.

## Phase 7: Clean-up

- [x] Delete what the rework replaces: `Joystick.cs`/`.tscn`, the old joystick, frame and weapon-button textures, and `Medieval36.tres`.
- [x] Delete unused scenes: `GameOverScreen` and `CharacterSheet`.
- [x] Delete `Sprites/UI/TakingArrow` (235 images). The Android export includes every resource, so they add to the app size even when unused.
- [x] Search for leftover style overrides and references to moved or deleted files.
- [x] Add a short "UI" section to `README.md` with the rules above.
- [x] Build the C# project and run a Godot import, only to confirm that everything compiles and loads. Gameplay and visual testing is yours.

---

## C# that remains

| Script | Why it can't be done in the editor |
|---|---|
| `GUI` | Passes player health, gold, weapon and ammo to the nodes |
| `TitleScreen`, `PauseScreen`, `DeathScreen` | Start, load or leave a game; pause the tree; check for a save |
| `AssaultOverScreen` | Fills in the results |
| `SettingsScreen`, `VolumeSlider` | Save settings; set audio bus volume |
| `HealingPotion` | Counts doses and heals |
| `DamagePopup` | Pooled; follows its actor |
| `PixelationTransition` | Waits for the next scene to load |
| `SafeArea` | Reads the phone's safe area |

## Not included

Troops, buildings, terrain and other world art; new settings; an inventory or character screen; saving potion doses.

## Check before starting

Work goes ahead with these choices unless you change them:

1. **Style:** dark wood, iron and thorns, with the paintings kept on the title screen.
2. **Layout:** the attack joystick moves from the middle right to the bottom right, and pause moves to the top right.
3. **Deletions:** the quiver animation frames, `GameOverScreen` and `CharacterSheet` are removed. They stay in git history.

## What to test afterwards

1. Every menu at 16:9, 20:9 and 4:3, and on a phone with a notch.
2. Moving, aiming, switching weapon and drinking a potion at the same time.
3. Attack: tap, hold, drag, release, and slide onto cancel, with each weapon.
4. Pausing or dying while holding a joystick, then continuing.
5. Winning and losing a wave: the results count up and Continue works.
6. Volume settings after a restart, and Load game from the title, pause and death screens.
7. Capture bars on several bases with different owners.
