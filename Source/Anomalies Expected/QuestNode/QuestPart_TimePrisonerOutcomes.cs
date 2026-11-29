using RimWorld;
using Verse;

namespace AnomaliesExpected
{
    public class QuestPart_TimePrisonerOutcomes : QuestPart
    {
        public Pawn pawn;
        public Map map;
        public string inSignalInitiate;
        private bool accepted;

        public override void Notify_QuestSignalReceived(Signal signal)
        {
            base.Notify_QuestSignalReceived(signal);
            if (signal.tag == inSignalInitiate && !accepted)
            {
                accepted = true;
                if (pawn == null)
                {
                    quest.End(QuestEndOutcome.Fail, sendLetter: false);
                    return;
                }
                Map targetMap = map;
                if (targetMap == null || !Find.Maps.Contains(targetMap))
                {
                    targetMap = Find.AnyPlayerHomeMap;
                }
                if (targetMap == null)
                {
                    GameComponent_AnomaliesExpected.instance.PutPawnInTimePrison(pawn);
                    quest.End(QuestEndOutcome.Fail, sendLetter: false);
                    return;
                }
                if (pawn.InMentalState)
                {
                    pawn.mindState.mentalStateHandler.Reset();
                }
                pawn.guest?.SetGuestStatus(null);
                if (pawn.Faction != Faction.OfPlayer)
                {
                    pawn.SetFaction(Faction.OfPlayer);
                }
                if (!RCellFinder.TryFindRandomPawnEntryCell(out IntVec3 entryCell, targetMap, CellFinder.EdgeRoadChance_Friendly))
                {
                    entryCell = CellFinder.RandomEdgeCell(targetMap);
                }
                GameComponent_AnomaliesExpected.instance.TakePawnFromTimePrison(entryCell, targetMap);
                Find.LetterStack.ReceiveLetter("LetterLabelTimePrisonerJoined".Translate(pawn.Named("PAWN")), "LetterTimePrisonerJoined".Translate(pawn.Named("PAWN")), LetterDefOf.PositiveEvent, pawn);
                quest.End(QuestEndOutcome.Success, sendLetter: false);
            }
        }

        public override void Cleanup()
        {
            base.Cleanup();
            if (!accepted && !pawn.DestroyedOrNull() && !pawn.Dead)
            {
                GameComponent_AnomaliesExpected.instance.PutPawnInTimePrison(pawn);
            }
        }

        public override void ExposeData()
        {
            base.ExposeData();
            Scribe_References.Look(ref pawn, "pawn");
            Scribe_References.Look(ref map, "map");
            Scribe_Values.Look(ref inSignalInitiate, "inSignalInitiate");
            Scribe_Values.Look(ref accepted, "accepted", false);
        }

    }
}
