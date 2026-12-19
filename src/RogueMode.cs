using System.Linq;
using Smile.API;
using UnityEngine;

namespace Boomerogue
{
    /// <summary>
    /// The mode itself. Each room is a round of the game's deathmatch that nobody wins: the players are on the same side,
    /// and the next round starts when they take an exit.
    /// </summary>
    internal sealed class RogueMode : GameMode
    {
        public const int MaxPlayers = 4;
        private const int DashButton = 2, AttackButton = 3;

        private readonly BoomerogueMod mod;
        private int bestBefore;
        private float overTimer;
        private bool isOver, isLeaving;

        public RogueMode(BoomerogueMod mod) { this.mod = mod; }

        public override string Name => "name";
        public override string Description => "description";

        /// <summary>Null when this mode isn't being played.</summary>
        public Run Run { get; private set; }
        public Room Room { get; private set; }
        public Hud Hud { get; private set; }

        public override void ConfigureRules(MatchSettings rules)
        {
            rules.playersHaveLives = mod.Hearts;
            rules.availablePowerups = PowerupType.None;
            rules.includeTutorial = false;
            rules.friendlyFire = false;
            rules.teamRevives = false;
            rules.autoBalance = false;
            rules.canThrowDiscs = true;
            rules.homingEnabled = true;
            rules.suddenDeathTime = -999f;
        }

        public override void OnMatchStart()
        {
            End();
            Hud = Hud.Create();
            NewRun();
        }

        private void NewRun()
        {
            bestBefore = mod.BestRoom;
            Run = new Run();
            isOver = isLeaving = false;
            overTimer = 0f;
        }

        public void End()
        {
            Room?.Destroy();
            Room = null;
            Run = null;
            if (Hud != null) Object.Destroy(Hud.gameObject);
            Hud = null;
        }

        public override void OnExit() => End();

        /// <summary>The map is loaded and the players are about to appear.</summary>
        public void PrepareRoom()
        {
            Room?.Destroy();
            Room = null;
            isLeaving = false;
            Room = new Room(Run);
            Hud.HideGameOver();
            foreach (var player in Game.Players)
            {
                if (Run.IsOut(player))
                {
                    player.actorState = Actor.ActorState.Dead;
                    player.DisableColliders();
                    player.gameObject.SetActive(false);
                    continue;
                }
                var spot = Room.SpotFor(player);
                player.transform.position = new Vector3(spot.x, spot.y, Actor.zPos);
                player.interpolatedTransform.ForgetPreviousTransforms();
            }
        }

        public override void OnUpdate()
        {
            if (Run == null || Room == null || isLeaving) return;
            // The game counts the lives; here they're kept for the next room.
            foreach (var player in Game.Players) Run.SetHearts(player, player.numLivesLeft);
            if (isOver) { GameOver(); return; }
            if (Game.Players.All(p => Run.IsOut(p) && !p.IsAlive()))
            {
                overTimer += Time.unscaledDeltaTime;
                if (overTimer < 1.6f) return;
                isOver = true;
                overTimer = 0f;
                mod.Audio.PlayGameSound("event:/music/sting_victory");
                Hud.ShowGameOver(Run, Run.RoomNumber > bestBefore && Run.RoomNumber > 1);
                return;
            }
            Room.Update();
            if (Room.Taken == null) return;
            BoomerogueMod.Sound("ui/submit");
            Run.Advance(Room.Taken.Leads, Room.Taken.Direction);
            NextRound();
        }

        private void NextRound()
        {
            // The round goes on while the screen closes.
            isLeaving = true;
            Game.Manager.StartCoroutine(Game.Manager.SkipToNextLevel());
        }

        private void GameOver()
        {
            // A moment's pause, so that buttons still being pressed from the fight don't count.
            overTimer += Time.unscaledDeltaTime;
            if (overTimer < 0.8f) return;
            foreach (var player in Game.Players)
            {
                var buttons = player.GetComponent<RewiredController>()?.rewiredPlayer;
                if (buttons == null) continue;
                if (buttons.GetButtonDown(AttackButton)) { Retry(); return; }
                if (buttons.GetButtonDown(DashButton)) { Quit(); return; }
            }
        }

        private void Retry()
        {
            BoomerogueMod.Sound("ui/submit");
            NewRun();
            foreach (var player in Game.Players)
            {
                player.ClearPowerups();
                player.StopShield();
                player.numLivesLeft = Run.MaxHearts;
            }
            NextRound();
        }

        private void Quit()
        {
            BoomerogueMod.Sound("ui/back");
            isLeaving = true;
            Game.Menus.QuitMatch();
        }

        /// <summary>A fallen player bought back at the Merchant's.</summary>
        public void BringBack(Player player)
        {
            player.gameObject.SetActive(true);
            player.numLivesLeft = Run.HeartsOf(player);
            Game.Manager.RespawnPlayer(player, 0.1f);
        }

        /// <summary>The game's own hearts over a character's head, for a moment.</summary>
        public void ShowHearts(Player player)
        {
            var bar = Game.Manager.GetPlayerHealthBar(player);
            if (bar == null) return;
            bar.UpdatePips(player.numLivesLeft);
            bar.ShowPips();
            DG.Tweening.DOVirtual.DelayedCall(1.5f, () => { if (bar != null) bar.HidePips(0.2f); });
        }
    }
}
