using System.Collections.Generic;
using System.Linq;
using Smile.API;
using UnityEngine;

namespace Boomerogue
{
    internal enum RoomKind { Hub, Normal, Danger, Loot, Treasure, Merchant, Boss }

    /// <summary>A game from the Hub to the game over: what the players carry from one room to the next.</summary>
    internal sealed class Run
    {
        private readonly BoomerogueMod mod = BoomerogueMod.Instance;
        private readonly SaveSlot save = BoomerogueMod.Instance.Saves.Current;
        private readonly Dictionary<int, Hero> heroes = new Dictionary<int, Hero>();
        private readonly List<LevelAsset> recentMaps = new List<LevelAsset>();
        /// <summary>How likely the next choice is to include a treasure room: it grows until one shows up.</summary>
        private float treasureChance = FirstTreasure;
        private const float FirstTreasure = 0.5f, MoreTreasure = 0.3f;

        /// <summary>0 for the Hub, 1 for the first room.</summary>
        public int RoomNumber { get; private set; }
        public RoomKind Kind { get; private set; } = RoomKind.Hub;
        public LevelAsset Map { get; private set; } = Maps.Hub;
        /// <summary>The side of the map the players come in from.</summary>
        public Vector2 EntrySide { get; private set; } = Vector2.down;
        public int Coins { get; private set; }
        public int CoinsFound { get; private set; }
        public int Kills { get; private set; }
        public Dictionary<int, int> KillsByPlayer { get; } = new Dictionary<int, int>();
        /// <summary>For each of the players.</summary>
        public int TokensFound { get; private set; }
        /// <summary>These get more expensive every time one is bought.</summary>
        public int GiftsBought, HeartsBought, TokensBought;

        public int BestRoom => save.BestRoom;
        public int PlayerCount => Mathf.Max(1, Game.Players.Count);

        /// <summary>How hard the monsters are: the room number, moved by the difficulty.</summary>
        public int Threat => mod.Difficulty.Value == Difficulty.Easy ? RoomNumber * 2 / 3 : mod.Difficulty.Value == Difficulty.Hard ? RoomNumber * 4 / 3 + 1 : RoomNumber;
        public float MonsterSpeed => Mathf.Min(1.6f, (mod.Difficulty.Value == Difficulty.Easy ? 0.85f : 1f) + Threat * 0.02f);

        /// <summary>How much a monster's blow hurts in this room.</summary>
        public int Pain(int damage) => Mathf.RoundToInt(damage * (0.9f + Threat * 0.03f));

        /// <summary>What the room with this number is, when it isn't up to the players: null = they choose.</summary>
        private RoomKind? Fixed(int room)
        {
            int every = mod.MerchantEvery;
            if (room % every == 0) return RoomKind.Merchant;
            return (room + 1) % (every * 2) == 0 ? RoomKind.Boss : (RoomKind?)null;
        }

        /// <summary>What's behind each of the exits of this room.</summary>
        public List<RoomKind> Choices(int count)
        {
            var next = Fixed(RoomNumber + 1);
            if (next != null) return Enumerable.Repeat(next.Value, count).ToList();
            // The first ones are always there, even when there are few exits.
            var kinds = new List<RoomKind>();
            if (Random.value < treasureChance) { kinds.Add(RoomKind.Treasure); treasureChance = 0f; }
            else treasureChance += MoreTreasure;
            kinds.Add(RoomKind.Normal);
            var others = new List<RoomKind> { RoomNumber > 1 ? RoomKind.Danger : RoomKind.Normal, RoomNumber > 1 && Random.value < 0.45f ? RoomKind.Loot : RoomKind.Normal };
            kinds.AddRange(others.OrderBy(_ => Random.value));
            while (kinds.Count < count) kinds.Add(RoomKind.Normal);
            return kinds.Take(count).OrderBy(_ => Random.value).ToList();
        }

        public void Advance(RoomKind kind, Vector2 direction)
        {
            if (Kind == RoomKind.Hub) Begin();
            RoomNumber++;
            Kind = kind;
            EntrySide = -direction;
            Map = Maps.Pick(kind, recentMaps);
            if (RoomNumber <= save.BestRoom) return;
            save.BestRoom = RoomNumber;
            mod.Saves.Save();
        }

        /// <summary>Everyone leaves the Hub.</summary>
        private void Begin()
        {
            foreach (var player in Game.Players) HeroOf(player).Begin();
            save.Runs++;
            mod.Saves.Save();
        }

        public Hero HeroOf(Player player)
        {
            if (!heroes.TryGetValue(player.playerID, out var hero)) heroes[player.playerID] = hero = new Hero(this, player);
            return hero;
        }

        public bool IsOut(Player player) => HeroOf(player).IsOut;

        // Coins, tokens and score

        /// <summary>Tokens aren't shared like coins: each one found is for everybody, so that nobody has to race for them.</summary>
        public void EarnToken()
        {
            TokensFound++;
            foreach (var player in Game.Players) HeroOf(player).Save.Tokens++;
            mod.Saves.Save();
        }

        public void Earn(int coins) { Coins += coins; CoinsFound += coins; }

        public bool Spend(int coins)
        {
            if (Coins < coins) return false;
            Coins -= coins;
            return true;
        }

        public void CountKill(Player by)
        {
            Kills++;
            if (by == null) return;
            KillsByPlayer.TryGetValue(by.playerID, out int count);
            KillsByPlayer[by.playerID] = count + 1;
        }
    }

    /// <summary>The game's maps that work for this mode.</summary>
    internal static class Maps
    {
        // No moving or falling floors, where monsters couldn't find their way.
        private static readonly string[] fights =
        {
            "LevelEnclosed", "LevelMiniIsland", "LevelIsland", "LevelMaze", "LevelMoving", "LevelPlants", "LevelSquare", "LevelRooms",
            "LevelTeleportals", "LevelSlideTraps", "LevelPools", "LevelMarketplace", "LevelTemple", "LevelTempleGarden",
            "LevelToaster", "LevelForest", "LevelPier", "LevelOnsen", "LevelCloudSweep", "LevelWhisk", "LevelBambooGrove", "LevelBridges",
            "LevelHenge", "LevelMist", "LevelRing", "LevelPinball",
        };
        private static readonly string[] calm = { "LevelEnclosed", "LevelTemple", "LevelMarketplace", "LevelBambooGrove", "LevelForest" };
        private static readonly string[] arenas = { "LevelEnclosed", "LevelPlants", "LevelRooms", "LevelForest", "LevelTemple", "LevelBambooGrove", "LevelHenge", "LevelWhisk" };

        /// <summary>The one the Hub is built in.</summary>
        public static LevelAsset Hub => Game.Levels.levelAssets.First(l => l != null && l.name == HubMap.Base);

        /// <summary>A random map, different from the latest ones.</summary>
        public static LevelAsset Pick(RoomKind kind, List<LevelAsset> recent)
        {
            var names = kind == RoomKind.Merchant || kind == RoomKind.Treasure ? calm : kind == RoomKind.Boss ? arenas : fights;
            var all = Game.Levels.levelAssets.Where(l => l != null && l.complexity != LevelAsset.Complexity.Tutorial && Game.Manager.IsDLCUnlocked(l.requiredDLC)).ToList();
            var good = all.Where(l => names.Contains(l.name)).ToList();
            if (good.Count == 0) good = all.Where(l => !l.isTrickyToNavigate).ToList();
            var fresh = good.Where(l => !recent.Contains(l)).ToList();
            if (fresh.Count == 0) fresh = good;
            var map = fresh[Random.Range(0, fresh.Count)];
            recent.Add(map);
            if (recent.Count > 6) recent.RemoveAt(0);
            return map;
        }
    }
}
