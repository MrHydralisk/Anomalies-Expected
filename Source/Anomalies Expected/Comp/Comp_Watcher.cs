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
        private int subGraphicsMaxIndex;
        private CellRect eyeRect;
        private float visableCheckTimer = 0f;
        private const float VisableCheckInterval = 0.333f;
        public bool isVisible;
        public float observedDuration = 0;
        public WatcherState state;
        private Mote distortionMote;

        public GraphicData graphicIris => parent.Graphic.data.attachments[0];

        public GraphicData graphicSclera => parent.Graphic.data.attachments[1];

        public override void PostSpawnSetup(bool respawningAfterLoad)
        {
            base.PostSpawnSetup(respawningAfterLoad);
            eyeRect = parent.OccupiedRect();
            subGraphicsMaxIndex = (parent.Graphic as Graphic_Indexed).SubGraphicsCount;
            Log.Message($"Watcher spawned {subGraphicsMaxIndex}");
            parent.overrideGraphicIndex = 0;
            state = WatcherState.Searching;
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
                            if (isVisible)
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
                }
                parent.overrideGraphicIndex = Mathf.Clamp(Mathf.FloorToInt((observedDuration / Props.SearchDurationsSec) * subGraphicsMaxIndex), 0, subGraphicsMaxIndex - 1);
                Log.Message($"isVisible {isVisible} {Find.TickManager.TicksGame}: {observedDuration} {parent.overrideGraphicIndex}");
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
            if (distortionMote == null || distortionMote.Destroyed)
            {
                distortionMote = MoteMaker.MakeAttachedOverlay(parent, Props.MoteMaintenance,Vector3.zero);
            }
            distortionMote?.Maintain();
            if (distortionMote != null)
            {
                float chargePct = Mathf.Clamp01(observedDuration / Props.SearchDurationsSec);
                distortionMote.Scale = Mathf.Lerp(1.0f, 1.45f, chargePct);
            }
            if (state == WatcherState.Activating)
            {
                state = WatcherState.Recharging;
                //if (!Props.soundActivate.NullOrUndefined())
                //{
                SoundDefOf.FlickSwitch.PlayOneShot(SoundInfo.InMap(parent));
                //}
                //if (Props.fleckOnUsed != null)
                //{
                FleckMaker.AttachedOverlay(this.parent, FleckDefOf.PsycastAreaEffect, Vector3.zero);
                //}
                Messages.Message("MessageAnimalInsanityPulse".Translate(parent.Named("SOURCE")), parent, MessageTypeDefOf.ThreatSmall);
                SoundDefOf.PsychicPulseGlobal.PlayOneShotOnCamera(parent.Map);
                if (parent.Map == Find.CurrentMap)
                {
                    Find.CameraDriver.shaker.DoShake(2f);
                }
                List<Pawn> pawns = parent.Map.mapPawns.AllPawnsSpawned.OrderBy(p => (p.PositionHeld - parent.Position).LengthHorizontalSquared).ToList();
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
                if (human != null)
                {
                    human.mindState.mentalBreaker.GetBreaksForIntensity(MentalBreakIntensity.Extreme, human.mindState.mentalBreaker.ChooseAnomalyBreak).Except(Props.ExcludeMentalBreaks).TryRandomElementByWeight((MentalBreakDef d) => d.Worker.CommonalityFor(human, moodCaused: true), out MentalBreakDef breakDef);
                    Log.Message($"{string.Join("\n", human.mindState.mentalBreaker.GetBreaksForIntensity(MentalBreakIntensity.Extreme, human.mindState.mentalBreaker.ChooseAnomalyBreak))}");
                    if (breakDef != null)
                    {
                        human.mindState.mentalBreaker.TryDoMentalBreak("influence", breakDef);
                        return;
                    }
                }
                foreach (Pawn animal in animals)
                {
                    animal.mindState.mentalStateHandler.TryStartMentalState(MentalStateDefOf.Manhunter, "influence");
                }
            }
        }

        //public override void PostExposeData()
        //{
        //    base.PostExposeData();
        //    Scribe_Values.Look(ref startTick, "startTick", 0);
        //    Scribe_Values.Look(ref totalDuration, "totalDuration", 0);
        //    Scribe_Values.Look(ref fadeOutDuration, "fadeOutDuration", 0);
        //    Scribe_Values.Look(ref damageMult, "damageMult", 1);
        //    Scribe_References.Look(ref instigator, "instigator");
        //    Scribe_Defs.Look(ref weaponDef, "weaponDef");
        //}
    }
}
