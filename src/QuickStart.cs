using System.Collections;
using System.Linq;
using Smile.API;
using UnityEngine;

namespace Boomerogue
{
    /// <summary>
    /// The button in the main menu: from the lobby straight into the game, even alone.
    /// The mode is also in the game's own list ("Mod modes"); from there too, the choices that don't matter here are skipped.
    /// </summary>
    internal static class QuickStart
    {
        private static bool active;

        private static bool IsChosen => GameModeSystem.Selected == BoomerogueMod.Instance.Mode;

        public static void Install(BoomerogueMod mod)
        {
            active = false;
            mod.Patches.Postfix(typeof(UIMenuLobby), "AreMoreBotsRequired", nameof(AfterAreMoreBotsRequired), handlerClass: typeof(QuickStart));
            mod.Patches.Prefix(typeof(UIMenuLobby), "UIResponse_Continue", nameof(BeforeContinue), handlerClass: typeof(QuickStart));
            mod.Patches.Prefix(typeof(UIMenuMatchSettings), "GoToNextSetting", nameof(BeforeNextSetting), handlerClass: typeof(QuickStart));
            mod.Events.MenuOpened += menu => { if (menu.MenuID == UIMenuBase.MenuType.Main) active = false; };
        }

        public static void Open()
        {
            var main = Game.Menus.GetMenu(UIMenuBase.MenuType.Main) as UIMenuMain;
            if (main == null) return;
            main.UIResponse_Start();
            active = true;
        }

        private static void AfterAreMoreBotsRequired(UIMenuLobby __instance, ref bool __result)
        {
            if (active && __instance.uiPlayers.Any(p => p.readyState == UILobbyPlayer.ReadyState.Ready && p.playerType == PlayerType.Human)) __result = false;
        }

        private static bool BeforeContinue(UIMenuLobby __instance, ref IEnumerator __result)
        {
            if (!active) return true;
            __result = Start(__instance);
            return false;
        }

        private static IEnumerator Start(UIMenuLobby lobby)
        {
            yield return new WaitForSecondsRealtime(0.25f);
            active = false;
            GameModeSystem.Select(BoomerogueMod.Instance.Mode);
            Fight(lobby);
        }

        private static bool BeforeNextSetting()
        {
            if (!IsChosen) return true;
            Fight((UIMenuLobby)Game.Menus.GetMenu(UIMenuBase.MenuType.Lobby));
            return false;
        }

        private static void Fight(UIMenuLobby lobby)
        {
            Game.Settings.numBots = 0;
            Game.Settings.numPlayers = Mathf.Min(RogueMode.MaxPlayers, lobby.GetNumHumanUIPlayers());
            ((UIMenuMatchSettings)Game.Menus.GetMenu(UIMenuBase.MenuType.MatchSettings)).UIResponse_Fight();
        }
    }
}
