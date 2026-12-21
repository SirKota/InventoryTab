using System;
using System.Collections.Generic;
using System.Linq;

using RimWorld;
using Verse;

namespace InventoryTab
{
    public class Slot : IComparable<Slot> {
        //This is the thing that is in this slot
        public Thing thingInSlot { get; private set; }
        public MainTabWindow_Inventory.Tabs tab { get; private set; }

        public string thingId;

        //This is all of the thing stack that was found
        public List<Thing> groupedThings;
        public int stackSize;
        //How many of the stacks are carried, worn or equipped by a pawn
        public int pawnHeldCount;

        //Cached when the slot is made so sorting and searching don't
        //recalculate them every frame
        public readonly float marketValue;
        public readonly string searchText;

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
            this.searchText = thing.Label + " " + thing.LabelNoCount;
        }

        public void Add(Thing thing) {
            groupedThings.Add(thing);
            stackSize += thing.stackCount;
            if (IsHeldByPawn(thing)) pawnHeldCount++;
            _sortedStacks = null;
        }

        public static bool IsHeldByPawn(Thing thing) {
            return thing.ParentHolder is Pawn_ApparelTracker
                || thing.ParentHolder is Pawn_EquipmentTracker
                || thing.ParentHolder is Pawn_InventoryTracker;
        }

        //Used for when List<T>.Sort is called, most valuable first
        public int CompareTo(Slot other) {
            return other.marketValue.CompareTo(marketValue);
        }
    }
}
