using CommunityToolkit.HighPerformance;
using RimWorld;
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Verse;
using Verse.Noise;
using Verse.Sound;
using Waylith.AssetBake;

namespace AnomaliesExpected
{
    public class Comp_ChronoPylon : ThingComp
    {
        public CompProperties_ChronoPylon Props => (CompProperties_ChronoPylon)props;

        public static readonly string[] RomanHours = ["I", "II", "III", "IV", "V", "VI", "VII", "VIII", "IX", "X", "XI", "XII"];

        protected float Radius => parent.def.specialDisplayRadius;
        protected Map map => parent.Map;

        private Sustainer sustainer;

        private static List<Plant> tmpPlants = new List<Plant>();
        public IEnumerable<IntVec3> GrowableCells;
        FloatRange daytimeRange = new FloatRange(0.25f, 0.75f);

        public override void PostSpawnSetup(bool respawningAfterLoad)
        {
            base.PostSpawnSetup(respawningAfterLoad);
            GrowableCells = GenRadial.RadialCellsAround(parent.Position, Radius, true);
            CompSchedule ScheduleComp = parent.TryGetComp<CompSchedule>();
            if (ScheduleComp != null)
            {
                daytimeRange = new FloatRange(ScheduleComp.Props.startTime, ScheduleComp.Props.endTime);
            }
        }

        public override void CompTickRare()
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

        public void SendChronoWave()
        {
            tmpPlants.Clear();
            foreach (IntVec3 cell in GrowableCells)
            {
                if (!cell.InBounds(map))
                {
                    continue;
                }
                Plant plant = cell.GetPlant(map);
                if (plant != null && !(plant.def.Size.Area > 1 && tmpPlants.Contains(plant)))
                {
                    tmpPlants.Add(plant);
                }
            }
            for (int i = 0; i < tmpPlants.Count; i++)
            {
                Plant plant = tmpPlants[i];
                float oldGrowth = plant.Growth;
                bool isMature = plant.LifeStage == PlantLifeStage.Mature;
                plant.Age += Props.TicksFromWave;
                plant.Growth += Props.TicksFromWave * plant.GrowthPerTick;
                if (((!isMature && plant.LifeStage == PlantLifeStage.Mature) || (int)(oldGrowth * 10f) != (int)(plant.Growth * 10f)) && plant.CurrentlyCultivated())
                {
                    map.mapDrawer.MapMeshDirty(plant.Position, MapMeshFlagDefOf.Things);
                }
            }
            if (!tmpPlants.Empty())
            {
                FleckMaker.Static(parent.TrueCenter(), map, FleckDefOf.PsycastAreaEffect, 2.33f);
            }
            tmpPlants.Clear();
        }

        public override IEnumerable<Gizmo> CompGetGizmosExtra()
        {
            foreach (Gizmo gizmo in base.CompGetGizmosExtra())
            {
                yield return gizmo;
            }
            if (DesignatorUtility.FindAllowedDesignator<Designator_ZoneAdd_Growing>() != null)
            {
                Command_Action command_Action = new Command_Action();
                command_Action.action = MakeMatchingGrowZone;
                command_Action.hotKey = KeyBindingDefOf.Misc2;
                command_Action.defaultDesc = "CommandSunLampMakeGrowingZoneDesc".Translate();
                command_Action.icon = ContentFinder<Texture2D>.Get("UI/Designators/ZoneCreate_Growing");
                command_Action.defaultLabel = "CommandSunLampMakeGrowingZoneLabel".Translate();
                yield return command_Action;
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

        private void MakeMatchingGrowZone()
        {
            Designator_ZoneAdd_Growing designator = DesignatorUtility.FindAllowedDesignator<Designator_ZoneAdd_Growing>();
            designator.DesignateMultiCell(GrowableCells.Where((IntVec3 iv3) => designator.CanDesignateCell(iv3).Accepted));
        }

        public override string CompInspectStringExtra()
        {
            List<string> inspectStrings = new List<string>();
            float curDayPercent = GenLocalDate.DayPercent(map);
            if (!daytimeRange.Includes(curDayPercent))
            {
                inspectStrings.Add("AnomaliesExpected.ChronoPylon.CompInspectString.Night".Translate());
            }
            else
            {
                int romanHourIndex = Mathf.Clamp(Mathf.FloorToInt(((curDayPercent - daytimeRange.TrueMin) / daytimeRange.Span) * 12f), 0, 11);
                inspectStrings.Add("AnomaliesExpected.ChronoPylon.CompInspectString.Day".Translate(RomanHours[romanHourIndex]));
            }
            return String.Join("\n", inspectStrings);
        }
    }
}
