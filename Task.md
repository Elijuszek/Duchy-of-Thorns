# Duchy of Thorns: What's Left

The mobile performance and architecture plan is implemented, except for the parts that need a phone, a measurement or a decision. This file lists those, then what to test after the big change.

## 1. Measure on a phone

None of the changes have been measured yet. On a mid-range Android phone, with the remote debugger (Debug → Deploy with Remote Debug), record during one full wave:

- frame time and physics frame time (Profiler),
- `Performance.ObjectNodeCount`, static memory, and how long `DefendWorld` takes to load,
- battery drop over 10 minutes of play at full brightness, from a full charge.

Compare against the commit before the change (`f654eca`) if possible. Also check:

- **Refresh rate.** On a 90 or 120 Hz phone, confirm the game reaches the screen's refresh rate. `max_fps` is 0 (no cap) and vsync is on. If it stays at 60, Android is limiting the app; find out how to request the display's highest refresh rate from Godot on Android.
- **Physics interpolation** (`physics/common/physics_interpolation`, now on). Movement should look smooth at 90/120 Hz. If anything jitters, or slides into place when it appears (troops, arrows, coins, damage numbers), it needs `ResetPhysicsInterpolation()` after it is placed. If it causes problems that can't be fixed quickly, turn the setting off: the game works the same without it, just less smooth above 60 FPS.

## 2. Try one at a time, keep what measures better

1. **Compatibility renderer.** For a 2D game it often uses less power and runs on more Android devices than the Vulkan "mobile" renderer. Set `rendering/renderer/rendering_method.mobile = "gl_compatibility"`, compare frame time and battery, and check that lights and particles still look right.
2. **Physics on a separate thread** (`physics/2d/run_on_separate_thread`). Only if the profiler shows physics as a large share of the frame time. It can also make things worse.

## 3. Decisions

- **Capturing every base.** `CapturableBaseManager` emits `PlayerCapturedAllBases`, but its only subscriber is commented out in `DefendWorld._Ready`. Should capturing all bases win the wave? Either connect it or remove the signal.
- **Unused scenes.** `GameOverScreen.tscn` (its restart button carries over a `player` that is never set) and `Scenes/World/Main/Lights.tscn` are not used by any scene. Remove them, or wire them in.

## 4. Tests

Set up GdUnit4 for the pure logic that can break silently: `ObjectPool` (take, return, return twice, grow), `WaveInfo.DequeueUnit`, the save round trip through `SaveJsonContext`, and the `CapturableBase` majority rule.

## What to test after the change

Behaviour that changed on purpose:

- **Capture bars** show the owner's colour and a full bar when a base is given to a team, at the start and after each wave. Before, `SetTeam` changed the owner without updating the bar, and a finished capture showed the previous owner's colour.
- **Healing potions** now work after loading a save, and after the player comes back at the end of a lost wave. Before, only a newly spawned player was connected.
- **Damage numbers** drift sideways in world space instead of in the actor's rotated frame, and are drawn above everyone.
- **Ranged troops** use their stats' speed after spawning (it was stuck at the scene's default), and are pushed by knockback while patrolling.
- **Loading** keeps the current screen up (paused, in a game) while the next scene loads, instead of freezing.

Check:

1. New game, a full wave, the upgrade phase, the next wave.
2. Dying during a wave: respawn from the death screen; and losing the wave while dead (the player comes back after the summary).
3. Save (after a wave), then load from the title, pause and death screens.
4. Archers, mages and footmen: walking, idle, attacking, chasing (footmen), knockback from the spear.
5. Arrows through the fireplace become fire arrows; fire arrows and spells fly through it.
6. Coins: dropped by troops, slide to the player, picked up, disappear after their timer.
7. Day/night colours over time, night sounds from 20:00 to 06:00, and each wave's start time.
8. Both joysticks: drag, release (the knob eases back), and keyboard movement.
9. Exit to the main menu from the pause and death screens.
