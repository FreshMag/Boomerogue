using Smile;
using Smile.API;
using UnityEngine;

namespace Boomerogue
{
    internal enum Difficulty { Easy, Normal, Hard }

    public sealed class BoomerogueMod : ModBase
    {
        internal static BoomerogueMod Instance { get; private set; }

        internal ConfigEntry<int> MerchantEvery;
        /// <summary>From version 1.0, when there were no saves.</summary>
        internal ConfigEntry<int> OldBestRoom;
        internal ConfigEntry<Difficulty> Difficulty;
        /// <summary>One for each place in the spell book: primary and secondary.</summary>
        internal KeyBind[] SpellKeys;
        internal Art Art { get; private set; }
        internal Saves Saves { get; private set; }
        internal RogueMode Mode { get; private set; }

        public override void OnLoad()
        {
            Difficulty = Config.Choice("difficulty", Boomerogue.Difficulty.Normal, "difficulty", "difficulty.help",
                "difficulty.easy", "difficulty.normal", "difficulty.hard");
            MerchantEvery = Config.Number("merchantEvery", 4, 3, 8, "merchantEvery", "merchantEvery.help");
            OldBestRoom = Config.Hidden("bestRoom", 0);
            SpellKeys = new[]
            {
                Keys.Add("spell1", "key.spell1", KeyCode.U, KeyCode.F, PadButton.RightBumper),
                Keys.Add("spell2", "key.spell2", KeyCode.I, KeyCode.G, PadButton.LeftBumper),
            };
        }

        public override void OnEnable()
        {
            Instance = this;
            Art = new Art(this);
            Saves = new Saves(this);
            Mode = new RogueMode(this);
            GameModes.Add(Mode);
            Hooks.Install(this);
            UI.AddMainMenuButton("Boomerogue", new SlotMenu(this).Open);
        }

        public override void OnDisable()
        {
            Mode.End();
            QuickStart.SetActive(false);
        }

        /// <summary>One of the game's sounds, at a point of the field.</summary>
        internal static void Sound(string name, Vector3? at = null) => Instance.Audio.PlayGameSound("event:/" + name, at);
    }
}
