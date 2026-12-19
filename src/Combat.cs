using System.Collections.Generic;
using Smile.API;
using UnityEngine;

namespace Boomerogue
{
    /// <summary>Something boomerangs, slashes and explosions can hit.</summary>
    internal interface ITarget
    {
        Vector2 Position { get; }
        float Radius { get; }
        bool IsHittable { get; }
        void Hit(Blow blow);
    }

    internal enum BlowKind { Disc, Melee, Punch, Explosion }

    internal sealed class Blow
    {
        public BlowKind Kind;
        public int Damage = 1;
        public Vector2 Direction;
        public Player By;
        public Disc Disc;
        public bool Fire, Ice;
    }

    /// <summary>
    /// Finds out what the players hit. Monsters aren't characters of the game, so its own collisions ignore them:
    /// each frame the path of every boomerang is compared with the position of every target.
    /// </summary>
    internal sealed class Combat
    {
        private readonly Dictionary<Disc, Vector2> lastPositions = new Dictionary<Disc, Vector2>();
        private readonly Dictionary<(object, ITarget), float> lastHits = new Dictionary<(object, ITarget), float>();
        private readonly List<Disc> gone = new List<Disc>();

        public void Update(List<ITarget> targets)
        {
            Discs(targets);
            Melee(targets);
            Explosions(targets);
        }

        private void Discs(List<ITarget> targets)
        {
            var discs = Game.Manager.activeDiscs;
            gone.Clear();
            foreach (var disc in lastPositions.Keys) if (disc == null || !discs.Contains(disc)) gone.Add(disc);
            foreach (var disc in gone) lastPositions.Remove(disc);

            for (int d = discs.Count - 1; d >= 0; d--)
            {
                if (d >= discs.Count) continue;
                var disc = discs[d];
                if (disc == null || !disc.gameObject.activeInHierarchy) continue;
                Vector2 now = disc.transform.position;
                // A long jump is a teleport, not a path.
                if (!lastPositions.TryGetValue(disc, out var before) || (now - before).sqrMagnitude > 64f) before = now;
                lastPositions[disc] = now;
                if (disc.movement == Projectile.Movement.Dropped || disc.movement == Projectile.Movement.Squished || disc.DiscOwner == null) continue;
                for (int t = targets.Count - 1; t >= 0; t--)
                {
                    var target = targets[t];
                    if (!target.IsHittable) continue;
                    if (DistanceToPath(target.Position, before, now) > target.Radius + Projectile.projectileColliderRadius + 0.15f) continue;
                    if (!IsNew(disc, target, 0.4f)) continue;
                    var direction = disc.velocity.sqrMagnitude > 0.1f ? disc.velocity.normalized : (target.Position - now).normalized;
                    target.Hit(new Blow
                    {
                        Kind = BlowKind.Disc, Direction = direction, By = disc.DiscOwner, Disc = disc,
                        Fire = disc.discPowerup.HasPowerup(PowerupType.FireDisc), Ice = disc.discPowerup.HasPowerup(PowerupType.SlimeDisc),
                    });
                    // Explosive boomerangs go off on contact, like when they hit a player.
                    if (disc.grenadeInstance != null && disc.grenadeInstance.gameObject.activeSelf) disc.grenadeInstance.explosiveTimer = 0f;
                }
            }
        }

        private void Melee(List<ITarget> targets)
        {
            foreach (var player in Game.Players)
            {
                if (player == null || !player.IsAlive()) continue;
                bool slash = player.IsAttacking, punch = !slash && player.isLunging && player.HasDiscs == 0;
                if (!slash && !punch) continue;
                Vector2 position = player.transform.position, forward = player.transform.up;
                for (int t = targets.Count - 1; t >= 0; t--)
                {
                    var target = targets[t];
                    if (!target.IsHittable) continue;
                    var way = target.Position - position;
                    if (way.magnitude > target.Radius + (slash ? 2.4f : 1.5f) || Vector2.Dot(way.normalized, forward) < 0.25f) continue;
                    if (!IsNew(player, target, 0.35f)) continue;
                    target.Hit(new Blow
                    {
                        Kind = slash ? BlowKind.Melee : BlowKind.Punch, Damage = slash ? 1 : 0, Direction = way.normalized, By = player,
                        Fire = slash && player.Has(PowerupType.FireDisc), Ice = slash && player.Has(PowerupType.SlimeDisc),
                    });
                }
            }
        }

        private void Explosions(List<ITarget> targets)
        {
            foreach (var thing in Game.Manager.activeExplosives)
            {
                var explosion = thing != null && thing.activeInHierarchy ? thing.GetComponent<Explosion>() : null;
                if (explosion == null || !explosion.explosionCollider.enabled) continue;
                Vector2 center = explosion.transform.position;
                bool ice = explosion.CompareTag("ExplosionFreeze");
                for (int t = targets.Count - 1; t >= 0; t--)
                {
                    var target = targets[t];
                    if (!target.IsHittable || (target.Position - center).magnitude > target.Radius + explosion.radius) continue;
                    if (!IsNew(explosion, target, 1.5f)) continue;
                    target.Hit(new Blow
                    {
                        Kind = BlowKind.Explosion, Damage = ice ? 1 : 2, Direction = (target.Position - center).normalized,
                        By = explosion.owner, Fire = explosion.isFireExplosion, Ice = ice,
                    });
                }
            }
        }

        private bool IsNew(object source, ITarget target, float pause)
        {
            var key = (source, target);
            if (lastHits.TryGetValue(key, out float last) && Time.time - last < pause) return false;
            lastHits[key] = Time.time;
            return true;
        }

        private static float DistanceToPath(Vector2 p, Vector2 a, Vector2 b)
        {
            var path = b - a;
            float t = path.sqrMagnitude < 1e-6f ? 0f : Mathf.Clamp01(Vector2.Dot(p - a, path) / path.sqrMagnitude);
            return (a + path * t - p).magnitude;
        }

        /// <summary>A monster got a player: the shield goes first, then a heart. Returns false if the player dodged it.</summary>
        public static bool Hurt(Player player, Vector2 direction, bool squash = false)
        {
            if (!player.IsAlive() || player.IsDashing || player.IsInvulnerable || player.isSpawningIn || !Game.IsPlaying) return false;
            if (player.IsShielded)
            {
                player.ShieldTakesDamage();
                player.StartPushback(direction * 1.2f, 0.2f, 0.15f);
                return true;
            }
            // With themselves as the killer, the game takes one life and lets them come back if any are left.
            player.SetKiller(player);
            if (!player.IsFrozen && !squash) player.character.Slice(-direction);
            player.Die(squash ? Actor.DeathType.squished : Actor.DeathType.melee);
            return true;
        }
    }
}
