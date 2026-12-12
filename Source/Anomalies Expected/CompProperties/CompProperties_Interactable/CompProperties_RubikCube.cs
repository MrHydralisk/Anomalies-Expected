using RimWorld;
using Verse;

namespace AnomaliesExpected
{
    public class CompProperties_RubikCube : CompProperties_Interactable
    {
        public int tickPerShift = 480;
        public int tickPerActivation = 500;
        public int tickPerDeactivation = 500;
        public IntRange tickPerActivity = new(2500, 10000);
        public IntRange activityGainOnInteraction = new(0, 3);
        public float startShakeBase = 0.40f;
        public FloatRange startShakeRange = new(0.25f, 0.60f);
        public float endShakeBase = 0.85f;
        public FloatRange endShakeRange = new(0.55f, 1.20f);

        public int countTilesOnlyAfter = 10;
        public float damagePerTileMult = 0.5f;
        public float damageDownedMult = 0.25f;
        public float damagePawnCollisionMult = 0.5f;
        public float damageBorderCollisionMult = 0.2f;

        public int hediffDurationPerDistance = 5000;
        public HediffDef slowdownHediffDef;
        public HediffDef tunnelingHediffDef;

        public CompProperties_RubikCube()
        {
            compClass = typeof(Comp_RubikCube);
        }
    }
}
