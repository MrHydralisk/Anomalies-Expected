using RimWorld;
using RimWorld.Planet;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Verse;
using Verse.AI.Group;

namespace AnomaliesExpected
{
    public class GameComponent_AnomaliesExpected : GameComponent
    {
        public static GameComponent_AnomaliesExpected instance;

        public List<AEEntityEntry> EntityEntries = new List<AEEntityEntry>();

        public List<Comp_Speedometer> trackedSpeedometers = new List<Comp_Speedometer>();

        public List<Pawn> TimePrisonPawns = new List<Pawn>();

        public bool isHavingSpeedometer => trackedSpeedometers.Any((Comp_Speedometer cs) => cs.parent.SpawnedOrAnyParentSpawned);
        public Thing curClockworkObelisk;
        public int tickToSpawnClockworkCheck = -1;

        public int lastTickTimePrison = -1;
        public IntRange tickPerReleaseTimePrison = new IntRange(1200000, 7200000);//20~120
        public int TickTillReleaseTimePrison
        {
            get
            {
                if (tickTillReleaseTimePrison < 0)
                {
                    tickTillReleaseTimePrison = 30000;// tickPerReleaseTimePrison.RandomInRange;
                }
                return tickTillReleaseTimePrison;
            }
        }
        private int tickTillReleaseTimePrison = -1;

        public GameComponent_AnomaliesExpected(Game game)
        {
            instance = this;
        }

        public override void LoadedGame()
        {
            base.LoadedGame();
            SyncWithEntityCodex();
            foreach (Map map in Find.Maps)
            {
                foreach (Thing thing in map.listerThings.AllThings)
                {
                    CompAEStudyUnlocks compAEStudyUnlocks = thing.TryGetComp<CompAEStudyUnlocks>();
                    if (compAEStudyUnlocks != null)
                    {
                        SyncEntityEntry(compAEStudyUnlocks);
                    }
                    //if (thing.def == ThingDefOfLocal.AE_Speedometer)
                    //{
                    //    FoundSpeedometer(thing);
                    //}
                }
                //foreach (Pawn pawn in map.mapPawns.AllPawns)
                //{
                //    foreach (Hediff hediff in pawn.health.hediffSet.hediffs)
                //    {
                //        if (!(hediff is IThingHolder thingHolder))
                //        {
                //            continue;
                //        }
                //        ThingOwner thingOwner = thingHolder.GetDirectlyHeldThings();
                //        if (thingOwner.NullOrEmpty())
                //        {
                //            continue;
                //        }
                //        if (thingOwner.FirstOrDefault().def == ThingDefOfLocal.AE_Speedometer)
                //        {
                //            FoundSpeedometer(thingOwner.FirstOrDefault());
                //        }
                //    }
                //}
            }
        }

        public override void StartedNewGame()
        {
            base.StartedNewGame();
            SyncWithEntityCodex();
        }

        public void SyncWithEntityCodex()
        {
            foreach (EntityCodexEntryDef eced in DefDatabase<EntityCodexEntryDef>.AllDefs)
            {
                AddFromEntityCodex(eced);
            }
            foreach (AEEntityEntry aeee in EntityEntries)
            {
                if (!aeee.parentEntityEntryRef.NullOrEmpty())
                {
                    aeee.parentEntityEntry = EntityEntries.FirstOrDefault((AEEntityEntry ee) => ee.ToString() == aeee.parentEntityEntryRef);
                }
            }
        }

        public void AddFromEntityCodex(EntityCodexEntryDef entityCodexEntryDef)
        {
            AEEntityEntry entityEntry = EntityEntries.FirstOrDefault((AEEntityEntry aeee) => aeee.EntityCodexEntryDef == entityCodexEntryDef);
            if (entityEntry == null)
            {
                entityEntry = new AEEntityEntry()
                {
                    AnomalyLabel = entityCodexEntryDef.LabelCap,
                    AnomalyDesc = entityCodexEntryDef.Description,
                    EntityCodexEntryDef = entityCodexEntryDef
                };
                EntityCodexEntryDefExtension modExt = entityCodexEntryDef?.GetModExtension<EntityCodexEntryDefExtension>();
                if (modExt != null)
                {
                    entityEntry.ThreatClass = modExt.defaultThreatClass;
                }
                EntityEntries.Add(entityEntry);
            }
        }

        public void SyncEntityEntry(CompAEStudyUnlocks compAEStudyUnlocks)
        {
            EntityCodexEntryDef entityCodexEntryDef = DefDatabase<EntityCodexEntryDef>.AllDefs.FirstOrDefault((EntityCodexEntryDef eced) => eced.linkedThings.Contains(compAEStudyUnlocks.parent.def));
            if (entityCodexEntryDef == null && (compAEStudyUnlocks.Props is CompProperties_AEStudyUnlocks AEStudyUnlocks) && !AEStudyUnlocks.isCreateEntityEntryWithoutCodexEntry)
            {
                return;
            }
            AEEntityEntry entityEntry = EntityEntries.FirstOrDefault((AEEntityEntry aeee) => ((aeee.EntityCodexEntryDef == entityCodexEntryDef && !compAEStudyUnlocks.isCreateSeparateEntityEntry) || (aeee.parentEntityEntry != null && aeee.parentEntityEntry.EntityCodexEntryDef == entityCodexEntryDef)) && (aeee.ThingDef == null || aeee.ThingDef == compAEStudyUnlocks.parent.def));
            if (entityEntry == null)
            {
                if (compAEStudyUnlocks.isCreateSeparateEntityEntry)
                {
                    entityEntry = new AEEntityEntry()
                    {
                        ThingDef = compAEStudyUnlocks.parent.def,
                        parentEntityEntry = EntityEntries.FirstOrDefault((AEEntityEntry aeee) => aeee.EntityCodexEntryDef == entityCodexEntryDef && ((aeee.ThingDef == null) || aeee.ThingDef == compAEStudyUnlocks.parent.def)),
                        AnomalyLabel = compAEStudyUnlocks.parent.def.LabelCap,
                        AnomalyDesc = compAEStudyUnlocks.parent.def.DescriptionDetailed
                    };
                    entityEntry.parentEntityEntryRef = entityEntry.parentEntityEntry?.ToString();
                }
                else
                {
                    entityEntry = new AEEntityEntry()
                    {
                        ThingDef = compAEStudyUnlocks.parent.def,
                        EntityCodexEntryDef = entityCodexEntryDef
                    };
                }
                if (compAEStudyUnlocks.Props is CompProperties_AEStudyUnlocks aeProps)
                {
                    entityEntry.category = aeProps.category;
                }
                EntityEntries.Add(entityEntry);
            }
            if (entityEntry.ThingDef == null)
            {
                entityEntry.ThingDef = compAEStudyUnlocks.parent.def;
            }
            if (EntityAddLetters(ref entityEntry, compAEStudyUnlocks.Letters))
            {
                if (!compAEStudyUnlocks.parent.LabelCap.NullOrEmpty())
                {
                    entityEntry.AnomalyLabel = compAEStudyUnlocks.parent.LabelCap;
                }
                if (!compAEStudyUnlocks.parent.DescriptionFlavor.NullOrEmpty())
                {
                    entityEntry.AnomalyDesc = compAEStudyUnlocks.parent.DescriptionFlavor;
                }
                entityEntry.ThreatClass = Mathf.Max(compAEStudyUnlocks.ThreatClass, entityEntry.ThreatClass);
            }
        }

        public void SyncEntityEntryFromVanilla(CompStudyUnlocks compStudyUnlocks)
        {
            if (compStudyUnlocks is CompAEStudyUnlocks compAEStudyUnlocks)
            {
                SyncEntityEntry(compAEStudyUnlocks);
                return;
            }
            EntityCodexEntryDef entityCodexEntryDef = DefDatabase<EntityCodexEntryDef>.AllDefs.FirstOrDefault((EntityCodexEntryDef eced) => eced.linkedThings.Contains(compStudyUnlocks.parent.def));
            AEEntityEntry entityEntry = EntityEntries.FirstOrDefault((AEEntityEntry aeee) => aeee.EntityCodexEntryDef == entityCodexEntryDef && (aeee.ThingDef == null || aeee.ThingDef == compStudyUnlocks.parent.def));
            if (entityEntry == null)
            {
                entityEntry = new AEEntityEntry()
                {
                    ThingDef = compStudyUnlocks.parent.def,
                    EntityCodexEntryDef = entityCodexEntryDef
                };
                EntityEntries.Add(entityEntry);
            }
            if (entityEntry.ThingDef == null)
            {
                entityEntry.ThingDef = compStudyUnlocks.parent.def;
            }
            EntityAddLetters(ref entityEntry, compStudyUnlocks.Letters);
        }

        public static bool EntityAddLetters(ref AEEntityEntry entityEntry, IReadOnlyList<ChoiceLetter> letters)
        {
            bool isAdded = false;
            foreach (ChoiceLetter choiceLetter in letters)
            {
                if (!entityEntry.letters.Any((ChoiceLetter cl) => cl.Label == choiceLetter.Label))
                {
                    ChoiceLetter copyLetter = LetterMaker.MakeLetter(choiceLetter.Label, choiceLetter.Text, choiceLetter.def, choiceLetter.lookTargets);
                    copyLetter.arrivalTick = choiceLetter.arrivalTick;
                    entityEntry.AddLetter(copyLetter);
                    isAdded = true;
                }
            }
            return isAdded;
        }

        public AEEntityEntry GetEntityEntryFromThingDef(ThingDef thingDef)
        {
            AEEntityEntry aEEntityEntry = EntityEntries.FirstOrDefault((AEEntityEntry aeee) => aeee.ThingDef == thingDef);
            if (aEEntityEntry == null && thingDef.entityCodexEntry != null)
            {
                aEEntityEntry = GetEntityEntryFromEntityCodexEntryDef(thingDef.entityCodexEntry);
            }
            return aEEntityEntry;
        }

        public AEEntityEntry GetEntityEntryFromEntityCodexEntryDef(EntityCodexEntryDef entityCodexEntryDef)
        {
            return EntityEntries.FirstOrDefault((AEEntityEntry aeee) => aeee.EntityCodexEntryDef == entityCodexEntryDef);
        }

        public override void GameComponentTick()
        {
            base.GameComponentTick();
            //if (Find.TickManager.TicksGame % 250 == 0)
            //{
            //    string toLog = $"[Anomalies Expected] [{Find.TickManager.TicksGame}] Clockwork tick {tickToSpawnClockworkCheck}";
            //    foreach (Comp_Speedometer speedometer in trackedSpeedometers)
            //        toLog+=$"\n[Anomalies Expected] Speedometer tick {speedometer.parent.Label} {speedometer.parent.Spawned} {speedometer.parent.SpawnedOrAnyParentSpawned} {speedometer.parent.SpawnedParentOrMe}";
            //    Log.Message(toLog);
            //}
            if (Find.TickManager.TicksGame % 2500 == 0)
            {
                if (!TimePrisonPawns.NullOrEmpty() && Find.TickManager.TicksGame > lastTickTimePrison + TickTillReleaseTimePrison)
                {
                    lastTickTimePrison = Find.TickManager.TicksGame;
                    tickTillReleaseTimePrison = -1;
                    IncidentParms incidentParms = new IncidentParms();
                    incidentParms.target = Find.AnyPlayerHomeMap;
                    Thing monolith = Find.Anomaly.monolith;
                    if (monolith != null && monolith.Spawned)
                    {
                        incidentParms.target = monolith.MapHeld;
                    }
                    incidentParms.forced = true;
                    incidentParms.bypassStorytellerSettings = true;
                    //Log.Message($"[Anomalies Expected] Spawning Time Prisoner incident in hour");
                    Find.Storyteller.incidentQueue.Add(IncidentDefOfLocal.AE_IncidentDef_CreepJoinerJoin_TimePrisoner, Find.TickManager.TicksGame + Rand.Range(0, 2500), incidentParms);
                }
                if (tickToSpawnClockworkCheck > 0)
                {
                    if (isHavingSpeedometer)
                    {
                        if (curClockworkObelisk == null && Find.TickManager.TicksGame > tickToSpawnClockworkCheck && !AEMod.Settings.DevDisableClockworkObelisk)
                        {
                            tickToSpawnClockworkCheck = -1;
                            IncidentParms incidentParms = new IncidentParms();
                            incidentParms.target = Find.AnyPlayerHomeMap;
                            Thing monolith = Find.Anomaly.monolith;
                            if (monolith != null && monolith.Spawned)
                            {
                                incidentParms.target = monolith.MapHeld;
                            }
                            incidentParms.forced = true;
                            incidentParms.bypassStorytellerSettings = true;
                            //Log.Message($"[Anomalies Expected] Spawning Clockwork Obelisk incident in hour");
                            Find.Storyteller.incidentQueue.Add(IncidentDefOfLocal.AE_IncidentDef_ObeliskClockworkSpawn, Find.TickManager.TicksGame + Rand.Range(0, 2500), incidentParms);
                        }
                    }
                    else
                    {
                        tickToSpawnClockworkCheck = -1;
                    }
                }
            }
        }

        public void TrackSpeedometer(Comp_Speedometer speedometer)
        {
            //Log.Message($"[Anomalies Expected] tracking Speedometer {trackedSpeedometers.IndexOf(speedometer)}");
            if (trackedSpeedometers.IndexOf(speedometer) == -1)
            {
                trackedSpeedometers.Add(speedometer);
                int levelNext = 1;
                for (int i = speedometer.UnlockedLevel + 1; i <= 6; i++)
                {
                    levelNext += i;
                }
                int newTicks = Find.TickManager.TicksGame + speedometer.Props.tickPerAction * levelNext;
                //Log.Message($"[Anomalies Expected] tracking Speedometer. Clockwork Obelisk incident expected to spawn in Min({tickToSpawnClockworkCheck},{Find.TickManager.TicksGame}+{speedometer.Props.tickPerAction * levelNext}) = {newTicks}");
                tickToSpawnClockworkCheck = tickToSpawnClockworkCheck == -1 ? newTicks : Mathf.Min(tickToSpawnClockworkCheck, newTicks);
            }
        }

        public void UntrackSpeedometer(Comp_Speedometer speedometer)
        {
            int index = trackedSpeedometers.IndexOf(speedometer);
            if (index > -1)
            {
                //Log.Message($"[Anomalies Expected] untracking Speedometer. {speedometer.parent.Label} {speedometer.parent.Spawned} {speedometer.parent.SpawnedOrAnyParentSpawned}");
                trackedSpeedometers.RemoveAt(index);
            }
            if (trackedSpeedometers.NullOrEmpty())
            {
                tickToSpawnClockworkCheck = -1;
                //Log.Message($"[Anomalies Expected] Clockwork Obelisk incident cancelled {tickToSpawnClockworkCheck}");
                if (curClockworkObelisk != null)
                {
                    curClockworkObelisk.Destroy();
                    curClockworkObelisk = null;
                }
            }
        }

        public void PutPawnInTimePrison(Pawn pawn)
        {
            if (pawn.Spawned)
            {
                pawn.DeSpawn(DestroyMode.Vanish);
            }
            pawn.jobs?.StopAll();
            pawn.GetLord()?.Notify_PawnLost(pawn, PawnLostCondition.Vanished);
            if (!pawn.IsWorldPawn())
            {
                Find.WorldPawns.PassToWorld(pawn, PawnDiscardDecideMode.KeepForever);
            }
            TimePrisonPawns.Add(pawn);
            List<Hediff> hediffs = pawn.health.hediffSet.hediffs.ToList();
            for (int j = 0; j < hediffs.Count; j++)
            {
                Hediff hediff = hediffs[j];
                if (hediff.TendableNow() || (hediff is Hediff_Injury injury && !injury.IsPermanent()) || hediff.def.isInfection || hediff.def == HediffDefOf.BloodLoss)
                {
                    HealthUtility.Cure(hediff);
                }
            }
            Hediff_SpeedometerFragmentLevel hediffSpeedometerFragment = pawn.health.hediffSet.GetFirstHediffOfDef(HediffDefOfLocal.Hediff_AESpeedometerFragment) as Hediff_SpeedometerFragmentLevel;
            if (hediffSpeedometerFragment == null)
            {
                hediffSpeedometerFragment = HediffMaker.MakeHediff(HediffDefOfLocal.Hediff_AESpeedometerFragment, pawn) as Hediff_SpeedometerFragmentLevel;
                pawn.health.AddHediff(hediffSpeedometerFragment);
            }
            hediffSpeedometerFragment.StoreRelations();
            lastTickTimePrison = Mathf.Max(lastTickTimePrison, Find.TickManager.TicksGame);
        }

        public Pawn TakePawnFromTimePrison(IntVec3 cell, Map map)
        {
            Pawn pawn = TimePrisonPawns.FirstOrDefault();
            if (pawn != null)
            {
                GenSpawn.Spawn(pawn, cell, map);
                TimePrisonPawns.Remove(pawn);
                Hediff_SpeedometerFragmentLevel hediffSpeedometerFragment = pawn.health.hediffSet.GetFirstHediffOfDef(HediffDefOfLocal.Hediff_AESpeedometerFragment) as Hediff_SpeedometerFragmentLevel;
                if (hediffSpeedometerFragment == null)
                {
                    hediffSpeedometerFragment = HediffMaker.MakeHediff(HediffDefOfLocal.Hediff_AESpeedometerFragment, pawn) as Hediff_SpeedometerFragmentLevel;
                    pawn.health.AddHediff(hediffSpeedometerFragment);
                }
                else
                {
                    hediffSpeedometerFragment.RestoreRelations();
                }
                TryBringChronoDial(pawn);
            }
            return pawn;
        }

        public void TryBringChronoDial(Pawn pawn)
        {
            if (pawn == null || EntityEntries.Any((AEEntityEntry aeee) => aeee.ThingDef == ThingDefOfLocal.AE_ChronoDialPrime))
            {
                return;
            }
            Thing chronoDial = ThingMaker.MakeThing(ThingDefOfLocal.AE_ChronoDialPrime);
            MinifiedThing minifiedBuilding = chronoDial.MakeMinified();
            if (minifiedBuilding != null && pawn?.inventory?.innerContainer != null)
            {
                if (!pawn.inventory.innerContainer.TryAdd(minifiedBuilding))
                {
                    if (pawn.Spawned)
                    {
                        GenPlace.TryPlaceThing(minifiedBuilding, pawn.Position, pawn.Map, ThingPlaceMode.Near);
                    }
                    else
                    {
                        Log.Error("TryBringChronoDial failed");
                        return;
                    }
                }
                chronoDial.TryGetComp<CompAEStudyUnlocks>()?.UnlockStudyNoteManual(0, pawn);
            }
        }

        public override void ExposeData()
        {
            base.ExposeData();
            Scribe_Collections.Look(ref EntityEntries, "EntityEntries", LookMode.Deep);
            Scribe_Collections.Look(ref TimePrisonPawns, "TimePrisonPawns", LookMode.Reference);
            if (Scribe.mode == LoadSaveMode.PostLoadInit)
            {
                if (EntityEntries == null)
                {
                    EntityEntries = new List<AEEntityEntry>();
                }
                if (TimePrisonPawns == null)
                {
                    TimePrisonPawns = new List<Pawn>();
                }
                TimePrisonPawns.RemoveAll(p => p.DestroyedOrNull());
            }
            Scribe_Values.Look(ref lastTickTimePrison, "lastTickTimePrison", -1);
            Scribe_Values.Look(ref tickTillReleaseTimePrison, "tickTillReleaseTimePrison", -1);
            Scribe_Values.Look(ref tickToSpawnClockworkCheck, "tickToSpawnClockworkCheck", -1);
            Scribe_References.Look(ref curClockworkObelisk, "curClockworkObelisk");
        }
    }
}
