# Code base
_____________________
## Object pooling

Any object that is added to the scene multiple times during gameplay (e.g., projectiles, NPCs, collectables) should inherit from the `IPoolable` interface. This interface minimizes the overhead of adding and removing objects by enabling objects to be added once, which are hidden and reused as needed.

The `ObjectPool` expands dynamically. In future versions, it should also support dynamic shrinking to conserve memory—ideally triggered during events like saving/loading or cutscenes to reduce performance impact.

## Game data

Items, skills, troops, buildings and waves are resource files in `Data`, so their numbers change without code. Their classes are in `Scenes/Data` (waves in `Scenes/World/WorldAI`). Items, skills, troops and buildings share the base class `GameInfo`: name, description and icon.

The file name is the id that saves refer to. Renaming a file needs a save upgrade step.

## Stats and damage

- `Stats` is a resource with base values. It is shared, so it never changes while playing.
- `CharacterStats` belongs to one living character. It adds the modifiers and holds the current health. Nothing else calculates stats or damage.
- A stat is `(base + flat modifiers) x (1 + percentages)`. Call `SetModifiers(source, modifiers, times)` to add, replace or remove what one skill, item or building gives.
- Damage is physical, ranged or magic. Armour reduces the first two, magic resistance the last: `damage x 100 / (100 + resistance)`, so 25 takes off a fifth, 100 takes off half, and a hit is never 0.

## Troops

Troops decide what to do in `Troop.Think`, five times per second, each starting at a random moment. That is where targets, paths and distances between troops are worked out. Keep new troop logic there instead of in every physics tick, and use `Battlefield` to find others instead of an `Area2D`.

## Saves

`SaveData.cs` has the save format. When a record changes shape, bump `SaveFile.CurrentVersion` and add a step to `SaveJsonContext.Upgrades`. A new parameter with a default value doesn't need that.

## Speed

- `enable_frame_pacing` is off in the project settings. When on, Android halves the frame rate as soon as a few frames are slow, and is slow to go back.
- Every atlas in a `TileSet` is loaded, even when no tile uses it, so only add the ones a map needs. Keep `use_texture_padding` off: it makes an extra, uncompressed copy of the atlas.
- Debug builds have a **Debug** button in the game: FPS, waves, gold, XP, and a battle of 30 troops to measure with. Measure speed in a release build.

## 3D characters (look test)

The game itself still uses the old sprites. `Scenes/LookTest` tries out their replacement:

- `CharacterAtlas` draws all 3D characters into one texture, each in its own cell, and adds the outline. A `Sprite2D` shows one cell, so Y-sorting works as usual. Nothing draws until `Redraw` is called.
- `HumanModel` is one character. The weapon hangs on the `Grip.R` bone.
- `SpriteSheet` is the pre-rendered alternative, only there to compare.

Models come from `ArtSource/build_look_test.py`, which Godot ignores. Run it with `blender --background --factory-startup --python ArtSource/build_look_test.py`; it writes the GLB files in `Models`. Colours are vertex colours, and alpha 0 marks cloth that takes the team colour.

When you add nodes inside an instanced scene, turn on Editable Children for it. Without that they work in the editor but are missing from exported builds.

## Actors


```mermaid
classDiagram
    Actor <|-- Player
    Actor <|-- Troop
    Troop <|-- Ranged
    Troop <|-- Cavalry
    IPoolable <|.. Troop

    class Actor {
        + Team
        + BaseStats
        + CharacterStats Stats
        + bool InBattle
        + Direction
        # bloodScene
        # knockback
        + HandleHit() Must be overridden
        + Die() Must be overridden
        + HandleKnockback()
        + GetTeam() Team
        + HasReachedPosition() bool
        + VelocityToward(Vector2) Vector2
        + RotateToward(float)
    }

    class Troop {
        + event RemovedFromSceneEventHandler
        - float detectionRange
        - float attackRange
        # Weapon weapon
        + Spawn(TroopInfo info, Vector2 position, Vector2 origin)
        + AddToScene()
        + RemoveFromScene()
        - Think()
        - SetState(TroopState newState)
        + HandleHit()
        + Die()
    }

    class IPoolable {
        <<interface>>
        + AddToScene()
        + RemoveFromScene()
    }

    class Ranged {
        - Deliver()
    }

    class Cavalry {
        // NOT IMPLEMENTED
    }

    class Player {
        + delegate void PlayerHealthChangedEH(float newHealth)
        + delegate void PlayerGoldChangedEH(int newGold, int oldGold)
        + delegate void DiedEH()

        + WeaponManager WeaponsManager
        + AnimationPlayer animationPlayer
        + AudioStreamPlayer coinsSound
        + Vector2 attackDirection
        + PackedScene damagePopup
        + GUI gui
        + Globals globals
        + HandleHit(float baseDamage, DamageType type, Vector2 impactPosition)
        + Die()
        + GetGold(int gold)
        + SetGold(int gold)
        + Heal(float hp)
        + StartAttack()
        + ReleaseAttack()
        + CancelAttack()
        + ChangeWeapon()
        + PlayIdle()
        + PlayWalking()
        + PlayAttackAnimation()
        + SetCameraTransform()
        + int Gold
        + PlayerProgress Progress
        + Equip(ItemInfo item, int? ammo)
        + PlayerSave Save()
        + Load(PlayerSave data)
    }

    class TroopsManager {
        - int startingCount
        + TroopInfo[] Troops
        - Dictionary<TroopInfo, ObjectPool<Troop>> pools
        + Troop HandleTroopSpawned(TroopInfo info, Vector2 spawnPosition, origin)
        + RemoveTeam(Team team)
    }
```



## Projectiles

```mermaid
classDiagram
    IPoolable <|.. Projectile
    Projectile <|-- Arrow
    Arrow <|-- FireArrow
    Spell <|-- Projectile
    FireSpell <|-- Spell

    class Projectile {
        + event RemovedFromSceneEH
        + ProjectileType Type
        + float Speed
        + float Damage
        + float Range
        + Team team
        # AudioStreamPlayer2D flyingSound
        # CollisionShape2D collisionShape
        # float traveledDistance
        # float moveAmount
        # Vector2 direction

        + AddToScene()
        + RemoveFromScene()
        + SetDirection(Vector2 direction)
    }

    class Arrow {
        # ArrowBodyEntered(Node body)
    }

    class FireArrow {
        - GpuParticles2D fire
        - GpuParticles2D embers
        + StartEmitting()
        + StopEmitting()
        # ArrowBodyEntered(Node body)
    }

    class Spell {
        # SpellBodyEntered(Node body)
    }

    class FireSpell {
        - GpuParticles2D fire
        - GpuParticles2D embers
        - Timer timer
        + AddToScene()
        + RemoveFromScene()
        + StartEmitting()
        + StopEmitting()
        # SpellBodyEntered(Node body)
    }

    class ProjectileManager {
        - int startingCount
        - Dictionary<ProjectileType, ObjectPool<Projectile>> projectilePool
        + HandleProjectileFired(type, damage, damageType, team, position, direction)
    }
```


## Loot

```mermaid
classDiagram
    IPoolable <|.. Coin

    class Coin {
        + event RemovedFromSceneEH
        + int Gold
        - CollisionShape2D takeArea
        - CollisionShape2D slideArea
        - CollisionShape2D collisionShape
        - Vector2 movementDirection
        - Tween tween

        + AddToScene()
        + RemoveFromScene()
        + Move(Vector2 destination)
        - TimerTimeout()
        - Area2DBodyEntered(Node body)
        - Area2DSlideBodyEntered(Node body)
        - Area2DSlideBodyExited(Node body)
    }

    class LootManager {
        - int CoinsCount
        - Dictionary<LootType, ObjectPool<Coin>> lootPool
        + HandleCoinsSpawned(int coins, Vector2 position, bool explosive)
    }
```
## Weapons


```mermaid
classDiagram
    Weapon <|-- Melee
    Weapon <|-- Projectile
    Melee <|-- Sword
    Melee <|-- Spear
    Melee <|-- Fists
    Projectile <|-- Bow
    Projectile <|-- Magic

    class Weapon {
        + float AttackDuration
        + float Damage
        + bool IsAttacking
        # DamageType damageType
        # float AttackDamage
        # Team team
        # Timer attackCooldown
        # AudioStreamPlayer2D deliverSound
        # AudioStreamPlayer2D attackSound
        + Initialize(Actor wielder)
        + StartCooldown()
    }

    class Melee {
        # CollisionShape2D
        + Idle()
        + Attack()
        + Deliver()
        + Walking()
        + Area2DBodyEntered(Node body)
    }

    class Projectile {
        + delegate void WeaponAmmoChangedEH
        + delegate void PlayerReloadedEH
        + int MaxAmmo
        + int CurrentAmmo
        + Marker2D WeaponDirection
        + Marker2D EndOfWeapon
        # ProjectileType projectileType
        # Globals globals
        + Attack()
        + Deliver()
        + Idle()
        + Walking()
        + bool CanAttack()
        + bool SetCurrentAmmo(int newAmmo)
    }

    class Magic {
        // NOT IMPLEMENTED
    }
```
# UI
______________________

Everything is in `Scenes/UI`, with its textures in `Sprites/UI`. Menus inherit `Components/ModalScreen.tscn` and round touch buttons inherit `HUD/HudButton.tscn`.

1. **Looks live in the theme.** Colours, fonts and styles go in `Theme/MainTheme.tres`, the project theme. Scenes choose a theme type variation (such as `HeadingLabel`) instead of overriding styles. Spacing overrides on containers are fine.
2. **Layout uses anchors and containers**, never fixed screen coordinates.
3. **Animations are `AnimationPlayer` nodes.** Tweens are only for values known at runtime, such as counting up gold.
4. **Signals are connected in the editor**, straight to built-in methods (`show`, `hide`, `play`) when no logic is needed.
5. **C# only supplies data or calls game systems.** It never sets colours, sizes or positions.
6. **Shared structure is an inherited scene**, not a copy.

UI textures are SVGs drawn at their size on a 1280 x 720 screen, and imported as `DPITexture` (Import dock > Import As). Godot redraws those at the real screen resolution, so they stay sharp on every display. The project's default filter is Nearest, for the pixel art in the world, so the root of a UI scene sets its texture filter to Linear.

Controls used during play are `TouchScreenButton` or `VirtualJoystick` nodes: a normal `Button` only reacts to the first finger.

# Material
______________________
## Sprites

## Animations

## Shaders

