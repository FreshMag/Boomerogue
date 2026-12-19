using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Smile.API;
using UnityEngine;

namespace Boomerogue
{
    /// <summary>
    /// Where the mode steps into the game. Except for the lobby, every hook leaves the game alone unless a run is on.
    /// </summary>
    internal static class Hooks
    {
        private static RogueMode Mode => BoomerogueMod.Instance.Mode;
        private static Run Run => Mode.Run;
        private static Room Room => Mode.Room;

        public static void Install(BoomerogueMod mod)
        {
            void Before(Type type, string method, string handler, Type[] arguments = null) => mod.Patches.Prefix(type, method, handler, arguments, typeof(Hooks));
            void After(Type type, string method, string handler, Type[] arguments = null) => mod.Patches.Postfix(type, method, handler, arguments, typeof(Hooks));

            Before(typeof(GameManager), "CreatePlayer", nameof(BeforeCreatePlayer));
            Before(typeof(LevelManager), "LoadNewLevel", nameof(BeforeLoadLevel));
            Before(typeof(GameManager), "StartRound", nameof(BeforeStartRound));
            Before(typeof(GameManager), "SpawnPlayer", nameof(BeforeSpawnPlayer));
            Before(typeof(Player), "Go", nameof(BeforeGo));
            After(typeof(Player), "Init", nameof(AfterInit), new[] { typeof(int), typeof(bool), typeof(bool), typeof(bool) });
            Before(typeof(GameManager), "CheckPlayersLeftStanding", nameof(BeforeCheckPlayersLeft));
            After(typeof(GameManager), "AreOpponents", nameof(AfterAreOpponents), new[] { typeof(Actor), typeof(Actor) });
            Before(typeof(Actor), "OnDamageColliderStay", nameof(BeforeStay));
            Before(typeof(Player), "OnShieldColliderStay", nameof(BeforeStay));
            After(typeof(GameManager), "OpponentsLeftStandingNow", nameof(AfterOpponentsLeft));
            After(typeof(LevelManager), "FindRandomPlayerRespawnPoint", nameof(AfterFindRespawnPoint));
            Before(typeof(UIMenuRoundTitles), "ShowRoundTitles", nameof(BeforeRoundTitles));
            Before(typeof(DestructableObstacle), "TakeDamage", nameof(BeforeObstacleDamage));
            After(typeof(Disc), "ApplyHoming", nameof(AfterHoming));
            QuickStart.Install(mod);
        }

        private static bool BeforeCreatePlayer(UILobbyPlayer lobbyPlayer) =>
            Run == null || (lobbyPlayer.playerType == PlayerType.Human && Game.Manager.players.Count < RogueMode.MaxPlayers);

        /// <summary>The next map is the one chosen by the run, whatever the playlist says.</summary>
        private static void BeforeLoadLevel(LevelManager __instance)
        {
            if (Run == null) return;
            __instance.matchPlaylist = new List<LevelAsset> { Run.Map };
            // At 1 the game would stop to show the instructions.
            if (__instance.matchIndex < 2) __instance.matchIndex = 2;
            foreach (var player in Game.Players)
            {
                player.gameObject.SetActive(true);
                player.maxActivePowerups = 99;
            }
        }

        private static void BeforeStartRound()
        {
            if (Run != null) Mode.PrepareRoom();
        }

        private static bool BeforeSpawnPlayer(Player player, ref IEnumerator __result) => Run == null || !Run.IsOut(player) || Skip(ref __result);
        private static bool BeforeGo(Player __instance) => Run == null || !Run.IsOut(__instance);

        /// <summary>The game gives everyone all their lives back at every round.</summary>
        private static void AfterInit(Player __instance, bool respawn)
        {
            if (Run == null || respawn) return;
            __instance.numLivesLeft = Run.HeartsOf(__instance);
            var bar = Game.Manager.GetPlayerHealthBar(__instance);
            if (bar != null) bar.UpdatePips(__instance.numLivesLeft);
        }

        /// <summary>Nobody wins by being the last one standing.</summary>
        private static bool BeforeCheckPlayersLeft(ref IEnumerator __result) => Run == null || Skip(ref __result);

        /// <summary>Everyone on the same side, without the game's teams: those would give everyone the same color.</summary>
        private static void AfterAreOpponents(Actor actor1, Actor actor2, ref bool __result)
        {
            if (Run != null && actor1 is Player && actor2 is Player) __result = false;
        }

        /// <summary>The players' own explosions only hurt monsters: with three hearts each, they'd be more of a trap than a power-up.</summary>
        private static bool BeforeStay(Collider2D collider) =>
            Run == null || !(collider.CompareTag("Explosion") || collider.CompareTag("ExplosionFire") || collider.CompareTag("ExplosionFreeze"));

        private static void AfterOpponentsLeft(ref int __result)
        {
            if (Run != null && __result < 2) __result = 2;
        }

        private static bool Skip(ref IEnumerator result)
        {
            result = Enumerable.Empty<object>().GetEnumerator();
            return false;
        }

        private static void AfterFindRespawnPoint(ref Vector3 __result)
        {
            if (Run == null || Room == null) return;
            var spot = Room.RespawnPoint();
            __result = new Vector3(spot.x, spot.y, __result.z);
        }

        /// <summary>"Ready, go!" only in the first room; then the name of the room, without stopping.</summary>
        private static bool BeforeRoundTitles(UIMenuRoundTitles __instance)
        {
            if (Run == null || Run.RoomNumber == 1) return true;
            string kind = Run.Kind.ToString().ToLowerInvariant();
            Mode.Hud.Announce(Run.Kind == RoomKind.Merchant ? Text.Get("merchant") : Text.Get("room", Run.RoomNumber), Text.Get("intro." + kind));
            __instance.OnTitleSequenceComplete();
            return false;
        }

        private static void BeforeObstacleDamage(DestructableObstacle __instance)
        {
            if (Run != null && Room != null && __instance.hitsLeft == 1) Room.DropCoins(__instance.transform.position, UnityEngine.Random.Range(0, 3));
        }

        /// <summary>Boomerangs curve a little toward monsters too, like they do toward opponents.</summary>
        private static void AfterHoming(Disc __instance)
        {
            if (Run == null || Room == null || !__instance.canHome) return;
            Vector2 position = __instance.transform.position, way = Vector2.zero;
            float nearest = __instance.homingRadius;
            foreach (var monster in Room.Monsters)
            {
                var toMonster = monster.Position - position;
                if (!monster.IsHittable || toMonster.magnitude >= nearest || Vector2.Dot(toMonster.normalized, __instance.velocity.normalized) < 0.75f) continue;
                nearest = toMonster.magnitude;
                way = toMonster;
            }
            if (way == Vector2.zero || Physics2D.Raycast(position, way.normalized, way.magnitude, 1 << Layer.Obstacle)) return;
            float speed = __instance.velocity.magnitude;
            var push = VectorExt.AddForce(way.normalized * __instance.throwSpeed * (1.25f + __instance.aimPower * 3f), ForceMode2D.Force, __instance.mass);
            __instance.velocity = Vector2.ClampMagnitude(__instance.velocity + (Vector2)push * __instance.timeScaler, speed);
        }
    }
}
