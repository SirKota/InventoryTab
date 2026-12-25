using UnityEngine;

using Verse;

using InventoryTab.Helpers;

namespace InventoryTab
{
    //The options, saved by the game between sessions
    public class InventoryTabSettings : ModSettings {
        public bool searchMap = false;
        public bool searchPawns = false;
        public bool searchShipChunks = false;
        public bool autoUpdate = true;
        public float autoUpdateTimeInterval = 5f;
        public SortOrder sortOrder = SortOrder.Price;

        public override void ExposeData() {
            base.ExposeData();
            Scribe_Values.Look(ref searchMap, "searchMap", false);
            Scribe_Values.Look(ref searchPawns, "searchPawns", false);
            Scribe_Values.Look(ref searchShipChunks, "searchShipChunks", false);
            Scribe_Values.Look(ref autoUpdate, "autoUpdate", true);
            Scribe_Values.Look(ref autoUpdateTimeInterval, "autoUpdateTimeInterval", 5f);
            Scribe_Values.Look(ref sortOrder, "sortOrder", SortOrder.Price);
        }
    }

    //Loaded by the game at startup; owns the settings and adds the
    //options to Options > Mod Settings
    public class InventoryTabMod : Mod {
        public static InventoryTabMod Instance { get; private set; }
        public static InventoryTabSettings Settings { get; private set; }

        private readonly OptionsHelper _settingsPageOptions = new OptionsHelper(null);

        public InventoryTabMod(ModContentPack content) : base(content) {
            Instance = this;
            Settings = GetSettings<InventoryTabSettings>();
        }

        public override string SettingsCategory() {
            return "Inventory Tab";
        }

        public override void DoSettingsWindowContents(Rect inRect) {
            _settingsPageOptions.DrawOptions(inRect);
        }

        //Saves the options to disk
        public static void Save() {
            if (Instance != null) { Instance.WriteSettings(); }
        }
    }
}
