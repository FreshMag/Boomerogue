using System.Collections.Generic;
using System.Linq;
using Smile.API;
using UnityEngine;

namespace Boomerogue
{
    /// <summary>The names end up in the saves.</summary>
    internal enum TalentKind { Magnet, Ricochet, GhostBoomerang }

    /// <summary>Passive abilities, always on. They come from the Mold King and are equipped in the Hub, at the Master Sword.</summary>
    internal static class Talents
    {
        /// <summary>How many can be equipped at once.</summary>
        public const int Slots = 3;
        public static readonly TalentKind[] All = { TalentKind.Magnet, TalentKind.Ricochet, TalentKind.GhostBoomerang };
        public static readonly Color Color = new Color32(0x8F, 0xA8, 0xFF, 0xFF);

        private static string Key(TalentKind talent) => talent == TalentKind.GhostBoomerang ? "ghost" : talent.ToString().ToLowerInvariant();
        public static string Name(TalentKind talent) => Text.Get("talent." + Key(talent));
        public static string Help(TalentKind talent) => Text.Get("talent." + Key(talent) + ".help");
        public static Sprite Icon(TalentKind talent) => BoomerogueMod.Instance.Art.Icon(Key(talent));

        /// <summary>In the Hub: puts the next talent that isn't in another slot in this one; after the last one, nothing.</summary>
        public static void Turn(CharacterSave save, int slot, int step)
        {
            var choices = save.Talents.Where(t => !save.Equipped.Contains(t) || save.Equipped[slot] == t).OrderBy(t => t).Select(t => (TalentKind?)t).ToList();
            choices.Add(null);
            save.Equipped[slot] = choices[(choices.IndexOf(save.Equipped[slot]) + step + choices.Count) % choices.Count];
        }
    }

    /// <summary>Ricochet: the damage jumps from a monster to the one next to it, losing half of its strength each time.</summary>
    internal sealed class Ricochet : MonoBehaviour
    {
        private const float Reach = 6.5f, Time = 0.28f;
        private const int Jumps = 2;
        private SpriteRenderer glow, core;
        private float age, length;

        public static void Spread(Room room, Monster first, int damage, Player by)
        {
            var hit = new List<Monster> { first };
            Vector2 from = first.Position;
            for (int i = 0; i < Jumps; i++)
            {
                damage /= 2;
                var next = room.Monsters.Where(m => m.IsHittable && !hit.Contains(m) && (m.Position - from).magnitude < Reach)
                    .OrderBy(m => (m.Position - from).sqrMagnitude).FirstOrDefault();
                if (next == null || damage < 1) return;
                hit.Add(next);
                Show(room, from, next.Position);
                from = next.Position;
                next.Damage(damage, by);
            }
        }

        private static void Show(Room room, Vector2 from, Vector2 to)
        {
            var arc = new GameObject("Ricochet").AddComponent<Ricochet>();
            arc.transform.SetParent(room.Holder, false);
            arc.transform.position = new Vector3((from.x + to.x) / 2f, (from.y + to.y) / 2f, -1.6f);
            arc.transform.rotation = Quaternion.FromToRotation(Vector3.up, to - from);
            arc.length = (to - from).magnitude;
            var square = BoomerogueMod.Instance.Art.Square;
            arc.glow = Art.Flat(square, arc.transform, Talents.Color, 0f, 0f, 16);
            arc.core = Art.Flat(square, arc.transform, Color.white, 0f, 0.02f, 17);
            BoomerogueMod.Sound("environment/disc_rico_metal", to);
        }

        private void Update()
        {
            age += UnityEngine.Time.deltaTime;
            if (age >= Time) { Destroy(gameObject); return; }
            float left = 1f - age / Time;
            glow.transform.localScale = new Vector3(0.75f * left, length, 1f);
            core.transform.localScale = new Vector3(0.28f * left, length, 1f);
        }
    }

    /// <summary>Ghost boomerang: on the way back to its owner, walls aren't there.</summary>
    internal static class GhostBoomerang
    {
        private static readonly HashSet<Disc> inside = new HashSet<Disc>();

        /// <summary>Before the boomerang moves. Returns the layers it normally bumps into, null if it isn't a ghost.</summary>
        public static LayerMask? Start(Disc disc)
        {
            var owner = disc.DiscOwner;
            if (owner == null || disc.movement == Projectile.Movement.Squished || !BoomerogueMod.Instance.Mode.Run.HeroOf(owner).Has(TalentKind.GhostBoomerang))
            {
                inside.Remove(disc);
                return null;
            }
            bool called = disc.movement == Projectile.Movement.Returning || owner.retrieveCharge > 0f;
            bool inWall = Physics2D.OverlapCircle(disc.transform.position, Projectile.projectileColliderRadius, disc.obstacleLayer);
            if (!called && !(inWall && inside.Contains(disc))) { inside.Remove(disc); return null; }
            if (inWall && inside.Add(disc)) Game.Particles.PlayPFX(PFXType.CloudPuffMini, disc.transform.position + Vector3.back * 1.5f, Talents.Color);
            else if (!inWall) inside.Remove(disc);
            // Let go in the middle of a wall: it still has to come out of it.
            if (inWall && disc.velocity.magnitude < 14f) disc.velocity = (owner.transform.position - disc.transform.position).normalized * 14f;
            var normal = disc.obstacleLayer;
            disc.obstacleLayer = 0;
            return normal;
        }
    }
}
