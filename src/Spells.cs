using System.Collections.Generic;
using Smile.API;
using UnityEngine;

namespace Boomerogue
{
    internal enum SpellKind { LightBeam, SlowTime }

    /// <summary>The two spells of a player: the primary one recharges in its normal time, the secondary one takes longer.</summary>
    internal sealed class SpellBook
    {
        public const int Slots = 2;
        private const float SecondarySlowness = 1.5f;

        private readonly Hero hero;
        private readonly float[] left = new float[Slots];

        public SpellBook(Hero hero) { this.hero = hero; }

        public SpellKind this[int slot] => hero.Save.Spells[slot];

        public static string Name(SpellKind spell) => Text.Get("spell." + (spell == SpellKind.LightBeam ? "beam" : "slow"));
        public static string Help(SpellKind spell) => Text.Get("spell." + (spell == SpellKind.LightBeam ? "beam" : "slow") + ".help");
        public static Sprite Icon(SpellKind spell) => BoomerogueMod.Instance.Art.Icon(spell == SpellKind.LightBeam ? "beam" : "clock");
        public static float Recharge(SpellKind spell, int slot) => (spell == SpellKind.LightBeam ? 20f : 30f) * (slot == 0 ? 1f : SecondarySlowness);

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

        /// <summary>The spell goes first. The one left behind keeps the part of its recharge that was missing.</summary>
        public void MakePrimary(SpellKind spell)
        {
            if (this[0] == spell) return;
            var missing = new float[Slots];
            for (int i = 0; i < Slots; i++) missing[i] = left[i] / Recharge(this[i], i);
            hero.Save.Spells.Reverse();
            for (int i = 0; i < Slots; i++) left[i] = missing[Slots - 1 - i] * Recharge(this[i], i);
        }

        public bool Cast(int slot)
        {
            var player = hero.Player;
            var room = BoomerogueMod.Instance.Mode.Room;
            if (room == null || !Game.IsPlaying || !player.IsAlive() || player.IsFrozen || player.isFalling || player.isSpawningIn) return false;
            if (left[slot] > 0f) { BoomerogueMod.Sound("ui/nope"); return false; }
            var spell = this[slot];
            left[slot] = Recharge(spell, slot);
            if (spell == SpellKind.LightBeam) LightBeam.Cast(hero, room);
            else SlowTime(player);
            return true;
        }

        /// <summary>Everything slows down for three seconds, except for the player and their boomerangs.</summary>
        private static void SlowTime(Player player)
        {
            const float fade = 0.4f, scale = 0.3f;
            player.activePowerup |= PowerupType.TimeImmune;
            // In slow seconds, and only a minimum: it goes on until time is back to normal.
            player.timeImmuneTimer = 1.5f * scale;
            player.timeImmunePFX.Play();
            // It starts at full strength, holds for the second number and fades out for the third.
            Game.Get<TimeKeeper>().SlowMoTimeWarp(0f, 3f - fade, fade, scale);
            BoomerogueMod.Sound("powerups/collect_power", player.transform.position);
            Game.Particles.PlayPFX(PFXType.SparkleBurst, player.transform.position + Vector3.back * 1.5f, Colors.Of(RoomKind.Merchant));
        }
    }

    /// <summary>A ray that goes through every monster in its way and stops at the first wall.</summary>
    internal sealed class LightBeam : MonoBehaviour
    {
        private const float Length = 60f, Width = 1.1f, Time = 0.5f, Strength = 5f;
        private readonly List<(SpriteRenderer Picture, Vector2 Size, Color Color)> layers = new List<(SpriteRenderer, Vector2, Color)>();
        private float age;

        public static void Cast(Hero hero, Room room)
        {
            var player = hero.Player;
            Vector2 from = player.transform.position, forward = ((Vector2)player.transform.up).normalized;
            float length = Length;
            var hits = Physics2D.CircleCastAll(from, 0.15f, forward, Length, 1 << Layer.Obstacle);
            System.Array.Sort(hits, (a, b) => a.distance.CompareTo(b.distance));
            foreach (var hit in hits)
            {
                // Crates and everything else that can be broken don't stop it.
                if (hit.collider.GetComponent<Breakable>() != null) continue;
                var fragile = hit.collider.GetComponentInParent<DestructableObstacle>();
                if (fragile != null) { while (fragile.hitsLeft > 0) fragile.TakeDamage(forward); continue; }
                length = hit.distance;
                break;
            }
            foreach (var target in room.Targets())
            {
                var way = target.Position - from;
                float along = Vector2.Dot(way, forward);
                if (!target.IsHittable || along < 0f || along > length + target.Radius || (way - forward * along).magnitude > target.Radius + Width) continue;
                target.Hit(new Blow { Kind = BlowKind.Beam, Damage = Mathf.RoundToInt(hero.Damage * Strength), Direction = forward, By = player });
            }
            player.StartPushback(-forward * 0.9f, 0.15f);
            Game.View.Shake(0.45f, 0.3f);
            BoomerogueMod.Sound("environment/lightning", from);
            BoomerogueMod.Sound("powerups/multidisc_burst", from);

            var beam = new GameObject("Light beam").AddComponent<LightBeam>();
            beam.transform.SetParent(room.Holder, false);
            beam.transform.position = new Vector3(from.x, from.y, -1.1f);
            beam.transform.rotation = Quaternion.FromToRotation(Vector3.up, forward);
            beam.Build(Mathf.Max(1f, length));
        }

        private void Build(float length)
        {
            var art = BoomerogueMod.Instance.Art;
            void Add(Sprite sprite, float y, Vector2 size, Color color)
            {
                var picture = Art.Flat(sprite, transform, color, 1f, 0f, 20 + layers.Count);
                picture.transform.localPosition = new Vector3(0f, y, -0.02f * layers.Count);
                layers.Add((picture, size, color));
            }
            Color glow = new Color(1f, 0.72f, 0.2f, 0.4f), light = new Color(1f, 0.9f, 0.45f, 0.75f);
            const float start = 1.2f;
            float middle = (start + length) / 2f, size = Mathf.Max(0.1f, length - start);
            Add(art.Square, middle, new Vector2(Width * 3.2f, size), glow);
            Add(art.Dot, start, Vector2.one * Width * 4f, glow);
            Add(art.Dot, length, Vector2.one * Width * 4.6f, glow);
            Add(art.Square, middle, new Vector2(Width * 2f, size), light);
            Add(art.Dot, start, Vector2.one * Width * 2.7f, light);
            Add(art.Dot, length, Vector2.one * Width * 3.2f, light);
            Add(art.Square, middle, new Vector2(Width, size), Color.white);
            Add(art.Dot, start, Vector2.one * Width * 1.7f, Color.white);
            Add(art.Dot, length, Vector2.one * Width * 2f, Color.white);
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
