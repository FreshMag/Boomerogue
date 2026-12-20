A cooperative roguelike mode for 1 to 4 players. Mold has taken over the kitchen: fight through room after room of monsters, pick where to go next and spend your coins at the Merchant. Each room is one of the game's maps, each run is different, and it keeps getting harder.

![Boomerogue](preview.png)

## How to play

Choose **Boomerogue** in the main menu, pick one of the 3 saves, join with every player and start. You can play alone, and bots stay out of it. The mode is also under *Mod modes* on the game mode screen, where it goes on with the last save you used.

1. **Get ready in the Hub.** There are no monsters here. Spend your tokens, then stand together at the gate to start the run.
2. **Clear the room.** Throw, slash and dash as usual, and cast spells. You can't hurt your friends here.
3. **Pick an exit.** Each one shows what's behind it. Stand together in its circle to go that way.
4. **Visit the Merchant** every 4 rooms. Stand in a circle to buy what's in it.

Everyone starts with **100 health**. Monsters, fire, falls and traps take some of it away. At zero you're out, until a friend pays the Merchant to bring you back with half your health. When nobody is left the run is over, and you're back in the Hub.

A **shield**, if you have one, takes the blows first and fills up again in every room.

## Saves and characters

Each save keeps its own record and the progress of every character. Progress belongs to the character, not to the player: to go on with your watermelon, choose the watermelon again. The accessories don't matter. A dot marks the characters that aren't starting from zero.

## The Hub

![The Hub](screenshots/1-hub.png)

Go up to somebody and slash to talk to them.

- **Elder Candy** sells upgrades that last forever, 10 levels each: max health, resistance, shield, boomerang damage and coins.
- **The Three Mad Dice** sell the same things, much stronger, but only for the next run. They can also give you a power-up to start with.
- **The spell cookbook** is where you choose which spell is the primary one.

They all want **tokens**. Monsters drop one now and then, the Mold King drops 3, treasure rooms hide one, and the Merchant trades them for coins. Every token found goes to everyone in the run, and it's saved at once.

## Spells

Everyone carries two. The secondary spell takes half as long again to recharge.

- **Light beam**: a strong ray in a straight line, up to the first wall. Recharges in 20 seconds, or 30 as the secondary spell.
- **Slow time**: slows down everything but you for 3 seconds. Recharges in 30 seconds, or 45 as the secondary spell.

The keys:

- **Primary spell**: U for the first player on the keyboard, F for the second, RB on a gamepad.
- **Secondary spell**: I for the first player on the keyboard, G for the second, LB on a gamepad.

You can change the keys in the settings of the mod. While Boomerogue is on, RB and LB cast spells instead of dashing.

![Choosing an exit](screenshots/3-exits.png)

## Rooms

- **Monsters**: defeat them all.
- **Danger**: more monsters, double coins.
- **Treasure**: fewer monsters, a lot of things to break and a token.
- **Merchant**: no monsters, take your time.
- **Mold King**: waits before every second Merchant, the first time in room 7.

## Monsters

- **Moldling**: hops straight at you.
- **Fruit fly**: circles over walls and holes, stops for a moment, then dives.
- **Spitter**: stays put and spits spores. You can hit the spores.
- **Beetle**: boomerangs bounce off its front. Go around it, or let it charge into a wall.
- **Mold King**: jumps where the red circle is, shoots spores all around and calls for help.

![The Mold King](screenshots/5-mold-king.png)

## Coins and the Merchant

Monsters drop coins. So do crates, pots and jars, and some coins are just lying around. The team shares them all.

- **One of three power-ups** that you can see before buying. They last for the whole run.
- **Mystery gift**: a random power-up, for less.
- **40 health** back, up to your maximum.
- **A token for everyone**. Each one you buy in a run costs more than the last.
- **Bring a friend back**, only when someone is out.

Prices go up slowly as you get further.

![The Merchant](screenshots/4-merchant.png)

## Settings

In the game, from *Mods*, *Boomerogue*, *Settings and order*:

- **Difficulty**: Easy, Normal or Hard. Changes how many monsters there are, their speed and their health.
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

The models are made by Blender scripts. To change them, edit the ones in `art` and run:

```powershell
blender --background --factory-startup --python art\build.py
```

## License

[Apache 2.0](LICENSE). Boomerang Fu belongs to Cranky Watermelon: this is an unofficial mod, and no files of the game are included.
