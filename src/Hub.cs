using System;
using System.Collections.Generic;
using System.Linq;
using Smile.API;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Boomerogue
{
    /// <summary>The map of the Hub. It's built inside one of the game's islands, of which only the sea, the light and the sounds are left.</summary>
    internal static class HubMap
    {
        private sealed class Layout
        {
            /// <summary>The coast.</summary>
            public float[][] Points = null;
            /// <summary>Obstacles: x, y, radius, or x, y, width, height, turn.</summary>
            public float[][] Walls = null;
            public Dictionary<string, float[]> Spots = null;
        }

        public const string Base = "LevelMiniIsland";
        private static Layout layout;

        private static Layout Map => layout ?? (layout = BoomerogueMod.Instance.Assets.LoadJson<Layout>("isle.json"));

        public static Vector2 Spot(string name) => new Vector2(Map.Spots[name][0], Map.Spots[name][1]);

        /// <summary>Called before the game looks for what's in the level.</summary>
        public static void Build(Level level)
        {
            foreach (string name in new[] { "Gameplay", "Terrain", "Props" })
            {
                var part = level.transform.Find(name);
                if (part == null) continue;
                part.gameObject.SetActive(false);
                part.SetParent(null, false);
                Object.Destroy(part.gameObject);
            }
            var isle = new GameObject("Sugar Isle").transform;
            isle.SetParent(level.transform, false);
            isle.rotation = Quaternion.identity;
            isle.position = Vector3.zero;
            Model.Create("isle", Vector2.zero, isle).gameObject.AddComponent<Fountain>();

            GameObject Place(string name, Vector2 at, string layer = "Default")
            {
                var go = new GameObject(name) { layer = LayerMask.NameToLayer(layer) };
                go.transform.SetParent(isle, false);
                go.transform.localPosition = at;
                return go;
            }
            var floor = Place("Floor", Vector2.zero, "Floor").AddComponent<PolygonCollider2D>();
            floor.isTrigger = true;
            floor.points = Map.Points.Select(p => new Vector2(p[0], p[1])).ToArray();
            foreach (var wall in Map.Walls)
            {
                var go = Place("Wall", new Vector2(wall[0], wall[1]), "Obstacle");
                go.transform.localRotation = Quaternion.Euler(0, 0, wall[4]);
                if (wall[3] > 0f) go.AddComponent<BoxCollider2D>().size = new Vector2(wall[2], wall[3]);
                else go.AddComponent<CircleCollider2D>().radius = wall[2];
            }

            var start = Spot("start");
            level.playerSpawnPoints = Enumerable.Range(0, 6).Select(i => Place("Player spawn", start + new Vector2((i % 3 - 1) * 3f, i / 3 * -2.5f)).transform).ToList();
            level.discSpawnPoints = new List<Transform> { Place("Disc spawn", start + new Vector2(0, 3)).transform };
            // Keeps everything one can do in the Hub in view.
            foreach (var at in new[] { Spot("candy"), Spot("dice"), Spot("exit") + new Vector2(0, 7f), new Vector2(0, -8f) })
                Place("Camera magnet", at).AddComponent<CameraMagnet>().cameraMagnetism = 0.7f;
        }

        /// <summary>The chocolate never stops.</summary>
        private sealed class Fountain : MonoBehaviour
        {
            private Model model;

            private void Update()
            {
                if (model == null) model = GetComponent<Model>();
                float beat = 0.035f * Mathf.Sin(Time.time * 5f);
                model.Pose("flow", Vector3.zero, new Vector3(0, Time.time * 40f % 360f, 0));
                model["flow"].localScale = new Vector3(1f + beat, 1f - beat, 1f + beat);
            }
        }
    }

    /// <summary>What can be done in the Hub: somebody to talk to, with what they offer.</summary>
    internal sealed class Keeper
    {
        public string Name, Line, Keys;
        public Color Color;
        public Sprite Icon;
        public Vector2 Position;
        /// <summary>How close one has to get.</summary>
        public float Reach;
        public Model Model;
        public HudTag Tag;
        public Func<Hero, List<Offer>> Offers;
        /// <summary>Moves the parts: gets the age and how happy they are (0 to 1).</summary>
        public Action<Model, float, float> Animate;
        public float Joy;

        /// <summary>A row of their list. The texts are read again after every change.</summary>
        internal sealed class Offer
        {
            public Sprite Icon;
            public string Name, Detail;
            /// <summary>In tokens; null = there's nothing to buy, and <see cref="Note"/> says why.</summary>
            public int? Price;
            public string Note;
            public Action Take;
            /// <summary>For those with several choices: left and right.</summary>
            public Action<int> Turn;
            /// <summary>Not something to buy, but a place where one of the things the character has goes.</summary>
            public bool IsSlot;
        }
    }

    /// <summary>The players' stay in the Hub: the characters who live there and the conversations with them.</summary>
    internal sealed class Hub
    {
        private readonly Room room;
        private readonly List<Keeper> keepers = new List<Keeper>();
        private readonly Dictionary<Player, Talk> talks = new Dictionary<Player, Talk>();
        private readonly Dictionary<Player, int> powers = new Dictionary<Player, int>();
        private float age;

        private static BoomerogueMod Mod => BoomerogueMod.Instance;

        public Hub(Room room)
        {
            this.room = room;
            Add("eldercandy", "candy", "candy", new Color32(0xFF, 0x8A, 0xA0, 0xFF), 4.4f, new Vector2(2.4f, 1.8f), 1.25f, 3.4f, ForGood, (model, time, joy) =>
            {
                float hop = Mathf.Abs(Mathf.Sin(joy * 10f)) * 0.5f;
                model.Body.localPosition = new Vector3(0, hop, 0);
                model.Body.localRotation = Quaternion.Euler(0, 0, 2.5f * Mathf.Sin(time * 1.4f));
                model.Pose("cane", new Vector3(0, 0.12f * Mathf.Max(0f, Mathf.Sin(time * 2.8f)), 0));
                // Blinks now and then.
                model["eyes"].localScale = new Vector3(1f, time % 3.7f < 0.12f ? 0.15f : 1f, 1f);
            });
            Add("dice", "dice", "dice", new Color32(0x7C, 0xC9, 0xF5, 0xFF), 4.8f, new Vector2(5.4f, 1.8f), 1.15f, 0f, ForNextRun, (model, time, joy) =>
            {
                int n = 0;
                foreach (string die in new[] { "red", "blue", "gold" })
                {
                    float phase = time * (1.7f + n * 0.55f) + n * 1.3f, hop = Mathf.Max(0f, Mathf.Sin(phase)) * 0.35f + Mathf.Abs(Mathf.Sin(joy * 12f + n)) * joy;
                    // Every so often one of them rolls over, just because.
                    float roll = Mathf.Clamp01((time + n * 2.7f) % 8f / 0.6f) * 360f;
                    model.Pose(die, new Vector3(0, hop + (roll < 360f ? 1.4f * Mathf.Sin(roll * Mathf.Deg2Rad / 2f) : 0f), 0), new Vector3(0, roll, 6f * Mathf.Sin(phase * 1.3f)));
                    n++;
                }
            });
            Add("cookbook", "book", "book", new Color32(0xFF, 0xDD, 0x7A, 0xFF), 3.8f, new Vector2(2.2f, 1.5f), 1.15f, 2.6f, Spells, (model, time, joy) =>
                model.Pose("spark", new Vector3(0, 0.25f + 0.14f * Mathf.Sin(time * 2.2f) + joy * 0.5f, 0), new Vector3(0, time * 90f + joy * 400f, 0)), "hub.turn");
            // It shows itself only to those who have something to show.
            if (Game.Players.All(p => room.Run.HeroOf(p).Save.Talents.Count == 0)) return;
            Add("sword", "sword", "sword", Talents.Color, 4.2f, new Vector2(3f, 2f), 1.25f, 4f, TalentsOf, (model, time, joy) =>
            {
                model.Pose("sword", new Vector3(0, 0.1f * Mathf.Sin(time * 1.6f) + joy * 0.6f, 0), new Vector3(0, 10f * Mathf.Sin(time * 0.7f) + joy * 360f, 0));
                model.Pose("star", new Vector3(0, 0.15f * Mathf.Sin(time * 2.4f), 0), new Vector3(0, time * 70f, 0));
                model["eyes"].localScale = new Vector3(1f, time % 4.3f < 0.12f ? 0.15f : 1f, 1f);
            }, "hub.turn", 8f);
            // The eyes turn with the blade.
            var sword = keepers.Last().Model;
            sword["eyes"].SetParent(sword["sword"], true);
        }

        private void Add(string model, string spot, string key, Color color, float reach, Vector2 size, float scale, float shadow, Func<Hero, List<Keeper.Offer>> offers, Action<Model, float, float> animate, string keys = "hub.keys", float top = 5.2f)
        {
            var at = HubMap.Spot(spot);
            string name = Text.Get("hub." + key);
            keepers.Add(new Keeper
            {
                Name = name, Line = Text.Get("hub." + key + ".line"), Keys = Text.Get(keys), Color = color, Icon = Mod.Art.Icon(model), Position = at, Reach = reach, Offers = offers, Animate = animate,
                Model = Shop.Solid(Model.Create(model, at, room.Holder, scale, shadow), size),
                Tag = Mod.Mode.Hud.Tag(at, top, name, null, color),
            });
        }

        public void Update(float dt)
        {
            age += dt;
            foreach (var keeper in keepers)
            {
                keeper.Joy = Mathf.Max(0f, keeper.Joy - dt * 1.3f);
                keeper.Animate(keeper.Model, age, keeper.Joy);
                var near = Game.Alive.FirstOrDefault(p => !talks.ContainsKey(p) && IsNear(p, keeper));
                keeper.Tag.Label = near != null ? Text.Get("hub.talk") : keeper.Name;
            }
            foreach (var player in talks.Keys.ToList()) if (player == null || !player.IsAlive()) Close(player);
        }

        private static bool IsNear(Player player, Keeper keeper) => ((Vector2)player.transform.position - keeper.Position).magnitude < keeper.Reach;

        /// <summary>The player's buttons for this frame. True if they're for a conversation, so the character must ignore them.</summary>
        public bool Listen(Player player)
        {
            var input = player.playerInput;
            if (talks.TryGetValue(player, out var talk))
            {
                if (!talk.Listen(input.inputMove, input.inputAttack, input.inputDash)) Close(player);
                return true;
            }
            if (!input.inputAttack || !player.IsAlive()) return false;
            var keeper = keepers.FirstOrDefault(k => IsNear(player, k));
            if (keeper == null) return false;
            player.StopAiming();
            talks[player] = new Talk(keeper, room.Run.HeroOf(player), Mod.Mode.Hud.PanelFor(player));
            BoomerogueMod.Sound("ui/submit");
            return true;
        }

        /// <summary>The panels aren't in the room: they'd stay on the screen.</summary>
        public void Destroy()
        {
            foreach (var talk in talks.Values) talk.Destroy();
            talks.Clear();
        }

        private void Close(Player player)
        {
            talks[player].Destroy();
            talks.Remove(player);
            BoomerogueMod.Sound("ui/back");
        }

        // What they offer

        private static bool Pay(Hero hero, int price)
        {
            if (hero.Save.Tokens < price) return false;
            hero.Save.Tokens -= price;
            return true;
        }

        /// <summary>The Elder Candy: upgrades that stay forever with the character.</summary>
        private List<Keeper.Offer> ForGood(Hero hero) => Upgrades.All.Select(upgrade =>
        {
            int level = hero.Save.LevelOf(upgrade), each = Upgrades.PerLevel(upgrade);
            bool full = level >= Upgrades.MaxLevel;
            return new Keeper.Offer
            {
                Icon = Upgrades.Icon(upgrade), Name = Upgrades.Name(upgrade),
                Detail = Text.Get("hub.level", level, Upgrades.MaxLevel) + "   " + (full ? Upgrades.Amount(upgrade, level * each)
                    : level == 0 ? Upgrades.Amount(upgrade, each) : Upgrades.Amount(upgrade, level * each) + " > " + Upgrades.Amount(upgrade, (level + 1) * each)),
                Price = full ? (int?)null : Upgrades.Price(level), Note = Text.Get("hub.max"),
                Take = () => { hero.Save.Levels[upgrade] = level + 1; hero.Refill(); },
            };
        }).ToList();

        /// <summary>The Three Mad Dice: the same, but bigger and only for the next run; and a power-up to start with.</summary>
        private List<Keeper.Offer> ForNextRun(Hero hero)
        {
            var offers = Upgrades.All.Select(upgrade => new Keeper.Offer
            {
                Icon = Upgrades.Icon(upgrade), Name = Upgrades.Name(upgrade), Detail = Text.Get("hub.nextRun", Upgrades.Amount(upgrade, Upgrades.Boost(upgrade))),
                Price = hero.Save.NextRun.Contains(upgrade) ? (int?)null : Upgrades.BoostPrice, Note = Text.Get("hub.ready"),
                Take = () => { hero.Save.NextRun.Add(upgrade); hero.Refill(); },
            }).ToList();
            bool chosen = hero.Save.NextPower != PowerupType.None;
            powers.TryGetValue(hero.Player, out int index);
            var power = chosen ? hero.Save.NextPower : Shop.Powers[index];
            offers.Add(new Keeper.Offer
            {
                Icon = Shop.Look(power).sprite, Name = Text.Get("hub.power"),
                Detail = chosen ? Powerup.GetPowerupNameString(power) : "<  " + Powerup.GetPowerupNameString(power) + "  >",
                Price = chosen ? (int?)null : Upgrades.PowerPrice, Note = Text.Get("hub.ready"),
                Take = () => hero.Save.NextPower = power,
                Turn = chosen ? (Action<int>)null : step => powers[hero.Player] = (index + step + Shop.Powers.Length) % Shop.Powers.Length,
            });
            return offers;
        }

        /// <summary>The cookbook: one row for each spell that can be carried.</summary>
        private static List<Keeper.Offer> Spells(Hero hero) => Enumerable.Range(0, SpellBook.Slots).Select(slot =>
        {
            var spell = hero.Save.Carried[slot];
            int level = spell == null ? 0 : hero.Save.LevelOf(spell.Value);
            return Choice(spell == null ? null : Spell.All[spell.Value].Icon, spell == null ? null : Spell.All[spell.Value].Name,
                spell == null ? null : Spell.Help(spell.Value, level) + "\n" + Text.Get("hub.spell", level, Spell.MaxLevel, SpellBook.Recharge(spell.Value, slot)),
                hero.Save.Spells.Count == 0 ? Text.Get("hub.noSpells") : null, Text.Get(slot == 0 ? "hub.primary" : "hub.secondary"), step => hero.Spells.Turn(slot, step));
        }).ToList();

        /// <summary>The Master Sword: one row for each talent that can be equipped.</summary>
        private static List<Keeper.Offer> TalentsOf(Hero hero) => Enumerable.Range(0, Talents.Slots).Select(slot =>
        {
            var talent = hero.Save.Equipped[slot];
            return Choice(talent == null ? null : Talents.Icon(talent.Value), talent == null ? null : Talents.Name(talent.Value), talent == null ? null : Talents.Help(talent.Value),
                hero.Save.Talents.Count == 0 ? Text.Get("hub.noTalents") : null, (slot + 1).ToString(), step => Talents.Turn(hero.Save, slot, step));
        }).ToList();

        /// <summary>A slot to fill: left, right or a slash go through what's available. A null name = nothing in it; <paramref name="none"/> = nothing to choose from.</summary>
        private static Keeper.Offer Choice(Sprite icon, string name, string detail, string none, string slot, Action<int> turn)
        {
            void Change(int step) { turn(step); Mod.Saves.Save(); }
            return new Keeper.Offer
            {
                Icon = icon, Name = none != null ? Text.Get("hub.empty") : "<  " + (name ?? Text.Get("hub.empty")) + "  >", Detail = detail ?? none ?? "", Note = slot, IsSlot = true,
                Turn = none != null ? (Action<int>)null : Change,
            };
        }

        /// <summary>One player in front of somebody's list.</summary>
        private sealed class Talk
        {
            private readonly Keeper keeper;
            private readonly Hero hero;
            private readonly TalkPanel panel;
            private List<Keeper.Offer> offers;
            private int selected;
            private float pause;
            /// <summary>The direction held while opening the list does not count.</summary>
            private bool wasStill;

            public Talk(Keeper keeper, Hero hero, Transform place)
            {
                this.keeper = keeper;
                this.hero = hero;
                offers = keeper.Offers(hero);
                panel = new TalkPanel(place, keeper, offers.Count);
                panel.Show(offers, selected, hero.Save.Tokens);
            }

            public void Destroy() => panel.Destroy();

            /// <summary>Returns false when the conversation is over.</summary>
            public bool Listen(Vector2 move, bool take, bool leave)
            {
                if (leave) return false;
                panel.Update(Time.unscaledDeltaTime);
                pause -= Time.unscaledDeltaTime;
                if (move.magnitude < 0.4f) { pause = 0f; wasStill = true; }
                else if (pause <= 0f && wasStill)
                {
                    pause = 0.26f;
                    if (Mathf.Abs(move.y) > Mathf.Abs(move.x))
                    {
                        selected = (selected + (move.y < 0f ? 1 : -1) + offers.Count) % offers.Count;
                        BoomerogueMod.Sound("ui/select");
                        Refresh();
                    }
                    else if (offers[selected].Turn != null)
                    {
                        offers[selected].Turn(move.x > 0f ? 1 : -1);
                        BoomerogueMod.Sound("ui/slider");
                        Refresh();
                    }
                }
                if (take) Take();
                return true;
            }

            private void Take()
            {
                var offer = offers[selected];
                if (offer.IsSlot && offer.Turn != null)
                {
                    offer.Turn(1);
                    BoomerogueMod.Sound("ui/slider");
                    Refresh();
                    return;
                }
                if (offer.Price == null || !Pay(hero, offer.Price.Value))
                {
                    BoomerogueMod.Sound("ui/nope");
                    panel.Refuse(selected);
                    return;
                }
                offer.Take();
                Mod.Saves.Save();
                keeper.Joy = 1f;
                BoomerogueMod.Sound("ui/unlock_item");
                Game.Particles.PlayPFX(PFXType.SparkleBurst, hero.Player.transform.position + Vector3.back * 1.5f, keeper.Color);
                Refresh();
            }

            private void Refresh()
            {
                offers = keeper.Offers(hero);
                panel.Show(offers, selected, hero.Save.Tokens);
            }
        }
    }
}
