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
            Before(typeof(Level), "Init", nameof(BeforeLevelInit));
            Before(typeof(Player), "Die", nameof(BeforeDie));
            Before(typeof(HealthBar), "ShowPips", nameof(BeforeShowPips));
            After(typeof(RewiredController), "Update", nameof(AfterInput));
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
            Before(typeof(Disc), "MoveProjectile", nameof(BeforeMoveDisc));
            After(typeof(Disc), "MoveProjectile", nameof(AfterMoveDisc));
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
            __instance.numLivesLeft = Hero.SpareLives;
        }

        private static void BeforeLevelInit(Level __instance)
        {
            if (Run != null && Run.Kind == RoomKind.Hub) HubMap.Build(__instance);
        }

        private static void BeforeDie(Player __instance)
        {
            if (Run != null && Game.IsPlaying && __instance.actorState != Actor.ActorState.Dead) Run.HeroOf(__instance).BeforeDeath();
        }

        /// <summary>The game's own hearts over the characters don't mean anything here.</summary>
        private static bool BeforeShowPips() => Run == null;

        /// <summary>The buttons have just been read: some are for spells or conversations instead of the character.</summary>
        private static void AfterInput(RewiredController __instance)
        {
            if (Run == null || Room == null || !Game.IsPlaying) return;
            var input = __instance.playerInput;
            var player = __instance.GetComponent<Player>();
            if (player == null || Run.IsOut(player)) return;
            if (Room.Hub != null && Room.Hub.Listen(player))
            {
                input.inputMove = Vector2.zero;
                input.inputDash = input.inputAttack = input.inputThrow = input.inputThrowHeld = input.inputWave = false;
                return;
            }
            for (int i = 0; i < SpellBook.Slots; i++)
            {
                if (!BoomerogueMod.Instance.SpellKeys[i].WasPressed(player)) continue;
                // In the game the shoulder buttons dash too.
                input.inputDash = false;
                Run.HeroOf(player).Spells.Cast(i);
            }
        }

        /// <summary>Nobody wins by being the last one standing.</summary>
        private static bool BeforeCheckPlayersLeft(ref IEnumerator __result) => Run == null || Skip(ref __result);

        /// <summary>Everyone on the same side, without the game's teams: those would give everyone the same color.</summary>
        private static void AfterAreOpponents(Actor actor1, Actor actor2, ref bool __result)
        {
            if (Run != null && actor1 is Player && actor2 is Player) __result = false;
        }

        /// <summary>The players' own explosions only hurt monsters: with health that has to last the whole run, they'd be more of a trap than a power-up.</summary>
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

        /// <summary>"Ready, go!" only in the first room; elsewhere the name of the place, without stopping.</summary>
        private static bool BeforeRoundTitles(UIMenuRoundTitles __instance)
        {
            if (Run == null || Run.RoomNumber == 1) return true;
            string kind = Run.Kind.ToString().ToLowerInvariant();
            Mode.Hud.Announce(Hud.TitleOf(Run), Text.Get("intro." + kind));
            __instance.OnTitleSequenceComplete();
            return false;
        }

        private static void BeforeObstacleDamage(DestructableObstacle __instance)
        {
            if (Run != null && Room != null && __instance.hitsLeft == 1) Room.DropCoins(__instance.transform.position, UnityEngine.Random.Range(0, 3));
        }

        private static void BeforeMoveDisc(Disc __instance, out LayerMask? __state) => __state = Run == null ? null : GhostBoomerang.Start(__instance);

        private static void AfterMoveDisc(Disc __instance, LayerMask? __state)
        {
            if (__state != null) __instance.obstacleLayer = __state.Value;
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
