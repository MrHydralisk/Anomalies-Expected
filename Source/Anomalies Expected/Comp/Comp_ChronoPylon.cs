using RimWorld;
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Verse;
using Verse.Noise;
using Verse.Sound;

namespace AnomaliesExpected
{
    public class Comp_ChronoPylon : ThingComp
    {
        public CompProperties_ChronoPylon Props => (CompProperties_ChronoPylon)props;

        public CompPowerTrader PowerComp => powerCompCached ?? (powerCompCached = parent.TryGetComp<CompPowerTrader>());
        private CompPowerTrader powerCompCached;

        protected float Radius => parent.def.specialDisplayRadius;
        protected Map map => parent.Map;

        private Sustainer sustainer;
        public bool isPowered => PowerComp?.PowerOn ?? true;

        private static List<Thing> tmpThings = new List<Thing>();

        public override void CompTickRare()
        {
            if (isPowered)
            {
                SendChronoWave();
                if (!Props.soundWorking.NullOrUndefined())
                {
                    if (sustainer == null || sustainer.Ended)
                    {
                        sustainer = Props.soundWorking.TrySpawnSustainer(SoundInfo.InMap(parent));
                    }
                    sustainer.Maintain();
                }
                else if (sustainer != null && !sustainer.Ended)
                {
                    sustainer.End();
                }
            }
        }

        public void SendChronoWave()
        {
            tmpThings.Clear();
            foreach (IntVec3 cell in GenRadial.RadialCellsAround(parent.Position, Radius, useCenter: true))
            {
                if (!cell.InBounds(map))
                {
                    continue;
                }
                tmpThings.AddRangeUnique(cell.GetThingList(map));
            }
            for (int i = 0; i < tmpThings.Count; i++)
            {
                Thing thing = tmpThings[i];
                if (thing is Plant plant)
                {
                    float oldGrowth = plant.Growth;
                    bool isMature = plant.LifeStage == PlantLifeStage.Mature;
                    plant.Age += Props.TicksFromWave;
                    plant.Growth += Props.TicksFromWave * plant.GrowthPerTick;
                    if (((!isMature && plant.LifeStage == PlantLifeStage.Mature) || (int)(oldGrowth * 10f) != (int)(plant.Growth * 10f)) && plant.CurrentlyCultivated())
                    {
                        map.mapDrawer.MapMeshDirty(plant.Position, MapMeshFlagDefOf.Things);
                    }
                }
            }
            tmpThings.Clear();
        }

        public override IEnumerable<Gizmo> CompGetGizmosExtra()
        {
            foreach (Gizmo gizmo in base.CompGetGizmosExtra())
            {
                yield return gizmo;
            }
            if (DebugSettings.ShowDevGizmos)
            {
                yield return new Command_Action
                {
                    action = delegate
                    {
                        SendChronoWave();
                    },
                    defaultLabel = "Dev: Chrono Wave",
                    defaultDesc = "Generate Chrono Wave."
                };
            }
        }

        public override void PostExposeData()
        {
            //Scribe_Values.Look(ref TickTillNextSpawn, "TickTillNextSpawn", Props.TickPerSpawn);
            //Scribe_References.Look(ref Source, "Source");
        }

        //public override string CompInspectStringExtra()
        //{
        //    List<string> inspectStrings = new List<string>();
        //    if (isConnected)
        //    {
        //        inspectStrings.Add("AnomaliesExpected.BloodPump.Connected".Translate(Source.LabelCap));
        //        inspectStrings.Add("AnomaliesExpected.BloodPump.TimeTillSpawn".Translate(TickTillNextSpawn.ToStringTicksToPeriod()));
        //    }
        //    else
        //    {
        //        inspectStrings.Add("AnomaliesExpected.BloodPump.NotConnected".Translate());
        //    }
        //    return String.Join("\n", inspectStrings);
        //}
    }
}
