using RimWorld;
using System.Collections.Generic;
using System.Linq;
using Verse;

namespace AnomaliesExpected
{
    public class ShiftingPawnEntry : IExposable
    {
        public Pawn pawn;
        public IntVec3 startCell;
        public IntVec3 destCell;
        public int startTick;
        public int flightTicks;
        public int postLandSlowTicks;
        public bool breakRoofOnLanding;
        public int lastStepIndex = 0;

        public void ExposeData()
        {
            Scribe_References.Look(ref pawn, "pawn");
            Scribe_Values.Look(ref startCell, "startCell");
            Scribe_Values.Look(ref destCell, "destCell");
            Scribe_Values.Look(ref startTick, "startTick");
            Scribe_Values.Look(ref flightTicks, "flightTicks");
            Scribe_Values.Look(ref postLandSlowTicks, "postLandSlowTicks");
            Scribe_Values.Look(ref breakRoofOnLanding, "breakRoofOnLanding");
            Scribe_Values.Look(ref lastStepIndex, "lastStepIndex", 0);
        }
    }
}