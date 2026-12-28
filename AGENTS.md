# Agents start here

This is a Unity 6 third-person roguelite dungeon crawler. The product name in project settings is **Untitled Roguelite**. The menu title is **Untitled Undead Roguelite**. The theme is low-poly undead heroes clearing randomly generated rooms.

The design is based on the Roblox game **Randomly Generated Droids (RGD)**:

- Game: https://www.roblox.com/games/5561268850/Randomly-Generated-Droids
- Wiki: https://unofficialrgd.miraheze.org/wiki/(Unofficial)_Randomly_Generated_Droids_Wiki

Use RGD as the reference for run structure, shops, items, friendlies, and long-term progression. Translate droids into undead, Circuits into Souls, and classes into the current fighter roster. Keep the undead / graveyard / crypt / castle / desert theme.

Read this file before changing gameplay, data, rooms, shops, inventory, or progression.

## Project facts

| Item | Value |
| --- | --- |
| Engine | Unity `6000.6.0f1` |
| Render pipeline | URP (`Assets/Settings/`) |
| Input | Unity Input System (`Assets/InputSystem_Actions.inputactions`) plus direct keyboard/mouse reads in gameplay scripts |
| Navigation | `com.unity.ai.navigation` NavMesh, rebuilt at runtime |
| Tests | Unity Test Framework, PlayMode only |
| Scenes | `Assets/Scenes/MainMenu.unity`, `Assets/Scenes/Run.unity` |
| Save file | `undead_roguelite_save.json` in `Application.persistentDataPath` |
| Runtime database | `Assets/Resources/GameDatabase.asset` |

Most of the game is built in code. Scenes are thin bootstraps. Rooms, the player, enemies, HUD, shops, and pickups are spawned at runtime.

## How a run works today

1. `GameSession` loads the database and save, then `MainMenuController` builds the menu in code.
2. Single Player starts `Run`. Multi Player exists as a stub: Host and Join are disabled.
3. `RunDirector` spawns the player, generates rooms in a line along +Z, and bakes a NavMesh.
4. A run currently looks like this:
   - Room 0: start room in world 1. This room is not a shop.
   - World 1: challenge rooms 1–9, then shop room 10
   - World 2: challenge rooms 11–19, then shop room 20
   - World 3: challenge rooms 21–29, then shop room 30
   - World 4: challenge rooms 31–39, then shop room 40
   - Entering a shop heals 50 HP, up to max. Later ascensions will restore less, matching RGD
   - Challenge rooms are combat 72%, puzzle 23%, empty 2.5%, treasure 2.5%
   - Puzzle rooms are hidden seals, a jump course, a seal sequence, or a crate push
   - Forgotten Graveyard and Haunted Crypt have water. Vampire Castle has lava. Buried Sands stays dry
   - Optional vault after the last challenge room of a world if that world was cleared in 120 seconds or with no damage
   - After the world 4 shop: hidden final boss in a shared boss arena
   - Bosses have raised HP, three phases at 66% and 33%, and a short phase shield. Unique kits and rooms are being added one boss at a time
5. There are 4 worlds: Forgotten Graveyard, Haunted Crypt, Vampire Castle, Buried Sands.
6. Clearing a room drops the north wall. Previous worlds are destroyed when the player enters a new world.
7. Victory banks run points (10 per scored room, doubled on win). A full clear scores 36 challenge rooms, 4 shops, and the boss. Points unlock Guardian (150) and Duelist (250). Wanderer is free.

Controls:

- WASD move, Space jump
- LMB attack, RMB block / parry (melee only)
- Q / E class abilities
- 1–8 hotbar, arrows cycle, Backspace drop
- B bag, Esc run menu
- E leaves shop / vault

## Code map

Gameplay scripts live under `Assets/Scripts/` in the `Roguelite` assembly.

| Area | Files | Role |
| --- | --- | --- |
| Core | `GameSession`, `SaveSystem`, `GameSettings`, `RunBootstrap`, `MainMenuBootstrap`, `PlayFromAnyScene`, `WatchRunBot` | Session, save, scene boot, automated watch-run |
| Data | `GameDatabase`, `*Definition`, `GameEnums` | ScriptableObject catalog |
| Rooms | `RunDirector`, `RoomFactory`, `RoomController`, `StartGate`, `PuzzleController` | Generation, occupancy, clear, puzzles |
| Player | `PlayerController`, `PlayerCombat`, `PlayerAbilities`, `PlayerInventory`, `ThirdPersonCamera` | Movement, combat, abilities, bag |
| Combat | `Health`, `CombatQuery`, `PlayerProjectile` | HP, line of sight, ranged shots |
| Enemies | `EnemyBrain`, `BossController`, `EnemyHealthBar`, `Projectile` | AI, boss phases, telegraphs, enemy shots |
| Loot | `ShopController`, `VaultController`, `Pickup`, `LootSpawner` | Shop UI flow, vault, drops |
| UI | `GameHud`, `MainMenuController`, `UiFactory` | Runtime uGUI |
| Visual | `CharacterVisual`, `EnemyVisual`, animators, weapon pose helpers, `PlaceholderFactory` | Low-poly prefabs with cube fallbacks |

Editor tools live in `Assets/Editor/`:

- `Roguelite/Setup Project` rebuilds data assets and scenes
- `Roguelite/Bind Hero Visuals`, `Roguelite/Bind Enemy Visuals`, and `Roguelite/Bind Weapon Visuals` attach pack prefabs
- Hero animation setup and watch-run launcher

When adding or changing catalog data, update all three of these together:

1. The ScriptableObject assets under `Assets/Data/`
2. `Assets/Resources/GameDatabase.asset`
3. `GameDatabase.CreateRuntimeDefaults()` and `Assets/Data/item-catalog.json`

`ProjectSetup.Run()` deletes and recreates `Assets/Data`. Do not treat that menu as a safe incremental edit.

## Current content

Characters:

- Wanderer: balanced, Cleaving Arc / Second Wind, Brave Person prefab
- Guardian: tank, Shield Bash / Bulwark, knight prefab and shield
- Duelist: nimble, Lunge / Riposte, archer prefab

The modular human hero pack also has unused Assassin, Warlock, and base-body prefabs. Use those before inventing new hero meshes. The Assassin prefab is reserved for a later Ninja.

Enemies: Skeleton, Zombie, Ghost, Vampire, Mummy. Skeletons attack fast for 4 damage. Zombies wind up slowly and hit for 14. Mummies attack fast for 13. Vampires attack at a normal pace for 6 and heal the damage they land. Ghosts keep their ranged bolts. Melee enemies start a swing only once they are close enough to hit. The hidden final boss is one of The Bone King, Grave Titan, Wailing Matron, Crimson Count, or The Sand Pharaoh, built from those bodies. Boss HP is 480 / 620 / 420 / 520 / 700. Boss damage still uses the base enemy damage times 1.6. The undead pack still has unused prefabs such as skeleton archer/mage, werewolf, lich, demon, anubis, and others.

Weapons: 16 definitions, gated by world number. Every character starts with Rusty Sword (8 damage, speed 1). The starter is not buyable. Each world has a sword, a slower heavier club or mace, a faster lighter dagger, and a bow. World 1 treasure can drop the world 1 buyable weapons. A shop at the end of world N sells buyable weapons for world N+1. The world 4 shop sells world 4 weapons.

Items: 15 definitions.

- Consumables: Bandages (heal 20), Grave Heart (heal 35), Whetstone (+15% melee damage), Paintball Mask (+30% ranged damage), Coffee (+1.1 move speed), Heart Container (+25 max HP and heal 25), Ankh (survive a lethal hit at 1 HP with 5s protection), Chili Pepper (ignore lava until damaged), Sundae (ignore water until damaged), Throwing Knives (3 throws), Smoke Bomb (jam the current room for 8s), The Bomb (kill the current room after 3s)
- Utilities (stay in the bag): Grave Bell and Iron Charm once per room, Soul Lantern once per world

Whetstone, Paintball Mask, and Coffee apply a permanent run bonus. Berries, juices, and the full potion table wait for a later laboratory pass.

Modifiers: Improved, Speedy, Violent, Tanky. Chance is 5%.

Currency is Souls. Enemies drop souls only. Treasure rooms can drop a weapon or item.

Inventory: 16 bag slots, 8 hotbar slots. Any bag slot can hold a weapon or item. Bag and hotbar slots show pictures of the actual weapon and item models. Drawn icons in `Assets/Resources/ItemIcons/` remain as fallback. The bag panel uses the backpack image in `Assets/Resources/Ui/backpack.png`. With the bag open, items can be dragged between bag slots and hotbar slots. Click-to-select still works: click a bag slot, then click another slot to swap, or click a hotbar slot / press 1–8 to map.

Shop: the brown shop layout is used for the shop at the end of each world. Offers are melee weapon, weapon, consumable/utility, and refresh. Shops sell the next world's buyable weapons. Entering a shop heals 50 HP, up to max. There is no shopkeeper NPC.

Rooms are generated from colored cubes. Rooms are `32` wide and `36` long. Combat layouts are a few pillars, a center block, or an L wall.

## Art and assets

Keep new art low-poly and consistent with the packs already in the project.

Already added:

- `Assets/LowpolyPack_Modular Human Hero/` heroes and weapons
- `Assets/LowpolyPack_Undead/` undead, bosses, and weapons
- `Assets/Animations/` shared Humanoid clips (Quaternius and KayKit, CC0). Credits are in `Assets/Animations/CREDITS.txt`

Still needed:

- Low-poly environment assets that fit the undead theme: floors, walls, graves, crypt stone, castle masonry, desert ruins, shop props, doors, clutter

If a visual prefab is missing, the runtime falls back to `PlaceholderFactory` humanoids and colored cubes. Prefer binding real pack prefabs through the existing visual binders.

## RGD reference, mapped onto this game

RGD is a 1–4 player randomly generated sword-fighting dungeon crawler. The party pushes through worlds of rooms, buys items in special rooms, and tries to reach the final room.

Useful RGD facts for this project:

- Standard rooms are about 32.5 x 32.5 studs, with tall walls. Worlds change every 10 rooms. The last room of a world is a shop. Starter weapons are not sold; shops sell the next world's gear.
- Circuits are the shop currency. This game uses Souls.
- Classes have starting items, passives, and Q/E abilities. Most classes start with a basic sword plus a class item.
- Items include weapons, consumables, utilities, and later systems such as berries, potions, gemstones, and sins.
- Shops sell typed slots. A typical shop is melee, weapon, weapon, consumable/utility, consumable/utility, plus a recycling bin in later worlds. Bought items usually restock as another item of the same type.
- Special-room variants include Shop, Laboratory, Forge, and Library. This project currently has one copied shop.
- A Friendly shopkeeper stands in special rooms. Killing a friendly costs HP. Killing 3 shopkeepers sends the next world to The Darkness, RGD's hell analog.
- Vaults appear after a fast or no-hit world and offer one free item.
- Ascension unlocks after the first win. There are 15 stacking difficulty levels, chosen in the lobby.
- Badges / awards track wins, Ascension milestones, and class clears.
- Multiplayer uses a lobby, shared rooms, and a vote button to leave the shop.

When a design question is open, check the RGD wiki first, then adapt the idea to undead, souls, and the current Unity combat.

## Missing features

These are not in the game yet, or exist only as stubs.

- **Multiplayer / lobby.** The menu has a Multi Player screen, but Host and Join are disabled. There is no lobby, join flow, or networked run. RGD supports co-op; this game is single-player only.
- **Ascension.** No post-win difficulty ladder, lobby picker, or stacked modifiers.
- **Trophies / achievements.** Save data tracks points and unlocked characters only.
- **More characters.** Three fighters exist. RGD's roster is class-based, with starting items and distinct kits.
- **More levels.** Four short worlds and one hidden boss. RGD has a long world list, alternate worlds, and secret worlds.
- **Environment art.** Rooms are colored primitives. Add low-poly environment assets that match the undead theme.

## Needs improving

- **Item definitions.** Items now carry kind, category, refresh, magnitude, shop cost, and uses. RGD items still have starting loadouts, passives, typed shop pools, world gating, and clearer tooltips. Expand definitions so starting items, passives, shop appearance, and world availability are data, not one-off code.
- **Shop room.** Every shop reuses the same counter, shelves, pillars, and rug. Add a shopkeeper. The intended RGD-like rule: the shopkeeper is a killable friendly. The player gets 3 friendly / shopkeeper kills. On the third kill, send the player to this game's Hell analog, the way RGD sends the next world to The Darkness.
- **Combat.** Hits, lock-on, block, parry, stamina, and enemy telegraphs exist, but the feel still needs work: readability, enemy variety, weapon identity, and room-to-room pressure.
- **Boss fights.** The shared layer is in: raised HP, phases, a phase shield, a boss health bar, and a generic arena. Unique kits and rooms still need to be added one boss at a time: Bone King, Grave Titan, Wailing Matron, Crimson Count, then Sand Pharaoh.
- **Level size.** Rooms are 32 wide and 36 long. Keep door flow and NavMesh generation working if the size changes again.

## Obvious bugs

Fix these when working in the related systems, and add coverage where the PlayMode test can reach them.

1. **Falling off the map is unhandled.** There is no kill-plane or recovery. If the player falls off, respawn them in the most recent room and remove a quarter of current health, with a minimum loss of 10 HP. Death still happens if that would drop HP to 0.

## Working rules

- Prefer data assets and the existing runtime factories over hand-placed scene objects.
- Keep single-player playable while multiplayer is unfinished.
- After room size, shop, inventory, combat, or aggro changes, update `Assets/Tests/PlayMode/FullRunSmokeTest.cs` if the smoke path or shop assertions change.
- `WatchRunBot` can autoplay a run when `Temp/watch-run.flag` exists. Keep bot hooks in player, combat, and inventory if you change those inputs.
- Do not commit `Library/`, `Temp/`, `Logs/`, or generated `.csproj` / `.sln` files.
- Match the current undead presentation. New heroes, enemies, shopkeepers, and Hell content should use the low-poly packs or new low-poly art in the same style.

## Suggested order for later work

1. Fix the remaining obvious bug: fall recovery.
2. Enlarge rooms, then restyle shops and add a killable shopkeeper plus the 3-kill Hell rule.
3. Expand item definitions, starting items, passives, and shop pools.
4. Improve combat feel and enemy behavior.
5. Add environment art, more characters, and more worlds.
6. Add Ascension, trophies, then multiplayer lobby and co-op.
