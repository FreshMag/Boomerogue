using System;
using System.Collections.Generic;
using System.Linq;
using Smile.API;
using UnityEngine;

namespace Boomerogue
{
    /// <summary>The names end up in the saves.</summary>
    internal enum SpellKind { LightBeam, SlowTime, Heal, Explosion, Immunity, Ice, Fire }

    /// <summary>What a spell is and how strong it gets: each list of numbers goes from level 1 to 5.</summary>
    internal sealed class Spell
    {
        public const int MaxLevel = 5;

        public static readonly IReadOnlyDictionary<SpellKind, Spell> All = new Dictionary<SpellKind, Spell>
        {
            [SpellKind.LightBeam] = new Spell("beam", 20f, new Color32(0xFF, 0xD2, 0x4D, 0xFF), (hero, room, level) => LightBeam.Cast(hero, room, Width[level - 1])),
            [SpellKind.SlowTime] = new Spell("slow", 30f, new Color32(0x4F, 0xC3, 0xF7, 0xFF), (hero, room, level) => SlowTime(hero.Player, SlowSeconds[level - 1])),
            [SpellKind.Heal] = new Spell("heal", 60f, new Color32(0x7B, 0xE0, 0x7A, 0xFF), Heal),
            [SpellKind.Explosion] = new Spell("explosion", 20f, new Color32(0xFF, 0x8A, 0x3D, 0xFF), Explosion),
            [SpellKind.Immunity] = new Spell("immunity", 40f, new Color32(0xFF, 0xE0, 0x66, 0xFF), (hero, room, level) => hero.Protect(ImmuneSeconds[level - 1])),
            [SpellKind.Ice] = new Spell("ice", 25f, new Color32(0x9A, 0xE4, 0xFF, 0xFF), Ice),
            [SpellKind.Fire] = new Spell("fire", 15f, new Color32(0xFF, 0x6A, 0x3A, 0xFF), Fire),
        };

        private static readonly float[] Width = { 1.1f, 1.65f, 2.2f, 2.75f, 3.3f };
        private static readonly float[] SlowSeconds = { 3f, 4f, 5f, 6f, 7f };
        private static readonly int[] Healed = { 50, 75, 100, 100, 100 };
        private static readonly float[] RegenSeconds = { 0f, 0f, 0f, 5f, 10f };
        private static readonly float[] BlastRadius = { 5f, 6f, 7f, 8f, 9f }, BlastStrength = { 3f, 4f, 5f, 6f, 7f };
        private static readonly float[] ImmuneSeconds = { 3f, 4f, 5f, 6f, 7f };
        private static readonly float[] IceRadius = { 5f, 6.5f, 8f, 9.5f, 11f };
        private static readonly float[] FlameLength = { 7.5f, 8.5f, 9.5f, 10.5f, 11.5f }, FlameAngle = { 28f, 32f, 36f, 40f, 45f }, FlameStrength = { 2f, 2.75f, 3.5f, 4.25f, 5f };
        private const float IceStrength = 2f;

        private readonly string key;
        private readonly Action<Hero, Room, int> cast;

        public float Recharge { get; }
        public Color Color { get; }
        public string Name => Text.Get("spell." + key);
        public Sprite Icon => BoomerogueMod.Instance.Art.Icon(key);

        private Spell(string key, float recharge, Color color, Action<Hero, Room, int> cast)
        {
            this.key = key;
            Recharge = recharge;
            Color = color;
            this.cast = cast;
        }

        public void Cast(Hero hero, Room room, int level) => cast(hero, room, level);

        /// <summary>What it does at a level, with its numbers.</summary>
        public static string Help(SpellKind spell, int level)
        {
            int i = level - 1;
            switch (spell)
            {
                case SpellKind.LightBeam: return Text.Get("spell.beam.help", 100f * Width[i] / Width[0]);
                case SpellKind.SlowTime: return Text.Get("spell.slow.help", SlowSeconds[i]);
                case SpellKind.Heal: return RegenSeconds[i] > 0f ? Text.Get("spell.heal.more", RegenSeconds[i]) : Text.Get("spell.heal.help", Healed[i]);
                case SpellKind.Explosion: return Text.Get("spell.explosion.help", 100f * BlastStrength[i]);
                case SpellKind.Immunity: return Text.Get("spell.immunity.help", ImmuneSeconds[i]);
                case SpellKind.Ice: return Text.Get("spell.ice.help", 100f * IceRadius[i] / IceRadius[0]);
                default: return Text.Get("spell.fire.help", 100f * FlameStrength[i]);
            }
        }

        /// <summary>Everything slows down, except for the player and their boomerangs.</summary>
        private static void SlowTime(Player player, float seconds)
        {
            const float fade = 0.4f, scale = 0.3f;
            player.activePowerup |= PowerupType.TimeImmune;
            // In slow seconds, and only a minimum: it goes on until time is back to normal.
            player.timeImmuneTimer = 1.5f * scale;
            player.timeImmunePFX.Play();
            // It starts at full strength, holds for the second number and fades out for the third.
            Game.Get<TimeKeeper>().SlowMoTimeWarp(0f, seconds - fade, fade, scale);
            BoomerogueMod.Sound("powerups/collect_power", player.transform.position);
            Game.Particles.PlayPFX(PFXType.SparkleBurst, player.transform.position + Vector3.back * 1.5f, All[SpellKind.SlowTime].Color);
        }

        private static void Heal(Hero hero, Room room, int level)
        {
            var player = hero.Player;
            hero.Heal(Mathf.CeilToInt(hero.MaxHealth * Healed[level - 1] / 100f));
            hero.Regenerate(RegenSeconds[level - 1]);
            if (player.isOnFire) player.ToggleFire(false, true);
            BoomerogueMod.Sound("combat/revive", player.transform.position);
            Game.Particles.PlayPFX(PFXType.SparkleBurst, player.transform.position + Vector3.back * 1.5f, All[SpellKind.Heal].Color);
            Wave.Show(room, player.transform.position, 3.5f, All[SpellKind.Heal].Color);
        }

        private static void Explosion(Hero hero, Room room, int level)
        {
            Vector2 from = hero.Player.transform.position;
            float radius = BlastRadius[level - 1];
            foreach (var target in Around(room, from, radius))
                target.Hit(new Blow { Kind = BlowKind.Spell, Damage = Mathf.RoundToInt(hero.Damage * BlastStrength[level - 1]), Direction = Away(target, from), By = hero.Player });
            SmashAround(from, radius, p => true);
            Game.View.Shake(0.7f, 0.45f);
            BoomerogueMod.Sound("death/exploded", from);
            Game.Particles.PlayPFX(PFXType.Explosion, new Vector3(from.x, from.y, -1.2f));
            for (int i = 0; i < 7; i++)
            {
                var at = from + Turned(Vector2.up, i * 360f / 7f) * radius * 0.65f;
                Game.Particles.PlayPFX(PFXType.ExplosionMini, new Vector3(at.x, at.y, -1f));
            }
            Wave.Show(room, from, radius, All[SpellKind.Explosion].Color, filled: true);
        }

        private static void Ice(Hero hero, Room room, int level)
        {
            Vector2 from = hero.Player.transform.position;
            float radius = IceRadius[level - 1];
            foreach (var target in Around(room, from, radius))
                target.Hit(new Blow { Kind = BlowKind.Spell, Damage = Mathf.RoundToInt(hero.Damage * IceStrength), Direction = Away(target, from), By = hero.Player, Ice = true });
            Game.View.Shake(0.35f, 0.3f);
            BoomerogueMod.Sound("powerups/ice_freeze", from);
            for (int i = 0; i < 12; i++)
            {
                var at = from + Turned(Vector2.up, i * 137.5f) * radius * Mathf.Sqrt((i + 0.5f) / 12f);
                Game.Particles.PlayPFX(PFXType.ExplosionFreezeMini, new Vector3(at.x, at.y, -0.8f));
            }
            Wave.Show(room, from, radius, All[SpellKind.Ice].Color, filled: true);
        }

        private static void Fire(Hero hero, Room room, int level)
        {
            Vector2 from = hero.Player.transform.position, forward = ((Vector2)hero.Player.transform.up).normalized;
            float length = FlameLength[level - 1], angle = FlameAngle[level - 1];
            // Something counts even if only a part of it is in front.
            bool IsAhead(Vector2 p, float size)
            {
                float distance = (p - from).magnitude;
                return distance < size + 0.8f || Vector2.Angle(p - from, forward) < angle + Mathf.Asin(size / distance) * Mathf.Rad2Deg;
            }
            foreach (var target in Around(room, from, length).Where(t => IsAhead(t.Position, t.Radius)))
                target.Hit(new Blow { Kind = BlowKind.Spell, Damage = Mathf.RoundToInt(hero.Damage * FlameStrength[level - 1]), Direction = Away(target, from), By = hero.Player, Fire = true });
            SmashAround(from, length, p => IsAhead(p, 0.5f));
            Game.View.Shake(0.3f, 0.3f);
            BoomerogueMod.Sound("combat/fire_ignite", from);
            BoomerogueMod.Sound("powerups/multidisc_burst", from);
            Flames.Breathe(room, from, forward, length, angle);
        }

        private static List<ITarget> Around(Room room, Vector2 from, float radius) =>
            room.Targets().Where(t => t.IsHittable && (t.Position - from).magnitude < radius + t.Radius).ToList();

        private static Vector2 Away(ITarget target, Vector2 from) => (target.Position - from).normalized;

        internal static Vector2 Turned(Vector2 direction, float degrees) => Quaternion.Euler(0, 0, degrees) * direction;

        /// <summary>The fragile parts of the map break too.</summary>
        private static void SmashAround(Vector2 from, float radius, Func<Vector2, bool> where)
        {
            foreach (var found in Physics2D.OverlapCircleAll(from, radius, 1 << Layer.Obstacle))
            {
                var at = found.ClosestPoint(from);
                if (where(at)) Smash(found, (at - from).normalized);
            }
        }

        internal static void Smash(Collider2D found, Vector2 direction)
        {
            var fragile = found.GetComponentInParent<DestructableObstacle>();
            while (fragile != null && fragile.hitsLeft > 0) fragile.TakeDamage(direction);
        }
    }

    /// <summary>The spells a player carries: the primary one recharges in its normal time, the secondary one takes longer. Either can be missing.</summary>
    internal sealed class SpellBook
    {
        public const int Slots = 2;
        private const float SecondarySlowness = 1.5f;

        private readonly Hero hero;
        private readonly float[] left = new float[Slots];

        public SpellBook(Hero hero) { this.hero = hero; }

        /// <summary>Null = empty.</summary>
        public SpellKind? this[int slot] => hero.Save.Carried[slot];

        public static float Recharge(SpellKind spell, int slot) => Spell.All[spell].Recharge * (slot == 0 ? 1f : SecondarySlowness);

        /// <summary>Seconds before the spell can be used again.</summary>
        public float Wait(int slot) => left[slot];

        public void Reset()
        {
            for (int i = 0; i < Slots; i++) left[i] = 0f;
        }

        public void Update(float dt)
        {
            for (int i = 0; i < Slots; i++)
            {
                if (left[i] <= 0f) continue;
                left[i] = Mathf.Max(0f, left[i] - dt);
                if (left[i] == 0f && hero.Player.IsAlive()) BoomerogueMod.Sound("ui/on");
            }
        }

        /// <summary>In the Hub: puts the next known spell in a slot; after the last one, nothing. If it was in the other slot, the two are swapped.</summary>
        public void Turn(int slot, int step)
        {
            var choices = hero.Save.Spells.Keys.OrderBy(s => s).Select(s => (SpellKind?)s).ToList();
            choices.Add(null);
            var carried = hero.Save.Carried;
            var next = choices[(choices.IndexOf(carried[slot]) + step + choices.Count) % choices.Count];
            int other = 1 - slot;
            if (next != null && carried[other] == next) carried[other] = carried[slot];
            carried[slot] = next;
            Reset();
        }

        public bool Cast(int slot)
        {
            var player = hero.Player;
            var room = BoomerogueMod.Instance.Mode.Room;
            if (room == null || !Game.IsPlaying || !player.IsAlive() || player.IsFrozen || player.isFalling || player.isSpawningIn) return false;
            var spell = this[slot];
            // With nothing to heal, it would be wasted.
            if (spell == null || left[slot] > 0f || (spell == SpellKind.Heal && hero.Health >= hero.MaxHealth))
            {
                BoomerogueMod.Sound("ui/nope");
                return false;
            }
            left[slot] = Recharge(spell.Value, slot);
            Spell.All[spell.Value].Cast(hero, room, hero.Save.LevelOf(spell.Value));
            return true;
        }
    }

    /// <summary>A circle that opens on the ground and fades away.</summary>
    internal sealed class Wave : MonoBehaviour
    {
        private const float Time = 0.45f;
        private SpriteRenderer ring, fill;
        private Color color;
        private float radius, age;

        public static void Show(Room room, Vector2 at, float radius, Color color, bool filled = false)
        {
            var wave = new GameObject("Wave").AddComponent<Wave>();
            wave.transform.SetParent(room.Holder, false);
            wave.transform.position = at;
            wave.radius = radius;
            wave.color = color;
            wave.ring = Art.Flat(BoomerogueMod.Instance.Art.Ring, wave.transform, color, 0f, 0.5f, 12);
            if (filled) wave.fill = Art.Flat(BoomerogueMod.Instance.Art.Dot, wave.transform, color, 0f, 0.45f, 11);
        }

        private void Update()
        {
            age += UnityEngine.Time.deltaTime;
            if (age >= Time) { Destroy(gameObject); return; }
            float part = age / Time, open = 1f - (1f - part) * (1f - part) * (1f - part);
            ring.transform.localScale = Vector3.one * radius * 2f * open;
            ring.color = new Color(color.r, color.g, color.b, 1f - part * part);
            if (fill == null) return;
            fill.transform.localScale = ring.transform.localScale;
            fill.color = new Color(color.r, color.g, color.b, 0.45f * (1f - part));
        }
    }

    /// <summary>The breath of fire: balls of flame that fly forward, growing and fading.</summary>
    internal sealed class Flames : MonoBehaviour
    {
        private const float Time = 0.55f, Spread = 0.22f;
        private readonly List<(SpriteRenderer Picture, Vector2 Way, float Delay, float Size)> balls = new List<(SpriteRenderer, Vector2, float, float)>();
        private float age;

        public static void Breathe(Room room, Vector2 from, Vector2 forward, float length, float angle)
        {
            var flames = new GameObject("Flames").AddComponent<Flames>();
            flames.transform.SetParent(room.Holder, false);
            flames.transform.position = from;
            const int count = 46;
            for (int i = 0; i < count; i++)
            {
                // Evenly from side to side, so that all the area of the spell can be seen.
                float side = (i * 0.618f % 1f * 2f - 1f) * angle * 0.92f;
                var way = Spell.Turned(forward, side) * length * UnityEngine.Random.Range(0.55f, 1f);
                var picture = Art.Flat(BoomerogueMod.Instance.Art.Dot, flames.transform, Color.clear, 0f, 1f, 14 + i % 4);
                flames.balls.Add((picture, way, i * Spread / count, UnityEngine.Random.Range(0.9f, 1.5f) * length * 0.2f));
            }
            for (int i = 0; i < 5; i++)
            {
                var at = from + Spell.Turned(forward, (i - 2) * angle * 0.35f) * length * (0.45f + 0.1f * (i % 3));
                Game.Particles.PlayPFX(PFXType.FireBurst, new Vector3(at.x, at.y, -1f));
            }
        }

        private void Update()
        {
            age += UnityEngine.Time.deltaTime;
            if (age >= Time + Spread) { Destroy(gameObject); return; }
            Color white = new Color(1f, 0.97f, 0.7f), orange = new Color(1f, 0.7f, 0.15f), red = new Color(0.9f, 0.2f, 0.1f);
            foreach (var (picture, way, delay, size) in balls)
            {
                float part = Mathf.Clamp01((age - delay) / Time), open = 1f - (1f - part) * (1f - part);
                picture.transform.localPosition = new Vector3(way.x * open, way.y * open, -1f);
                picture.transform.localScale = Vector3.one * size * (0.25f + 0.75f * open) * (1f - part * part * 0.5f);
                var color = part < 0.35f ? Color.Lerp(white, orange, part / 0.35f) : Color.Lerp(orange, red, (part - 0.35f) / 0.65f);
                color.a = part <= 0f ? 0f : 0.85f * (1f - part * part);
                picture.color = color;
            }
        }
    }

    /// <summary>A ray that goes through everything in its way, walls included.</summary>
    internal sealed class LightBeam : MonoBehaviour
    {
        private const float Length = 70f, Time = 0.5f, Strength = 5f;
        private readonly List<(SpriteRenderer Picture, Vector2 Size, Color Color)> layers = new List<(SpriteRenderer, Vector2, Color)>();
        private float age;

        public static void Cast(Hero hero, Room room, float width)
        {
            var player = hero.Player;
            Vector2 from = player.transform.position, forward = ((Vector2)player.transform.up).normalized;
            foreach (var target in room.Targets().ToArray())
            {
                var way = target.Position - from;
                float along = Vector2.Dot(way, forward);
                if (!target.IsHittable || along < 0f || along > Length || (way - forward * along).magnitude > target.Radius + width) continue;
                target.Hit(new Blow { Kind = BlowKind.Spell, Damage = Mathf.RoundToInt(hero.Damage * Strength), Direction = forward, By = player });
            }
            foreach (var hit in Physics2D.CircleCastAll(from, width * 0.5f, forward, Length, 1 << Layer.Obstacle)) Spell.Smash(hit.collider, forward);
            player.StartPushback(-forward * 0.9f, 0.15f);
            Game.View.Shake(0.45f, 0.3f);
            BoomerogueMod.Sound("environment/lightning", from);
            BoomerogueMod.Sound("powerups/multidisc_burst", from);

            var beam = new GameObject("Light beam").AddComponent<LightBeam>();
            beam.transform.SetParent(room.Holder, false);
            // High enough to be seen over the walls it goes through.
            beam.transform.position = new Vector3(from.x, from.y, -3f);
            beam.transform.rotation = Quaternion.FromToRotation(Vector3.up, forward);
            beam.Build(width);
        }

        private void Build(float width)
        {
            var art = BoomerogueMod.Instance.Art;
            void Add(Sprite sprite, float y, Vector2 size, Color color)
            {
                var picture = Art.Flat(sprite, transform, color, 1f, 0f, 20 + layers.Count);
                picture.transform.localPosition = new Vector3(0f, y, -0.02f * layers.Count);
                layers.Add((picture, size, color));
            }
            Color glow = new Color(1f, 0.72f, 0.2f, 0.4f), light = new Color(1f, 0.9f, 0.45f, 0.75f);
            const float start = 1.2f, middle = (start + Length) / 2f, size = Length - start;
            Add(art.Square, middle, new Vector2(width * 3.2f, size), glow);
            Add(art.Dot, start, Vector2.one * width * 4f, glow);
            Add(art.Square, middle, new Vector2(width * 2f, size), light);
            Add(art.Dot, start, Vector2.one * width * 2.7f, light);
            Add(art.Square, middle, new Vector2(width, size), Color.white);
            Add(art.Dot, start, Vector2.one * width * 1.7f, Color.white);
            Show();
        }

        private void Update()
        {
            age += UnityEngine.Time.unscaledDeltaTime;
            if (age >= Time) Destroy(gameObject);
            else Show();
        }

        private void Show()
        {
            // Opens at once, trembles, then gets thinner and thinner.
            float part = age / Time, width = Mathf.Clamp01(age / 0.05f + 0.3f) * (1f - part * part) * (1f + 0.08f * Mathf.Sin(age * 90f));
            foreach (var (picture, size, color) in layers)
            {
                bool isDot = size.x == size.y;
                picture.transform.localScale = new Vector3(size.x * width, isDot ? size.y * width : size.y, 1f);
                picture.color = new Color(color.r, color.g, color.b, color.a * (1f - part * part * part));
            }
        }
    }
}
