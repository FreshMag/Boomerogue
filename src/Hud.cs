using System.Collections.Generic;
using Smile.API;
using Smile.UI;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Boomerogue
{
    /// <summary>What's written over the game: room, coins, hearts, labels on things and the game over panel.</summary>
    internal sealed class Hud : MonoBehaviour
    {
        private static readonly Color32 ink = new Color32(0x2E, 0x22, 0x3A, 0xFF);
        private static readonly Color32 cream = new Color32(0xFF, 0xF4, 0xDC, 0xFF);

        private readonly List<HudTag> tags = new List<HudTag>();
        private readonly List<PlayerRow> rows = new List<PlayerRow>();
        private readonly List<Image> pointers = new List<Image>();
        private Canvas canvas;
        private RectTransform tagLayer, playLayer, coinIcon;
        private TextMeshProUGUI bossName;
        private Chip roomTitle, roomNote, coinCount, bigTitle, bigNote;
        private RectTransform bossBar, bossFill;
        private GameObject panel;
        private float announceTime, coinPop;
        private int shownCoins = -1;

        private static Art Art => BoomerogueMod.Instance.Art;
        private static RogueMode Mode => BoomerogueMod.Instance.Mode;

        public static Hud Create()
        {
            var go = new GameObject("Boomerogue HUD", typeof(Canvas), typeof(CanvasScaler));
            DontDestroyOnLoad(go);
            var hud = go.AddComponent<Hud>();
            hud.Build();
            return hud;
        }

        private void Build()
        {
            canvas = GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 100;
            var scaler = GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.matchWidthOrHeight = 1f;

            tagLayer = Box(transform, "Tags", Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            playLayer = Box(transform, "Play", Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            coinCount = Label(playLayer, 54, new Vector2(0, 1), new Vector2(105, -72), Colors.Gold);
            coinCount.Box.rectTransform.pivot = new Vector2(0, 0.5f);
            coinIcon = Picture(playLayer, Art.Icon("coin"), new Vector2(0, 1), new Vector2(78, -72), new Vector2(96, 96)).rectTransform;
            roomNote = Label(playLayer, 30, new Vector2(0.5f, 1), new Vector2(0, -104), cream, 0.65f);
            roomTitle = Label(playLayer, 52, new Vector2(0.5f, 1), new Vector2(0, -54), cream);

            bossBar = Picture(playLayer, Art.Square, new Vector2(0.5f, 1), new Vector2(0, -158), new Vector2(720, 38), ink).rectTransform;
            bossFill = Picture(bossBar, Art.Square, new Vector2(0, 0.5f), new Vector2(5, 0), new Vector2(710, 28), Colors.Of(RoomKind.Boss)).rectTransform;
            bossFill.pivot = new Vector2(0, 0.5f);
            bossName = Words(bossBar, 30, new Vector2(0.5f, 0.5f), Vector2.zero, TextAlignmentOptions.Center, cream);

            bigNote = Label(transform, 44, new Vector2(0.5f, 0.5f), new Vector2(0, 122), cream, 0.6f);
            bigTitle = Label(transform, 90, new Vector2(0.5f, 0.5f), new Vector2(0, 215), Colors.Gold, 0.6f);
            bigTitle.Visibility = bigNote.Visibility = 0f;
        }

        /// <summary>Big text in the middle for a couple of seconds.</summary>
        public void Announce(string title, string note)
        {
            bigTitle.Text = title;
            bigNote.Text = note;
            announceTime = 2.6f;
        }

        private void Update()
        {
            var run = Mode.Run;
            var state = Game.State;
            bool visible = run != null && (state == GameManager.GameState.Playing || state == GameManager.GameState.TransitionIn);
            canvas.enabled = visible;
            if (!visible) return;

            float dt = Time.unscaledDeltaTime;
            announceTime -= dt;
            float shown = Mathf.Clamp01(Mathf.Min(announceTime / 0.3f, (2.6f - announceTime) / 0.2f));
            bigTitle.Visibility = bigNote.Visibility = shown;

            playLayer.gameObject.SetActive(panel == null);
            tagLayer.gameObject.SetActive(panel == null);
            if (panel != null) return;

            if (run.Coins != shownCoins)
            {
                if (run.Coins > shownCoins && shownCoins >= 0) coinPop = 1f;
                shownCoins = run.Coins;
                coinCount.Text = "  " + shownCoins;
            }
            coinPop = Mathf.MoveTowards(coinPop, 0f, dt * 5f);
            coinIcon.localScale = Vector3.one * (1f + 0.25f * coinPop);

            var room = Mode.Room;
            roomTitle.Text = run.Kind == RoomKind.Merchant ? Text.Get("merchant") : Text.Get("room", run.RoomNumber);
            roomNote.Text = room == null ? "" : run.Kind == RoomKind.Merchant ? Text.Get("merchant.help")
                : room.IsClear ? Text.Get("choose") : room.MonstersLeft == 1 ? Text.Get("left.one") : Text.Get("left", room.MonstersLeft);
            var boss = room?.Boss;
            bossBar.gameObject.SetActive(boss != null);
            if (boss != null)
            {
                bossName.text = Text.Get("moldking");
                bossFill.sizeDelta = new Vector2(710f * boss.Health / boss.MaxHealth, 28);
            }
            ShowPlayers(run);
            ShowLastMonsters(room);
        }

        /// <summary>When only a few monsters are left, the edge of the screen shows where the ones outside are.</summary>
        private void ShowLastMonsters(Room room)
        {
            const int few = 3;
            for (int i = 0; i < few; i++)
            {
                if (pointers.Count <= i) pointers.Add(Picture(playLayer, Art.Icon("moldling"), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(88, 88)));
                bool wanted = room != null && !room.IsClear && room.MonstersLeft <= few && i < room.Monsters.Count && room.Boss == null;
                if (wanted)
                {
                    var point = Project(playLayer, room.Monsters[i].Position);
                    var inside = Keep(point, playLayer, 70f, 70f);
                    wanted = (point - inside).sqrMagnitude > 400f;
                    pointers[i].rectTransform.anchoredPosition = inside;
                    pointers[i].transform.localScale = Vector3.one * (1f + 0.08f * Mathf.Sin(Time.unscaledTime * 6f));
                }
                pointers[i].enabled = wanted;
            }
        }

        /// <summary>Where a point of the field is on a full-screen layer, from its middle.</summary>
        internal static Vector2 Project(RectTransform layer, Vector3 point)
        {
            var camera = Game.View.gameCamera;
            if (camera == null) return Vector2.zero;
            RectTransformUtility.ScreenPointToLocalPointInRectangle(layer, camera.WorldToScreenPoint(point), null, out var local);
            return local;
        }

        internal static Vector2 Keep(Vector2 point, RectTransform layer, float margin, float top)
        {
            var half = layer.rect.size / 2f;
            return new Vector2(Mathf.Clamp(point.x, margin - half.x, half.x - margin), Mathf.Clamp(point.y, margin - half.y, half.y - top));
        }

        private void ShowPlayers(Run run)
        {
            var players = Game.Players;
            while (rows.Count < players.Count) rows.Add(new PlayerRow(playLayer, run.MaxHearts));
            const float gap = 60f;
            float width = rows.Count > 0 ? rows[0].Width : 0f, total = players.Count * width + (players.Count - 1) * gap;
            for (int i = 0; i < rows.Count; i++)
            {
                rows[i].Root.gameObject.SetActive(i < players.Count && players[i] != null);
                if (i >= players.Count || players[i] == null) continue;
                rows[i].Root.anchoredPosition = new Vector2(-total / 2f + i * (width + gap), 58);
                rows[i].Show(players[i], run.HeartsOf(players[i]));
            }
        }

        /// <summary>The hearts of one player, next to a dot of their color.</summary>
        private sealed class PlayerRow
        {
            private readonly Image dot;
            private readonly Image[] hearts;
            public RectTransform Root { get; }
            public float Width => 56f + hearts.Length * 54f;

            public PlayerRow(Transform parent, int count)
            {
                hearts = new Image[count];
                Root = Box(parent, "Player", new Vector2(0.5f, 0), new Vector2(0.5f, 0), Vector2.zero, Vector2.zero);
                var back = Picture(Root, MenuKit.RoundedBox, new Vector2(0, 0.5f), new Vector2(Width / 2f, 0), new Vector2(Width + 26, 74), new Color(0.18f, 0.13f, 0.23f, 0.65f));
                back.type = Image.Type.Sliced;
                dot = Picture(Root, Art.Dot, new Vector2(0, 0.5f), new Vector2(22, 0), new Vector2(38, 38));
                for (int i = 0; i < count; i++) hearts[i] = Picture(Root, Art.Icon("heart"), new Vector2(0, 0.5f), new Vector2(82 + i * 54, 0), new Vector2(60, 60));
            }

            public Color Color => dot.color;

            public void Show(Player player, int count)
            {
                // Sliced or burnt characters change color.
                if (player.IsAlive()) dot.color = player.GetColor();
                for (int i = 0; i < hearts.Length; i++) hearts[i].color = i < count ? Color.white : new Color(0.05f, 0.03f, 0.08f, 0.55f);
            }
        }

        // Labels on things

        /// <param name="sticky">It stays at the edge of the screen when the point is outside.</param>
        public HudTag Tag(Vector2 at, float height, string text, Sprite icon, Color color, bool sticky = false)
        {
            var tag = new GameObject("Tag", typeof(RectTransform)).AddComponent<HudTag>();
            tag.transform.SetParent(tagLayer, false);
            tag.Build(new Vector3(at.x, at.y, -height), text, icon, color, sticky);
            tags.Add(tag);
            return tag;
        }

        public void ClearTags()
        {
            foreach (var tag in tags) if (tag != null) Destroy(tag.gameObject);
            tags.Clear();
        }

        // Game over

        public void ShowGameOver(Run run, bool record)
        {
            HideGameOver();
            var back = Picture(transform, Art.Square, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(6000, 3000), new Color(0.12f, 0.07f, 0.16f, 0.72f));
            panel = back.gameObject;
            var box = Picture(back.transform, MenuKit.RoundedBox, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(980, 720), cream);
            box.type = Image.Type.Sliced;
            Picture(box.transform, Art.Icon("moldking"), new Vector2(0.5f, 1), new Vector2(0, 10), new Vector2(230, 230));
            Line(box.transform, Text.Get("over"), 92, -165, Colors.Red);
            Line(box.transform, Text.Get("over.room", run.RoomNumber), 52, -262, ink);
            Line(box.transform, record ? Text.Get("over.record") : Text.Get("over.best", BoomerogueMod.Instance.BestRoom.Value), 36, -322,
                record ? (Color)new Color32(0xD9, 0x8A, 0x00, 0xFF) : new Color(0.18f, 0.13f, 0.23f, 0.7f));
            Line(box.transform, Text.Get("over.score", run.Kills, run.CoinsFound), 42, -390, ink);

            // Everybody's share, in their color.
            var players = Game.Players;
            for (int i = 0; i < players.Count && players.Count > 1; i++)
            {
                run.KillsByPlayer.TryGetValue(players[i].playerID, out int kills);
                float x = (i - (players.Count - 1) / 2f) * 170f;
                Picture(box.transform, Art.Dot, new Vector2(0.5f, 1), new Vector2(x - 34, -460), new Vector2(42, 42), i < rows.Count ? rows[i].Color : Color.white);
                Line(box.transform, kills.ToString(), 40, -460, ink).rectTransform.anchoredPosition = new Vector2(x + 22, -460);
            }
            Line(box.transform, Text.Get("over.again"), 44, -560, new Color32(0x2F, 0x8F, 0x4E, 0xFF));
            Line(box.transform, Text.Get("over.quit"), 44, -625, new Color32(0x3D, 0x6F, 0xC4, 0xFF));
        }

        public void HideGameOver()
        {
            if (panel != null) Destroy(panel);
            panel = null;
        }

        private static TextMeshProUGUI Line(Transform parent, string text, float size, float y, Color color)
        {
            var line = Words(parent, size, new Vector2(0.5f, 1), new Vector2(0, y), TextAlignmentOptions.Center, color);
            line.text = text;
            return line;
        }

        // Pieces

        internal static RectTransform Box(Transform parent, string name, Vector2 anchorMin, Vector2 anchorMax, Vector2 position, Vector2 size)
        {
            var rect = (RectTransform)new GameObject(name, typeof(RectTransform)).transform;
            rect.SetParent(parent, false);
            rect.anchorMin = anchorMin;
            rect.anchorMax = anchorMax;
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
            return rect;
        }

        internal static Image Picture(Transform parent, Sprite sprite, Vector2 anchor, Vector2 position, Vector2 size, Color? color = null)
        {
            var image = Box(parent, "Picture", anchor, anchor, position, size).gameObject.AddComponent<Image>();
            image.sprite = sprite;
            image.color = color ?? Color.white;
            image.raycastTarget = false;
            return image;
        }

        /// <summary>Words on a dark rounded box that fits them, like the game's own buttons.</summary>
        internal static Chip Label(Transform parent, float size, Vector2 anchor, Vector2 position, Color color, float alpha = 0.85f)
        {
            var box = Picture(parent, MenuKit.RoundedBox, anchor, position, new Vector2(100, size * 1.35f), new Color(ink.r / 255f, ink.g / 255f, ink.b / 255f, alpha));
            box.type = Image.Type.Sliced;
            var words = Words(box.transform, size, new Vector2(0.5f, 0.5f), Vector2.zero, TextAlignmentOptions.Center, color);
            return new Chip(box, words);
        }

        internal static TextMeshProUGUI Words(Transform parent, float size, Vector2 anchor, Vector2 position, TextAlignmentOptions alignment, Color color)
        {
            var rect = Box(parent, "Words", anchor, anchor, position, new Vector2(1400, size * 1.4f));
            if (alignment == TextAlignmentOptions.Left) rect.pivot = new Vector2(0, 0.5f);
            var label = rect.gameObject.AddComponent<TextMeshProUGUI>();
            label.font = MenuKit.Font;
            label.fontSize = size;
            label.color = color;
            label.alignment = alignment;
            label.enableWordWrapping = false;
            label.raycastTarget = false;
            return label;
        }
    }

    internal sealed class Chip
    {
        private readonly TextMeshProUGUI words;
        private readonly float alpha;
        private readonly Color color;

        public Image Box { get; }

        public Chip(Image box, TextMeshProUGUI words)
        {
            Box = box;
            this.words = words;
            alpha = box.color.a;
            color = words.color;
        }

        public string Text
        {
            set
            {
                if (words.text == value) return;
                words.text = value;
                Box.enabled = value.Length > 0;
                var fit = words.GetPreferredValues(value);
                Box.rectTransform.sizeDelta = new Vector2(fit.x + words.fontSize * 0.9f, fit.y + words.fontSize * 0.2f);
            }
        }

        public Color Color { set => words.color = value; }

        /// <summary>0 = invisible, 1 = as it is.</summary>
        public float Visibility
        {
            set
            {
                Box.color = new Color(Box.color.r, Box.color.g, Box.color.b, alpha * value);
                words.alpha = color.a * value;
                Box.transform.localScale = Vector3.one * (0.8f + 0.2f * value);
            }
        }
    }

    /// <summary>A label that stays over a point of the field.</summary>
    internal sealed class HudTag : MonoBehaviour
    {
        private Vector3 target;
        private Chip label, price;
        private Image coin;
        private RectTransform parent;
        private bool sticky;

        public void Build(Vector3 at, string text, Sprite icon, Color color, bool sticky)
        {
            target = at;
            this.sticky = sticky;
            parent = (RectTransform)transform.parent;
            label = Hud.Label(transform, 30, new Vector2(0.5f, 0.5f), Vector2.zero, Color.Lerp(color, Color.white, 0.55f));
            label.Text = text;
            if (icon != null) Hud.Picture(transform, icon, new Vector2(0.5f, 0.5f), new Vector2(0, 54), new Vector2(84, 84));
            Place();
        }

        /// <summary>For things on sale: the price, red if there aren't enough coins, and the name only for those who come close.</summary>
        public void Price(int amount, bool affordable, bool near)
        {
            if (price == null)
            {
                price = Hud.Label(transform, 32, new Vector2(0.5f, 0.5f), new Vector2(12, 0), Colors.Gold);
                coin = Hud.Picture(transform, BoomerogueMod.Instance.Art.Icon("coin"), new Vector2(0.5f, 0.5f), new Vector2(-32, 0), new Vector2(52, 52));
            }
            label.Box.rectTransform.anchoredPosition = new Vector2(0, -50);
            label.Box.gameObject.SetActive(near);
            if (near) transform.SetAsLastSibling();
            price.Text = "  " + amount;
            price.Color = affordable ? Colors.Gold : new Color32(0xFF, 0x7A, 0x86, 0xFF);
            coin.color = affordable ? Color.white : new Color(0.75f, 0.6f, 0.6f);
        }

        public void Remove() => Destroy(gameObject);

        private void LateUpdate() => Place();

        private void Place()
        {
            var point = Hud.Project(parent, target);
            var kept = sticky ? Hud.Keep(point, parent, 110f, 210f) : point;
            transform.localPosition = kept;
            transform.localScale = Vector3.one * (kept == point ? 1f : 0.8f);
        }
    }
}
