using RimWorld;
using UnityEngine;
using Verse;

namespace AnomaliesExpected
{
    public class AEMod : Mod
    {
        public static AESettings Settings
        {
            get; private set;
        }

        private float prevHeight = float.MaxValue;
        private Vector2 scrollPos;

        private string newEndingBuffer = "";

        public AEMod(ModContentPack content) : base(content)
        {
            Settings = GetSettings<AESettings>();
        }

        public override void DoSettingsWindowContents(Rect inRect)
        {
            base.DoSettingsWindowContents(inRect);
            Rect rect = new Rect(0f, 0f, inRect.width - 20f, prevHeight);
            Widgets.BeginScrollView(inRect, ref scrollPos, rect);
            Listing_Standard options = new Listing_Standard();
            options.maxOneColumn = true;
            options.Begin(rect);
            options.Label("AnomaliesExpected.Settings.BakingPies.ReplicationLimit".Translate(Settings.ReplicationLimit.ToString()));
            Settings.ReplicationLimit = (int)options.Slider(Settings.ReplicationLimit, 0, 5000);
            options.CheckboxLabeled("AnomaliesExpected.Settings.BakingPies.DespawnPiecesOnDestroy".Translate().RawText, ref Settings.DespawnPiecesOnDestroy);
            options.CheckboxLabeled("AnomaliesExpected.Settings.BakingPies.SpawnPiePieceNotification".Translate().RawText, ref Settings.SpawnPiePieceNotification);
            options.GapLine();
            options.CheckboxLabeled("AnomaliesExpected.Settings.BeamTarget.PoweBeamRequireBeamTarget".Translate().RawText, ref Settings.PoweBeamRequireBeamTarget);
            options.CheckboxLabeled("AnomaliesExpected.Settings.BeamTarget.BeamTargetLetter".Translate().RawText, ref Settings.BeamTargetLetter);
            options.GapLine();
            options.Label("AnomaliesExpected.Settings.BloodLake.UndergroundFleshmassNestMult".Translate(Settings.UndergroundFleshmassNestMult.ToString()));
            Settings.UndergroundFleshmassNestMult = Mathf.Round(options.Slider(Settings.UndergroundFleshmassNestMult, 0.1f, 2f) * 100f) / 100f;
            options.Label("AnomaliesExpected.Settings.BloodLake.UndergroundFleshmassNestOffmapMult".Translate(Settings.UndergroundFleshmassNestRestore.ToStringPercent()));
            Settings.UndergroundFleshmassNestRestore = Mathf.Round(options.Slider(Settings.UndergroundFleshmassNestRestore, 0.05f, 1f) * 100f) / 100f;
            options.Label("AnomaliesExpected.Settings.BloodLake.UndergroundFleshmassNestFrequencyMult".Translate(Settings.UndergroundFleshmassNestFrequencyMult.ToString()));
            Settings.UndergroundFleshmassNestFrequencyMult = Mathf.Round(options.Slider(Settings.UndergroundFleshmassNestFrequencyMult, 0.1f, 2f) * 10f) / 10f;
            options.Label("AnomaliesExpected.Settings.BloodLake.BloodLakeSubMapMaxSize".Translate(Settings.BloodLakeSubMapMaxSize.ToString()));
            Settings.BloodLakeSubMapMaxSize = Mathf.RoundToInt(options.Slider(Settings.BloodLakeSubMapMaxSize, 75, 325));
            options.GapLine();
            options.Label("AnomaliesExpected.Settings.Patch.VoidProvactionCooldown".Translate(Settings.VoidProvactionCooldown.ToString()));
            Settings.VoidProvactionCooldown = Mathf.RoundToInt(options.Slider(Settings.VoidProvactionCooldown, 12, 120));
            options.GapLine();
            options.CheckboxLabeled("AnomaliesExpected.Settings.ObeliskClockwork.HandSecond".Translate().RawText, ref Settings.NotifyClockworkHandSecond);
            options.CheckboxLabeled("AnomaliesExpected.Settings.ObeliskClockwork.HandMinute".Translate().RawText, ref Settings.NotifyClockworkHandMinute);
            options.CheckboxLabeled("AnomaliesExpected.Settings.ObeliskClockwork.HandHour".Translate().RawText, ref Settings.NotifyClockworkHandHour);
            options.CheckboxLabeled("AnomaliesExpected.Settings.ObeliskClockwork.HandDay".Translate().RawText, ref Settings.NotifyClockworkHandDay);
            options.CheckboxLabeled("AnomaliesExpected.Settings.Patch.DisableNotifyHealedAging".Translate().RawText, ref Settings.PatchDisableNotifyHealedAging);
            options.CheckboxLabeled("Disable Clockwork Obelisk [In case enountered issue]", ref Settings.DevDisableClockworkObelisk);
            options.CheckboxLabeled("AnomaliesExpected.Settings.ChronoDial.Effect".Translate().RawText, ref Settings.ChronoDialEffect);
            options.GapLine();
            options.CheckboxLabeled("AnomaliesExpected.Settings.BrokenStatue.DisableSpineBreaker".Translate(), ref Settings.BrokenStatueDisableSpineBreaker);
            options.CheckboxLabeled("AnomaliesExpected.Settings.BrokenStatue.Letter".Translate().RawText, ref Settings.BrokenStatueLetter);
            options.GapLine();
            options.CheckboxLabeled("AnomaliesExpected.Settings.RubikCube.NotifyRubikCube".Translate(), ref Settings.NotifyRubikCube);
            options.GapLine();
            if (Current.Game != null && options.ButtonText("AnomaliesExpected.Settings.ResearchTab.Unlock".Translate().RawText))
            {
                Find.ResearchManager.Notify_MonolithLevelChanged(Find.Anomaly.Level);
            }
            if (Prefs.DevMode)
            {
                options.GapLine();
                options.CheckboxLabeled("AnomaliesExpected.Settings.DevMode.Info".Translate().RawText, ref Settings.DevModeInfo);
                if (Settings.DevModeInfo)
                {
                    options.GapLine();
                    options.CheckboxLabeled("Disable observer effect for Broken Statue", ref Settings.IsIgnoringObserver);
                    options.GapLine();
                    options.Label("AnomaliesExpected.Settings.Endings.Label".Translate(Settings.FinishedEndings.Count));
                    int indexToRemove = -1;
                    for (int i = 0; i < Settings.FinishedEndings.Count; i++)
                    {
                        Rect rowRect = options.GetRect(28f);
                        rowRect.SplitVertically(28f, out Rect rectLeft, out Rect rectRight);
                        Text.Anchor = TextAnchor.MiddleCenter;
                        if (Widgets.ButtonText(rectLeft, "-"))
                        {
                            indexToRemove = i;
                        }
                        Text.Anchor = TextAnchor.MiddleLeft;
                        Widgets.Label(rectRight, Settings.FinishedEndings[i]);
                        options.Gap(options.verticalSpacing);
                    }
                    if (indexToRemove >= 0)
                    {
                        Settings.FinishedEndings.RemoveAt(indexToRemove);
                    }
                    Rect newRowRect = options.GetRect(28f);
                    newRowRect.SplitVertically(28f, out Rect rectNewLeft, out Rect rectNewRight);
                    Text.Anchor = TextAnchor.MiddleLeft;
                    newEndingBuffer = Widgets.TextField(rectNewRight, newEndingBuffer);
                    Text.Anchor = TextAnchor.MiddleCenter;
                    if (Widgets.ButtonText(rectNewLeft, "+"))
                    {
                        string newEnding = newEndingBuffer?.Trim();
                        if (Settings.OpenEnding(newEnding))
                        {
                            newEndingBuffer = "";
                        }
                    }
                    Text.Anchor = TextAnchor.UpperLeft;
                    options.Gap(options.verticalSpacing);
                    options.GapLine();
                }
            }
            prevHeight = options.CurHeight;
            options.End();
            Widgets.EndScrollView();
        }

        public override string SettingsCategory()
        {
            return "AnomaliesExpected.Settings.Title".Translate().RawText;
        }
    }
}
