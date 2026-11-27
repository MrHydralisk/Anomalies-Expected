using Verse;

namespace AnomaliesExpected
{
    public class CompProperties_ChronoDial : CompProperties
    {
        public int TicksFromWave = 2500;

        public CompProperties_ChronoDial()
        {
            compClass = typeof(Comp_ChronoDial);
        }
    }
}
