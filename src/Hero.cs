using System.Collections.Generic;
using System.Linq;
using Smile.API;
using UnityEngine;

namespace Boomerogue
{
    internal enum Upgrade { Health, Resistance, Shield, Boomerang, Coins }

    /// <summary>What can be bought with tokens: for good from the Elder Candy, for a single run from the dice.</summary>
    internal static class Upgrades
    {
        public const int MaxLevel = 10, BoostPrice = 2, PowerPrice = 3;
        public static readonly Upgrade[] All = { Upgrade.Health, Upgrade.Resistance, Upgrade.Shield, Upgrade.Boomerang, Upgrade.Coins };

        /// <summary>How much each level adds: points for health and shield, hundredths for the others.</summary>
        public static int PerLevel(Upgrade upgrade) => upgrade == Upgrade.Resistance ? 4 : 10;

        /// <summary>The same, but for one run only.</summary>
        public static int Boost(Upgrade upgrade)
        {
            switch (upgrade)
            {
                case Upgrade.Health: return 50;
                case Upgrade.Resistance: return 25;
                case Upgrade.Shield: return 40;
                case Upgrade.Boomerang: return 50;
                default: return 100;
            }
        }

        /// <summary>From 1 token for the first level to 5 for the last.</summary>
        public static int Price(int level) => 1 + level / 2;

        public static string Name(Upgrade upgrade) => Text.Get("upgrade." + upgrade.ToString().ToLowerInvariant());
        public static string Amount(Upgrade upgrade, int value) => "+" + value + (upgrade == Upgrade.Health || upgrade == Upgrade.Shield ? "" : "%");
        public static Sprite Icon(Upgrade upgrade)
        {
            string[] icons = { "heart", "armor", "shield", "boomerang", "coin" };
            return BoomerogueMod.Instance.Art.Icon(icons[(int)upgrade]);
        }
    }

    /// <summary>A player during a run: health, shield, spells and everything their character has bought.</summary>
    internal sealed class Hero
    {
        public const int BaseHealth = 100, BaseDamage = 10;
        private const float SafeTime = 1f;

        private readonly Run run;
        /// <summary>Those that count for this run; before leaving the Hub, the ones waiting in the save.</summary>
        private List<Upgrade> boosts;
        private float extraCoins, immune, regeneration, healed;

        public Player Player { get; }
        public CharacterSave Save { get; }
        public SpellBook Spells { get; }
        public int Health { get; private set; }
        public int Shield { get; private set; }
        public bool IsOut => Health <= 0;
        /// <summary>Nothing can hurt them.</summary>
        public bool IsImmune => immune > 0f;
        public bool Has(TalentKind talent) => Save.Equipped.Contains(talent);

        public Hero(Run run, Player player)
        {
            this.run = run;
            Player = player;
            Save = BoomerogueMod.Instance.Saves.Current.Of(player.character.characterType);
            Spells = new SpellBook(this);
            Refill();
        }

        private int Total(Upgrade upgrade) => Save.LevelOf(upgrade) * Upgrades.PerLevel(upgrade);
        private int Boost(Upgrade upgrade) => (boosts ?? Save.NextRun).Contains(upgrade) ? Upgrades.Boost(upgrade) : 0;

        public int MaxHealth => BaseHealth + Total(Upgrade.Health) + Boost(Upgrade.Health);
        public int MaxShield => Total(Upgrade.Shield) + Boost(Upgrade.Shield);
        /// <summary>The part of each blow that isn't felt. The two kinds don't just add up, so it never gets to everything.</summary>
        public float Resistance => 1f - (1f - Total(Upgrade.Resistance) / 100f) * (1f - Boost(Upgrade.Resistance) / 100f);
        public int Damage => Mathf.RoundToInt(BaseDamage * (1f + (Total(Upgrade.Boomerang) + Boost(Upgrade.Boomerang)) / 100f));
        public float CoinRate => 1f + (Total(Upgrade.Coins) + Boost(Upgrade.Coins)) / 100f;

        /// <summary>Leaving the Hub: what was bought for the next run is used up now.</summary>
        public void Begin()
        {
            boosts = Save.NextRun.ToList();
            Save.NextRun.Clear();
            Refill();
            Spells.Reset();
            if (Save.NextPower == PowerupType.None) return;
            BoomerogueMod.Instance.Powerups.Give(Player, Save.NextPower);
            Save.NextPower = PowerupType.None;
        }

        public void Refill()
        {
            Health = MaxHealth;
            Shield = MaxShield;
        }

        /// <summary>The shield comes back in every room; health doesn't.</summary>
        public void EnterRoom()
        {
            immune = 0f;
            if (run.Kind == RoomKind.Hub) Refill();
            else Shield = MaxShield;
        }

        public void Heal(int amount)
        {
            int felt = Mathf.Min(MaxHealth - Health, amount);
            if (felt <= 0) return;
            Health += felt;
            BoomerogueMod.Instance.Mode.Hud.Pop(Player.transform.position, "+" + felt, Colors.Of(RoomKind.Normal));
        }

        /// <summary>Health that comes back little by little.</summary>
        public void Regenerate(float seconds) => regeneration = Mathf.Max(regeneration, seconds);

        /// <summary>Makes the player immune to everything for a while.</summary>
        public void Protect(float seconds)
        {
            immune = Mathf.Max(immune, seconds);
            if (Player.isOnFire) Player.ToggleFire(false, true);
            BoomerogueMod.Sound("powerups/shield_on", Player.transform.position);
            Bubble.Show(BoomerogueMod.Instance.Mode.Room, this);
        }

        private void UpdateSpells(float dt)
        {
            Spells.Update(dt);
            if (immune > 0f && (immune -= dt) <= 0f) BoomerogueMod.Sound("powerups/shield_off", Player.transform.position);
            if (regeneration <= 0f || !Player.IsAlive()) return;
            regeneration -= dt;
            healed += dt;
            if (healed < 1f) return;
            healed -= 1f;
            Heal(Mathf.CeilToInt(MaxHealth * RegenPart));
        }

        /// <summary>The shine around an immune player. It blinks when it's about to end.</summary>
        private sealed class Bubble : MonoBehaviour
        {
            private Hero hero;
            private SpriteRenderer ring, fill;

            public static void Show(Room room, Hero hero)
            {
                var bubble = new GameObject("Bubble").AddComponent<Bubble>();
                bubble.transform.SetParent(room.Holder, false);
                bubble.hero = hero;
                var color = Spell.All[SpellKind.Immunity].Color;
                bubble.ring = Art.Flat(BoomerogueMod.Instance.Art.Ring, bubble.transform, color, 4.4f, 0f, 13);
                bubble.fill = Art.Flat(BoomerogueMod.Instance.Art.Dot, bubble.transform, new Color(color.r, color.g, color.b, 0.28f), 4.4f, 0f, 12);
                bubble.LateUpdate();
            }

            private void LateUpdate()
            {
                if (hero.Player == null || !hero.IsImmune) { Destroy(gameObject); return; }
                var at = hero.Player.transform.position;
                transform.position = new Vector3(at.x, at.y, -2.2f);
                transform.localScale = Vector3.one * (1f + 0.05f * Mathf.Sin(Time.time * 7f));
                ring.enabled = fill.enabled = hero.immune > 1f || hero.immune % 0.25f > 0.1f;
            }
        }

        /// <summary>The coins this player gets for one picked up: the fractions are kept for the next ones.</summary>
        public int CoinsFor(int coins)
        {
            extraCoins += coins * (CoinRate - 1f);
            int extra = Mathf.FloorToInt(extraCoins + 0.001f);
            extraCoins -= extra;
            return coins + extra;
        }

        /// <summary>Takes the blow off the shield first, then off the health.</summary>
        private void Lose(int amount)
        {
            if (run.Kind == RoomKind.Hub || IsImmune) return;
            int felt = Mathf.Max(1, Mathf.RoundToInt(amount * (1f - Resistance))), stopped = Mathf.Min(Shield, felt);
            Shield -= stopped;
            Health = Mathf.Max(0, Health - (felt - stopped));
            var hud = BoomerogueMod.Instance.Mode.Hud;
            if (stopped > 0) hud.Pop(Player.transform.position, "-" + stopped, Colors.Shield);
            if (felt > stopped) hud.Pop(Player.transform.position + new Vector3(stopped > 0 ? 1.4f : 0f, 0f), "-" + (felt - stopped), Colors.Red);
        }

        /// <summary>A monster got the player. Returns false if it missed.</summary>
        public bool Hurt(int amount, Vector2 direction, bool squash = false)
        {
            if (!Player.IsAlive() || Player.IsDashing || Player.IsInvulnerable || Player.isSpawningIn || IsImmune || !Game.IsPlaying) return false;
            if (Player.IsShielded)
            {
                Player.ShieldTakesDamage();
                Player.StartPushback(direction * 1.2f, 0.2f, 0.15f);
                return true;
            }
            Lose(amount);
            if (IsOut)
            {
                // With themselves as the killer, the game takes the last life.
                Player.SetKiller(Player);
                if (!Player.IsFrozen && !squash) Player.character.Slice(-direction);
                Player.Die(squash ? Actor.DeathType.squished : Actor.DeathType.melee);
                return true;
            }
            if (Player.IsFrozen) Player.Unfreeze();
            Player.StopAiming();
            Player.StartPushback(direction * 1.1f, 0.18f, 0.12f);
            Player.character.SetFacialExpression(FacialExpression.hurt);
            Player.playerInput.StartVibration(0.6f, 0.15f);
            Player.StartCoroutine(Player.TemporaryInvulnerability(SafeTime));
            BoomerogueMod.Sound("combat/disarm_hit", Player.transform.position);
            Game.View.Shake(0.2f, 0.2f);
            return true;
        }

        /// <summary>
        /// The game is about to defeat the player by itself, e.g. because of a hole or a moving wall.
        /// Here it only costs some health: if any is left, they come back at once.
        /// </summary>
        public void BeforeDeath()
        {
            if (!IsOut) Lose(FallDamage);
            if (Player.killer == null) Player.SetKiller(Player);
            // The game takes one, and lets the player come back if any are left.
            Player.numLivesLeft = IsOut ? 1 : SpareLives;
        }

        public void Update()
        {
            UpdateSpells(Time.unscaledDeltaTime);
            if (!Player.isOnFire || !Player.IsAlive()) { burning = 0f; return; }
            // In the game fire always defeats; here it hurts for a while, then goes out.
            Player.burnTimer = 0f;
            float before = burning;
            burning += Time.deltaTime;
            if (Mathf.Floor(burning / BurnPause) == Mathf.Floor(before / BurnPause)) return;
            Lose(BurnDamage);
            BoomerogueMod.Sound("combat/disarm_hit", Player.transform.position);
            if (IsOut)
            {
                Player.SetKiller(Player);
                Player.Die(Actor.DeathType.fire);
            }
            else if (burning > BurnPause * 3f) Player.ToggleFire(false, true);
        }

        /// <summary>Bought back at the Merchant's.</summary>
        public void Revive()
        {
            Health = Mathf.CeilToInt(MaxHealth / 2f);
            Shield = MaxShield;
        }

        /// <summary>What the game needs to see to bring a player back after a fall.</summary>
        public const int SpareLives = 2;
        private const int FallDamage = 25, BurnDamage = 6;
        private const float BurnPause = 0.6f, RegenPart = 0.05f;
        private float burning;
    }
}
