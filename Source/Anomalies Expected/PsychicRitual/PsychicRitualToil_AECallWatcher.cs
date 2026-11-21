using RimWorld;
using RimWorld.Planet;
using UnityEngine;
using Verse;
using Verse.AI.Group;

namespace AnomaliesExpected
{
    public class PsychicRitualToil_AECallWatcher : PsychicRitualToil
    {
        private PsychicRitualRoleDef invokerRole;
        private bool isTargetSelected = false;
        private int multFromQuality;

        protected PsychicRitualToil_AECallWatcher() : base()
        {
        }

        public PsychicRitualToil_AECallWatcher(PsychicRitualRoleDef invokerRole)
        {
            this.invokerRole = invokerRole;
        }

        public override void End(PsychicRitual psychicRitual, PsychicRitualGraph parent, bool success)
        {
            base.End(psychicRitual, parent, success);
            Map map = psychicRitual.Map;
            if (map == null)
            {
                return;
            }
            if (Find.CurrentMap != map || !WorldRendererUtility.DrawingMap)
            {
                CameraJumper.TryJump(new TargetInfo(psychicRitual.assignments.Target.Cell, map));
            }
            multFromQuality = (psychicRitual.def as PsychicRitualDef_AECallWatcher).MultFromQuality(psychicRitual.PowerPercent);
            isTargetSelected = false;
            if (success && multFromQuality > 0)
            {
                if (!Find.TickManager.Paused)
                {
                    Find.TickManager.Pause();
                }
                BeginWatcherTargeting(psychicRitual, map);
            }
            else
            {
                multFromQuality = 2;
                SpawnWatcherAt(map, psychicRitual.assignments.Target.Cell);
            }
        }

        private void BeginWatcherTargeting(PsychicRitual psychicRitual, Map map)
        {
            TargetingParameters targetParams = new TargetingParameters
            {
                canTargetLocations = true,
                canTargetPawns = true,
                canTargetBuildings = true,
                validator = (TargetInfo targ) => targ.Cell.InBounds(map) && !targ.Cell.Fogged(map)
            };
            Find.Targeter.BeginTargeting(targetParams,
                action: delegate (LocalTargetInfo lti)
                {
                    isTargetSelected = true;
                    SpawnWatcherAt(map, lti.Cell);
                },
                highlightAction: delegate (LocalTargetInfo lti)
                {
                    if (lti.IsValid && lti.Cell.InBounds(map))
                    {
                        GenDraw.DrawRadiusRing(lti.Cell, 3.2f);
                    }
                },
                targetValidator: null,
                onUpdateAction: delegate
                {
                    if (!Find.TickManager.Paused)
                    {
                        Find.TickManager.Pause();
                    }
                },
                actionWhenFinished: delegate
                {
                    if (!isTargetSelected)
                    {
                        SpawnWatcherAt(map, psychicRitual.assignments.Target.Cell);
                    }
                },
                onGuiAction: (LocalTargetInfo lti) =>
                {
                    Widgets.MouseAttachedLabel("AnomaliesExpected.Watcher.CallWatcher.MouseAttachedLabel".Translate(ThingDefOfLocal.AE_Watcher.label));
                }
            );
        }

        private void SpawnWatcherAt(Map map, IntVec3 spawnCell)
        {
            spawnCell.x = Mathf.Clamp(spawnCell.x, 6, map.Size.x - 7);
            spawnCell.z = Mathf.Clamp(spawnCell.z, 6, map.Size.z - 7);
            Thing watcher = ThingMaker.MakeThing(ThingDefOfLocal.AE_Watcher);
            GenSpawn.Spawn(watcher, spawnCell, map);
            Comp_Watcher compWatcher = watcher.TryGetComp<Comp_Watcher>();
            if (compWatcher != null)
            {
                compWatcher.isRitualSpawned = true;
                compWatcher.targetMult = multFromQuality;
            }
            FleckMaker.Static(spawnCell.ToVector3Shifted(), map, FleckDefOf.PsycastSkipFlashEntry, 6f);
            if (isTargetSelected)
            {
                Messages.Message("AnomaliesExpected.Watcher.CallWatcher.Spawned.Message".Translate(watcher.LabelCap).RawText, watcher, MessageTypeDefOf.NeutralEvent);
            }
            else
            {
                Find.LetterStack.ReceiveLetter("AnomaliesExpected.Watcher.CallWatcher.NoTarget.Letter.Label".Translate(), "AnomaliesExpected.Watcher.CallWatcher.NoTarget.Letter.Desc".Translate(watcher.LabelCap), LetterDefOf.ThreatBig, watcher);
            }
            if (Find.TickManager.Paused)
            {
                Find.TickManager.TogglePaused();
            }
        }

        public override void ExposeData()
        {
            base.ExposeData();
            Scribe_Values.Look(ref multFromQuality, "multFromQuality", 1);
            Scribe_Defs.Look(ref invokerRole, "invokerRole");
        }
    }
}
