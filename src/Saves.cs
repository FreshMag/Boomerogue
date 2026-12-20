using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Newtonsoft.Json;
using Newtonsoft.Json.Converters;
using Smile.API;

namespace Boomerogue
{
    /// <summary>What a character keeps from one run to the next. Hats don't matter: it belongs to the watermelon, the milk, the sushi...</summary>
    internal sealed class CharacterSave
    {
        public int Tokens;
        public Dictionary<Upgrade, int> Levels = new Dictionary<Upgrade, int>();
        /// <summary>Bought from the dice, waiting for the next run.</summary>
        public List<Upgrade> NextRun = new List<Upgrade>();
        public PowerupType NextPower = PowerupType.None;
        /// <summary>The primary spell first.</summary>
        public List<SpellKind> Spells = new List<SpellKind> { SpellKind.LightBeam, SpellKind.SlowTime };

        [JsonIgnore] public bool HasProgress => Tokens > 0 || NextRun.Count > 0 || NextPower != PowerupType.None || Levels.Values.Any(l => l > 0);

        public int LevelOf(Upgrade upgrade) => Levels.TryGetValue(upgrade, out int level) ? level : 0;

        /// <summary>The file can be edited by hand, or come from another version.</summary>
        public void Repair()
        {
            Tokens = Math.Max(0, Tokens);
            Levels = Levels ?? new Dictionary<Upgrade, int>();
            foreach (var upgrade in Levels.Keys.ToList()) Levels[upgrade] = Math.Max(0, Math.Min(Upgrades.MaxLevel, Levels[upgrade]));
            NextRun = (NextRun ?? new List<Upgrade>()).Distinct().ToList();
            var known = new[] { SpellKind.LightBeam, SpellKind.SlowTime };
            Spells = (Spells ?? new List<SpellKind>()).Where(known.Contains).Union(known).ToList();
        }
    }

    internal sealed class SaveSlot
    {
        public int BestRoom, Runs;
        public Dictionary<CharacterType, CharacterSave> Characters = new Dictionary<CharacterType, CharacterSave>();

        public CharacterSave Of(CharacterType character)
        {
            if (!Characters.TryGetValue(character, out var save)) Characters[character] = save = new CharacterSave();
            return save;
        }

        public bool HasProgress(CharacterType character) => Characters.TryGetValue(character, out var save) && save.HasProgress;
    }

    /// <summary>The three saves. They're next to the game's own, so that updating or removing the mod doesn't touch them.</summary>
    internal sealed class Saves
    {
        public const int Count = 3;

        private sealed class Content
        {
            public int Format = 1, Last;
            public SaveSlot[] Slots = new SaveSlot[Count];
        }

        private static readonly JsonSerializerSettings settings = new JsonSerializerSettings
        {
            Formatting = Formatting.Indented,
            Converters = { new StringEnumConverter() },
            // Otherwise the saved spells would be added to the default ones.
            ObjectCreationHandling = ObjectCreationHandling.Replace,
        };

        private readonly BoomerogueMod mod;
        private Content content;

        public Saves(BoomerogueMod mod) { this.mod = mod; }

        private static string FilePath => Game.Get<DataManager>().platformData.GetPath("Boomerogue.json");

        private Content Data
        {
            get
            {
                if (content == null) content = Load();
                return content;
            }
        }

        public int Last => Data.Last;
        public SaveSlot this[int slot] => Data.Slots[slot];

        /// <summary>The save in use: the last one chosen.</summary>
        public SaveSlot Current => Data.Slots[Data.Last] ?? (Data.Slots[Data.Last] = NewSlot());

        public void Choose(int slot)
        {
            Data.Last = slot;
            _ = Current;
            Save();
        }

        public void Delete(int slot)
        {
            Data.Slots[slot] = null;
            Save();
        }

        /// <summary>The record from before there were saves goes to the first one.</summary>
        private SaveSlot NewSlot()
        {
            var slot = new SaveSlot { BestRoom = mod.OldBestRoom };
            mod.OldBestRoom.Value = 0;
            return slot;
        }

        private Content Load()
        {
            string path = FilePath;
            Content loaded = null;
            if (File.Exists(path))
            {
                try { loaded = JsonConvert.DeserializeObject<Content>(File.ReadAllText(path), settings); }
                catch (Exception e) when (e is JsonException || e is IOException || e is UnauthorizedAccessException)
                {
                    mod.Log.Error("Could not read the saves: " + e.Message);
                    // Set aside, so that the next save doesn't destroy what could still be recovered.
                    try { File.Copy(path, path + ".unreadable", true); } catch (IOException) { } catch (UnauthorizedAccessException) { }
                }
            }
            loaded = loaded ?? new Content();
            var slots = loaded.Slots ?? new SaveSlot[0];
            Array.Resize(ref slots, Count);
            loaded.Slots = slots;
            loaded.Last = Math.Max(0, Math.Min(Count - 1, loaded.Last));
            foreach (var slot in slots.Where(s => s != null))
            {
                slot.Characters = (slot.Characters ?? new Dictionary<CharacterType, CharacterSave>()).Where(c => c.Value != null).ToDictionary(c => c.Key, c => c.Value);
                foreach (var character in slot.Characters.Values) character.Repair();
            }
            return loaded;
        }

        public void Save()
        {
            try
            {
                string path = FilePath, fresh = path + ".new";
                Directory.CreateDirectory(Path.GetDirectoryName(path));
                File.WriteAllText(fresh, JsonConvert.SerializeObject(Data, settings));
                if (File.Exists(path)) File.Replace(fresh, path, null);
                else File.Move(fresh, path);
            }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException) { mod.Log.Error("Could not write the saves: " + e.Message); }
        }
    }
}
