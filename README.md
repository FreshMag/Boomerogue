A cooperative roguelike mode for 1 to 4 players. Mold has taken over the kitchen: fight through room after room of monsters, pick where to go next and spend your coins at the Merchant. Each room is one of the game's maps, each run is different, and it keeps getting harder.

![Boomerogue](preview.png)

## How to play

Choose **Boomerogue** in the main menu, join with every player and start. You can play alone, and bots stay out of it. The mode is also under *Mod modes* on the game mode screen.

1. **Clear the room.** Throw, slash and dash as usual. Boomerangs can't hurt your friends here.
2. **Pick an exit.** Each one shows what's behind it. Stand together in its circle to go that way.
3. **Visit the Merchant** every 4 rooms. Stand in a circle to buy what's in it.

Everyone has **3 hearts**. A hit costs one, and you come back a moment later. At zero you're out, until a friend pays the Merchant to bring you back. When nobody is left, the run is over.

![Choosing an exit](screenshots/2-exits.png)

## Rooms

- **Monsters**: defeat them all.
- **Danger**: more monsters, double coins.
- **Treasure**: fewer monsters and a lot of things to break.
- **Merchant**: no monsters, take your time.
- **Mold King**: waits before every second Merchant, the first time in room 7.

## Monsters

- **Moldling**: hops straight at you.
- **Fruit fly**: circles over walls and holes, stops for a moment, then dives.
- **Spitter**: stays put and spits spores. You can hit the spores.
- **Beetle**: boomerangs bounce off its front. Go around it, or let it charge into a wall.
- **Mold King**: jumps where the red circle is, shoots spores all around and calls for help.

![The Mold King](screenshots/4-mold-king.png)

## Coins and the Merchant

Monsters drop coins. So do crates, pots and jars, and some coins are just lying around. The team shares them all.

- **One of three power-ups** that you can see before buying. They last for the whole run.
- **Mystery gift**: a random power-up, for less.
- **One heart** back, up to your maximum.
- **Bring a friend back**, only when someone is out.

Prices go up slowly as you get further.

![The Merchant](screenshots/3-merchant.png)

## Settings

In the game, from *Mods*, *Boomerogue*, *Settings and order*:

- **Difficulty**: Easy, Normal or Hard. Changes how many monsters there are, their speed and their health.
- **Hearts**: from 2 to 5 for each player.
- **Merchant every**: from 3 to 8 rooms.

The mod is in English and Italian, and follows the game's language.

## Installation

You need Boomerang Fu 1.4.2 on Windows and [Smile](https://github.com/FreshMag/Smile) 1.3.0 or later. Drag the `.smile` file into SmileModManager and turn the mod on.

## Building it

You need the .NET SDK and the game with Smile installed. If the game isn't in Steam's default folder, see `Directory.Build.props`.

```powershell
dotnet build -p:Deploy=true    # builds and copies the mod into the game
.\tools\package.ps1            # creates dist\Boomerogue-<version>.smile
```

The models are made by a Blender script. To change them, edit `art\build.py` and run it:

```powershell
blender --background --factory-startup --python art\build.py
```

## License

[Apache 2.0](LICENSE). Boomerang Fu belongs to Cranky Watermelon: this is an unofficial mod, and no files of the game are included.
