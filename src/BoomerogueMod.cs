using Smile;
using Smile.API;

namespace Boomerogue
{
    internal enum Difficulty { Easy, Normal, Hard }

    public sealed class BoomerogueMod : ModBase
    {
        internal static BoomerogueMod Instance { get; private set; }

        internal ConfigEntry<int> Hearts, MerchantEvery, BestRoom;
        internal ConfigEntry<Difficulty> Difficulty;
        internal Art Art { get; private set; }
        internal RogueMode Mode { get; private set; }

        public override void OnLoad()
        {
            Difficulty = Config.Choice("difficulty", Boomerogue.Difficulty.Normal, "difficulty", "difficulty.help",
                "difficulty.easy", "difficulty.normal", "difficulty.hard");
            Hearts = Config.Number("hearts", 3, 2, 5, "hearts", "hearts.help");
            MerchantEvery = Config.Number("merchantEvery", 4, 3, 8, "merchantEvery", "merchantEvery.help");
            BestRoom = Config.Hidden("bestRoom", 0);
        }

        public override void OnEnable()
        {
            Instance = this;
            Art = new Art(this);
            Mode = new RogueMode(this);
            GameModes.Add(Mode);
            Hooks.Install(this);
            UI.AddMainMenuButton("Boomerogue", QuickStart.Open);
        }

        public override void OnDisable() => Mode.End();

        /// <summary>One of the game's sounds, at a point of the field.</summary>
        internal static void Sound(string name, UnityEngine.Vector3? at = null) => Instance.Audio.PlayGameSound("event:/" + name, at);
    }
}
