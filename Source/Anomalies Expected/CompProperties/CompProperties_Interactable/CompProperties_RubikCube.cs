using RimWorld;
using System.Collections.Generic;
using Verse;

namespace AnomaliesExpected
{
    public class CompProperties_RubikCube : CompProperties_Interactable
    {
        public int tickPerShift = 480;
        public int tickPerActivation = 500;
        public int tickPerDeactivation = 500;
        public float startShakeBase = 0.40f;
        public FloatRange startShakeRange = new(0.25f, 0.60f);
        public float endShakeBase = 0.85f;
        public FloatRange endShakeRange = new(0.55f, 1.20f);
        public HediffDef slowdownHediffDef;

        public CompProperties_RubikCube()
        {
            compClass = typeof(Comp_RubikCube);
        }
    }
}
