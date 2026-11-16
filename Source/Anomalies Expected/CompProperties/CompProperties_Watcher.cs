using System.Collections.Generic;
using Verse;

namespace AnomaliesExpected
{
    public class CompProperties_Watcher : CompProperties
    {
        public int TickPerSpawn;
        public SoundDef soundWorking;
        public int SearchDurationsSec = 30;
        public int ReloadUnderSec = 10;
        public List<MentalBreakDef> ExcludeMentalBreaks = new List<MentalBreakDef>();
        public ThingDef MoteMaintenance;

        public CompProperties_Watcher()
        {
            compClass = typeof(Comp_Watcher);
        }
    }
}
