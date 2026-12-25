using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;

using RimWorld;
using Verse;

namespace InventoryTab
{
    //The ways the list can be sorted. The settings file saves these by name, and each
    //one needs an InventoryTab_Sort... text in the language files
    public enum SortOrder {
        Price,
        Name,
        Amount,
        TotalValue
    }

    public class Slot {
        //This is the thing that is in this slot
        public Thing thingInSlot { get; private set; }
        public MainTabWindow_Inventory.Tabs tab { get; private set; }

        public string thingId;

        //This is all of the thing stack that was found
        public List<Thing> groupedThings;
        public int stackSize;
        //How many of the stacks are carried, worn or equipped by a pawn
        public int pawnHeldCount;

        //Cached when the slot is made so sorting doesn't recalculate it every time
        public readonly float marketValue;

        //What all the stacks are worth together, worked out the first time it's needed
        private float? _totalValue;
        public float TotalValue {
            get {
                if (_totalValue == null) {
                    float total = 0;
                    foreach (Thing thing in groupedThings) {
                        if (thing.Destroyed == false) { total += thing.MarketValue * thing.stackCount; }
                    }
                    _totalValue = total;
                }
                return _totalValue.Value;
            }
        }

        //The names of all the stacks, built the first time something is searched for
        private HashSet<string> _searchNames;

        //The stacks sorted biggest first, built the first time the slot is expanded
        private List<Thing> _sortedStacks;
        public List<Thing> SortedStacks {
            get {
                if (_sortedStacks == null) {
                    _sortedStacks = groupedThings.OrderByDescending(t => t.stackCount).ToList();
                }
                return _sortedStacks;
            }
        }

        public Slot(Thing thing, string tId, MainTabWindow_Inventory.Tabs tab) {
            this.thingInSlot = thing;
            this.thingId = tId;
            this.tab = tab;

            this.groupedThings = new List<Thing>();
            groupedThings.Add(thing);
            this.stackSize = thing.stackCount;
            if (IsHeldByPawn(thing)) pawnHeldCount++;

            this.marketValue = thing.MarketValue;
        }

        public void Add(Thing thing) {
            groupedThings.Add(thing);
            stackSize += thing.stackCount;
            if (IsHeldByPawn(thing)) pawnHeldCount++;
            _sortedStacks = null;
            _searchNames = null;
            _totalValue = null;
        }

        //True if any stack in the slot matches, so searching for "masterwork" finds
        //the one masterwork rifle in a group of normal ones
        public bool MatchesSearch(Regex search) {
            if (_searchNames == null) {
                _searchNames = new HashSet<string>();
                foreach (Thing thing in groupedThings) {
                    //A corpse that was destroyed since the scan has no name anymore
                    if (thing.Destroyed) { continue; }
                    _searchNames.Add(thing.Label);
                    _searchNames.Add(thing.LabelNoCount);
                }
            }

            foreach (string name in _searchNames) {
                if (search.IsMatch(name)) { return true; }
            }
            return false;
        }

        public static bool IsHeldByPawn(Thing thing) {
            return thing.ParentHolder is Pawn_ApparelTracker
                || thing.ParentHolder is Pawn_EquipmentTracker
                || thing.ParentHolder is Pawn_InventoryTracker;
        }

        //Used to sort the list, names from A to Z and everything else highest first.
        //Ties go by name, otherwise they swap places every time the list updates
        public static int Compare(Slot a, Slot b, SortOrder order) {
            int result = 0;
            if (order == SortOrder.Price)      { result = b.marketValue.CompareTo(a.marketValue); }
            if (order == SortOrder.Amount)     { result = b.stackSize.CompareTo(a.stackSize); }
            if (order == SortOrder.TotalValue) { result = b.TotalValue.CompareTo(a.TotalValue); }

            if (result != 0) { return result; }
            return string.Compare(a.thingId, b.thingId, StringComparison.CurrentCulture);
        }
    }
}
