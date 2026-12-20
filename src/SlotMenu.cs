using System.Collections;
using System.Linq;
using Smile.API;
using Smile.UI;
using UnityEngine;
using UnityEngine.UI;

namespace Boomerogue
{
    /// <summary>The page that opens from the main menu: which of the three saves to play.</summary>
    internal sealed class SlotMenu
    {
        private readonly BoomerogueMod mod;
        private readonly ModPageHandle page, deletePage;
        private int toConfirm = -1;

        private Saves Saves => mod.Saves;

        public SlotMenu(BoomerogueMod mod)
        {
            this.mod = mod;
            page = mod.UI.AddPage("slots", Build, inMainMenu: false);
            deletePage = mod.UI.AddPage("slots.delete", BuildDelete, inMainMenu: false);
        }

        public void Open() => page.Open();

        private void Build(PageBuilder builder)
        {
            builder.Header("slots");
            for (int i = 0; i < Saves.Count; i++)
            {
                int slot = i;
                var save = Saves[i];
                builder.Button(Text.Get("slots.name", i + 1), Text.Get(save == null ? "slots.new" : "slots.continue"), () => Choose(slot));
                if (save == null) builder.Help("slots.empty");
                else
                {
                    builder.Help(Describe(save));
                    ShowCharacters(builder.content, save);
                }
            }
            if (!Enumerable.Range(0, Saves.Count).Any(i => Saves[i] != null)) return;
            builder.Section("slots.manage");
            builder.Button("slots.delete", "slots.delete.open", () => { toConfirm = -1; deletePage.Open(); });
        }

        private static string Describe(SaveSlot save) =>
            save.Runs == 0 ? Text.Get("slots.fresh") : Text.Get("slots.info", Mathf.Max(1, save.BestRoom), save.Runs);

        /// <summary>The faces of those who have made some progress.</summary>
        private static void ShowCharacters(Transform content, SaveSlot save)
        {
            var faces = Game.Manager.characters.Where(c => c != null && save.HasProgress(c.characterType)).Select(c => c.lobbySpriteIdle).Where(s => s != null).Distinct().ToList();
            if (faces.Count == 0) return;
            var row = Hud.Box(content, "Characters", new Vector2(0, 1), new Vector2(0, 1), Vector2.zero, new Vector2(1660, 84));
            var size = row.gameObject.AddComponent<LayoutElement>();
            size.minHeight = size.preferredHeight = 84f;
            float step = Mathf.Min(84f, 860f / faces.Count);
            for (int i = 0; i < faces.Count; i++)
            {
                var face = Hud.Picture(row, faces[i], new Vector2(0, 0.5f), new Vector2(800f + i * step, 0), new Vector2(78, 78));
                face.preserveAspect = true;
            }
        }

        private void BuildDelete(PageBuilder builder)
        {
            builder.Header("slots.delete");
            builder.Text("slots.delete.help");
            for (int i = 0; i < Saves.Count; i++)
            {
                int slot = i;
                if (Saves[i] == null) continue;
                builder.Button(Text.Get("slots.name", i + 1), Text.Get(toConfirm == i ? "slots.delete.sure" : "slots.delete.button"), () =>
                {
                    if (toConfirm == slot) { Saves.Delete(slot); toConfirm = -1; }
                    else toConfirm = slot;
                    deletePage.Page.Refresh();
                });
                builder.Help(Describe(Saves[i]));
            }
        }

        private void Choose(int slot)
        {
            Saves.Choose(slot);
            page.Close();
            Game.Manager.StartCoroutine(ThenLobby());
        }

        /// <summary>Once the page is gone, so that the lobby finds the main menu as it expects it.</summary>
        private IEnumerator ThenLobby()
        {
            yield return null;
            while (page.IsOpen) yield return null;
            QuickStart.OpenLobby();
        }
    }
}
