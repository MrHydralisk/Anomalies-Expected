using RimWorld;
using RimWorld.Planet;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Verse;
using Verse.Sound;

namespace AnomaliesExpected
{
    public class Comp_Watcher : ThingComp
    {
        public CompProperties_Watcher Props => (CompProperties_Watcher)props;
        protected CompAEStudyUnlocks StudyUnlocks => studyUnlocksCached ?? (studyUnlocksCached = parent.TryGetComp<CompAEStudyUnlocks>());
        private CompAEStudyUnlocks studyUnlocksCached;
        protected GameCondition_Watcher gameCondition => gameConditionCached ?? (gameConditionCached = parent.Map.gameConditionManager.GetActiveCondition<GameCondition_Watcher>());
        private GameCondition_Watcher gameConditionCached;

        private int subGraphicsMaxIndex;
        private CellRect eyeRect;
        private float visableCheckTimer = 0f;
        private const float VisableCheckInterval = 0.333f;
        public bool isVisible;
        public float observedDuration = 0;
        public WatcherState state;
        private Mote distortionMote;
        public bool isRitualSpawned;
        public int targetMult = 1;
        public int ticksTillDissapeare;
        public bool isActivatedOnce;

        public GraphicData graphicIris => parent.Graphic.data.attachments[0];

        public GraphicData graphicSclera => parent.Graphic.data.attachments[1];

        public override void PostSpawnSetup(bool respawningAfterLoad)
        {
            base.PostSpawnSetup(respawningAfterLoad);
            eyeRect = parent.OccupiedRect();
            subGraphicsMaxIndex = (parent.Graphic as Graphic_Indexed).SubGraphicsCount;
            parent.overrideGraphicIndex = 0;
            state = WatcherState.Searching;
            ticksTillDissapeare = Props.TicksPerDissapeare;
            StudyUnlocks.UnlockStudyNoteManual(0);
        }

        public override void PostDeSpawn(Map map, DestroyMode mode = DestroyMode.Vanish)
        {
            base.PostDeSpawn(map, mode);
            if (distortionMote != null && !distortionMote.Destroyed)
            {
                distortionMote.Destroy();
                distortionMote = null;
            }
        }

        public override bool DontDrawParent()
        {
            return !isVisible;
        }

        public override void PostDraw()
        {
            base.PostDraw();
            float dt = Time.unscaledDeltaTime;
            visableCheckTimer += dt;
            if (visableCheckTimer >= VisableCheckInterval && !Find.WindowStack.WindowsForcePause)
            {
                visableCheckTimer = 0;
                isVisible = Find.CurrentMap == parent.Map && WorldRendererUtility.DrawingMap && eyeRect.Overlaps(Find.CameraDriver.CurrentViewRect);
                switch (state)
                {
                    case WatcherState.Searching:
                        {
                            if (isVisible || isRitualSpawned)
                            {
                                observedDuration = Mathf.Min(observedDuration + 1, Props.SearchDurationsSec);
                                if (observedDuration >= Props.SearchDurationsSec)
                                {
                                    state = WatcherState.Activating;
                                }
                            }
                            else
                            {
                                observedDuration = Mathf.Max(observedDuration - 0.25f, 0);
                            }
                            break;
                        }
                    case WatcherState.Recharging:
                        {
                            if (isVisible)
                            {
                                observedDuration = Mathf.Max(observedDuration - 1, 0);
                            }
                            else
                            {
                                observedDuration = Mathf.Max(observedDuration - 0.25f, 0);
                            }
                            if (observedDuration <= Props.ReloadUnderSec)
                            {
                                state = WatcherState.Searching;
                            }
                            break;
                        }
                    case WatcherState.Dissapearing:
                        {
                            observedDuration = Mathf.Max(observedDuration - 1, 0);
                            break;
                        }
                }
                parent.overrideGraphicIndex = Mathf.Clamp(Mathf.FloorToInt((observedDuration / Props.SearchDurationsSec) * subGraphicsMaxIndex), 0, subGraphicsMaxIndex - 1);
            }
            if (isVisible)
            {
                Vector3 drawPos = parent.DrawPos;
                Rot4 rot = parent.Rotation;
                Vector3 scleraPos = drawPos + new Vector3(0, -0.03f, 0);
                (graphicSclera.Graphic as Graphic_Indexed).SubGraphicAtIndex(state == WatcherState.Activating ? 1 : 0).Draw(scleraPos, rot, parent);
                Vector3 mousePos = Input.mousePosition;
                Vector3 eyePos = Find.Camera.WorldToScreenPoint(drawPos);
                Vector2 irisOffset = Vector2.ClampMagnitude(new Vector2((mousePos.x - eyePos.x) / Screen.width, (mousePos.y - eyePos.y) / Screen.height), 1);
                Vector3 irisPos = drawPos + new Vector3(irisOffset.x, -0.015f, irisOffset.y);
                graphicIris.Graphic.Draw(irisPos, rot, parent);
            }
        }

        public override void CompTick()
        {
            if (state == WatcherState.Dissapearing && observedDuration <= 0)
            {
                parent.Destroy();
                return;
            }
            if (distortionMote == null || distortionMote.Destroyed)
            {
                distortionMote = MoteMaker.MakeAttachedOverlay(parent, Props.MoteMaintenance, Vector3.zero);
            }
            distortionMote?.Maintain();
            if (distortionMote != null)
            {
                float chargePct = Mathf.Clamp01(observedDuration / Props.SearchDurationsSec);
                distortionMote.Scale = Mathf.Lerp(1.0f, 1.45f, chargePct);
            }
            if (Find.TickManager.TicksGame % 250 == 0)
            {
                ticksTillDissapeare -= 250;
                if (ticksTillDissapeare <= 0 && (state == WatcherState.Searching || state == WatcherState.Recharging))
                {
                    state = WatcherState.Dissapearing;
                }
            }
            if (state == WatcherState.Activating)
            {
                if (!isActivatedOnce && !isRitualSpawned)
                {
                    StudyUnlocks.UnlockStudyNoteManual(1);
                    StudyUnlocks.entityEntry.IncreasePawnStudy(0);
                    if (StudyUnlocks.entityEntry.CurrPawnAmountStudied.FirstOrDefault() >= 5)
                    {
                        StudyUnlocks.UnlockStudyNoteManual(2);
                    }
                    isActivatedOnce = true;
                }
                gameCondition?.Notify_Activated();
                state = WatcherState.Recharging;
                SoundDefOf.PsycastPsychicPulse.PlayOneShot(SoundInfo.InMap(parent));
                if (parent.Map == Find.CurrentMap)
                {
                    Find.CameraDriver.shaker.DoShake(2f * targetMult);
                }
                List<Pawn> pawns = parent.Map.mapPawns.AllPawnsSpawned.OrderBy(p => (p.PositionHeld - parent.Position).LengthHorizontalSquared).ToList();
                List<GlobalTargetInfo> targetInfos = [parent];
                for (int j = 0; j < targetMult; j++)
                {
                    Pawn human = null;
                    float costHuman = -1;
                    List<Pawn> animals = new List<Pawn>();
                    for (int i = 0; i < pawns.Count && (i < 10 || (human == null && animals.Count < 3)); i++)
                    {
                        Pawn pawn = pawns[i];
                        if (pawn.DeadOrDowned || pawn.InAggroMentalState)
                        {
                            continue;
                        }
                        if (pawn.RaceProps.Humanlike)
                        {
                            float cost = (1 - (pawn.needs?.mood?.CurLevel ?? 0.5f)) * pawn.GetStatValue(StatDefOf.PsychicSensitivity);
                            if (isRitualSpawned && pawn.HostileTo(Faction.OfPlayer))
                            {
                                cost *= 1.2f;
                            }
                            if (cost > costHuman)
                            {
                                human = pawn;
                                costHuman = cost;
                            }
                        }
                        else if (pawn.RaceProps.Animal)
                        {
                            animals.Add(pawn);
                        }
                    }
                    bool isTriggered = false;
                    if (human != null)
                    {
                        human.mindState.mentalBreaker.GetBreaksForIntensity(MentalBreakIntensity.Extreme, human.mindState.mentalBreaker.ChooseAnomalyBreak).Except(Props.ExcludeMentalBreaks).TryRandomElementByWeight((MentalBreakDef d) => d.Worker.CommonalityFor(human, moodCaused: true), out MentalBreakDef breakDef);
                        if (breakDef != null)
                        {
                            isTriggered = true;
                            if (!human.mindState.mentalBreaker.TryDoMentalBreak("AnomaliesExpected.Watcher.CallWatcher.MentalReason".Translate(), breakDef))
                            {
                                human.mindState.mentalStateHandler.TryStartMentalState(MentalStateDefOf.Berserk, "AnomaliesExpected.Watcher.CallWatcher.MentalReason".Translate(), forceWake: true);
                            }
                            targetInfos.Add(human);
                            pawns.Remove(human);
                        }
                    }
                    if (!isTriggered)
                    {
                        for (int i = 0; i < animals.Count && i < 3; i++)
                        {
                            Pawn animal = animals[i];
                            animal.mindState.mentalStateHandler.TryStartMentalState(MentalStateDefOf.Manhunter, "AnomaliesExpected.Watcher.CallWatcher.MentalReason".Translate());
                            targetInfos.Add(animal);
                            pawns.Remove(animal);
                        }
                    }
                }
                Messages.Message("AnomaliesExpected.Watcher.Message.PsychicPulse".Translate(parent.Named("SOURCE")), targetInfos, MessageTypeDefOf.ThreatSmall);
                if (isRitualSpawned)
                {
                    state = WatcherState.Dissapearing;
                }
            }
        }

        public override void PostExposeData()
        {
            base.PostExposeData();
            Scribe_Values.Look(ref isRitualSpawned, "isRitualSpawned", false);
            Scribe_Values.Look(ref isActivatedOnce, "isActivatedOnce", false);
            Scribe_Values.Look(ref state, "state", WatcherState.Activating);
            Scribe_Values.Look(ref observedDuration, "observedDuration", 0);
            Scribe_Values.Look(ref targetMult, "targetMult", 0);
            Scribe_Values.Look(ref ticksTillDissapeare, "ticksTillDissapeare", 0);
        }
    }
}
