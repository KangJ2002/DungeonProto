# 3D Dungeon Escape!

A third-person, over-the-shoulder action game made in Unity for the Game Engine Basics final project.
A wizard fights through a winding cave, defeats the boss "Prison Guardian" and escapes.

- **Team:** Team 17 (solo project)
- **Developer:** 강준혁
- **Engine:** Unity 6000.6.0f1, URP
- **Languages in game:** Korean and English (switch in Settings)

## Play it

- **Windows build:** download the zip from the [Releases](https://github.com/KangJ2002/DungeonProto/releases) page, unzip it and run the .exe.
- **Playtime video:** [https://youtu.be/ZFNpC6cd2Gc]
- **From the source:** open the `DungeonEscape/DungeonEscape` folder in Unity 6000.6.0f1, open `Assets/Scenes/Dungeon.unity` and press Play.

## How to play

| Input | Action |
|---|---|
| WASD | Move |
| Space | Jump |
| Mouse | Look and aim |
| Left click | Fireball |
| Right click | Hold to aim, release for Area Blast |
| Left Shift | Teleport |
| ESC | Pause and Settings |

## How the game works

1. Pick a difficulty (Easy, Normal, Hard, Very Hard).
2. Cross three cave areas: the Cave Library, the Abandoned Storeroom and the Skeleton Armory.
3. Beat the boss in the round cave and run out through the exit tunnel.
4. The result screen shows your time, deaths and a grade (S, A, B or C).

- Each group of monsters drops a spellbook when cleared. Pick it up and choose 1 of 3 upgrade cards (10 upgrades, up to level 5 each).
- Clearing a whole area drops a potion (+40 HP).
- A checkpoint saves at each area. After death you restart that area with full HP and keep your upgrades.
- The boss has three attack patterns (fire zones, barrage, charge), summons monsters with a shield at 75% and 35% HP, and enters phase 2 at 50%. Its weak points take 3x damage while exposed.

## Game mechanics used

Projectiles, object pooling, NavMesh chase, state machine AI, Animator state machine, 2D Blend Tree, Animation Events, ragdolls, dynamic lighting and particles. The project report explains each one with the script and line that drives it.

## Project layout

- `DungeonEscape/DungeonEscape/Assets/Scripts/`: game code (84 scripts), grouped into Player, Combat, Enemies, Boss, Pool, World and UI
- `DungeonEscape/DungeonEscape/Assets/Editor/`: Editor tools (12 scripts), including the menu **Dungeon > Build Cave Dungeon**, which builds the level and bakes the NavMesh

## Future work

- Add a boss pattern that follows the charge.
- Replay the whole game and rebalance after the latest changes.

## Credits

All downloaded assets are CC0. Credit is not required, but here are the sources:

- **Kay Lousberg (KayKit):** Adventurers 2.0, Skeletons 1.1, Character Animations 1.1, Dungeon Pack 1.0, Forest Nature Pack
- **Kenney:** Modular Cave Kit, RPG Audio, Impact Sounds, Interface Sounds, Sci-Fi Sounds, Music Jingles
- **OpenGameArt:** 80 CC0 creature SFX (rubberduck), fire crackling, Dungeon Ambience (yd), Heavy Dungeon (MintoDog)
- Some 3D models (wisp, fireball, spellbook, crystal, mushroom and others) and the title logo were made with my own Python scripts.
