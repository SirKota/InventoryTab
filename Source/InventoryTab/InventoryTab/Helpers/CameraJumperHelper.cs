using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

using Verse;

namespace InventoryTab.Helpers
{
    public static class CameraJumperHelper{

        //Tell us the last thing we jumped to
        private static Thing _lastJumpedThing;
        //The index of the things we already jumped to
        private static int _jumpIndex;
        
        //This takes a whole list of things but will only jump to one at a time.
        //The game clears the selection when it jumps, so select things after this
        public static void Jump(List<Thing> things) {
            //if the thing list only has one thing in it we don't need to
            // do the loop code
            if (things.Count == 1) {
                CameraJumper.TryJumpAndSelect(things[0]);

                //Resets the variable used for loop jumping
                ResetTracking(things[0]);
                return;
            }

            //if the thing currently looping is not the same as the last thing
            //then avoid the looping code and jump to the first in the list
            if (_lastJumpedThing != things[0]) {
                CameraJumper.TryJumpAndSelect(things[0]);
                //Resets the variable used for loop jumping
                ResetTracking(things[0]);
                return;
            }

            //If we made it this far then we need to do a loop jump
            _jumpIndex++;

            //this will keep it looping
            if (_jumpIndex > things.Count - 1) {
                _jumpIndex = 0;
            }

            CameraJumper.TryJumpAndSelect(things[_jumpIndex]);
        }

        private static void ResetTracking(Thing thing) {
            _lastJumpedThing = thing;
            _jumpIndex = 0;
        }

    }
}
