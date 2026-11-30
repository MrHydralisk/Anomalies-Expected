using RimWorld;
using Verse;

namespace AnomaliesExpected
{
    public class ScenPart_RequireEndingUnlock : ScenPart
    {
        public string endingKey;

        public bool IsUnlocked => AEMod.Settings.FinishedEndings?.Contains(endingKey) ?? false;

        public override string Summary(Scenario scen)
        {
            string endingName = $"AnomaliesExpected.Settings.Endings.{endingKey}".Translate();
            if (IsUnlocked)
            {
                return "AnomaliesExpected.Scenario.RequireEndingUnlock.Unlocked".Translate(endingName);
            }
            return $"<color=#ff6666>{"AnomaliesExpected.Scenario.RequireEndingUnlock.Locked".Translate(endingName)}</color>";
        }

        public override void ExposeData()
        {
            base.ExposeData();
            Scribe_Values.Look(ref endingKey, "endingKey");
        }
    }
}
