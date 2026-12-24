# Code base
_____________________
## Object pooling

Any object that is added to the scene multiple times during gameplay (e.g., projectiles, NPCs, collectables) should inherit from the `IPoolable` interface. This interface minimizes the overhead of adding and removing objects by enabling objects to be added once, which are hidden and reused as needed.

The `ObjectPool` always keeps some spare objects ready: half of its starting size. When they run low, it makes one more in every frame, because many at once are a stutter in the middle of a battle.

Often it is known how many will be needed. `TroopsManager.Expect` says so for the garrison and for the enemies of the next wave, and `World.PrepareNext` then makes them one by one before they arrive.

In future versions, the pool should also support dynamic shrinking to conserve memory—ideally triggered during events like saving/loading or cutscenes to reduce performance impact.

## Game data

Items, skills, troops, buildings and waves are resource files in `Data`, so their numbers change without code. Their classes are in `Scenes/Data` (waves in `Scenes/World/WorldAI`). Items, skills, troops and buildings share the base class `GameInfo`: name, description and icon.

The file name is the id that saves refer to. Renaming a file needs a save upgrade step.

## Stats and damage

- `Stats` is a resource with base values. It is shared, so it never changes while playing.
- `CharacterStats` belongs to one living character. It adds the modifiers and holds the current health. Nothing else calculates stats or damage.
- A stat is `(base + flat modifiers) x (1 + percentages)`. Call `SetModifiers(source, modifiers, times)` to add, replace or remove what one skill, item or building gives. For a new stat, add it at the end of `StatType` (resources save the number), give it a base value in `Stats.Get` and a name in `StatText`.
- Damage is physical, ranged or magic. Armour reduces the first two, magic resistance the last: `damage x 100 / (100 + resistance)`, so 25 takes off a fifth, 100 takes off half, and a hit is never 0.

- A hit is a `Hit`: damage, type, team, attacker and stun. `Actor.HandleHit` is the only way to hurt someone, and the attacker gets the XP.

## Classes, XP and skills

- A `ClassInfo` in `Data/Classes` has the starting stats and items of a class, and its skills. The class chosen at the start gives the stats. The weapon in hand decides which class is active, so which skills can be used and which XP grows. Bare hands count as warrior.
- Each class has its own XP, in `PlayerProgress`. The curve is in `Levels`. There is no level for the whole player. An enemy is worth `TroopInfo.Experience`, split by the share of its health the player took.
- Skills are resources in `Data/Skills`. `StrikeSkill` hits around the player, `HealSkill` heals bit by bit while the player walks slowly and can't attack, `BuffSkill` gives stats or a shield for a while, and `ShotSkill` changes a shot, and is paid for when that leaves. For a new kind of skill, inherit `ActiveSkill`.
- The player selects a skill in the panel at the bottom left, and attacks then use it. While it can't be used, they are normal attacks. It stays selected, for each class apart.
- `PlayerSkills` keeps the selection, the running heal, cooldowns and buffs. `SkillBook` keeps the levels, points and rules of the skill tree.
- `Actor.Stun` stops anyone, and `StunStars` shows it, also around a shot that stuns. `Actor.Mend` gives health with a green glow (`HealAura`); `Heal` also shows the number.

## Skill tree

- Every skill is a `SkillInfo`. One that only gives stats needs no code: list them in `Modifiers`, as given by each level. What only the highest level gives goes in `LastLevelModifiers`. `Branch` says which classes it belongs to (none for the middle), `Requires` which skills come first, and `RequiredLevel` and `LevelStep` the class level for the first and each next level. `FreeLevels` are known from the start.
- To add one, make the resource in `Data/Skills` and put a `SkillNode` with it under its branch in `SkillTree/SkillTree.tscn`. The lines are drawn from `Requires`; the branch gives the colour.
- The first skill of a class is at the edge, and its branch grows towards the middle. The player only sees what is learned and what comes right after it (`SkillBook.IsRevealed`); the rest are faint stars. Pressing a skill asks before it spends points and gold.
- Each class level after the first gives a point for that class, and every third level one more (`SkillBook.PointsAt`). The experience of all classes together gives the common level, and that gives points for the middle in the same way. A skill between branches costs a point of each class. Points aren't saved: they follow from the class levels and the learned skills. The numbers are in `SkillBook`.
- An upgrade also costs gold: the price of the first level, which follows from `Power` (1 to 4), times the new level (`SkillInfo.PriceOf`). A reset is free and gives all points back, but not the gold. After an older version, which gave more points, it can give fewer back than were spent; the question before it says how many (`SkillBook.PointsBack`).
- After changing `Power`, `LevelStep` or `RequiredLevel`, make sure that there is always something to spend points on: at every level at least 2 skills of the class and 1 common one.
- A learned skill shines like a star (`Star.gdshader`). `SkillNode` gives it the part of its levels that is learned: each level makes it brighter, its rays longer, and adds a spark that circles it. The sparks are drawn by the shader, so there are no particle nodes.
- It is a page of the book (see "The book"). The popup that explains a skill belongs to the book, because the tree cuts off what goes over its own edge.
- The sky, rune rings and stars behind it are made by `ArtSource/build_skill_tree.py`, in Blender. The ring is one quarter, turned four times. The shaders in `Material/Shaders/SkillTree` make all of it move: twinkling stars, drifting mist, light along the runes and the lines, and glowing skills. In the picture of the stars, red is not a colour but the moment each star twinkles.

## Items and shops

An `ItemInfo` in `Data/Items` is something to wear, a potion, or a bundle of arrows. `Slot` says where it goes, `Quality` (1 to 5) gives the colour of its frame, and `Branch` with `RequiredLevel` the class level it needs; without a branch that is the common level. A weapon has a `WeaponScene`, shared by all qualities of its kind, and `Model`, `Icon` and `Damage` in the item replace those of the scene. A weapon can go in the primary or the secondary slot. Each normal shot of a staff takes `ManaCost`; a skill takes only its own. Troops have no mana and shoot without.

- `Player.Inventory` does everything with items: wear, take off, drink, buy, sell and pick up. `MissingFor` gives the class level that is still needed, as text, and `MostToBuy` how many the player can buy with their level, gold and room. `Player.Equip` only puts something on, without the bag; use it for tests.
- `Player.Quiver` holds the arrows for every bow, at most 100. Troops have no quiver and never run out. An `AmmoLabel` shows how many are left: yellow from `Quiver.Few`, red from `VeryFew`. When a weapon can't shoot, `Weapon.Problem` says why, the player raises `CouldNotAttack`, and the HUD tells it, at most once in 3 seconds for the same problem.
- A `ShopInfo` in `Data/Shops` lists what a trader sells: `Supplies` on top, and `Items` in rows of five, so put the five qualities of a kind together. Selling gives 40% of the price.
- **Traders** are the children of `Traders` in `DefendWorld`. Each has a look and a `Home`: the plot of the building they live in. That building says what they sell (`Shop` in its `BuildingInfo`), and its level says up to which quality (`GoodsQuality`). Better goods are grey, and their description says which level of the building they need. The player can only talk to them inside, so in peace. Close to one, or with the mouse on them, their name shows. F opens the shop, and so does a double click. On a touch screen there is a button; for keyboard and mouse it can be turned on in the settings.
- **Drops:** a `TroopInfo` with `DropChance` and `Drops` sometimes leaves an item. The more expensive, the rarer. What is still on the ground after a wave is given to the player.

The damage of a weapon is multiplied with the melee, arrow or magic multiplier of who holds it (`Weapon.AttackDamage`). That result is the attack damage in the inventory; the damage in the description of an item is without it.

`InventoryPage` (in the book) and `ShopScreen` are built from the parts in `Scenes/UI/Items`. An `ItemButton` can be dragged to any `ItemButton` or `ItemGrid` whose `Accepts` says yes. In a shop that buys or sells one; a click asks first, with a slider for things that stack. What the player can't wear or buy yet is grey (the variations `ItemCommonLocked` and so on), but it opens too: the window says what is missing, and that answer is grey. Every window has a "Go back".

While something is dragged, its own place fades and every place that takes it gets a golden frame (`DropTarget`). For a finger the picture is larger and hangs above it: `DragPictureTouch.tscn`.

The bag is sorted by `ItemKind` until the player moves something. From then on every item keeps its own place (`PlayerProgress.BagPlaces`, which is saved), and something new takes the first free one. `Inventory.Bag` gives what lies in each place, with null for an empty one. Dropping an item on another swaps them, also between the bag and the character when both fit.

`ItemText` turns an item into an `InfoContent`, compared with what is worn in its place.

**Adding an item:** make a resource in `Data/Items`, make its icon with `build_icons.py` (see "Making icons and frames"), and put it in a shop or in the drops of a troop.

## The book

`BookScreen` in `Scenes/UI/Book` is an old book that lies open on the leather of the window, with a bookmark for each page: inventory, skills, map and quests. The last two are still empty.

- A page inherits `BookPage`. It is made when it is opened for the first time, and is hidden while another one is open. `Refresh` is called every time it is opened, because another page may have changed something.
- Every page has a key (`InputActions.BookPages`): I, K, M, and J for the quests. It turns to the page, or closes the book when that page is already open. While a page asks something (`CloseQuestion`), the keys only close that question.
- The book is one picture, `Sprites/UI/Book/Book.png`, made by `ArtSource/build_book.py`. What is on the pages lies in `Table/Pages`: 488 pixels on the left, 60 for the fold, 492 on the right. The places of the pages are written both in the script and in `BookScreen.tscn`, so change them together.
- Only the icon of a `Bookmark` sticks out. The name slides out under the mouse, or while a finger presses it. It may cover the frame of the window, but has to stay on the screen: at 16:9 there is room for a name as long as "Inventory". On a touch screen the bookmarks are larger and stick out further (`touchPlace` and `touchIcon`, in the scenes).
- The map of stars fills both pages, without the fold. `Paper.gdshader` draws the worn edges of the paper from `Book.png` over it, so it looks painted on the pages. The mist is a picture that ends; behind it is `Night`, in the colour that the mist fades to, and the stars go on everywhere. The levels lie over the right side; `SkillTree` keeps what it looks at in the middle of the rest (`covered`).
- The popup of the book is small, through `SmallTheme.tres`. The popups of the shops and the buildings keep their size.
- The pages have their own theme, `BookTheme.tres`: dark and slightly bolder ink instead of light text with an outline. `LightLabel` is for text on something dark, such as a bar. Popups and questions aren't on the paper and keep the look of leather.
- The book only opens in peace. `DefendWorld.CanOpenScreen` stops its keys in a wave, and `GUI.AllowBook` hides its buttons.
- Text must stay on its page, also with a full bag and high levels. That is why the stats are a table, in which a long name goes on in the next line.
- To add a page: make its scene, add it to `BookPageType`, and add the scene and a bookmark with an icon to `BookScreen.tscn`, all in the same order. To fill the map or the quests, change `MapPage.tscn` or `QuestsPage.tscn`.

## Blocking

A shield is an item with `Block`: the share of a hit from the front that it stops while the player holds the block button or key. It also stops stuns. Blocking is slow, and there are no attacks meanwhile. The button is only there with a shield in hand, so not with a bow.

## Controls

`Controls` knows whether the player uses touch or keyboard and mouse, and tells the HUD when that changes. The keys are input actions in the project settings; changed ones are saved in `user://settings.cfg`. To make a new action changeable, add it to `rebindable` in `Controls`, and a `KeyButton` for it to the Controls tab of `SettingsScreen`. An action can have more keys, such as Escape and P for pause; the player changes the first. A window that can be closed asks `InputActions.GoesBack`, which is Backspace or the pause key. Godot also makes a mouse click of every touch, so ignore mouse events whose device is `DeviceIdEmulation`.

With keyboard and mouse, the player can turn the buttons of the HUD off (`Controls.ShowsButtons`). `InUse` then shows only the chosen skill, the weapon and the potions. A new HUD button that should go away too belongs in `buttons` of `GUI`; the two of the book are apart, because they are also away in a wave.

## Troops

Troops decide what to do in `Troop.Think`, five times per second, each starting at a random moment. That is where targets, paths and distances between troops are worked out. Keep new troop logic there instead of in every physics tick, and use `Battlefield` to find others instead of an `Area2D`.

- **Walls:** an enemy who finds a closed gate or a piece of wall on its way breaks it first. The troops of the city stay behind the walls while those hold, until they go after the last enemies. `Battlefield` knows every piece, so nobody needs a physics ray to look for walls.
- **Gear:** a building gives everyone of a kind better clothes, a better weapon and other stats with a `TroopGear` in its `BuildingLevel.Gear`: the blacksmith the footmen, the archery the archers, the wizard tower the wizards. The building points to the troop and never the other way round, because Godot can't load resources that point at each other. `City.GearOf` says what a troop gets now. `DefendWorldAI.PrepareGarrison` passes it to `TroopsManager.Equip`, which dresses everyone in the pool again, and who is made later. The weapon is only a look: how it fights stays in the scene of the troop, and the damage in the multipliers of the gear's `Stats`.
- **The two sides** have the colour `TroopLook.TeamColor` for their cloth: red for the Duchy, blue for the enemy, and black with gold for the best of the enemy. There is no edge or glow around the figures. Footmen wear a `Coat` over their armour, because armour alone shows little cloth, and they keep it when the blacksmith gives them better armour. Cloth of the player and the villagers is never blue (`CharacterChoices.ClothColors`).
- **Towers:** somebody on a watchtower is `IsHighUp`. Swords don't reach them, and their shots fly over walls and trees. Archers there also see and shoot further.

## The game cycle

`DefendWorld` goes round in `GamePhase`: peace, wave, result, and peace again.

- **Peace:** the player shops, builds, upgrades and repairs, and starts the next wave. Doors and gates are open, and the villagers walk around.
- **Wave:** doors are closed after everyone inside is moved out, and the villagers hide. The wave is lost when the main building falls: when more enemies than defenders stay near it for too long (`captureTime`). A player who dies can respawn in front of it, after a wait that grows with each death in the wave (`respawnWait` and the two next to it).
- **Result:** gold is settled and saved before the result is shown. A lost wave is played again, without its reward. The buildings pay their income after every wave, also a lost one.

A `WaveInfo` is a list of `WaveGroup`s that arrive one after another and take turns on the roads the wave uses. An arrow (`AttackArrow`) warns five seconds before each one. When no enemies are left, the next group comes sooner. When the last few don't come to the main building, the allies go after them (`Battlefield.HuntingTeam`).

**Doors:** an `EnterableBuilding` on a plot closes when it has a closed door, a doorway shape and a doorstep. Turn off `Closes In Wave` for places to fight from. Watchtowers are not such buildings: their door never closes.

**Villagers:** the markers under `Villagers/Spots` in `DefendWorld` are where they stand, looking along the marker. When a wave starts they run to the closest door. Houses and the main building bring more of them, so keep more spots than villagers.

## Music and sounds

- `Sounds/Music`: music, on the `Music` bus.
- `Sounds/Ambience`: long background sounds, such as the night, on the `Ambient` bus. `NightSounds` makes the night slowly louder and softer.
- `Sounds/SFX`: short sounds of things that happen, by what makes them, on the `Effects` bus.

`AmbientMusic` in `World` plays a random track now and then. After each silence (`minSilence` to `maxSilence`) there is a chance of one (`playChance`). Tracks fade in and out, and fade away early when a wave starts or ends, or night falls or ends, unless they suit that too.

To add a track, import it with Loop off, make an `AmbientTrack` in `Data/Music`, choose its `Moods` (day or night, in peace or in a wave), and add it to `tracks` in `AmbientMusic.tscn`.

## Saves

The game saves itself. Call `World.Autosave()` after anything the player would hate to lose, such as buying, building or spending points. It does nothing during a wave, so the save from the start of the wave is kept. It also saves when the app goes to the background or closes.

`SaveSystem` writes on another thread. A `SaveFile` must not change after it is handed over, so copy anything that lives on, as `PlayerProgress.Copy` does. The new file is checked before it replaces the old one, which stays as `save.bak` and is read when `save.dat` is damaged. `SaveIndicator` shows the quill and scroll, or a message when saving failed.

`SaveData.cs` has the save format. When a record changes shape, bump `SaveFile.CurrentVersion` and add a step to `SaveJsonContext.Upgrades`. A new parameter with a default value doesn't need that.

Buildings are saved by the name of their plot, and damage to the walls by the name of the piece. Renaming one of those nodes needs an upgrade step too.

## The map

`Scenes/World/Main/DefendWorld/CityMap.tscn` is the ground and everything on it, 72 x 54 tiles of 48 pixels, with the plots and walls of the city. `DefendWorld` adds the game: waves, traders, villagers and enemy paths.

- **Ground:** the layers under `Tiles` share `WorldTiles.tres`. Its terrains (dirt, stone road, water, tall grass and so on) pick the right edges, so paint with the Terrains tab of the TileMap editor.
- **Objects:** drag scenes from `Scenes/World/Scenery` into one of the groups in the map. Their origin is where they stand. The world sorts everything by Y, so a parent of such objects needs `Y Sort Enabled`.
- **Draw order (z):** ground -1, things that lie flat 0, shadows 1, characters and tall objects 2, projectiles and damage numbers 3, the front of a tower's platform 4, names 5. Somebody on a tower is one higher than on the ground.
- **Shadows** are separate sprites named `Shadow`, split from the painted ones, so they can be moved or replaced.
- **Enemy paths:** `City.FindPaths` calculates them on another thread: at the start of a game, after something is built, and when the doors close or open for a wave, because enemies would push against a closed door forever. New paths are only in use a few moments after they are made, when `PathsVersion` changes; before that every path is empty. A player who can't walk to the doorstep of the main building after loading, for example because of an older save, is put at the start (`DefendWorld.CheckPlace`). It reads the bodies in the `Obstacles` group, so there is nothing to bake in the editor.
- **Troops that get nowhere:** others can push a walking troop behind a corner that it had already passed, and then the next point of its path lies behind the wall. When something solid keeps it in place between two decisions, it looks for a new path from where it is (`Troop.isHeldUp`), and for a second nobody pushes it. In that second it also keeps its path: a new one can begin with a few steps back, and with another one after each of those it would never get on. `ReachedDistance` has to stay below what `agent_radius` leaves around a body, now 7 pixels.
- **Collision layers:** 4 stops people and arrows, 7 (walls and gates) stops enemies and their arrows, and 8 (the river and low things) stops only people. Ranged troops walk closer when something blocks their shot.
- **Entrances:** enemies come from the markers under `Entrances`. A wave's `AttackDirections` says how many of them it uses, picked at random.
- **`Scenery`** fades what hides the player (`ICover`) and makes plants rustle. The wind is in `Sway.gdshader`.

`ArtSource/build_scenery.gd` packs the objects from the texture pack into one texture and writes their scenes. To add one, give it a line in that script and run it; the command is at the top. The tents are modelled and rendered by `build_tents.py`, with their shadows and flags; run `build_scenery.gd` afterwards. The flags wave with `FlagWave.gdshader`.
- **Fires:** `Fireplace.tscn` is the open fire, and `CookingFire.tscn` is the same with a pot: wide flames behind it and low ones in front. Both light the ground, throw embers and set arrows on fire. `Torch.tscn` only gives light, and only at night. The light of all of them is a `NightLight`: `DayNightCycle` tells the group `NightLights` when night falls or ends, and by day they have their `Day Energy`. These lights add (`Blend Mode`): one that mixes makes the ground black while it fades. The flames are 16 drawn frames (`Flames`), made by `ArtSource/build_fire.gd`; every fire starts at another one. Flames in the group `NightLights` only burn at night, such as those of `FireBowl.tscn`. The light also flickers (see "Speed"). Their particles have a `Preprocess`, so they already burn in the first picture of a map.

## The city

The camp grows into a village, a town and a city. The level of the main building is the stage (`City.Stage`), and it decides what else can be built.

- **Buildings are resources** in `Data/Buildings`. A `BuildingInfo` has a `BuildingLevel` for each level: its price, the stage it needs, its scenes and picture, and what it gives. That can be troops in every wave (`Garrison`), what troops wear (`Gear`), gold after a wave (`Income`), better goods (`GoodsQuality`), stats for the player (`Modifiers`), `Villagers`, and `Health` for walls. What the player reads about them is made from those numbers in `BuildingText`. Scenes and pictures are paths, so only what stands there takes memory.
- **Names:** the player only sees the name of the level (`BuildSite.DisplayName`), such as "Commander's tent", and never the kind of building. So give every level a name that fits its picture.
- **Inside:** while a building is see-through because the player is behind it, `EnterableBuilding.ShowsInside` is false, and a trader who lives there isn't drawn.
- **Plots:** each `BuildingPlot` under `Plots` in the map is the place for one building. Its origin is the middle of the front, like that of a building. `Start Level` is what stands there in a new game, and `Look` picks one of the scenes of a level, so not every house is the same.
- **Building:** close to a plot, F or the hammer button opens `BuildingScreen`, and so does a double click from any distance (`DefendWorld.TryClick`). That counts two clicks on the same building within half a second itself, because Windows doesn't when the mouse moved in between. Over what can be clicked, the mouse is a hand. `City` takes the gold, puts the building up, moves the player out of its way (`Free` finds the nearest place where they touch nothing, on their side of the walls; who only leans on something stays) and looks for new paths.
- **Something happens when you build:** the building comes up out of the ground (`Building.RiseUp`, the animation `Build`) in a cloud of dust. `City.Built` says where, for everything that the player builds, upgrades or repairs, and `EffectsManager.HandleBuilt` takes a `BuildDust` from its pool for what is on the screen. Nothing of this happens while a game loads.
- **The highest level of a building has something special:** lit windows, golden weather vanes, a crystal with sparks, embers, green steam or a fire on the watchtower. The scripts below put it there: `shine()` in `building_kit.py` marks a place, for light (`Glow.tscn`), gold that glints (`Glint.tscn`) or any other scene in `Scenes/World/Decorations`. All of it is drawn by shaders, so it costs no code per frame. A `Glow` shines most at night, because it reads `daylight`, which `DayNightCycle` sets.
- **Walls:** the children of `Walls` are the places for the pieces, corners and gates (`WallSite`). While there are none, pegs show where the gates come, and the player can build the walls there. They are built and upgraded together, but every piece has its own health. Damage stays until the walls are repaired or upgraded. Repairing costs half the price of the level when everything is broken, and less when less is. After that, new paths are made, like after building.
- **Gates:** they are open in peace. During a wave they open for the people of the city while no enemy is near, and even a closed one doesn't stop the player or the troops. Enemies have to break the door. Every gate has a `NavigationLink2D` that leads through it, and so has every piece of wall once it is broken, so enemies always have a way in.
- **Watchtowers** stand in the wall, next to the gates. Walking into the door brings the player on top, and staying on the hatch for a moment brings them back down. Every level adds an archer. Where those stand is set in the scene (`posts`).
- **Growing:** what is under `Camp` in the map is only there in a camp, and what is under `Village` until it is a town. The roads inside the walls get better tiles (`City.PaveRoads`).

**Adding or changing a building:** model it in `ArtSource/build_buildings.py`, with the parts in `building_kit.py`. Run that in Blender with the name of the building, and then `python ArtSource/write_building_scenes.py`. With `--blend` the first script only saves the model, to open it in Blender. The second script writes the scenes in `Scenes/World/Buildings/City`, so don't change those by hand; change what they inherit from: `CityBuilding.tscn`, `CityRoom.tscn`, `Watchtower.tscn`, `WallPiece.tscn` or `Gate.tscn`. A new building also needs a resource in `Data/Buildings` and a plot in the map, and somebody who sells things there needs a shop and a trader.

## Speed

- **The first time is slow.** C# is only translated to machine code when it is needed, and a screen or picture is only prepared when it is first drawn. On a phone, either can take more than 0.1 seconds. `CodePreparer` translates all code in the background from the moment the app starts. Other slow first times belong behind the loading screen: `World` draws the death screen there once, for example.
- **Make things before they are needed, a little per frame.** `World.PrepareNext` makes one troop, figure or outfit at a time. It works behind the loading screen until nothing is left, and in every frame of the game after that. Something new that is slow to make belongs there too.
- **C# cleans up its memory** now and then, which holds up the game for 20 to 40 ms on a phone. `SceneChanger` has that done behind the loading screen. The less a script throws away, the later it happens again.
- **Lights:** Godot copies the pictures of all lights into one texture, and makes all of that again when a light gets a picture that isn't in it yet. A light that changes its picture must be a `FlickeringLight`, which keeps all of its pictures in there. Pictures of lights are imported at 160 pixels at most (`Size Limit`), which is plenty for something so soft. `Texture Scale` makes them as large as they should be.
- **Graphics memory** is taken in blocks: 32, 64 and 128 MB, and then 256 MB each. So one picture too many, above 224 MB, costs 256 MB. A full city with a wave uses about 208 MB. The whole game then needs about 870 MB on the phone, and with another block about 1130 MB. These keep it below:
  - `staging_buffer/max_size_mb` in the project settings: what Godot keeps for sending pictures to the graphics card.
  - `directional_shadow/size`: Godot always makes this picture for the shadows of 3D lights. Ours have no shadows, so it is small. Make it larger again if they get some.
  - The picture of all characters has its full size from the start, and the previous map is gone before the next one starts. Otherwise the old and the new one are in memory together for a moment.
  - To measure: `RenderingServer.GetRenderingInfo` with `VideoMemUsed` for what is in use, and `GL mtrack` in `adb shell dumpsys meminfo <app>` for what is taken.
- `enable_frame_pacing` is off in the project settings. When on, Android halves the frame rate as soon as a few frames are slow, and is slow to go back.
- Every atlas in a `TileSet` is loaded, even when no tile uses it, so only add the ones a map needs. Keep `use_texture_padding` off: it makes an extra, uncompressed copy of the atlas.
- Debug builds can have a **Debug** button in the game. It is off now; tick `Debug Menu` in the inspector of the root of `World.tscn` to get it back. It has FPS, waves, gold, XP, and a battle of 30 troops to measure with. Measure speed in a release build.

## 3D characters

Every person in the game is a live 3D model shown as a 2D sprite. The code is in `Scenes/Actors/Models`:

- `CharacterLook` says what somebody looks like: body, colours, armour parts and what is in each hand. Set `CharacterSprite.Look` and the change shows at the next draw.
- `CharacterMeshes` joins those parts into one mesh, so a character is one draw call. Equal looks share a mesh. `CharacterSprite.ChangeInto` throws the old mesh away, for who changes clothes for good.
- `CharacterRenderer` is a node in `World.tscn`. It draws everybody on the screen into one texture, 30 times per second, each in its own cell. Figures and outfits are made ahead of time, and otherwise at most one per draw, so arriving troops don't cause a stutter. The texture has room for 80 characters. It grows when more are on the screen, but that costs time and memory: raise `Starting Rows` when that becomes normal. Physics interpolation is off for its viewport and camera, or everybody is drawn in the wrong place when the texture grows. A viewport doesn't take that setting over from its parent.
- `CharacterSprite` shows one cell and plays the animations. Its origin is at the feet.
- `CharacterChoices` lists the hair, beards, bodies and colours. Saves keep the chosen names in `PlayerProgress.Appearance`, so renaming one needs a save upgrade step.

An actor never rotates. `Facing` turns the picture and the weapon's hit area. Projectiles are drawn at chest height. Trees and walls stop them at ground level, but characters are hit where the shot is seen to go through them (`Battlefield.FindHit`). An arrow catches fire the same way (`Fireplace.FindFire`).

**Attacking on the move:** the player slows down (`AttackingSpeed`), and `CharacterModel.PoseWalking` joins two clips: the legs of `Step`, turned to where somebody walks, and everything above the hips from the attack. The legs step backwards when that is behind them. The upper body never follows the hips, so a drawn bow stays on the line of the aim. `BOW_AIM` in the Blender script and `CharacterSprite.ChestHeight` must describe the same height.

**Adding armour or a weapon:** model it in `ArtSource/build_characters.py`, then use its name as `Model` in the item, or in the scene of a weapon for troops. Another quality of the same piece only needs other colours: add it to `SETS` in that script. Run the script with `blender --background --factory-startup --python ArtSource/build_characters.py`; it writes `Skeleton.glb`, `Parts.glb` and `Weapons.glb` in `Models`. Colours are vertex colours, and their alpha says what the game may recolour: 0 team cloth, 0.25 skin, 0.5 hair, 0.75 moves with the bow string, 0.9 metal that shines, 1 fixed. Shining metal shows the sky, flashes in the sun and gleams now and then (`Toon.gdshader`). `DayNightCycle` sets the shader global `daylight`, so it is dull at night. Keep `Remove Immutable Tracks` off in the import settings, or a pose from one animation leaks into the next.

**Walking:** the steps are made from the path of the feet (`Gait` in the same script), and the legs follow. On the ground a foot goes straight back at one speed, so it doesn't slide when the character moves as fast as the clip was made for. `CharacterSprite` has the same speeds and seconds, and plays a clip faster or slower to fit: walking below 92 pixels per second, jogging from there, running from 125, and `Step` while attacking. Change a number in both places. Up and down the screen the same speed is further on the ground; there the steps are only a part of that faster, or the legs would look too busy.

What hangs from the belt uses the `skirt` weights of that script, so it goes with the leg under it, and what lies over the shoulders uses `mantle`. Leave at least 6 mm between layers, or the lower one shows through.

The debug menu has buttons for the next armour, weapon and shield, and a random look.

When you add nodes inside an instanced scene, turn on Editable Children for it. Without that they work in the editor but are missing from exported builds.

## Actors


```mermaid
classDiagram
    Actor <|-- Player
    Actor <|-- Troop
    Actor <|-- Villager
    Actor <|-- Trader
    Troop <|-- Ranged
    Troop <|-- Cavalry
    IPoolable <|.. Troop

    class Actor {
        + Team
        + BaseStats
        + CharacterStats Stats
        + bool InBattle
        + Direction
        + Facing
        # CharacterSprite character
        # knockback
        + HandleHit(Hit hit, Vector2 impactPosition) Must be overridden
        + Heal(float amount)
        + Mend(float amount) float
        # Stun(float seconds)
        + bool IsStunned
        + bool IsHighUp
        + ClimbOn(Watchtower tower, Vector2 position)
        + ClimbOff()
        + Die() Must be overridden
        + HandleKnockback()
        + GetTeam() Team
        + HasReachedPosition() bool
        + VelocityToward(Vector2) Vector2
        # TurnToward(Vector2)
    }

    class Troop {
        + event RemovedFromSceneEventHandler
        + event LeftBattle
        - float detectionRange
        - float attackRange
        # Weapon weapon
        + Dress(TroopInfo kind, TroopGear? gear)
        + Spawn(Vector2 position, Vector2 origin)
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
        + AudioStreamPlayer coinsSound
        + Vector2 attackDirection
        + PackedScene damagePopup
        + GUI gui
        + Globals globals
        + HandleHit(Hit hit, Vector2 impactPosition)
        + PlayerSkills Skills
        + ClassInfo ActiveClass
        + SelectSkill(int slot)
        + Block(bool held)
        + GainExperience(DamageType type, float amount)
        + Die()
        + GetGold(int gold)
        + SetGold(int gold)
        + Heal(float hp)
        + StartAttack()
        + ReleaseAttack()
        + CancelAttack()
        + ChangeWeapon(int step)
        + SetCameraTransform()
        + int Gold
        + PlayerProgress Progress
        + Inventory Inventory
        + Quiver Quiver
        + Equip(ItemInfo item, ItemSlot? chosen)
        + Unequip(ItemSlot slot)
        + SetAppearance(string key, string choice)
        + PlayerSave Save()
        + Load(PlayerSave data)
    }

    class Trader {
        + ShopInfo Shop
        + SetPresent(bool present)
    }

    class Villager {
        + Settle(VillagersManager home, Marker2D firstSpot)
        + HideAtHome()
        + ComeOut()
    }

    class TroopsManager {
        - int startingCount
        + TroopInfo[] Troops
        - Dictionary<TroopInfo, ObjectPool<Troop>> pools
        + Troop HandleTroopSpawned(TroopInfo info, Vector2 spawnPosition, origin)
        + Equip(TroopInfo troop, TroopGear? gear)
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

    class EffectsManager {
        - int mostStuckArrows
        + HandleArrowStopped(ProjectileType type, Vector2 position, float rotation, Node body)
        + HandleBuilt(Rect2 ground)
        - DropLooseArrows()
    }
    EffectsManager o-- StuckArrow
    EffectsManager o-- BrokenArrow
    EffectsManager o-- BuildDust
    IPoolable <|.. BuildDust
    IPoolable <|.. StuckArrow
    IPoolable <|.. BrokenArrow

    class ProjectileManager {
        - int startingCount
        - Dictionary<ProjectileType, ObjectPool<Projectile>> projectilePool
        + HandleProjectileFired(Shot shot)
    }
```

An arrow that hits a tree, a wall or a building sticks in it for 30 seconds (`StuckArrow`), or breaks when that is of stone (`BrokenArrow`). Stone is every body in the group `Stone`; the scripts that write the scenes put them in it (`STONE` in `write_building_scenes.py` and `build_scenery.gd`). An arrow that flies down the screen only disappears, because it hits a side that nobody sees. `EffectsManager` looks twice a second whether what an arrow sticks in is still there. The pictures come from `ArtSource/build_arrows.py`; what an arrow hits is smaller than its picture.


## Loot

```mermaid
classDiagram
    IPoolable <|.. Coin
    IPoolable <|.. ItemDrop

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

    class ItemDrop {
        + Place(ItemInfo dropped, Vector2 position)
        + GiveTo(Player player)
    }

    class LootManager {
        - int CoinsCount
        - Dictionary<LootType, ObjectPool<Coin>> lootPool
        + HandleCoinsSpawned(int coins, Vector2 position, bool explosive)
        + HandleItemDropped(ItemInfo item, Vector2 position)
        + CollectItems(Player player)
    }
```
## Weapons


```mermaid
classDiagram
    Weapon <|-- Melee
    Weapon <|-- Projective

    class Weapon {
        + string Model
        + WeaponStyle Style
        + float AttackDuration
        + float Damage
        + bool IsAttacking
        + DamageType DamageType
        + float AttackDamage
        # Team team
        + Initialize(Actor wielder)
        + CanAttack() bool
        + Attack()
        + Cancel()
        + StartCooldown()
    }

    class Melee {
        - CollisionShape2D collisionShape
        - float hitStart
        - float hitEnd
        - float knockBack
        - HitReached()
    }

    class Projective {
        + Quiver? Quiver
        + bool IsReady
        # ProjectileType projectileType
        + Shoot(float deviation, SpecialShot? special)
    }
```

A new weapon is a scene that inherits `Melee.tscn` or `Projective.tscn`; it needs no script. `Style` chooses its animations. A melee attack always finishes once started, and hits between `hitStart` and `hitEnd`, given as parts of `AttackDuration`. It hits the nearest enemy that its area reaches, or as many as `StatType.MELEE_TARGETS` says, and a wall only when it reaches nobody else. Skills such as Shield bash hit everybody. Bows and staffs shoot on release. The player's bows take arrows from the `Quiver`, and staffs take `ManaCost`; the weapons of troops have neither, so they never run out.

# UI
______________________

Everything is in `Scenes/UI`, with its textures in `Sprites/UI`. Menus inherit `Components/ModalScreen.tscn`, which also has their click sound and, in its `Corner`, a button to go back that a scene can switch on. Other windows use `Components/BackButton.tscn`; there is no button with the word "Close". On a touch screen it is drawn larger around its middle (`BackButtonTouch` in the theme), so no window moves. The buttons of the title screen are `Components/SheathButton.tscn`, with a sword that comes out; connect what they do to `Drawn` instead of `pressed`, or the next screen covers it. Only the title screen has its own structure. Round touch buttons inherit `HUD/HudButton.tscn`.

1. **Looks live in the theme.** Colours, fonts and styles go in `Theme/MainTheme.tres`, the project theme. Scenes choose a theme type variation (such as `HeadingLabel`) instead of overriding styles. Spacing overrides on containers are fine.
2. **Layout uses anchors and containers**, never fixed screen coordinates.
3. **Animations are `AnimationPlayer` nodes.** Tweens are only for values known at runtime, such as counting up gold.
4. **Signals are connected in the editor**, straight to built-in methods (`show`, `hide`, `play`) when no logic is needed.
5. **C# only supplies data or calls game systems.** It never sets colours, sizes or positions. The exceptions follow something that moves: `AttackArrow` the camera, `InfoPopup` what it explains, and `SkillTree` and `SkillLink` the map of skills.
6. **Shared structure is an inherited scene**, not a copy.
7. **Anything with an icon to choose, buy or upgrade is explained by `Components/InfoPopup.tscn`.** Put one in the screen and call `Attach` with a function that returns an `InfoContent`. It opens by hovering, or by holding for 0.4 seconds, which never presses the button. To show the same in a question before buying, use `Components/InfoView.tscn`.

UI textures are SVGs drawn at their size on a 1280 x 720 screen, and imported as `DPITexture` (Import dock > Import As). Godot redraws those at the real screen resolution, so they stay sharp on every display. The project's default filter is Nearest, for the pixel art in the world, so the root of a UI scene sets its texture filter to Linear.

### Making icons and frames

Both are modelled and rendered in Blender by scripts, which need a few seconds for each. The SVG files have the picture inside, so they work like drawn ones. Their first lines say how to make one again.

- **Roses:** the petals of every red rose come from `ArtSource/rose.py`: in the icons and frames (`rose` in `build_icons.py`), on weapons and on the banners of the loading screen. The roses pressed into leather and printed on paper are flat and have a shape of their own.
- `ArtSource/build_icons.py` makes `Sprites/UI/Icons`. An icon is a function that puts props together, such as `sword`, `flame` or `shield`. The items in `Icons/Items` are pictures of their real models, from `build_characters.py`, and are named after their file in `Data/Items`. So after changing a model, make its icon again.
- The icons of the buildings are their pictures made smaller: `ArtSource/build_buildings.py -- Icons`. Those of the troops are pictures of their model in the game. Both are ordinary PNG files.
- `ArtSource/build_book.py` makes `Sprites/UI/Book`: the old book, its bookmarks and the drawings on its pages. `BOOK_TARGET` makes it write somewhere else, to try something. The large pictures are compressed for the graphics card (see their `.import`), because the book stays in memory.
- `ArtSource/build_interface.py` makes the buttons, panels, bars, joysticks and the frames of the skills: leather with embossed roses and vines, dark red enamel with gold engraving, and squares in brown ink for the empty slots of the inventory. The frames of the skills stay night blue, like the sky behind them. The borders that the theme doesn't stretch are set in `MainTheme.tres`; keep decoration inside them.
- `ScrollText`, `NodeRing`, `NodeGlow` and the shades are drawn by hand.

A new SVG is first imported as an ordinary texture: change it to `DPITexture`, or it gets blurry.

Controls used during play are `TouchScreenButton` or `VirtualJoystick` nodes: a normal `Button` only reacts to the first finger.

## Loading screen

- `SceneChanger.ChangeScene` always shows `Transitions/LoadingScreen.tscn`. It goes away when everything behind it is ready, in this order. Input does nothing until then.
  1. The next scene loads in the background.
  2. When the screen is covered, the previous scene is removed. A phone has too little memory for both.
  3. The next scene starts, paused. A map makes everybody in it and the enemies of the next wave, for 8 ms per frame, so the loading screen keeps moving (`World.PrepareNext`).
  4. The camera goes to its place and everybody is drawn (`World.PrepareFirstPicture`).
  5. A few frames are drawn, because the first ones are slow.
- What was loaded is then complete and sharp, and the loading screen fades away in a quarter of a second. `Transitions/PixelationTransition.tscn` isn't used now: it lets a game appear in large pixels that get sharp.
- Each painting is a scene in `Transitions/Paintings`, inherited from `Painting.tscn`, with its own effects: stars, drifting mist, mist at the sides of the screen, a flickering light, a part that turns, and particles. They are settings of its material (`Material/Shaders/Loading/Painting.gdshader`), of `Sparks` and of `Motes`. The depth picture next to each painting keeps stars in the sky and mist between things.
- `RandomPainting.tscn` picks one. The title screen uses it too.
- Each painting also has the colours and the emblem of the loading bar (`Transitions/LoadingBar.tscn`): see `Loading bar` in the inspector of its root. The emblems are in `Sprites/UI/Loading/Emblems` and `Sprites/UI/Icons`.
- The particles are `CPUParticles2D`: the shader of GPU particles takes seconds to compile the first time, which froze the screen.
- The paintings are from before the two sides changed colours: in them the Duchy is blue, and the fallen kingdom red.

### Making paintings

`ArtSource/build_loading_art.py` makes them in Blender, with the characters of the game. Its first lines say how to make one again, a small preview, or only its `.blend`. The scenes are also saved in `ArtSource/LoadingScenes`, to open and look around in; the script is the source, and running it with `--blend` replaces them.

For a new painting, add a function to `SCENES`, inherit a scene from `Painting.tscn` and add it to `RandomPainting.tscn`. Godot can't read a JPEG with a colour profile, so the script removes it.

# Material
______________________
## Sprites

## Animations

## Shaders
