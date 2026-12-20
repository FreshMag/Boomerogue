using System;
using System.Collections.Generic;
using System.Linq;
using Smile.API;
using UnityEngine;
using Random = UnityEngine.Random;

namespace Boomerogue
{
    /// <summary>The Merchant's room: three power-ups on show, a mystery gift, a heart, a token and, when needed, help for a fallen friend.</summary>
    internal sealed class Shop
    {
        /// <summary>The power-ups that are any use against monsters.</summary>
        public static readonly PowerupType[] Powers =
        {
            PowerupType.MoveFaster, PowerupType.DashThroughWalls, PowerupType.Shield, PowerupType.ExplosiveDisc, PowerupType.MultiDisc,
            PowerupType.TeleportDisc, PowerupType.FireDisc, PowerupType.ExtraDisc, PowerupType.SlimeDisc, PowerupType.ControlledDisc, PowerupType.DrillDisc,
        };

        private const int HeartHealth = 40;

        private readonly Room room;
        private readonly List<Offer> offers = new List<Offer>();
        private readonly Model merchant;
        private readonly Vector2 middle;
        private float age, joy;

        private Run Run => room.Run;

        public Shop(Room room)
        {
            this.room = room;
            middle = room.Grid.Best(p => Mathf.Min(room.Grid.RoomAt(p), 9) * 3f - (p - room.Grid.Center).magnitude * 0.3f, 3);
            var stall = room.Grid.Nearest(middle + new Vector2(0, 7.5f), 2);
            Solid(Model.Create("stall", stall, room.Holder, 1.25f), new Vector2(8f, 2.4f)).Turn(180f);
            merchant = Model.Create("merchant", stall + new Vector2(0, -1.9f), room.Holder, 1f, 3.6f);
            Solid(merchant, new Vector2(3f, 1.6f));

            var shown = Powers.Where(p => Game.Players.Any(player => !player.Has(p))).OrderBy(_ => Random.value).Take(3).ToList();
            int price = Price(18);
            for (int i = 0; i < shown.Count; i++)
            {
                var power = shown[i];
                var look = Look(power);
                Add(new Vector2((i - (shown.Count - 1) / 2f) * 6.5f, 0f), "pedestal", look.sprite, look.color,
                    Powerup.GetPowerupNameString(power), () => price, player => Give(player, power), once: true);
            }
            var fallen = Game.Players.Where(Run.IsOut).ToList();
            float left = fallen.Count > 0 ? -9.75f : -6.5f;
            Add(new Vector2(left, -6.5f), "mystery", null, new Color32(0xA2, 0x6B, 0xF2, 0xFF), Text.Get("shop.mystery"),
                () => Price(10) + Run.GiftsBought * 3, GiveRandom);
            Add(new Vector2(left + 6.5f, -6.5f), "heart", null, Colors.Red, Text.Get("shop.heart", HeartHealth), () => Price(12) + Run.HeartsBought * 4, Heal);
            Add(new Vector2(left + 13f, -6.5f), "token", null, Colors.Token, Text.Get("shop.token"), () => 20 + Run.TokensBought * 5, Exchange);
            if (fallen.Count > 0)
                Add(new Vector2(left + 19.5f, -6.5f), "wingheart", null, new Color32(0xFF, 0xE0, 0x8A, 0xFF), Text.Get("shop.revive"), () => Price(12), Revive);
        }

        /// <summary>Prices go up slowly, as the players' income does.</summary>
        private int Price(int start) => Mathf.RoundToInt(start * (1f + 0.04f * (Run.RoomNumber - BoomerogueMod.Instance.MerchantEvery)));

        internal static Model Solid(Model model, Vector2 size)
        {
            model.gameObject.layer = Layer.Obstacle;
            model.gameObject.AddComponent<BoxCollider2D>().size = size;
            return model;
        }

        public bool IsFree(Vector2 place) => offers.All(o => (o.Pad.Position - place).magnitude > 6f) && (place - middle - new Vector2(0, 6f)).magnitude > 7f;

        private void Add(Vector2 offset, string model, Sprite icon, Color color, string name, Func<int> price, Func<Player, bool> buy, bool once = false)
        {
            var at = room.Grid.Nearest(middle + offset, 2, p => offers.All(o => (o.Pad.Position - p).magnitude > 5.5f));
            offers.Add(new Offer(room, at, model, icon, color, name, price, buy, once));
        }

        public void Update(float dt)
        {
            age += dt;
            joy = Mathf.Max(0f, joy - dt);
            var near = room.NearestPlayer(merchant.transform.position);
            if (near != null)
            {
                var way = (Vector2)(near.transform.position - merchant.transform.position);
                merchant.Turn(Mathf.Clamp(Vector2.SignedAngle(Vector2.down, way), -35f, 35f) + 180f);
            }
            float hop = joy > 0f ? Mathf.Abs(Mathf.Sin(joy * 12f)) * 0.5f : 0f;
            merchant.Body.localPosition = new Vector3(0, hop, 0);
            merchant.Pose("lid", new Vector3(0, hop * 0.5f + 0.03f * Mathf.Abs(Mathf.Sin(age * 5f)), 0));
            merchant.Pose("handL", new Vector3(0, 0.1f * Mathf.Sin(age * 2.2f) + hop * 1.5f, 0));
            merchant.Pose("handR", new Vector3(0, 0.1f * Mathf.Sin(age * 2.2f + 1f) + hop * 1.5f, 0));

            foreach (var offer in offers)
            {
                if (!offer.Update(dt)) continue;
                var buyer = offer.Pad.Buyer;
                int price = offer.Price;
                bool sold = buyer != null && Run.Coins >= price && offer.Buy(buyer);
                offer.Pad.Reset(refused: !sold);
                if (!sold) { BoomerogueMod.Sound("ui/nope"); continue; }
                Run.Spend(price);
                joy = 0.8f;
                BoomerogueMod.Sound("ui/unlock_item");
                Game.Particles.PlayPFX(PFXType.SparkleBurst, new Vector3(offer.Pad.Position.x, offer.Pad.Position.y, -1.5f), Colors.Gold);
                offer.Sold();
            }
        }

        private static bool Give(Player player, PowerupType power)
        {
            if (player.Has(power)) { player.Say(Text.Get("shop.already")); return false; }
            BoomerogueMod.Instance.Powerups.Give(player, power);
            return true;
        }

        private static bool GiveRandom(Player player)
        {
            var missing = Powers.Where(p => !player.Has(p)).ToList();
            if (missing.Count == 0) { player.Say(Text.Get("shop.already")); return false; }
            if (!Give(player, missing[Random.Range(0, missing.Count)])) return false;
            BoomerogueMod.Instance.Mode.Run.GiftsBought++;
            return true;
        }

        private bool Heal(Player player)
        {
            var hero = Run.HeroOf(player);
            if (hero.Health >= hero.MaxHealth) { player.Say(Text.Get("shop.healthy")); return false; }
            hero.Heal(HeartHealth);
            Run.HeartsBought++;
            BoomerogueMod.Instance.Mode.Hud.Pop(player.transform.position, "+" + HeartHealth, Colors.Of(RoomKind.Normal));
            return true;
        }

        private bool Exchange(Player player)
        {
            Run.TokensBought++;
            Run.EarnToken();
            return true;
        }

        private bool Revive(Player player)
        {
            var fallen = Game.Players.FirstOrDefault(p => p != null && Run.IsOut(p) && !p.IsAlive());
            if (fallen == null) return false;
            Run.HeroOf(fallen).Revive();
            BoomerogueMod.Instance.Mode.BringBack(fallen);
            return true;
        }

        internal static AlertBar.PowerupColor Look(PowerupType power) =>
            Game.Manager.alertBars[0].powerupColors.FirstOrDefault(c => c.powerupType == power) ?? new AlertBar.PowerupColor();

        /// <summary>One thing for sale, with its pad in front and its price above.</summary>
        private sealed class Offer
        {
            private readonly Func<int> price;
            private readonly Func<Player, bool> buy;
            private readonly Model model;
            private readonly GameObject icon;
            private readonly HudTag tag;
            private readonly bool once;
            private float age = Random.value * 5f;
            private bool gone;

            public Pad Pad { get; }
            public int Price => price();
            public bool Buy(Player player) => buy(player);

            public Offer(Room room, Vector2 at, string name, Sprite sprite, Color color, string label, Func<int> price, Func<Player, bool> buy, bool once)
            {
                this.price = price;
                this.buy = buy;
                this.once = once;
                Pad = new Pad(room.Holder, at, 1.9f, 1f, color);
                model = Model.Create(name, at, room.Holder, name == "pedestal" ? 1.1f : 1.3f, 2.4f);
                if (sprite != null)
                {
                    var flat = Art.Flat(sprite, model.transform, Color.white, 2.6f / Mathf.Max(0.01f, sprite.bounds.size.y), 2f, 3);
                    icon = flat.gameObject;
                }
                tag = BoomerogueMod.Instance.Mode.Hud.Tag(at + new Vector2(0, -2.4f), 0f, label, null, color);
            }

            public bool Update(float dt)
            {
                if (gone) return false;
                age += dt;
                float bob = 0.18f * Mathf.Sin(age * 2.5f);
                if (icon != null) icon.transform.localPosition = new Vector3(0, 0, -2.2f - bob);
                else { model.Body.localPosition = new Vector3(0, 0.3f + bob, 0); model.Turn(180f + 14f * Mathf.Sin(age * 1.3f)); }
                bool near = Game.Alive.Any(p => ((Vector2)p.transform.position - Pad.Position).magnitude < 3.5f);
                tag.Price(Price, BoomerogueMod.Instance.Mode.Run.Coins >= Price, near);
                return Pad.Update(dt, together: false);
            }

            public void Sold()
            {
                if (!once) return;
                gone = true;
                if (icon != null) UnityEngine.Object.Destroy(icon);
                Pad.Hide();
                tag.Remove();
            }
        }
    }
}
