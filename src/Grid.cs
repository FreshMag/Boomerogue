using System;
using System.Collections.Generic;
using Smile.API;
using UnityEngine;

namespace Boomerogue
{
    /// <summary>
    /// The level seen as a grid of one-unit cells: where one can walk, how much room there is around,
    /// and which way the nearest player is.
    /// </summary>
    internal sealed class Grid
    {
        public const float BodyRadius = 0.85f;
        private const int Unreached = int.MaxValue;

        private readonly int width, height;
        private readonly Vector2 origin;
        private readonly bool[] open, reachable;
        private readonly int[] distance, room, queue;
        private readonly LayerMask obstacles = 1 << Layer.Obstacle;
        private int refresh;

        public Vector2 Center { get; }
        public Bounds Bounds { get; }

        public Grid(Level level)
        {
            Physics2D.SyncTransforms();
            Bounds = Measure(level);
            width = Mathf.Clamp(Mathf.CeilToInt(Bounds.size.x), 10, 160);
            height = Mathf.Clamp(Mathf.CeilToInt(Bounds.size.y), 10, 160);
            Center = Bounds.center;
            origin = Center - new Vector2(width - 1, height - 1) / 2f;
            int count = width * height;
            open = new bool[count];
            reachable = new bool[count];
            distance = new int[count];
            room = new int[count];
            queue = new int[count];
            for (int i = 0; i < count; i++) open[i] = Check(i);

            // Only the part where the players can actually get to counts.
            var starts = new List<Vector2>();
            foreach (var spawn in level.playerSpawnPoints) starts.Add(spawn.position);
            Spread(starts);
            for (int i = 0; i < count; i++) reachable[i] = distance[i] != Unreached;
            MeasureRoom();
        }

        /// <summary>The level's borders; where there aren't any, whatever floor there is around the players.</summary>
        private static Bounds Measure(Level level)
        {
            if (level.box != null) return level.box.bounds;
            var bounds = new Bounds(level.playerSpawnPoints[0].position, Vector3.zero);
            foreach (var spawn in level.playerSpawnPoints) bounds.Encapsulate(spawn.position);
            var start = bounds;
            foreach (var floor in Physics2D.OverlapBoxAll(start.center, start.size + new Vector3(40, 40), 0f, Game.Levels.floorLayers)) bounds.Encapsulate(floor.bounds);
            return bounds;
        }

        private bool Check(int i)
        {
            var p = At(i);
            return !Physics2D.OverlapCircle(p, BodyRadius, obstacles) && Game.Levels.IsInInitialBounds(p)
                && Game.Levels.HazardContactPoints(p, BodyRadius, false) == 0;
        }

        private Vector2 At(int i) => origin + new Vector2(i % width, i / width);

        private int Index(Vector2 p)
        {
            int x = Mathf.RoundToInt(p.x - origin.x), y = Mathf.RoundToInt(p.y - origin.y);
            return x < 0 || y < 0 || x >= width || y >= height ? -1 : y * width + x;
        }

        public bool IsOpen(Vector2 p) { int i = Index(p); return i >= 0 && open[i]; }

        /// <summary>How many steps away the nearest obstacle or hole is.</summary>
        public int RoomAt(Vector2 p) { int i = Index(p); return i >= 0 && reachable[i] ? room[i] : 0; }

        /// <summary>Walls can move and obstacles can be destroyed: a few cells are checked again every frame.</summary>
        public void RefreshSome(int cells = 60)
        {
            for (int n = 0; n < cells; n++)
            {
                refresh = (refresh + 1) % open.Length;
                open[refresh] = Check(refresh);
            }
        }

        /// <summary>Distances from the given points; afterwards <see cref="Toward"/> leads to the nearest one.</summary>
        public void Spread(IEnumerable<Vector2> targets)
        {
            for (int i = 0; i < distance.Length; i++) distance[i] = Unreached;
            int head = 0, tail = 0;
            foreach (var target in targets)
            {
                int i = NearestIndex(target, 3, j => open[j]);
                if (i < 0 || distance[i] == 0) continue;
                distance[i] = 0;
                queue[tail++] = i;
            }
            while (head < tail)
            {
                int i = queue[head++];
                for (int side = 0; side < 4; side++)
                {
                    int j = Neighbor(i, side);
                    if (j < 0 || !open[j] || distance[j] != Unreached) continue;
                    distance[j] = distance[i] + 1;
                    queue[tail++] = j;
                }
            }
        }

        private int Neighbor(int i, int side)
        {
            int x = i % width, y = i / width;
            switch (side)
            {
                case 0: return x > 0 ? i - 1 : -1;
                case 1: return x < width - 1 ? i + 1 : -1;
                case 2: return y > 0 ? i - width : -1;
                default: return y < height - 1 ? i + width : -1;
            }
        }

        private void MeasureRoom()
        {
            int head = 0, tail = 0;
            for (int i = 0; i < room.Length; i++)
            {
                room[i] = reachable[i] ? Unreached : 0;
                if (!reachable[i]) queue[tail++] = i;
            }
            while (head < tail)
            {
                int i = queue[head++];
                for (int side = 0; side < 4; side++)
                {
                    int j = Neighbor(i, side);
                    if (j < 0 || room[j] != Unreached) continue;
                    room[j] = room[i] + 1;
                    queue[tail++] = j;
                }
            }
        }

        /// <summary>Direction to walk in from a point, zero if there's no way.</summary>
        public Vector2 Toward(Vector2 from)
        {
            int here = NearestIndex(from, 2, i => open[i] && distance[i] != Unreached);
            if (here < 0) return Vector2.zero;
            int x = here % width, y = here / width, best = here;
            for (int dy = -1; dy <= 1; dy++)
                for (int dx = -1; dx <= 1; dx++)
                {
                    int nx = x + dx, ny = y + dy;
                    if (nx < 0 || ny < 0 || nx >= width || ny >= height) continue;
                    int j = ny * width + nx;
                    // Diagonals only where both sides are free, so as not to cut corners.
                    if (!open[j] || distance[j] >= distance[best] || !open[y * width + nx] || !open[ny * width + x]) continue;
                    best = j;
                }
            var way = At(best) - from;
            return way.sqrMagnitude < 0.01f ? Vector2.zero : way.normalized;
        }

        private int NearestIndex(Vector2 p, int reach, Func<int, bool> good)
        {
            int cx = Mathf.RoundToInt(p.x - origin.x), cy = Mathf.RoundToInt(p.y - origin.y), best = -1;
            float bestDistance = float.MaxValue;
            for (int y = Mathf.Max(0, cy - reach); y <= Mathf.Min(height - 1, cy + reach); y++)
                for (int x = Mathf.Max(0, cx - reach); x <= Mathf.Min(width - 1, cx + reach); x++)
                {
                    int i = y * width + x;
                    float d = (At(i) - p).sqrMagnitude;
                    if (d >= bestDistance || !good(i)) continue;
                    best = i;
                    bestDistance = d;
                }
            return best;
        }

        /// <summary>The reachable spot nearest to a point, at least <paramref name="space"/> steps from any wall or hole.</summary>
        public Vector2 Nearest(Vector2 p, int space = 1, Func<Vector2, bool> good = null)
        {
            for (; space > 0; space--)
            {
                int i = NearestIndex(p, 200, j => reachable[j] && open[j] && room[j] >= space && (good == null || good(At(j))));
                if (i >= 0) return At(i);
            }
            return good != null ? Nearest(p) : p;
        }

        /// <summary>The reachable spot with the highest score.</summary>
        public Vector2 Best(Func<Vector2, float> score, int space = 1)
        {
            for (; space > 0; space--)
            {
                float bestScore = float.MinValue;
                int best = -1;
                for (int i = 0; i < open.Length; i++)
                {
                    if (!reachable[i] || !open[i] || room[i] < space) continue;
                    float s = score(At(i));
                    if (s <= bestScore) continue;
                    bestScore = s;
                    best = i;
                }
                if (best >= 0) return At(best);
            }
            return Center;
        }

        /// <summary>A random reachable spot; gives up the condition if nothing satisfies it.</summary>
        public Vector2 Random(int space, Func<Vector2, bool> good)
        {
            for (int tries = 0; tries < 400; tries++)
            {
                int i = UnityEngine.Random.Range(0, open.Length);
                if (reachable[i] && open[i] && room[i] >= space && good(At(i))) return At(i);
            }
            return space > 1 ? Random(space - 1, good) : Best(p => good(p) ? UnityEngine.Random.value + 1f : UnityEngine.Random.value);
        }

        /// <summary>Whether something this wide can go straight from a point to another.</summary>
        public bool IsStraight(Vector2 from, Vector2 to, float radius, bool overHoles = false)
        {
            var way = to - from;
            if (Physics2D.CircleCast(from, radius, way.normalized, way.magnitude, obstacles)) return false;
            if (overHoles) return true;
            int steps = Mathf.CeilToInt(way.magnitude);
            for (int i = 1; i < steps; i++)
                if (!IsOpen(from + way * ((float)i / steps))) return false;
            return true;
        }
    }

    internal static class Layer
    {
        public static readonly int Obstacle = LayerMask.NameToLayer("Obstacle");
    }
}
