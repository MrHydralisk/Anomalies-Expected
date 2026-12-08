using RimWorld;
using RimWorld.Planet;
using System.Collections.Generic;
using System.Linq;
using Verse;
using Waylith.Math;

namespace AnomaliesExpected
{
    public class GameCondition_Watcher : GameCondition_ForceWeather
    {
        private IntRange TicksPerSpawn = new IntRange(5000, 15000);
        private const int TicksPerScan = 30;
        private const int GridSectorSize = 5;

        private Dictionary<IntVec2, float> cameraHeatmap = new Dictionary<IntVec2, float>();
        private int ticksTillSpawn;

        public override void Init()
        {
            if (!ModLister.AnomalyInstalled)
            {
                End();
            }
            else
            {
                base.Init();
                ticksTillSpawn = new IntRange(2500, 5000).RandomInRange;
                cameraHeatmap.Clear();
            }
        }

        public override void GameConditionTick()
        {
            base.GameConditionTick();
            if (SingleMap == null)
            {
                return;
            }
            if (Find.TickManager.TicksGame % TicksPerScan == 0 && Find.CurrentMap == SingleMap && WorldRendererUtility.DrawingMap)
            {
                Scan(SingleMap);
            }
            ticksTillSpawn--;
            if (ticksTillSpawn <= 0)
            {
                SpawnWatcher(SingleMap);
                cameraHeatmap.Clear();
                ticksTillSpawn = TicksPerSpawn.RandomInRange;
            }
        }

        public void Scan(Map map)
        {

            CellRect viewRect = Find.CameraDriver.CurrentViewRect;
            IntVec3 centerCell = viewRect.CenterCell;
            float maxRadius = new IntVec2(viewRect.Width / 2, viewRect.Height / 2).Magnitude;
            viewRect.ClipInsideMap(map);
            if (viewRect.Width > 0 && viewRect.Height > 0 && viewRect.Area <= 16000)
            {
                int startX = (viewRect.minX / GridSectorSize) * GridSectorSize;
                int startZ = (viewRect.minZ / GridSectorSize) * GridSectorSize;
                for (int x = startX; x <= viewRect.maxX; x += GridSectorSize)
                {
                    for (int z = startZ; z <= viewRect.maxZ; z += GridSectorSize)
                    {
                        IntVec2 sectorCenter = new IntVec2(x + 2, z + 2);
                        IntVec3 sectorCenter3 = sectorCenter.ToIntVec3;
                        if (!sectorCenter.ToIntVec3.InBounds(map))
                        {
                            continue;
                        }
                        float heatValue = 0.75f + (1 - (centerCell.DistanceTo(sectorCenter3) / maxRadius)) * 0.25f;
                        if (map.areaManager.Home[sectorCenter3])
                        {
                            heatValue += 0.2f;
                        }
                        if (cameraHeatmap.TryGetValue(sectorCenter, out float value))
                        {
                            cameraHeatmap[sectorCenter] = value + heatValue;
                        }
                        else
                        {
                            cameraHeatmap[sectorCenter] = heatValue;
                        }
                    }
                }
            }
        }

        private void SpawnWatcher(Map map)
        {
            IntVec3 targetCell;
            if (cameraHeatmap.Count > 0)
            {
                float maxValue = cameraHeatmap.Values.Max();
                targetCell = cameraHeatmap.Where(kvp => maxValue - kvp.Value < 1).RandomElement().Key.ToIntVec3;
            }
            else
            {
                targetCell = CellFinder.RandomNotEdgeCell(15, map);
            }
            targetCell.x = Mathf.Clamp(targetCell.x, 6, map.Size.x - 7);
            targetCell.z = Mathf.Clamp(targetCell.z, 6, map.Size.z - 7);
            Thing watcher = ThingMaker.MakeThing(ThingDefOfLocal.AE_Watcher);
            GenSpawn.Spawn(watcher, targetCell, map);
        }

        public override void End()
        {
            foreach (Thing watcher in SingleMap.listerThings.ThingsOfDef(ThingDefOfLocal.AE_Watcher))
            {
                Comp_Watcher compWatcher = watcher.TryGetComp<Comp_Watcher>();
                if (compWatcher != null && compWatcher.state != WatcherState.Dissapearing)
                {
                    compWatcher.state = WatcherState.Dissapearing;
                }
            }
            base.End();
            SingleMap.weatherDecider.StartNextWeather();
        }

        public void Notify_Activated()
        {
            ticksTillSpawn -= Rand.Range(2500, 5000);
        }

        public override void ExposeData()
        {
            base.ExposeData();
            Scribe_Values.Look(ref ticksTillSpawn, "ticksTillSpawn", TicksPerSpawn.min);
            Scribe_Collections.Look(ref cameraHeatmap, "cameraHeatmap", LookMode.Value, LookMode.Value);
            if (Scribe.mode == LoadSaveMode.PostLoadInit && cameraHeatmap == null)
            {
                cameraHeatmap = new Dictionary<IntVec2, float>();
            }
        }
    }
}
