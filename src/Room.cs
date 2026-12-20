using System.Collections.Generic;
using System.Linq;
using Smile.API;
using UnityEngine;

namespace Boomerogue
{
    /// <summary>What's going on in the current map: waves of monsters, things to break, coins, the Merchant and the exits.</summary>
    internal sealed class Room
    {
        private readonly Combat combat = new Combat();
        private readonly List<ITarget> targets = new List<ITarget>();
        private readonly List<Breakable> breakables = new List<Breakable>();
        private readonly List<Exit> exits = new List<Exit>();
        private readonly Queue<List<MonsterKind>> waves = new Queue<List<MonsterKind>>();
        private readonly Queue<MonsterKind> arriving = new Queue<MonsterKind>();
        private readonly List<Vector2> playerSpots = new List<Vector2>();
        private readonly Shop shop;
        private readonly Chest chest;
        private float spawnTimer = 0.4f, spreadTimer, clearTimer;

        public Run Run { get; }
        public RoomKind Kind => Run.Kind;
        /// <summary>Null in the other rooms.</summary>
        public Hub Hub { get; }
        public Grid Grid { get; }
        public Transform Holder { get; }
        public List<Monster> Monsters { get; } = new List<Monster>();
        public List<Spore> Spores { get; } = new List<Spore>();
        public bool IsClear { get; private set; }
        /// <summary>The exit the players took, once they have.</summary>
        public Exit Taken { get; private set; }
        public MoldKing Boss => Monsters.OfType<MoldKing>().FirstOrDefault();
        public int MonstersLeft => Monsters.Count + arriving.Count + waves.Sum(w => w.Count);

        public Room(Run run)
        {
            Run = run;
            Holder = new GameObject("Boomerogue Room").transform;
            Grid = new Grid(Game.CurrentLevel);
            PlacePlayers();
            if (Kind == RoomKind.Hub)
            {
                Hub = new Hub(this);
                exits.Add(new Exit(this, HubMap.Spot("exit"), Vector2.up, RoomKind.Normal, withSign: false));
                IsClear = true;
                return;
            }
            if (Kind == RoomKind.Merchant)
            {
                shop = new Shop(this);
                return;
            }
            if (Kind == RoomKind.Treasure)
            {
                chest = Chest.Place(this, Grid.Nearest(Grid.Center, 3));
                return;
            }
            PlanWaves();
            PlaceThings();
        }

        public void Destroy()
        {
            Hub?.Destroy();
            if (Holder != null) Object.Destroy(Holder.gameObject);
            BoomerogueMod.Instance.Mode.Hud.ClearTags();
        }

        /// <summary>The players come in together, from the side opposite the direction they took.</summary>
        private void PlacePlayers()
        {
            var door = Kind == RoomKind.Hub ? HubMap.Spot("start") : Edge(Run.EntrySide);
            for (int i = 0; i < Game.Players.Count; i++)
                playerSpots.Add(Grid.Nearest(door, 2, p => playerSpots.All(other => (other - p).magnitude > 2.8f)));
        }

        public Vector2 SpotFor(Player player)
        {
            int i = Game.Manager.players.IndexOf(player);
            return i >= 0 && i < playerSpots.Count ? playerSpots[i] : Grid.Nearest(Grid.Center);
        }

        /// <summary>The farthest place one can get to on a side, as close as possible to the middle of it.</summary>
        private Vector2 Edge(Vector2 side) => Grid.Best(p =>
        {
            var way = p - Grid.Center;
            return Vector2.Dot(way, side) - 0.6f * Mathf.Abs(Vector2.Dot(way, new Vector2(-side.y, side.x)));
        }, 2);

        // Monsters

        private void PlanWaves()
        {
            if (Kind == RoomKind.Boss)
            {
                waves.Enqueue(new List<MonsterKind> { MonsterKind.MoldKing });
                return;
            }
            int threat = Run.Threat;
            float budget = (3.5f + threat * 1.3f) * (1f + 0.45f * (Run.PlayerCount - 1));
            if (Kind == RoomKind.Danger) budget *= 1.5f;
            if (Kind == RoomKind.Loot) budget *= 0.6f;
            var kinds = new List<(MonsterKind Kind, float Cost, float Weight)> { (MonsterKind.Moldling, 1f, 5f) };
            if (threat >= 2) kinds.Add((MonsterKind.Fly, 1.5f, 3f));
            if (threat >= 3) kinds.Add((MonsterKind.Spitter, 2f, 2f));
            if (threat >= 5) kinds.Add((MonsterKind.Beetle, 3f, 2f));
            var all = new List<MonsterKind>();
            while (budget >= 1f && all.Count < 45)
            {
                var affordable = kinds.Where(k => k.Cost <= budget).ToList();
                float pick = Random.value * affordable.Sum(k => k.Weight);
                var choice = affordable.First(k => (pick -= k.Weight) <= 0f || k.Equals(affordable.Last()));
                all.Add(choice.Kind);
                budget -= choice.Cost;
            }
            int count = Mathf.Clamp(Mathf.CeilToInt(all.Count / (5f + Run.PlayerCount)), 1, 4);
            for (int i = 0; i < count; i++) waves.Enqueue(all.Where((_, n) => n % count == i).ToList());
        }

        private void SpawnMonsters(float dt)
        {
            spawnTimer -= dt;
            if (spawnTimer > 0f) return;
            if (arriving.Count > 0)
            {
                var kind = arriving.Dequeue();
                spawnTimer = 0.3f;
                Monsters.Add(Monster.Spawn(kind, this, SpawnPoint(kind)));
                return;
            }
            // The next wave comes when almost nothing is left of the one before.
            if (waves.Count > 0 && Monsters.Count <= Run.PlayerCount) foreach (var kind in waves.Dequeue()) arriving.Enqueue(kind);
        }

        private Vector2 SpawnPoint(MonsterKind kind)
        {
            if (kind == MonsterKind.MoldKing) return Grid.Best(p => Mathf.Min(DistanceToPlayers(p), 20f) - (p - Grid.Center).magnitude * 0.5f, 3);
            return Grid.Random(kind == MonsterKind.Beetle ? 2 : 1, p =>
            {
                float distance = DistanceToPlayers(p);
                return distance > 10f && distance < 34f && Monsters.All(m => (m.Position - p).magnitude > 2.5f);
            });
        }

        public void SpawnNear(MonsterKind kind, Vector2 at) =>
            Monsters.Add(Monster.Spawn(kind, this, Grid.Random(1, p => (p - at).magnitude < 8f && (p - at).magnitude > 3f && DistanceToPlayers(p) > 3.5f)));

        public void DefeatAll()
        {
            waves.Clear();
            arriving.Clear();
            foreach (var monster in Monsters.ToArray()) monster.Defeat(null);
            foreach (var spore in Spores.ToArray()) spore.Burst();
        }

        public Player NearestPlayer(Vector2 from, System.Func<Player, bool> which = null)
        {
            Player nearest = null;
            float best = float.MaxValue;
            foreach (var player in Game.Players)
            {
                if (player == null || !player.IsAlive() || (which != null && !which(player))) continue;
                float distance = ((Vector2)player.transform.position - from).sqrMagnitude;
                if (distance >= best) continue;
                best = distance;
                nearest = player;
            }
            return nearest;
        }

        private float DistanceToPlayers(Vector2 p)
        {
            var player = NearestPlayer(p);
            return player == null ? 100f : ((Vector2)player.transform.position - p).magnitude;
        }

        /// <summary>Where a defeated player comes back: away from the monsters, but not too far from the others.</summary>
        public Vector2 RespawnPoint()
        {
            return Grid.Best(p =>
            {
                float danger = Monsters.Count == 0 ? 12f : Mathf.Min(12f, Monsters.Min(m => (m.Position - p).magnitude));
                var friend = NearestPlayer(p);
                float distance = friend == null ? (p - Grid.Center).magnitude : Mathf.Abs(((Vector2)friend.transform.position - p).magnitude - 4f);
                return danger * 2f - distance * 0.5f;
            }, 2);
        }

        public Vector2 KeepInside(Vector2 p)
        {
            var bounds = Grid.Bounds;
            return new Vector2(Mathf.Clamp(p.x, bounds.min.x + 1f, bounds.max.x - 1f), Mathf.Clamp(p.y, bounds.min.y + 1f, bounds.max.y - 1f));
        }

        // Things and coins

        private void PlaceThings()
        {
            int count = Kind == RoomKind.Loot ? Random.Range(9, 13) : Kind == RoomKind.Boss ? 2 : Random.Range(3, 7);
            for (int i = 0; i < count; i++)
            {
                var spot = Grid.Random(2, p => playerSpots.All(s => (s - p).magnitude > 4f) && breakables.All(b => (b.Position - p).magnitude > 2.4f));
                breakables.Add(Breakable.Place(this, spot, Random.value < 0.55f));
            }
            if (Kind == RoomKind.Loot)
                Coin.Place(this, Grid.Random(2, p => playerSpots.All(s => (s - p).magnitude > 12f) && breakables.All(b => (b.Position - p).magnitude > 2.4f)), isToken: true);
            // A few coins lying around, in a row.
            int rows = Kind == RoomKind.Loot ? 4 : Kind == RoomKind.Boss ? 0 : Random.Range(1, 3);
            for (int i = 0; i < rows; i++)
            {
                var start = Grid.Random(2, p => playerSpots.All(s => (s - p).magnitude > 6f));
                var step = (Vector2)(Quaternion.Euler(0, 0, Random.Range(0, 4) * 45f) * Vector2.right) * 1.8f;
                for (int n = 0; n < 4; n++)
                    if (Grid.IsOpen(start + step * n) && Grid.RoomAt(start + step * n) > 0) Coin.Place(this, start + step * n);
            }
        }

        public void DropCoins(Vector2 at, int count)
        {
            for (int i = 0; i < count; i++) Coin.Throw(this, at);
        }

        public void DropTokens(Vector2 at, int count)
        {
            for (int i = 0; i < count; i++) Coin.Throw(this, at, isToken: true);
        }

        public void Forget(Breakable thing) => breakables.Remove(thing);

        // Round by round

        public void Update()
        {
            if (Taken != null) return;
            float dt = Time.deltaTime;
            Grid.RefreshSome();
            spreadTimer -= dt;
            if (spreadTimer <= 0f)
            {
                spreadTimer = 0.2f;
                Grid.Spread(Game.Alive.Select(p => (Vector2)p.transform.position));
            }
            combat.Update(Targets());

            if (!IsClear)
            {
                SpawnMonsters(dt);
                if (MonstersLeft > 0 || (chest != null && !chest.IsDone)) clearTimer = 0.7f;
                else if ((clearTimer -= dt) <= 0f) Clear();
                return;
            }
            shop?.Update(dt);
            Hub?.Update(dt);
            foreach (var exit in exits)
                if (exit.Update(dt)) { Taken = exit; return; }
        }

        /// <summary>Everything that can be hit right now.</summary>
        public List<ITarget> Targets()
        {
            targets.Clear();
            targets.AddRange(Monsters);
            targets.AddRange(Spores);
            targets.AddRange(breakables);
            if (chest != null) targets.Add(chest);
            return targets;
        }

        private void Clear()
        {
            IsClear = true;
            foreach (var spore in Spores.ToArray()) spore.Burst();
            OpenExits();
            if (Kind == RoomKind.Merchant || Kind == RoomKind.Treasure) return;
            BoomerogueMod.Sound("ui/progress_complete");
            BoomerogueMod.Instance.Mode.Hud.Announce(Text.Get("clear"), Text.Get("clear.help"));
        }

        private void OpenExits()
        {
            var sides = new[] { Vector2.up, Vector2.right, Vector2.left, Vector2.down }.Where(s => s != Run.EntrySide);
            var places = new List<(Vector2 Side, Vector2 Place)>();
            foreach (var side in sides)
            {
                var place = Edge(side);
                // Round maps can have two sides end up in the same place.
                if (places.All(p => (p.Place - place).magnitude > 9f) && (shop == null || shop.IsFree(place))) places.Add((side, place));
            }
            if (places.Count == 0) places.Add((-Run.EntrySide, Edge(-Run.EntrySide)));
            var kinds = Run.Choices(places.Count);
            for (int i = 0; i < places.Count; i++) exits.Add(new Exit(this, places[i].Place, places[i].Side, kinds[i]));
        }
    }
}
