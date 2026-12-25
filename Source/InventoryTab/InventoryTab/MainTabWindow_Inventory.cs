using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using System.Linq;

using UnityEngine;

using RimWorld;
using Verse;

using InventoryTab.Helpers;

namespace InventoryTab{
    public class MainTabWindow_Inventory : MainTabWindow {

        //This is used for convenience’s sake
        public enum Tabs {
            All,
            Foods,
            Manufactured,
            RawResources,
            Items,
            Weapons,
            Apperal,
            Building,
            Chunks,
            Corpses
        }
        //Sets the size of the window
        public override Vector2 RequestedTabSize
        {
            get
            {
                return new Vector2(600f, 750f);
            }
        }

        //Used to define the height of the slot for the items
        private const float _slotHeight = 32;
        //Height of a row showing a single stack inside an expanded item group
        private const float _stackRowHeight = 28;
        //How far stack rows are indented under their item group
        private const float _stackIndent = 32;
        //Where the item list starts, below the header and the two rows of tabs
        private const float _listTop = 37f + _slotHeight * 3;

        //Hold the position of the scroll
        private Vector2 _scrollPosition;
        //What tab is currently being viewed
        private Tabs _currentTab = Tabs.All;

        //Used for searching items
        private string _searchFor = "";
        private Regex _searchRegex;

        private List<Thing> _things = new List<Thing>();
        //Every slot found on the last scan, for all tabs
        private List<Slot> _allSlots = new List<Slot>();
        //The slots for the current tab and search, sorted. Only rebuilt when something changes.
        private List<Slot> _visibleSlots = new List<Slot>();

        //Which item groups are expanded to show their individual stacks.
        //Keyed by the slot's thingId so it survives the auto update refresh.
        private HashSet<string> _expandedSlots = new HashSet<string>();

        private float _timer;

        //Set when the map needs to be scanned again
        private bool _dirty = false;
        //Set when the tab or search changed and the visible list needs rebuilding
        private bool _filterDirty = true;

        //A holder for all the options
        private OptionsHelper _options;

        private static Texture2D _settingsTex;
        private static Texture2D _searchTex;
        private static Texture2D _pawnTex;
        //Size of the marker shown on items a pawn is holding
        private const float _pawnMarkerSize = 20;

        public MainTabWindow_Inventory() {
            this._options = new OptionsHelper(this);
        }

        public override void PostOpen() {
            base.PostOpen();
            //Reset this to zero, because it retains it;s position form the
            //previous time it was opened
            this._scrollPosition = Vector2.zero;

            //Set it so it's in the map view, no point seeing the items you have in world view
            //plus the selector might not work right in planet view(untested)
            Find.World.renderer.wantedMode = RimWorld.Planet.WorldRenderMode.None;

            UpdateThings();
            _timer = _options.AutoUpdateTimeInterval;
        }

        //The game calls this once per frame. It calls DoWindowContents several times
        //per frame, counting down in there made the timer run more than twice as fast
        public override void WindowUpdate() {
            base.WindowUpdate();

            _timer -= Time.deltaTime;
            if (_options.AutoUpdate == true && _timer < 0) {
                _dirty = true;
                _timer = _options.AutoUpdateTimeInterval;
            }
        }

        public override void DoWindowContents(Rect inRect) {
            //Cache the font and anchor before changing it, so
            //later we can set it back to what it was before.
            GameFont fontBefore = Text.Font;
            TextAnchor anchorBefore = Text.Anchor;

            if (_dirty == true) { UpdateThings(); }

            //Draw the header; options, search and how many items were found
            DrawHeader(inRect, _things.Count);
            //Draws the tabs
            DrawTabs(inRect);

            if (_filterDirty == true) { RebuildVisibleSlots(); }

            //Draw all the items based on tabs and options
            DrawMainRect(inRect, _visibleSlots);

            //Reset the font and anchor after we are done drawing all our stuff
            Text.Font = fontBefore;
            Text.Anchor = anchorBefore;
        }

        public override void PostClose(){
            if (Find.WindowStack.IsOpen<Dialog_Options>() == true){
                Find.WindowStack.TryRemove(typeof(Dialog_Options));
            }

            base.PostClose();
        }

        //Scans the map for items and groups them. This is the expensive part,
        //so it only runs on open, on the auto update timer, or when asked.
        public void UpdateThings() {
            _things = ItemFinderHelper.GetAllMapItems(Find.CurrentMap, _options);
            _allSlots = CombineThings(_things);

            _dirty = false;
            _filterDirty = true;
        }

        public void Dirty() {
            _dirty = true;
        }

        //Things can be used up, butchered or burned between two scans. There's nothing
        //left to draw or select then, so skip it and scan again
        private bool IsGone(Thing thing) {
            if (thing.Destroyed == false) { return false; }
            _dirty = true;
            return true;
        }

        //Filters the slots by tab and search and sorts them, once per change
        //instead of every frame
        private void RebuildVisibleSlots() {
            _visibleSlots.Clear();
            for (int i = 0; i < _allSlots.Count; i++) {
                Slot slot = _allSlots[i];
                if (_currentTab != Tabs.All && slot.tab != _currentTab) { continue; }
                if (_searchRegex != null && slot.MatchesSearch(_searchRegex) == false) { continue; }
                _visibleSlots.Add(slot);
            }

            SortOrder order = _options.SortOrder;
            _visibleSlots.Sort((a, b) => Slot.Compare(a, b, order));
            _filterDirty = false;
        }

        private void DrawHeader(Rect inRect, int itemCount) {
            if (_settingsTex == null) {
                _settingsTex = ContentFinder<Texture2D>.Get("UI/settings", true);
                _searchTex = ContentFinder<Texture2D>.Get("UI/search", true);
                _pawnTex = ContentFinder<Texture2D>.Get("UI/InventoryTab_Pawn", true);
            }

            //Draw a label for all the items found
            Rect label = new Rect(0, 0, 256, 25);
            Text.Font = GameFont.Small;
            Widgets.Label(label, "TotalFound".Translate() + ": " + itemCount);
            //Draw the search bar
            Rect searchOptions = new Rect(0, 25, 200, 25);
            string newSearch = Widgets.TextField(searchOptions, _searchFor);
            if (newSearch != _searchFor) {
                _searchFor = newSearch;
                _searchRegex = BuildSearchRegex(newSearch);
                _filterDirty = true;
            }

            //Next to the search bar is the button to pick the sort order
            Rect sortRect = new Rect(searchOptions.xMax + 10, searchOptions.y, 170, searchOptions.height);
            if (Widgets.ButtonText(sortRect, "InventoryTab_SortBy".Translate(SortOrderLabel(_options.SortOrder))) == true) {
                OpenSortMenu();
            }

            Rect optionsRect = new Rect(inRect.width - 25, 0, 25, 25);
            TooltipHandler.TipRegion(optionsRect, new TipSignal("Options".Translate()));
            if (Widgets.ButtonImage(optionsRect, _settingsTex) == true) {
                if (Find.WindowStack.IsOpen<Dialog_Options>() == true) {
                    Find.WindowStack.TryRemove(typeof(Dialog_Options));
                }
                else {
                    Find.WindowStack.Add(new Dialog_Options(_options));
                }
            }

            Rect searchRect = new Rect(optionsRect.x - 35, 0, 25, 25);
            TooltipHandler.TipRegion(searchRect, new TipSignal("Search".Translate()));
            if (Widgets.ButtonImage(searchRect, _searchTex) == true) {
                _dirty = true;
            }

        }

        private static string SortOrderLabel(SortOrder order) {
            return ("InventoryTab_Sort" + order).Translate();
        }

        private void OpenSortMenu() {
            List<FloatMenuOption> choices = new List<FloatMenuOption>();
            foreach (SortOrder order in Enum.GetValues(typeof(SortOrder))) {
                choices.Add(new FloatMenuOption(SortOrderLabel(order), delegate () {
                    _options.SortOrder = order;
                    _scrollPosition = Vector2.zero;
                    //The same slots in a different order, so there's no need to scan the map
                    _filterDirty = true;
                }));
            }
            Find.WindowStack.Add(new FloatMenu(choices));
        }

        //Search still accepts regex, but a half typed pattern like "(" falls back
        //to a plain text search instead of throwing an error every frame
        private static Regex BuildSearchRegex(string search) {
            if (string.IsNullOrEmpty(search)) { return null; }
            try {
                return new Regex(search, RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
            }
            catch (ArgumentException) {
                return new Regex(Regex.Escape(search), RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
            }
        }

        private void DrawTabs(Rect rect) {
            Rect tabRect = new Rect(rect);
            //Need to give it a minY or they get drawn one pixel tall
            tabRect.yMin += 120f;

            List<TabRecord> tabs = new List<TabRecord>();

            //Creating all the tabs, we have to reCreate all these at runtime because they don't update
            tabs.Add(new TabRecord("TabAll".Translate(),          delegate () { TabClick(Tabs.All); },          _currentTab == Tabs.All));
            tabs.Add(new TabRecord("TabFoods".Translate(),        delegate () { TabClick(Tabs.Foods); },        _currentTab == Tabs.Foods));
            tabs.Add(new TabRecord("TabManufactured".Translate(), delegate () { TabClick(Tabs.Manufactured); }, _currentTab == Tabs.Manufactured));
            tabs.Add(new TabRecord("TabRawResources".Translate(), delegate () { TabClick(Tabs.RawResources); }, _currentTab == Tabs.RawResources));
            tabs.Add(new TabRecord("TabItems".Translate(),        delegate () { TabClick(Tabs.Items); },        _currentTab == Tabs.Items));

            tabs.Add(new TabRecord("TabWeapons".Translate(),      delegate () { TabClick(Tabs.Weapons); },      _currentTab == Tabs.Weapons));
            tabs.Add(new TabRecord("TabApparel".Translate(),      delegate () { TabClick(Tabs.Apperal); },      _currentTab == Tabs.Apperal));
            tabs.Add(new TabRecord("TabBuildings".Translate(),    delegate () { TabClick(Tabs.Building); },     _currentTab == Tabs.Building));
            tabs.Add(new TabRecord("TabChunks".Translate(),       delegate () { TabClick(Tabs.Chunks); },       _currentTab == Tabs.Chunks));
            tabs.Add(new TabRecord("TabCorpses".Translate(),      delegate () { TabClick(Tabs.Corpses); },      _currentTab == Tabs.Corpses));

            //Draw the tabs, the last argument is how many rows you want
            TabDrawer.DrawTabs(tabRect, tabs, 2, 200);
        }

        private void DrawMainRect(Rect inRect, List<Slot> slots) {
            Rect mainRect = new Rect(inRect.x, inRect.y + _listTop, inRect.width, inRect.height - _listTop);

            //Work out how tall the list is, counting the stack rows of expanded groups
            float totalHeight = 0;
            for (int i = 0; i < slots.Count; i++) {
                totalHeight += _slotHeight;
                if (_expandedSlots.Contains(slots[i].thingId)) {
                    totalHeight += slots[i].groupedThings.Count * _stackRowHeight;
                }
            }

            //Only rows inside this range are on screen, everything else is skipped
            float visibleTop = _scrollPosition.y;
            float visibleBottom = _scrollPosition.y + mainRect.height;

            //This is for the scrolling
            Rect viewRect = new Rect(0, 0, mainRect.width - 16f, totalHeight + 6f);
            Widgets.BeginScrollView(mainRect, ref _scrollPosition, viewRect);
            {
                float y = 0;
                for (int i = 0; i < slots.Count; i++) {
                    Slot slot = slots[i];

                    if (y + _slotHeight >= visibleTop && y <= visibleBottom) {
                        Rect slotRect = new Rect(32, y, viewRect.width - 32, _slotHeight);

                        //For every second slot hightlight it to make it a bit easier to see
                        if (i % 2 == 1) Widgets.DrawLightHighlight(slotRect);

                        Widgets.DrawHighlightIfMouseover(slotRect);

                        //Draw the slot
                        DrawThingSlot(slot, slotRect);
                    }
                    y += _slotHeight;

                    //Draw every stack of the item underneath it when expanded
                    if (_expandedSlots.Contains(slot.thingId)) {
                        float blockHeight = slot.groupedThings.Count * _stackRowHeight;
                        if (y + blockHeight >= visibleTop && y <= visibleBottom) {
                            List<Thing> stacks = slot.SortedStacks;
                            for (int j = 0; j < stacks.Count; j++) {
                                float rowY = y + j * _stackRowHeight;
                                if (rowY + _stackRowHeight < visibleTop) { continue; }
                                if (rowY > visibleBottom) { break; }
                                Rect stackRect = new Rect(32 + _stackIndent, rowY, viewRect.width - 32 - _stackIndent, _stackRowHeight);
                                DrawStackRow(stacks[j], stackRect);
                            }
                        }
                        y += blockHeight;
                    }
                }
            }
            Widgets.EndScrollView();
        }

        private void DrawThingSlot(Slot slot, Rect slotRect) {
            Thing thing = slot.thingInSlot;
            if (IsGone(thing) == true) { return; }

            //Draw the image of the thing
            Rect imageRect = new Rect(slotRect.x, slotRect.y, 32f, 32f);
            Widgets.ThingIcon(imageRect, thing);

            Widgets.InfoCardButton(slotRect.x + imageRect.width + 5, slotRect.y, thing.def);

            Text.Font = GameFont.Small;
            Text.Anchor = TextAnchor.MiddleLeft;

            Rect labelRect = new Rect(slotRect);
            labelRect.x += imageRect.width + 35;
            labelRect.width -= imageRect.width + 35 + _pawnMarkerSize + 6;

            //Set the label for the thing, we use custom stacksize so we have to set it here
            string thingLabel = slot.thingId + " (x" + slot.stackSize + ")";
            //If item is a humanlike corpse we want to display their name
            if (slot.tab == Tabs.Corpses && thing is Corpse corpse && corpse.InnerPawn != null && corpse.InnerPawn.def.race.Humanlike == true){
                thingLabel = thing.Label;
            }

            if (Widgets.ButtonInvisible(labelRect) == true){
                //Handles clicking of the slot, this was a bitch to get working correctly
                HandleClick(slot.groupedThings);
            }

            Widgets.Label(labelRect, thingLabel);

            //Marker at the end of the row when pawns are holding some of this item
            if (slot.pawnHeldCount > 0) {
                Rect markerRect = new Rect(slotRect.xMax - _pawnMarkerSize - 4, slotRect.y + (slotRect.height - _pawnMarkerSize) / 2f, _pawnMarkerSize, _pawnMarkerSize);
                GUI.DrawTexture(markerRect, _pawnTex);
                TooltipHandler.TipRegion(markerRect, new TipSignal("HeldByPawnsTip".Translate(slot.pawnHeldCount, slot.groupedThings.Count)));
            }

            //The button in front of the item that expands it to show every stack
            bool expanded = _expandedSlots.Contains(slot.thingId);
            Rect rectDropDown = new Rect(4, slotRect.y + 4, 24, 24);
            TooltipHandler.TipRegion(rectDropDown, new TipSignal((expanded ? "HideStacks" : "ShowStacks").Translate(slot.groupedThings.Count)));
            if (Widgets.ButtonImage(rectDropDown, expanded ? TexButton.Collapse : TexButton.Reveal) == true) {
                if (expanded) _expandedSlots.Remove(slot.thingId);
                else _expandedSlots.Add(slot.thingId);
            }

        }

        //Draws one stack of an item inside an expanded item group
        private void DrawStackRow(Thing thing, Rect rowRect) {
            if (IsGone(thing) == true) { return; }

            Widgets.DrawBoxSolid(rowRect, new Color(1f, 1f, 1f, 0.03f));
            Widgets.DrawHighlightIfMouseover(rowRect);

            Rect iconRect = new Rect(rowRect.x, rowRect.y + 2, 24, 24);
            Widgets.ThingIcon(iconRect, thing);

            Text.Font = GameFont.Small;
            Text.Anchor = TextAnchor.MiddleLeft;

            //LabelCap already includes the stack count, quality and hit points.
            //The name gets the whole row, up to the pawn marker
            Rect labelRect = new Rect(iconRect.xMax + 6, rowRect.y, rowRect.xMax - iconRect.xMax - 6 - _pawnMarkerSize - 10, rowRect.height);
            Widgets.Label(labelRect, thing.LabelCap.Truncate(labelRect.width));

            //Marker at the end of the row when a pawn is holding this stack
            if (Slot.IsHeldByPawn(thing)) {
                Rect markerRect = new Rect(rowRect.xMax - _pawnMarkerSize - 4, rowRect.y + (rowRect.height - _pawnMarkerSize) / 2f, _pawnMarkerSize, _pawnMarkerSize);
                GUI.DrawTexture(markerRect, _pawnTex);
            }

            //Only build the tooltip text when the mouse is actually over the row
            //Hovering still shows where the stack is (stockpile, shelf, or who has it)
            if (Mouse.IsOver(rowRect)) {
                TooltipHandler.TipRegion(rowRect, new TipSignal(thing.LabelCap + "\n" + GetStackLocation(thing)));
            }

            //Clicking a stack selects and jumps to just that stack
            if (Widgets.ButtonInvisible(rowRect) == true) {
                HandleClick(new List<Thing> { thing });
            }
        }

        //Finds the pawn holding a thing, if any, and how it's holding it
        private static Pawn GetHoldingPawn(Thing thing, out string howKey) {
            if (thing.ParentHolder is Pawn_ApparelTracker apparel) { howKey = "StackWornBy"; return apparel.pawn; }
            if (thing.ParentHolder is Pawn_EquipmentTracker equipment) { howKey = "StackEquippedBy"; return equipment.pawn; }
            if (thing.ParentHolder is Pawn_InventoryTracker inventory) { howKey = "StackCarriedBy"; return inventory.pawn; }
            howKey = null;
            return null;
        }

        //Describes where a stack is, e.g. "Stockpile zone 1", "Worn by Bob", "Bookcase"
        private string GetStackLocation(Thing thing) {
            Pawn pawn = GetHoldingPawn(thing, out string key);

            if (pawn != null) {
                string name = pawn.LabelShortCap;
                if (pawn.Dead) name += " (" + "StackDead".Translate() + ")";
                return key.Translate(name);
            }

            if (thing.Spawned) {
                SlotGroup group = thing.GetSlotGroup();
                if (group != null && group.parent != null) {
                    return group.parent.SlotYielderLabel().CapitalizeFirst();
                }
                return "StackOnGround".Translate();
            }

            //Kept inside furniture, like a bookcase or an outfit stand
            Thing holder = thing.SpawnedParentOrMe;
            return holder != null ? holder.LabelCap : "";
        }

        private void TabClick(Tabs tab) {
            _currentTab = tab;
            _scrollPosition = Vector2.zero;
            //Switching tabs only needs the list filtered again, not a whole new map scan
            _filterDirty = true;
        }

        //Selects every thing in the list (or the pawn, corpse or furniture holding it)
        //and jumps the camera to one of them
        private void HandleClick(List<Thing> things) {
            //Leave out anything that's gone or was taken off the map since the last scan
            List<Thing> found = things.FindAll(t => t.Destroyed == false && t.SpawnedParentOrMe != null);
            if (found.Count < things.Count) { _dirty = true; }

            Find.Selector.ClearSelection();
            if (found.Count == 0) { return; }

            //Jump to one of them, cycling through them on repeated clicks. This has to
            //come first, because the game clears the selection when it jumps
            CameraJumperHelper.Jump(found);

            //Then select all of them. SpawnedParentOrMe is the thing itself when it's
            //lying around, or whatever is holding it
            for (int i = 0; i < found.Count; i++) {
                Find.Selector.Select(found[i].SpawnedParentOrMe);
            }
        }

        //Combines all the things into easier to manage slots
        private List<Slot> CombineThings(List<Thing> things) {
            Dictionary<string, Slot> slotMap = new Dictionary<string, Slot>();
            List<Slot> result = new List<Slot>();

            for (int i = 0; i < things.Count; i++) {
                Thing thing = things[i];
                string tId = thing.LabelCapNoCount.Split('(')[0].Trim().CapitalizeFirst();

                //If a slot already exists for the thing then add it to it
                if (slotMap.TryGetValue(tId, out Slot existing)) {
                    existing.Add(thing);
                    continue;
                }

                //Create a new slot
                Slot s = new Slot(thing, tId, AssignTab(thing));
                slotMap.Add(tId, s);
                result.Add(s);
            }

            return result;
        }

        private Tabs AssignTab(Thing thing) {

            //For some reason a thing that's been minifide dosen't have a thing categories
            //but as far as i know it;s the only thing that dosen't so just add it to the builing tab
            if (thing.def.thingCategories == null) {
                return Tabs.Building;
            }

            ThingDef def = thing.def;
            if (def.IsWithinCategory(ThingCategoryDefOf.Foods))        return Tabs.Foods;
            if (def.IsWithinCategory(ThingCategoryDefOf.Manufactured)) return Tabs.Manufactured;
            if (def.IsWithinCategory(ThingCategoryDefOf.ResourcesRaw)) return Tabs.RawResources;
            if (def.IsWithinCategory(ThingCategoryDefOf.Items))        return Tabs.Items;
            if (def.IsWithinCategory(ThingCategoryDefOf.Weapons))      return Tabs.Weapons;
            if (def.IsWithinCategory(ThingCategoryDefOf.Apparel))      return Tabs.Apperal;
            if (def.IsWithinCategory(ThingCategoryDefOf.Buildings))    return Tabs.Building;
            if (def.IsWithinCategory(ThingCategoryDefOf.Chunks))       return Tabs.Chunks;
            if (def.IsWithinCategory(ThingCategoryDefOf.Corpses))      return Tabs.Corpses;

            return Tabs.All;
        }


    }
}
