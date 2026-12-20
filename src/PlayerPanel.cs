using System.Collections.Generic;
using Smile.API;
using Smile.UI;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Boomerogue
{
    /// <summary>A player's corner of the screen: face, health and shield in numbers, the two spells and the tokens.</summary>
    internal sealed class PlayerPanel
    {
        public const float Width = 420f, Height = 104f;
        private const float BarWidth = 186f, BarHeight = 40f;

        private readonly Image face, health, trail, shield, shieldBack;
        private readonly TextMeshProUGUI healthText, shieldText, tokens;
        private readonly SpellIcon[] spells = new SpellIcon[SpellBook.Slots];
        private float shown = -1f, shownTrail, keysTimer;

        public RectTransform Root { get; }
        /// <summary>For the dots of the game over panel.</summary>
        public Color Color { get; private set; } = Color.white;

        private static Art Art => BoomerogueMod.Instance.Art;

        public PlayerPanel(Transform parent)
        {
            Root = Hud.Box(parent, "Player", new Vector2(0.5f, 0), new Vector2(0.5f, 0), Vector2.zero, Vector2.zero);
            var left = new Vector2(0, 0.5f);
            var back = Hud.Picture(Root, MenuKit.RoundedBox, left, new Vector2(Width / 2f, 0), new Vector2(Width, Height), Hud.Ink(0.78f));
            back.type = Image.Type.Sliced;
            face = Hud.Picture(Root, null, left, new Vector2(48, 10), new Vector2(76, 76));
            face.preserveAspect = true;

            Image Bar(float y, float height, float width, Color color)
            {
                var bar = Hud.Picture(Root, Art.Square, left, new Vector2(94, y), new Vector2(width, height), color);
                bar.rectTransform.pivot = left;
                return bar;
            }
            Bar(14, BarHeight, BarWidth, new Color(0.07f, 0.04f, 0.1f, 1f));
            trail = Bar(14, BarHeight - 8f, BarWidth - 8f, new Color(1f, 0.93f, 0.8f, 1f));
            health = Bar(14, BarHeight - 8f, BarWidth - 8f, Color.white);
            trail.rectTransform.anchoredPosition += new Vector2(4, 0);
            health.rectTransform.anchoredPosition += new Vector2(4, 0);
            healthText = Hud.Words(Root, 27, left, new Vector2(94 + BarWidth / 2f, 14), TextAlignmentOptions.Center, Color.white);
            shieldBack = Bar(-25, 24, BarWidth, new Color(0.07f, 0.04f, 0.1f, 1f));
            shield = Bar(-25, 18, BarWidth - 6f, Colors.Shield);
            shield.rectTransform.anchoredPosition += new Vector2(3, 0);
            shieldText = Hud.Words(Root, 19, left, new Vector2(94 + BarWidth / 2f, -25), TextAlignmentOptions.Center, Color.white);
            foreach (var words in new[] { healthText, shieldText }) { words.outlineWidth = 0.22f; words.outlineColor = new Color32(0x2E, 0x22, 0x3A, 0xFF); }

            Hud.Picture(Root, Art.Icon("token"), left, new Vector2(28, -36), new Vector2(34, 34));
            tokens = Hud.Words(Root, 25, left, new Vector2(48, -36), TextAlignmentOptions.Left, Colors.Token);
            for (int i = 0; i < spells.Length; i++) spells[i] = new SpellIcon(Root, 322f + i * 64f, i == 0 ? 60f : 52f);
        }

        public void Show(Hero hero, float dt)
        {
            var player = hero.Player;
            // Sliced or burnt characters change color.
            if (player.IsAlive()) Color = player.GetColor();
            face.sprite = hero.IsOut ? player.character.lobbySpriteIdle : player.character.lobbySpriteHappy ?? player.character.lobbySpriteIdle;
            face.color = hero.IsOut ? new Color(0.35f, 0.3f, 0.4f, 0.8f) : Color.white;

            float part = (float)hero.Health / hero.MaxHealth;
            shown = shown < 0f ? part : Mathf.MoveTowards(shown, part, dt * 4f);
            // What has just been lost stays visible for a moment.
            shownTrail = Mathf.Max(shown, Mathf.MoveTowards(shownTrail, shown, dt * 0.5f));
            health.rectTransform.sizeDelta = new Vector2((BarWidth - 8f) * shown, BarHeight - 8f);
            trail.rectTransform.sizeDelta = new Vector2((BarWidth - 8f) * shownTrail, BarHeight - 8f);
            Color good = new Color32(0x62, 0xC4, 0x5C, 0xFF), low = new Color32(0xF2, 0xA0, 0x2E, 0xFF);
            health.color = part > 0.6f ? good : part > 0.3f ? Color.Lerp(low, good, (part - 0.3f) / 0.3f) : Color.Lerp(Colors.Red, low, 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 8f));
            healthText.text = hero.Health + " / " + hero.MaxHealth;

            bool hasShield = hero.MaxShield > 0;
            shield.enabled = shieldBack.enabled = shieldText.enabled = hasShield;
            if (hasShield)
            {
                shield.rectTransform.sizeDelta = new Vector2((BarWidth - 6f) * hero.Shield / hero.MaxShield, 18f);
                shieldText.text = hero.Shield + " / " + hero.MaxShield;
            }
            tokens.text = hero.Save.Tokens.ToString();

            keysTimer -= dt;
            for (int i = 0; i < spells.Length; i++)
            {
                if (keysTimer <= 0f) spells[i].ShowKey(KeyName(player, BoomerogueMod.Instance.SpellKeys[i]));
                spells[i].Show(hero.Spells, i, hero.IsOut, dt);
            }
            if (keysTimer <= 0f) keysTimer = 1f;
        }

        /// <summary>The key as this player sees it: theirs of the two keyboard layouts, or the gamepad's button.</summary>
        private static string KeyName(Player player, KeyBind key)
        {
            var controllers = player.playerInput.rewiredController.rewiredPlayer.controllers;
            if (controllers.joystickCount > 0) return ModKeys.NameOf(key.Gamepad.Value);
            bool second = KeyBind.Uses(controllers, SettingsManager.Rewired_MapID_Keyboard_Two) && !KeyBind.Uses(controllers, SettingsManager.Rewired_MapID_Keyboard_One);
            return ModKeys.NameOf(second ? key.KeyboardTwo.Value : key.KeyboardOne.Value);
        }

        /// <summary>A spell with a shade that goes away clockwise while it recharges.</summary>
        private sealed class SpellIcon
        {
            private readonly RectTransform root;
            private readonly Image back, icon, shade;
            private readonly TextMeshProUGUI seconds, key;
            private float pop;
            private bool wasReady = true;

            public SpellIcon(Transform parent, float x, float size)
            {
                root = Hud.Box(parent, "Spell", new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(x, 12), new Vector2(size, size));
                var middle = new Vector2(0.5f, 0.5f);
                back = Hud.Picture(root, Art.Dot, middle, Vector2.zero, Vector2.one * size, Color.white);
                icon = Hud.Picture(root, null, middle, Vector2.zero, Vector2.one * size * 0.84f);
                shade = Hud.Picture(root, Art.Dot, middle, Vector2.zero, Vector2.one * size, new Color(0.1f, 0.06f, 0.15f, 0.78f));
                shade.type = Image.Type.Filled;
                shade.fillMethod = Image.FillMethod.Radial360;
                shade.fillOrigin = (int)Image.Origin360.Top;
                shade.fillClockwise = false;
                seconds = Hud.Words(root, 28, middle, Vector2.zero, TextAlignmentOptions.Center, Color.white);
                key = Hud.Words(parent, 20, new Vector2(0, 0.5f), new Vector2(x, -35), TextAlignmentOptions.Center, Hud.Cream);
            }

            public void ShowKey(string name) => key.text = name;

            public void Show(SpellBook spells, int slot, bool isOut, float dt)
            {
                var spell = spells[slot];
                icon.enabled = key.enabled = spell != null;
                if (spell == null)
                {
                    shade.fillAmount = 0f;
                    seconds.text = "";
                    back.color = new Color(1f, 1f, 1f, 0.12f);
                    root.localScale = Vector3.one;
                    wasReady = true;
                    return;
                }
                float wait = spells.Wait(slot);
                icon.sprite = Spell.All[spell.Value].Icon;
                shade.fillAmount = isOut ? 1f : wait / SpellBook.Recharge(spell.Value, slot);
                seconds.text = wait > 0f && !isOut ? Mathf.CeilToInt(wait).ToString() : "";
                back.color = wait > 0f || isOut ? new Color(0.6f, 0.56f, 0.68f) : new Color(1f, 0.93f, 0.7f);
                if (wait <= 0f && !wasReady) pop = 1f;
                wasReady = wait <= 0f;
                pop = Mathf.MoveTowards(pop, 0f, dt * 3f);
                root.localScale = Vector3.one * (1f + 0.35f * pop);
            }
        }
    }

    /// <summary>What somebody in the Hub offers to a player, above that player's panel.</summary>
    internal sealed class TalkPanel
    {
        private const float RowHeight = 66f, Top = 112f, Bottom = 46f;
        private readonly RectTransform root;
        private readonly TextMeshProUGUI tokens;
        private readonly Row[] rows;
        private float shake, age;
        private int shaken, selected;

        private sealed class Row
        {
            public RectTransform Root;
            public Image Back, Icon, Token;
            public TextMeshProUGUI Name, Detail, Price, Note;
        }

        private static Color Dark => Hud.Ink(1f);

        public TalkPanel(Transform place, Keeper keeper, int count)
        {
            float height = Top + count * RowHeight + Bottom, width = PlayerPanel.Width;
            root = Hud.Box(place, "Talk", new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(width / 2f, PlayerPanel.Height / 2f + 12f), new Vector2(width, height));
            root.pivot = new Vector2(0.5f, 0f);
            Vector2 top = new Vector2(0.5f, 1f), left = new Vector2(0, 1f), right = new Vector2(1, 1f);
            var back = Hud.Picture(root, MenuKit.RoundedBox, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(width, height), Hud.Cream);
            back.type = Image.Type.Sliced;
            var head = Hud.Picture(root, MenuKit.RoundedBox, top, new Vector2(0, -30), new Vector2(width, 60), Color.Lerp(keeper.Color, Dark, 0.25f));
            head.type = Image.Type.Sliced;
            Hud.Picture(root, keeper.Icon, left, new Vector2(44, -26), new Vector2(92, 92));
            var name = Hud.Words(root, 29, left, new Vector2(94, -30), TextAlignmentOptions.Left, Color.white);
            name.rectTransform.sizeDelta = new Vector2(width - 94 - 100, 44);
            name.enableAutoSizing = true;
            name.fontSizeMax = 29;
            name.text = keeper.Name;
            Hud.Picture(root, Art.Icon("token"), right, new Vector2(-74, -30), new Vector2(42, 42));
            tokens = Hud.Words(root, 30, right, new Vector2(-50, -30), TextAlignmentOptions.Left, Color.white);
            var line = Hud.Words(root, 20, top, new Vector2(34, -86), TextAlignmentOptions.Center, Hud.Ink(0.75f));
            line.rectTransform.sizeDelta = new Vector2(width - 100, 46);
            line.enableWordWrapping = true;
            line.enableAutoSizing = true;
            line.fontSizeMin = 14;
            line.fontSizeMax = 20;
            line.text = keeper.Line;
            var help = Hud.Words(root, 20, new Vector2(0.5f, 0f), new Vector2(0, 22), TextAlignmentOptions.Center, Hud.Ink(0.6f));
            help.text = keeper.Keys;

            rows = new Row[count];
            for (int i = 0; i < count; i++)
            {
                var row = rows[i] = new Row { Root = Hud.Box(root, "Row", top, top, new Vector2(0, -Top - RowHeight * (i + 0.5f)), new Vector2(width - 20, RowHeight - 6)) };
                Vector2 start = new Vector2(0, 0.5f), end = new Vector2(1, 0.5f);
                row.Back = Hud.Picture(row.Root, MenuKit.RoundedBox, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(width - 20, RowHeight - 6), Color.white);
                row.Back.type = Image.Type.Sliced;
                row.Icon = Hud.Picture(row.Root, null, start, new Vector2(34, 0), new Vector2(50, 50));
                row.Icon.preserveAspect = true;
                row.Name = Hud.Words(row.Root, 24, start, new Vector2(66, 12), TextAlignmentOptions.Left, Dark);
                row.Detail = Hud.Words(row.Root, 18, start, new Vector2(66, -14), TextAlignmentOptions.Left, Hud.Ink(0.75f));
                row.Detail.enableWordWrapping = row.Detail.enableAutoSizing = true;
                row.Detail.fontSizeMin = 10;
                row.Token = Hud.Picture(row.Root, Art.Icon("token"), end, new Vector2(-62, 0), new Vector2(38, 38));
                row.Price = Hud.Words(row.Root, 28, end, new Vector2(-40, 0), TextAlignmentOptions.Left, Dark);
                row.Note = Hud.Words(row.Root, 20, end, new Vector2(-52, 0), TextAlignmentOptions.Center, new Color32(0x2F, 0x8F, 0x4E, 0xFF));
            }
        }

        private static Art Art => BoomerogueMod.Instance.Art;

        public void Show(List<Keeper.Offer> offers, int selected, int money)
        {
            this.selected = selected;
            tokens.text = money.ToString();
            for (int i = 0; i < rows.Length; i++)
            {
                var row = rows[i];
                var offer = offers[i];
                bool forSale = offer.Price != null, costs = forSale && offer.Price > 0, affordable = forSale && money >= offer.Price;
                row.Back.color = i == selected ? new Color32(0xFF, 0xD9, 0x6B, 0xFF) : new Color32(0xF1, 0xE0, 0xBD, 0xFF);
                row.Icon.sprite = offer.Icon;
                row.Icon.enabled = offer.Icon != null;
                row.Name.text = offer.Name;
                // Longer explanations use the second line of the detail instead of going over the price.
                row.Detail.text = offer.Detail;
                // Those with something to choose have their note beside the name, and more room below.
                row.Detail.rectTransform.sizeDelta = new Vector2(PlayerPanel.Width - (offer.IsSlot ? 96 : 130), offer.IsSlot ? 36 : 25);
                row.Detail.rectTransform.anchoredPosition = new Vector2(66, offer.IsSlot ? -10 : -14);
                row.Detail.fontSizeMax = offer.IsSlot ? 15 : 18;
                row.Name.rectTransform.anchoredPosition = new Vector2(66, offer.IsSlot ? 18 : 12);
                row.Note.rectTransform.anchoredPosition = new Vector2(-52, offer.IsSlot ? 18 : 0);
                row.Note.fontSize = offer.IsSlot ? 17 : 20;
                row.Token.enabled = row.Price.enabled = costs;
                row.Note.enabled = !forSale;
                row.Note.text = offer.Note;
                if (costs) row.Price.text = offer.Price.ToString();
                row.Price.color = affordable ? Dark : Colors.Red;
                row.Token.color = affordable ? Color.white : new Color(1f, 1f, 1f, 0.5f);
            }
        }

        public void Refuse(int row)
        {
            shaken = row;
            shake = 0.4f;
        }

        public void Update(float dt)
        {
            age += dt;
            shake = Mathf.Max(0f, shake - dt);
            root.localScale = Vector3.one * Mathf.SmoothStep(0.7f, 1f, age / 0.12f);
            for (int i = 0; i < rows.Length; i++)
            {
                var at = rows[i].Root.anchoredPosition;
                rows[i].Root.anchoredPosition = new Vector2(i == shaken ? Mathf.Sin(shake * 60f) * shake * 25f : 0f, at.y);
                rows[i].Root.localScale = Vector3.one * (i == selected ? 1.02f : 1f);
            }
        }

        public void Destroy() => Object.Destroy(root.gameObject);
    }
}
