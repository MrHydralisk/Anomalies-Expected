using RimWorld;
using System.Collections.Generic;
using System.Linq;
using Verse;

namespace AnomaliesExpected
{
    public class ScenPart_AgitatedVoid : ScenPart
    {
        public IntRange ticksPerTrigger = new IntRange(240000, 480000);
        public IntRange incidentActiveDelayRange = new IntRange(2500, 10000);
        public int tickNextTrigger = -1;

        public override void PostGameStart()
        {
            base.PostGameStart();
            tickNextTrigger = Find.TickManager.TicksGame + ticksPerTrigger.RandomInRange;
        }

        public override void Tick()
        {
            base.Tick();
            if (Find.AnyPlayerHomeMap == null)
            {
                return;
            }
            else if (Find.TickManager.TicksGame >= tickNextTrigger)
            {
                if (Trigger())
                {
                    tickNextTrigger = Find.TickManager.TicksGame + ticksPerTrigger.RandomInRange;
                }
                else
                {
                    tickNextTrigger = Find.TickManager.TicksGame + 20000;
                }
            }
        }

        public bool Trigger()
        {
            Map map = Find.AnyPlayerHomeMap;
            List<IncidentDef> list = new List<IncidentDef>();
            foreach (EntityCodexEntryDef allDef in DefDatabase<EntityCodexEntryDef>.AllDefs)
            {
                if (allDef.provocationIncidents.NullOrEmpty() || !allDef.Discovered)
                {
                    continue;
                }
                foreach (IncidentDef provocationIncident in allDef.provocationIncidents)
                {
                    IncidentParms incidentParms = StorytellerUtility.DefaultParmsNow(provocationIncident.category, map);
                    incidentParms.bypassStorytellerSettings = true;
                    if (provocationIncident.Worker.ChanceFactorNow(incidentParms.target) > 0 && provocationIncident.Worker.CanFireNow(incidentParms))
                    {
                        list.Add(provocationIncident);
                    }
                }
            }
            if (list.TryRandomElementByWeight((IncidentDef id) => id.category == IncidentCategoryDefOf.ThreatBig ? 1f : id.category == IncidentCategoryDefOf.ThreatSmall ? 0.5f : 0.25f, out IncidentDef incidentToActivate))
            {
                IncidentParms incidentParms2 = StorytellerUtility.DefaultParmsNow(incidentToActivate.category, map);
                incidentParms2.bypassStorytellerSettings = true;
                Find.Storyteller.incidentQueue.Add(incidentToActivate, Find.TickManager.TicksGame + incidentActiveDelayRange.RandomInRange, incidentParms2);
                return true;
            }
            return false;
        }

        public override string Summary(Scenario scen)
        {
            if (scen?.AllParts.Any(sp => (sp is ScenPart_RequireEndingUnlock lockPart) && !lockPart.IsUnlocked) ?? false)
            {
                return $"<color=#ff6666>{"AnomaliesExpected.Misc.Redacted".Translate()}</color>";
            }
            return "AnomaliesExpected.Scenario.AgitatedVoid.Desc".Translate(ticksPerTrigger.min.ToStringTicksToDays(), ticksPerTrigger.max.ToStringTicksToDays());
        }

        public override void ExposeData()
        {
            base.ExposeData();
        }
    }
}
