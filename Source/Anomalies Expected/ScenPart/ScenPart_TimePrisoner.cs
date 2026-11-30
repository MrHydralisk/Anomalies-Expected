using RimWorld;
using System.Linq;
using Verse;

namespace AnomaliesExpected
{
    public class ScenPart_TimePrisoner : ScenPart
    {
        public override void PostMapGenerate(Map map)
        {
            base.PostMapGenerate(map);

            Pawn firstPawn = Find.GameInitData?.startingAndOptionalPawns?.FirstOrDefault();
            if (firstPawn == null || (Find.GameInitData?.startingAndOptionalPawns?.Any(p => (p?.health?.hediffSet?.GetFirstHediffOfDef(HediffDefOfLocal.Hediff_AESpeedometerFragment) ?? null) != null) ?? false))
            {
                return;
            }
            Hediff_SpeedometerFragmentLevel hediffSpeedometerFragment = HediffMaker.MakeHediff(HediffDefOfLocal.Hediff_AESpeedometerFragment, firstPawn) as Hediff_SpeedometerFragmentLevel;
            hediffSpeedometerFragment.isScenario = true;
            hediffSpeedometerFragment.SetLevelTo(4);
            firstPawn.health.AddHediff(hediffSpeedometerFragment);
            Thing chronoDial = ThingMaker.MakeThing(ThingDefOfLocal.AE_ChronoDialPrime);
            MinifiedThing minifiedBuilding = chronoDial.MakeMinified();
            if (minifiedBuilding != null && firstPawn?.inventory?.innerContainer != null)
            {
                if (!firstPawn.inventory.innerContainer.TryAdd(minifiedBuilding))
                {
                    if (firstPawn.Spawned)
                    {
                        GenPlace.TryPlaceThing(minifiedBuilding, firstPawn.Position, firstPawn.Map, ThingPlaceMode.Near);
                    }
                    else
                    {
                        Log.Error("TryBringChronoDial failed");
                        return;
                    }
                }
            }
        }

        public override string Summary(Scenario scen)
        {
            if (scen?.AllParts.Any(sp => (sp is ScenPart_RequireEndingUnlock lockPart) && !lockPart.IsUnlocked) ?? false)
            {
                return $"<color=#ff6666>{"AnomaliesExpected.Misc.Redacted".Translate()}</color>";
            }
            return base.Summary(scen);
        }

        public override void ExposeData()
        {
            base.ExposeData();
        }
    }
}
