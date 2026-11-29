using RimWorld;
using System;
using System.Collections.Generic;
using System.Linq;
using Verse;
using Verse.Sound;
using Waylith.Math;

namespace AnomaliesExpected
{
    public class Hediff_SpeedometerFragmentLevel : Hediff_Level
    {
        private List<DirectPawnRelation> directRelations = new List<DirectPawnRelation>();
        public static List<int> stageWeight = [1, 2, 4, 2];
        public static IntRange stageDur = new IntRange(15000, 25000);
        public int tickNextSwitch = -1;
        public bool isScenario;

        public long AgeBiologicalTicksFrozen
        {
            get
            {
                if (ageBiologicalTicksFrozen == -1)
                {
                    ageBiologicalTicksFrozen = pawn.ageTracker.AgeBiologicalTicks;
                }
                return ageBiologicalTicksFrozen;
            }
        }
        protected long ageBiologicalTicksFrozen = -1;

        public int lastTickTimePrison = -1;
        public IntRange tickPerCaptureTimePrison = new IntRange(900000, 1800000);//15~30
        public int TickTillCaptureTimePrison
        {
            get
            {
                if (tickTillCaptureTimePrison < 0)
                {
                    tickTillCaptureTimePrison = 30000;// tickPerReleaseTimePrison.RandomInRange;
                }
                return tickTillCaptureTimePrison;
            }
        }
        private int tickTillCaptureTimePrison = -1;

        public override void Tick()
        {
            base.Tick();
            if (!pawn.Spawned)
            {
                return;
            }
            if (pawn.IsHashIntervalTick(5000))
            {
                pawn.ageTracker.AgeTickMothballed((int)(AgeBiologicalTicksFrozen - pawn.ageTracker.AgeBiologicalTicks));
            }
            if (pawn.IsHashIntervalTick(250))
            {
                if (!isScenario && Find.TickManager.TicksGame > lastTickTimePrison + TickTillCaptureTimePrison)
                {
                    tickTillCaptureTimePrison = -1;
                    Find.LetterStack.ReceiveLetter("AnomaliesExpected.TimePrisoner.Letter.Captured.Label".Translate(pawn.Named("PAWN")), "AnomaliesExpected.TimePrisoner.Letter.Captured.Text".Translate(pawn.Named("PAWN")), LetterDefOf.NeutralEvent, new LookTargets(pawn));
                    GameComponent_AnomaliesExpected.instance.PutPawnInTimePrison(pawn);
                }
                else if (Find.TickManager.TicksGame >= tickNextSwitch)
                {
                    SwitchState();
                }
            }
        }

        public void SwitchState()
        {
            int index = 2;
            if (isScenario)
            {
                index = Enumerable.Range(0, stageWeight.Count).RandomElementByWeight(i => stageWeight[i]);
            }
            else
            {
                if (CurStageIndex > 1)
                {
                    index = Enumerable.Range(0, 2).RandomElementByWeight(i => stageWeight[i]);
                }
                else
                {
                    index = Enumerable.Range(2, 2).RandomElementByWeight(i => stageWeight[i]);
                }
            }
            SetLevelTo(index + 1);
        }

        public override void SetLevelTo(int targetLevel)
        {
            base.SetLevelTo(targetLevel);
            SoundDefOf.Tick_Tiny.PlayOneShot(SoundInfo.InMap(pawn));
            tickNextSwitch = Find.TickManager.TicksGame + stageDur.RandomInRange * stageWeight[Math.Clamp(targetLevel - 1, 0, stageWeight.Count)];
        }

        public void StoreRelations()
        {
            if (pawn.relations != null)
            {
                directRelations = pawn.relations.DirectRelations.ToList();
                pawn.relations.ClearAllRelations();
            }
        }

        public void RestoreRelations()
        {
            if (pawn.relations != null && !directRelations.NullOrEmpty())
            {
                foreach (DirectPawnRelation relation in directRelations)
                {
                    pawn.relations.AddDirectRelation(relation.def, relation.otherPawn);
                }
                directRelations.Clear();
            }
            SetLevelTo(3);
            lastTickTimePrison = Mathf.Max(lastTickTimePrison, Find.TickManager.TicksGame);
        }

        public override IEnumerable<Gizmo> GetGizmos()
        {
            foreach (Gizmo gizmo in base.GetGizmos())
            {
                yield return gizmo;
            }
            if (DebugSettings.ShowDevGizmos)
            {
                yield return new Command_Action
                {
                    action = delegate
                    {
                        List<FloatMenuOption> floatMenuOptions = new List<FloatMenuOption>();
                        for (int i = 0; i <= stageWeight.Count; i++)
                        {
                            floatMenuOptions.Add(new FloatMenuOption("AnomaliesExpected.Speedometer.TurnPointer".Translate(i), delegate
                            {
                                SetLevelTo(i + 1);
                            }));
                        }
                        floatMenuOptions.Add(new FloatMenuOption("AnomaliesExpected.Speedometer.TurnPointer.Label".Translate(), delegate
                        {
                            SwitchState();
                        }));
                        Find.WindowStack.Add(new FloatMenu(floatMenuOptions));
                    },
                    defaultLabel = "Dev: " + "AnomaliesExpected.Speedometer.TurnPointer.Label".Translate(),
                    defaultDesc = "AnomaliesExpected.Speedometer.TurnPointer.Desc".Translate(),
                };
            }
        }

        public override void ExposeData()
        {
            base.ExposeData();
            Scribe_Values.Look(ref ageBiologicalTicksFrozen, "ageBiologicalTicksFrozen", -1);
            Scribe_Values.Look(ref tickNextSwitch, "tickNextSwitch", -1);
            Scribe_Values.Look(ref lastTickTimePrison, "lastTickTimePrison", -1);
            Scribe_Values.Look(ref tickTillCaptureTimePrison, "tickTillCaptureTimePrison", -1);
            Scribe_Values.Look(ref isScenario, "isScenario", false);
            Scribe_Collections.Look(ref directRelations, "directRelations", LookMode.Deep);
            if (Scribe.mode == LoadSaveMode.PostLoadInit)
            {
                for (int i = 0; i < directRelations.Count; i++)
                {
                    if (directRelations[i].otherPawn == null)
                    {
                        Log.Warning("Pawn " + pawn?.ToString() + " has relation \"" + directRelations[i].def.defName + "\" with null pawn after loading. This means that we forgot to serialize pawns somewhere (e.g. pawns from passing trade ships).");
                    }
                }
                directRelations.RemoveAll((DirectPawnRelation x) => x.otherPawn == null);
            }
        }
    }
}
