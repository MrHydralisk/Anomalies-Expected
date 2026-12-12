using System.Collections.Generic;
using Verse;

namespace AnomaliesExpected
{
    public class ShiftingPawnEntry : IExposable
    {
        public Pawn pawn;
        public IntVec3 startCell;
        public IntVec3 destCell;
        public int tickCaught = -1;
        public List<float> pendingCrushDamages = [];
        public int debuffDuration;
        public float slowdownSeverity;
        public float instabilitySeverity;

        public void ExposeData()
        {
            Scribe_References.Look(ref pawn, "pawn");
            Scribe_Values.Look(ref startCell, "startCell");
            Scribe_Values.Look(ref destCell, "destCell");
            Scribe_Values.Look(ref tickCaught, "tickCaught", -1);
            Scribe_Values.Look(ref debuffDuration, "debuffDurationTicks", 0);
            Scribe_Values.Look(ref slowdownSeverity, "slowdownSeverity", 0);
            Scribe_Values.Look(ref instabilitySeverity, "tunnelingSeverity", 0);
            Scribe_Collections.Look(ref pendingCrushDamages, "pendingCrushDamages", LookMode.Value);
            if (Scribe.mode == LoadSaveMode.PostLoadInit && pendingCrushDamages == null)
            {
                pendingCrushDamages = [];
            }
        }
    }
}