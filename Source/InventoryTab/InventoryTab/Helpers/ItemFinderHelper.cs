using System;
using System.Collections.Generic;

using RimWorld;
using Verse;

namespace InventoryTab.Helpers
{
    public class ItemFinderHelper {

        //This is how we get all the items on the map
        public static List<Thing> GetAllMapItems(Map map, OptionsHelper options){
            List<Thing> results = new List<Thing>();
            if (map == null) { return results; }

            List<Thing> allThings = map.listerThings.AllThings;
            bool searchPawns = options.SearchPawns;
            bool wholeMap = options.SearchWholeMap;

            for (int i = 0; i < allThings.Count; i++){
                Thing thing = allThings[i];

                //Only items, and cheap checks first so most things are skipped quickly
                if (thing.def.category != ThingCategory.Item) { continue; }
                //If not searching the whole map, it has to be in a stockpile or shelf
                if (wholeMap == false && thing.IsInAnyStorage() == false) { continue; }
                //Skip anything hidden under the fog of war
                if (thing.Position.Fogged(map) == true) { continue; }

                //Check for apparel and if it has some add it to the list
                CorpseApparelHandler(thing, results, searchPawns);
                //add the thing to the list
                results.Add(thing);
            }

            //Bookcases and outfit stands keep their things inside, so those aren't in the
            //list of everything on the map. They are storage, so they always count
            List<IHaulSource> furniture = map.haulDestinationManager.AllHaulSourcesListForReading;
            for (int i = 0; i < furniture.Count; i++) {
                if (furniture[i] is Thing building && building.Position.Fogged(map) == true) { continue; }

                ThingOwner contents = furniture[i].GetDirectlyHeldThings();
                if (contents != null) { results.AddRange(contents); }
            }

            //Handled all the searching all the pawns inventorys
            if (searchPawns == true){
                foreach (Pawn pawn in map.mapPawns.AllPawnsSpawned) {
                    //Colonists, slaves, the colony's animals and mechs, and prisoners
                    if (pawn == null || (pawn.Faction != Faction.OfPlayer && pawn.IsPrisonerOfColony == false)) { continue; }

                    //Add all the thing from the pawns inventory
                    if (pawn.inventory != null){
                        results.AddRange(pawn.inventory.GetDirectlyHeldThings());
                    }
                    //Add all the thing the pawn has equiped
                    if (pawn.equipment != null){
                        results.AddRange(pawn.equipment.GetDirectlyHeldThings());
                    }
                    //Add all the thing the pawn is wearing Apperal
                    if (pawn.apparel != null){
                        results.AddRange(pawn.apparel.GetDirectlyHeldThings());
                    }
                }
            }

            //Another mod can leave a destroyed thing in an inventory. Leave those out, the
            //window scans again whenever it finds one so it would never stop scanning
            results.RemoveAll(thing => thing.Destroyed);

            return results;
        }

        private static void CorpseApparelHandler(Thing thing, List<Thing> things, bool searchPawns) {
            if (searchPawns == false) { return; }

            //Corpses of animals, mechanoids and some modded creatures don't wear apparel
            Corpse corpse = thing as Corpse;
            if (corpse == null || corpse.InnerPawn == null || corpse.InnerPawn.apparel == null) { return; }

            //Add pawns apparel to list
            things.AddRange(corpse.InnerPawn.apparel.GetDirectlyHeldThings());
        }

    }
}
