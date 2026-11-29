using RimWorld;
using RimWorld.QuestGen;
using System.Linq;
using Verse;

namespace AnomaliesExpected
{
    public class QuestNode_Root_TimePrisoner_Arrival : QuestNode
    {
        protected override bool TestRunInt(Slate slate)
        {
            return QuestGen_Get.GetMap() != null && GameComponent_AnomaliesExpected.instance != null && !GameComponent_AnomaliesExpected.instance.TimePrisonPawns.NullOrEmpty();
        }

        protected override void RunInt()
        {
            Quest quest = QuestGen.quest;
            Slate slate = QuestGen.slate;
            Map map = QuestGen_Get.GetMap();
            Pawn pawn = GameComponent_AnomaliesExpected.instance.TimePrisonPawns.FirstOrDefault();
            if (pawn == null)
            {
                return;
            }
            slate.Set("joiner", pawn);
            QuestGen.AddToGeneratedPawns(pawn);
            QuestPart_TimePrisonerOutcomes part = new QuestPart_TimePrisonerOutcomes
            {
                pawn = pawn,
                map = map,
                inSignalInitiate = quest.InitiateSignal
            };
            quest.AddPart(part);
            QuestPart_Choice choicePart = new QuestPart_Choice();
            QuestPart_Choice.Choice choice = new QuestPart_Choice.Choice();
            choice.rewards.Add(new Reward_Pawn { pawn = pawn });
            choicePart.choices.Add(choice);
            quest.AddPart(choicePart);
        }
    }
}
