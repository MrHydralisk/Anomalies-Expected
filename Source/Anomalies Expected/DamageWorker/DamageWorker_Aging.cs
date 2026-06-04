using RimWorld;
using System.Collections.Generic;
using UnityEngine;
using Verse;
using static HarmonyLib.Code;
using Verse.Noise;

namespace AnomaliesExpected
{
    public class DamageWorker_Aging : DamageWorker
    {
        private static List<Thing> thingsToAffect = new List<Thing>();

        public override DamageResult Apply(DamageInfo dinfo, Thing thing)
        {
            AE_DamageDefExtension damageDefExtension = dinfo.Def.GetModExtension<AE_DamageDefExtension>();
            if (damageDefExtension != null)
            {
                if (!damageDefExtension.isDealDamageToSelf && thing == dinfo.Instigator)
                {
                    return new DamageResult();
                }
                long ticksAged = Mathf.CeilToInt(3600000L * dinfo.Amount);
                if (thing is Pawn pawn)
                {
                    float OrganicMult = pawn.def.race.IsFlesh ? 1 : damageDefExtension.DamageMultiplierForNonOrganic;
                    DamageResult damageResult = new DamageResult();
                    foreach (BodyPartRecord bodyPartRecord in pawn.RaceProps.body.AllParts)
                    {
                        if (bodyPartRecord.coverageAbs > 0f && !pawn.health.hediffSet.PartIsMissing(bodyPartRecord))
                        {
                            Hediff hediff = HediffMaker.MakeHediff(def.hediff, pawn, bodyPartRecord);
                            hediff.Severity = bodyPartRecord.def.GetMaxHealth(pawn) * (OrganicMult * dinfo.Amount / 400);
                            pawn.health.AddHediff(hediff, bodyPartRecord, dinfo, damageResult);
                        }
                    }
                    pawn.ageTracker.AgeBiologicalTicks += ticksAged;
                    return damageResult;
                }
                else
                {
                    if (thing is Plant plant)
                    {
                        int TicksAged = (int)ticksAged;
                        float oldGrowth = plant.Growth;
                        bool isMature = plant.LifeStage == PlantLifeStage.Mature;
                        plant.Age += TicksAged;
                        plant.Growth += TicksAged * plant.GrowthPerTick;
                        if (((!isMature && plant.LifeStage == PlantLifeStage.Mature) || (int)(oldGrowth * 10f) != (int)(plant.Growth * 10f)) && plant.CurrentlyCultivated())
                        {
                            plant.Map.mapDrawer.MapMeshDirty(plant.Position, MapMeshFlagDefOf.Things);
                        }
                    }
                    dinfo.SetAmount(thing.MaxHitPoints * (dinfo.Amount / 100));
                }
            }
            return base.Apply(dinfo, thing);
        }
    }
}
