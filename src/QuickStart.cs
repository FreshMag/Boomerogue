using System.Collections;
using System.Linq;
using Smile.API;
using UnityEngine;

namespace Boomerogue
{
    /// <summary>
    /// From the main menu straight into the game, even alone: first the save, then the characters.
    /// The mode is also in the game's own list ("Mod modes"); from there too, the choices that don't matter here are skipped,
    /// and the save is the last one used.
    /// </summary>
    internal static class QuickStart
    {
        private const string DotName = "Boomerogue progress";
        private static bool active;

        private static bool IsChosen => GameModeSystem.Selected == BoomerogueMod.Instance.Mode;
        private static UIMenuLobby Lobby => (UIMenuLobby)Game.Menus.GetMenu(UIMenuBase.MenuType.Lobby);

        public static void Install(BoomerogueMod mod)
        {
            active = false;
            mod.Patches.Postfix(typeof(UIMenuLobby), "AreMoreBotsRequired", nameof(AfterAreMoreBotsRequired), handlerClass: typeof(QuickStart));
            mod.Patches.Prefix(typeof(UIMenuLobby), "UIResponse_Continue", nameof(BeforeContinue), handlerClass: typeof(QuickStart));
            mod.Patches.Prefix(typeof(UIMenuMatchSettings), "GoToNextSetting", nameof(BeforeNextSetting), handlerClass: typeof(QuickStart));
            mod.Patches.Postfix(typeof(UICharacterGridCell), "UpdateColors", nameof(AfterUpdateColors), handlerClass: typeof(QuickStart));
            mod.Events.MenuOpened += menu => { if (menu.MenuID == UIMenuBase.MenuType.Main) SetActive(false); };
        }

        public static void OpenLobby()
        {
            var main = Game.Menus.GetMenu(UIMenuBase.MenuType.Main) as UIMenuMain;
            if (main == null) return;
            main.UIResponse_Start();
            SetActive(true);
        }

        public static void SetActive(bool value)
        {
            active = value;
            if (Lobby == null || Lobby.characterGridCells == null) return;
            foreach (var cell in Lobby.characterGridCells) if (cell != null && cell.character != null) ShowDot(cell);
        }

        private static void AfterUpdateColors(UICharacterGridCell __instance) => ShowDot(__instance);

        /// <summary>A dot on the characters that don't start from scratch in this save.</summary>
        private static void ShowDot(UICharacterGridCell cell)
        {
            var dot = cell.container.Find(DotName);
            bool wanted = active && BoomerogueMod.Instance.Saves.Current.HasProgress(cell.currentCharacter.characterType);
            if (dot == null)
            {
                if (!wanted) return;
                var art = BoomerogueMod.Instance.Art;
                dot = Hud.Picture(cell.container, art.Dot, new Vector2(0, 1), new Vector2(14, -14), new Vector2(40, 40), new Color32(0x2E, 0x22, 0x3A, 0xFF)).transform;
                dot.name = DotName;
                Hud.Picture(dot, art.Dot, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(29, 29), Colors.Token);
            }
            dot.SetAsLastSibling();
            dot.gameObject.SetActive(wanted);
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
            Fight(Lobby);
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
