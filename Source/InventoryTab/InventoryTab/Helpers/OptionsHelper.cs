using System;
using System.Collections.Generic;

using UnityEngine;

using Verse;

namespace InventoryTab.Helpers
{
    public class OptionsHelper {

        //The options live in InventoryTabMod.Settings so the game saves them between sessions
        private static InventoryTabSettings S { get => InventoryTabMod.Settings; }

        public bool SearchWholeMap { get => S.searchMap; }
        public bool SearchPawns { get => S.searchPawns; }
        public bool SearchShipChunk { get => S.searchShipChunks; }

        public bool AutoUpdate { get => S.autoUpdate; }
        //Never refresh more often than this; a 0 second timer would rescan the map every frame
        private const float _minUpdateInterval = 0.5f;
        public float AutoUpdateTimeInterval { get => Mathf.Max(_minUpdateInterval, S.autoUpdateTimeInterval); }

        //Picked from the button next to the search bar, so it's saved right away
        public SortOrder SortOrder {
            get => S.sortOrder;
            set { S.sortOrder = value; InventoryTabMod.Save(); }
        }

        private const float _optionsHeight = 32;
        private const float _indexJumper = 30;

        private MainTabWindow_Inventory _window;

        public OptionsHelper(MainTabWindow_Inventory window) {
            this._window = window;
        }

        public void DrawOptions(Rect inRect) {
            //Put back at the end, the game logs an error when it's left changed
            TextAnchor anchorBefore = Text.Anchor;

            int index = 1;
            float optionsX = 200;

            //Draw the option for searching the whole map
            Text.Anchor = TextAnchor.MiddleLeft;
            Rect rectStockpile = new Rect(0, _indexJumper, 128, 32);
            Widgets.Label(rectStockpile, "SearchMap".Translate());
            //This rect is created for the checkbox so when you mouse over it, it tells you what it does
            Rect checkBoxRect = new Rect(rectStockpile.x + optionsX, rectStockpile.y, 24, 24);
            Widgets.Checkbox(checkBoxRect.x, checkBoxRect.y, ref S.searchMap);
            //add a tooltip for the searchMap option
            TooltipHandler.TipRegion(checkBoxRect, new TipSignal("SearchMapToolTip".Translate()));
            index++;

            //Draw the option for searching the pawns
            Rect rectPawn = new Rect(0, index * _indexJumper, 128, 32);
            Widgets.Label(rectPawn, "SearchPawns".Translate());
            //This rect is created for the checkbox so when you mouse over it, it tells you what it does
            checkBoxRect = new Rect(rectPawn.x + optionsX, rectPawn.y, 24, 24);
            Widgets.Checkbox(checkBoxRect.x, checkBoxRect.y, ref S.searchPawns);
            //add a tooltip for the searchMap option
            TooltipHandler.TipRegion(checkBoxRect, new TipSignal("SearchPawnsToolTip".Translate()));
            index++;
            
            Rect rectAutoUpdate = new Rect(0, index * _indexJumper, 128, 32);
            Widgets.Label(rectAutoUpdate, "AutoUpdate".Translate());
            checkBoxRect = new Rect(rectAutoUpdate.x + optionsX, rectAutoUpdate.y, 24, 24);
            Widgets.Checkbox(checkBoxRect.x, checkBoxRect.y, ref S.autoUpdate);
            TooltipHandler.TipRegion(rectAutoUpdate, new TipSignal("AutoUpdateToolTip".Translate()));
            index++;

            Rect rectTimeInterval = new Rect(0, index * _indexJumper, 256, 32);
            Widgets.Label(rectTimeInterval, string.Format("AutoUpdateTimeInterval".Translate() + ": {0}", AutoUpdateTimeInterval));
            Rect floatRect = new Rect(rectTimeInterval.x + optionsX, rectTimeInterval.y + 10, 128, 32);
            //Snap to half seconds so the label doesn't show long decimals
            S.autoUpdateTimeInterval = Mathf.Round(Widgets.HorizontalSlider(floatRect, AutoUpdateTimeInterval, _minUpdateInterval, 5) * 2f) / 2f;
            
            //_window is null when drawn from the game's Mod Settings page
            if (Widgets.ButtonInvisible(inRect) == true && _window != null) {
                _window.Dirty();
            }

            Text.Anchor = anchorBefore;
        }

    }
}
