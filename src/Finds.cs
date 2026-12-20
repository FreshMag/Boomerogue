using System.Linq;
using Smile.API;
using UnityEngine;

namespace Boomerogue
{
    /// <summary>The chest of a treasure room, with a spell inside. Any blow opens it.</summary>
    internal sealed class Chest : MonoBehaviour, ITarget
    {
        private const float OpenTime = 0.55f, ShowTime = 1.6f;
        private Room room;
        private Model model;
        private SpriteRenderer glow;
        private float age, opened = -1f;
        private bool given;

        public Vector2 Position { get; private set; }
        public float Radius => 1.6f;
        public bool IsHittable => opened < 0f;
        /// <summary>The players have seen what was inside.</summary>
        public bool IsDone => opened > OpenTime + ShowTime;

        public static Chest Place(Room room, Vector2 at)
        {
            var model = Model.Create("chest", at, room.Holder, 1.5f, 4.6f);
            Shop.Solid(model, new Vector2(3.4f, 2.3f));
            model.Turn(180f);
            var chest = model.gameObject.AddComponent<Chest>();
            chest.room = room;
            chest.model = model;
            chest.Position = at;
            chest.glow = Art.Flat(BoomerogueMod.Instance.Art.Shadow, model.transform, Colors.Of(RoomKind.Treasure), 10f, 0.03f);
            Game.View.AddCameraTarget(model.transform, 1f, 0.6f);
            return chest;
        }

        public void Hit(Blow blow)
        {
            if (opened >= 0f) return;
            opened = 0f;
            // Not ui/charge_up: it's a loop, and would never stop.
            BoomerogueMod.Sound("environment/manhole_cover", Position);
        }

        private void Update()
        {
            if (!Game.IsPlaying) return;
            age += Time.deltaTime;
            glow.color = new Color(1f, 0.85f, 0.4f, 0.4f + 0.12f * Mathf.Sin(age * 3f));
            if (opened < 0f)
            {
                // Something inside wants to get out.
                float jump = Mathf.Max(0f, Mathf.Sin(age * 9f)) * (age % 2.2f < 0.7f ? 1f : 0f);
                model.Body.localPosition = new Vector3(0, jump * 0.18f, 0);
                model.Pose("lid", Vector3.zero, new Vector3(-jump * 9f, 0, 0));
                return;
            }
            opened += Time.deltaTime;
            float part = Mathf.Clamp01(opened / OpenTime);
            model.Body.localPosition = Vector3.zero;
            model.Body.localScale = new Vector3(1f + 0.1f * Mathf.Sin(part * Mathf.PI), 1f - 0.14f * Mathf.Sin(part * Mathf.PI), 1f);
            model.Pose("lid", Vector3.zero, new Vector3(-112f * part * part, 0, 0));
            if (part < 1f || given) return;
            given = true;
            Finds.Spell(room, Position);
        }
    }

    /// <summary>The icon of what has just been found: comes up, floats for a while and vanishes.</summary>
    internal sealed class Prize : MonoBehaviour
    {
        private const float Time = 4.5f;
        private SpriteRenderer icon, back;
        private float age;

        public static void Show(Room room, Vector2 at, Sprite sprite, Color color)
        {
            var prize = new GameObject("Prize").AddComponent<Prize>();
            prize.transform.SetParent(room.Holder, false);
            prize.transform.position = at;
            prize.back = Art.Flat(BoomerogueMod.Instance.Art.Shadow, prize.transform, color, 0f, 0f, 18);
            prize.icon = Art.Flat(sprite, prize.transform, Color.white, 0f, 0f, 19);
            for (int i = 0; i < 3; i++) Game.Particles.PlayPFX(PFXType.SparkleBurst, new Vector3(at.x, at.y, -1.5f - i), color);
        }

        private void Update()
        {
            age += UnityEngine.Time.deltaTime;
            if (age >= Time) { Destroy(gameObject); return; }
            float rise = 1f - Mathf.Pow(1f - Mathf.Clamp01(age / 0.6f), 3f), size = rise * Mathf.Clamp01((Time - age) / 0.3f);
            var at = new Vector3(0, 0, -1f - 3.6f * rise - 0.2f * Mathf.Sin(age * 3f));
            icon.transform.localPosition = at;
            icon.transform.localScale = Vector3.one * size * 3.4f / Mathf.Max(0.01f, icon.sprite.bounds.size.y);
            back.transform.localPosition = at + new Vector3(0, 0, 0.1f);
            back.transform.localScale = Vector3.one * size * (6.5f + 0.5f * Mathf.Sin(age * 5f));
        }
    }

    /// <summary>Spells and talents found during a run. Like tokens, they're for everybody, and they're saved at once.</summary>
    internal static class Finds
    {
        /// <summary>For those who have nothing more to learn from what's been found.</summary>
        private const int Consolation = 2;

        private static CharacterSave[] SavesOf(Run run) => Game.Players.Select(p => run.HeroOf(p).Save).Distinct().ToArray();

        /// <summary>A random spell, more likely one that somebody doesn't have yet. Never one that everybody has brought to the last level, unless they all are.</summary>
        private static SpellKind PickSpell(Run run)
        {
            var saves = SavesOf(run);
            var all = Boomerogue.Spell.All.Keys.Select(s => (Kind: s, Weight: saves.Sum(save => save.LevelOf(s) == 0 ? 3 : save.LevelOf(s) < Boomerogue.Spell.MaxLevel ? 1 : 0))).ToArray();
            if (all.All(s => s.Weight == 0)) return all[Random.Range(0, all.Length)].Kind;
            int pick = Random.Range(0, all.Sum(s => s.Weight));
            return all.First(s => (pick -= s.Weight) < 0).Kind;
        }

        public static void Spell(Room room, Vector2 at)
        {
            var kind = PickSpell(room.Run);
            var spell = Boomerogue.Spell.All[kind];
            Prize.Show(room, at, spell.Icon, spell.Color);
            BoomerogueMod.Sound("ui/unlock_item");
            foreach (var player in Game.Players)
            {
                var hero = room.Run.HeroOf(player);
                int level = hero.Save.Learn(kind);
                if (level == 0) hero.Save.Tokens += Consolation;
                if (player.IsAlive()) player.Say(level == 0 ? Text.Get("found.max", Consolation) : level == 1 ? Text.Get("found.new") : Text.Get("found.level", level), 3f);
            }
            BoomerogueMod.Instance.Saves.Save();
            BoomerogueMod.Instance.Mode.Hud.Announce(spell.Name, Text.Get("found.spell"));
        }

        /// <summary>What the Mold King leaves behind. False if there's nothing left to find.</summary>
        public static bool Talent(Room room, Vector2 at)
        {
            var saves = SavesOf(room.Run);
            var missing = Talents.All.Where(t => saves.Any(s => !s.Talents.Contains(t))).OrderByDescending(t => saves.Count(s => !s.Talents.Contains(t)) + Random.value * 0.9f).ToArray();
            if (missing.Length == 0) return false;
            var talent = missing[0];
            Prize.Show(room, at, Talents.Icon(talent), Talents.Color);
            BoomerogueMod.Sound("ui/unlock_item");
            foreach (var player in Game.Players)
            {
                var hero = room.Run.HeroOf(player);
                bool isNew = !hero.Save.Talents.Contains(talent);
                if (isNew) hero.Save.Talents.Add(talent);
                else hero.Save.Tokens += Consolation;
                if (player.IsAlive()) player.Say(isNew ? Text.Get("found.new") : Text.Get("found.max", Consolation), 3f);
            }
            BoomerogueMod.Instance.Saves.Save();
            BoomerogueMod.Instance.Mode.Hud.Announce(Talents.Name(talent), Text.Get("found.talent"));
            return true;
        }
    }
}
