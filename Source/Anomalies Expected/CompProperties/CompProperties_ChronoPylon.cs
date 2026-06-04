using Verse;

namespace AnomaliesExpected
{
    public class CompProperties_ChronoPylon : CompProperties
    {
        public int TicksFromWave = 2500;
        public SoundDef soundWorking;

        public CompProperties_ChronoPylon()
        {
            compClass = typeof(Comp_ChronoPylon);
        }
    }
}
