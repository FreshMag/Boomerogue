using System.Collections.Generic;
using System.Linq;
using Smile.API;
using UnityEngine;

namespace Boomerogue
{
    internal enum RoomKind { Normal, Danger, Treasure, Merchant, Boss }

    /// <summary>A game from the first room to the game over: what the players carry from one room to the next.</summary>
    internal sealed class Run
    {
        private readonly BoomerogueMod mod = BoomerogueMod.Instance;
        private readonly Dictionary<int, int> hearts = new Dictionary<int, int>();
        private readonly List<LevelAsset> recentMaps = new List<LevelAsset>();

        /// <summary>1 for the first room.</summary>
        public int RoomNumber { get; private set; } = 1;
        public RoomKind Kind { get; private set; } = RoomKind.Normal;
        public LevelAsset Map { get; private set; }
        /// <summary>The side of the map the players come in from.</summary>
        public Vector2 EntrySide { get; private set; } = Vector2.down;
        public int Coins { get; private set; }
        public int CoinsFound { get; private set; }
        public int Kills { get; private set; }
        public Dictionary<int, int> KillsByPlayer { get; } = new Dictionary<int, int>();
        /// <summary>Gifts and hearts get more expensive every time one is bought.</summary>
        public int GiftsBought, HeartsBought;

        public int MaxHearts => mod.Hearts;
        public int PlayerCount => Mathf.Max(1, Game.Players.Count);

        public Run() => Map = Maps.Pick(Kind, recentMaps);

        /// <summary>How hard the monsters are: the room number, moved by the difficulty.</summary>
        public int Threat => mod.Difficulty.Value == Difficulty.Easy ? RoomNumber * 2 / 3 : mod.Difficulty.Value == Difficulty.Hard ? RoomNumber * 4 / 3 + 1 : RoomNumber;
        public float MonsterSpeed => Mathf.Min(1.6f, (mod.Difficulty.Value == Difficulty.Easy ? 0.85f : 1f) + Threat * 0.02f);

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
            var kinds = new List<RoomKind> { RoomKind.Normal };
            if (RoomNumber > 1) kinds.Add(RoomKind.Danger);
            kinds.Add(RoomNumber > 1 && Random.value < 0.45f ? RoomKind.Treasure : RoomKind.Normal);
            while (kinds.Count < count) kinds.Add(RoomKind.Normal);
            return kinds.OrderBy(_ => Random.value).Take(count).ToList();
        }

        public void Advance(RoomKind kind, Vector2 direction)
        {
            RoomNumber++;
            Kind = kind;
            EntrySide = -direction;
            Map = Maps.Pick(kind, recentMaps);
            if (RoomNumber > mod.BestRoom) mod.BestRoom.Value = RoomNumber;
        }

        // Hearts

        public int HeartsOf(Player player) => hearts.TryGetValue(player.playerID, out int count) ? count : MaxHearts;
        public void SetHearts(Player player, int count) => hearts[player.playerID] = Mathf.Clamp(count, 0, MaxHearts);
        public bool IsOut(Player player) => HeartsOf(player) <= 0;

        // Coins and score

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
        private static readonly string[] calm = { "LevelEnclosed", "LevelTemple", "LevelMarketplace", "LevelBambooGrove", "LevelHenge", "LevelForest" };
        private static readonly string[] arenas = { "LevelEnclosed", "LevelPlants", "LevelRooms", "LevelForest", "LevelTemple", "LevelBambooGrove", "LevelHenge", "LevelWhisk" };

        /// <summary>A random map, different from the latest ones.</summary>
        public static LevelAsset Pick(RoomKind kind, List<LevelAsset> recent)
        {
            var names = kind == RoomKind.Merchant ? calm : kind == RoomKind.Boss ? arenas : fights;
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
