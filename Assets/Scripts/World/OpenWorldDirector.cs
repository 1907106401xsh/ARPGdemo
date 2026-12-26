using System;
using System.Collections.Generic;
using UnityEngine;
using TinySwordsARPG.Core;
using TinySwordsARPG.Enemies;
using TinySwordsARPG.Player;

namespace TinySwordsARPG.World
{
    [Serializable]
    public class WorldZoneInfo
    {
        public string zoneId;
        public string displayName;
        public string subtitle;
        public Rect worldBounds;
        public Color themeColor = Color.white;
        public bool isSafeZone;

        public string LocalizedName => L10n.Get($"zone_{zoneId}_name", displayName);
        public string LocalizedSubtitle => L10n.Get($"zone_{zoneId}_sub", subtitle);
    }

    [Serializable]
    public class WorldCampDefinition
    {
        public string campId;
        public string campTitle;
        public Vector2 center;
        public bool isMainObjective = true;
        public EnemyBase leaderEnemy;
        public List<EnemyBase> campEnemies = new List<EnemyBase>();
        public bool isCleared;
    }

    public class OpenWorldDirector : MonoBehaviour
    {
        public static OpenWorldDirector Instance { get; private set; }

        [SerializeField] private List<WorldZoneInfo> zones = new List<WorldZoneInfo>();
        [SerializeField] private List<WorldCampDefinition> camps = new List<WorldCampDefinition>();

        public List<WorldZoneInfo> Zones => zones;
        public List<WorldCampDefinition> Camps => camps;
        public WorldZoneInfo CurrentZone { get; private set; }
        public EnemyBase ActiveBoss { get; private set; }
        public int ClearedObjectives { get; private set; }
        public int TotalObjectives => camps != null ? camps.Count : 0;

        public event Action<WorldZoneInfo> OnZoneChanged;
        public event Action<int, int, string> OnObjectiveProgressChanged;
        public event Action<EnemyBase> OnActiveBossChanged;
        public event Action<string> OnMilestoneBanner;
        public event Action<string> OnCampCleared;

        private bool _victoryTriggered;

        private void Awake()
        {
            Instance = this;
        }

        private void Start()
        {
            foreach (WorldCampDefinition camp in camps)
            {
                if (camp.campEnemies == null) continue;
                for (int i = camp.campEnemies.Count - 1; i >= 0; i--)
                {
                    EnemyBase e = camp.campEnemies[i];
                    if (e == null)
                    {
                        camp.campEnemies.RemoveAt(i);
                        continue;
                    }
                    WorldCampDefinition captured = camp;
                    e.OnEnemyDied += dead => HandleCampEnemyDied(captured, dead);
                }
            }

            RecalculateObjectives();
            UpdateCurrentZone(forceNotify: true);
            L10n.OnLanguageChanged += HandleLanguageChanged;
        }

        private void OnDestroy()
        {
            L10n.OnLanguageChanged -= HandleLanguageChanged;
        }

        private void HandleLanguageChanged(GameLanguage lang)
        {
            RecalculateObjectives();
            if (CurrentZone != null) OnZoneChanged?.Invoke(CurrentZone);
            if (ActiveBoss != null) OnActiveBossChanged?.Invoke(ActiveBoss);
        }

        public void ConfigureWorld(List<WorldZoneInfo> zoneList, List<WorldCampDefinition> campList)
        {
            zones = zoneList;
            camps = campList;
        }

        private void Update()
        {
            if (GameManager.Instance == null || GameManager.Instance.State != GameState.Playing) return;
            if (PlayerController.Instance == null) return;

            UpdateCurrentZone(forceNotify: false);
            UpdateNearbyBoss();
        }

        private void UpdateCurrentZone(bool forceNotify)
        {
            if (PlayerController.Instance == null || zones == null || zones.Count == 0) return;
            Vector2 p = PlayerController.Instance.transform.position;

            WorldZoneInfo matched = zones[0];
            for (int i = 0; i < zones.Count; i++)
            {
                if (zones[i].worldBounds.Contains(p))
                {
                    matched = zones[i];
                    break;
                }
            }

            if (forceNotify || CurrentZone == null || CurrentZone.zoneId != matched.zoneId)
            {
                CurrentZone = matched;
                OnZoneChanged?.Invoke(matched);
            }
        }

        private void UpdateNearbyBoss()
        {
            Vector2 p = PlayerController.Instance.transform.position;
            EnemyBase closestBoss = null;
            float bestDist = 15.5f;

            foreach (WorldCampDefinition camp in camps)
            {
                if (camp.isCleared || camp.leaderEnemy == null || !camp.leaderEnemy.IsAlive) continue;
                float d = Vector2.Distance(p, camp.leaderEnemy.transform.position);
                if (d < bestDist)
                {
                    bestDist = d;
                    closestBoss = camp.leaderEnemy;
                }
            }

            if (ActiveBoss != closestBoss)
            {
                ActiveBoss = closestBoss;
                OnActiveBossChanged?.Invoke(ActiveBoss);
            }
        }

        private void HandleCampEnemyDied(WorldCampDefinition camp, EnemyBase dead)
        {
            camp.campEnemies.Remove(dead);
            if (camp.leaderEnemy == dead)
            {
                camp.leaderEnemy = null;
            }

            if (!camp.isCleared && camp.campEnemies.Count == 0)
            {
                camp.isCleared = true;
                RecalculateObjectives();
                string campLocalized = L10n.Get(camp.campId, camp.campTitle);
                OnMilestoneBanner?.Invoke(L10n.Format("banner_liberated_fmt", campLocalized));
                OnCampCleared?.Invoke(camp.campId);
                SaveSystem.Instance?.SaveGame(silent: true);

                if (!_victoryTriggered && ClearedObjectives >= TotalObjectives && TotalObjectives > 0)
                {
                    _victoryTriggered = true;
                    GameManager.Instance?.TriggerVictory();
                }
            }
            else
            {
                RecalculateObjectives();
            }
        }

        private void RecalculateObjectives()
        {
            int cleared = 0;
            int total = 0;
            foreach (WorldCampDefinition c in camps)
            {
                if (!c.isMainObjective) continue;
                total++;
                if (c.isCleared) cleared++;
            }
            ClearedObjectives = cleared;
            string label = cleared >= total && total > 0
                ? L10n.Get("obj_all_cleared")
                : L10n.Format("obj_progress_fmt", cleared, total);
            OnObjectiveProgressChanged?.Invoke(cleared, total, label);
        }

        public bool IsCampCleared(string campId)
        {
            foreach (var c in camps) if (c.campId == campId) return c.isCleared;
            return false;
        }

        public List<string> GetClearedCampIds()
        {
            List<string> list = new List<string>();
            foreach (var c in camps) if (c.isCleared) list.Add(c.campId);
            return list;
        }

        public void RestoreClearedCamps(List<string> clearedIds)
        {
            if (clearedIds == null) return;
            HashSet<string> set = new HashSet<string>(clearedIds);
            foreach (var c in camps)
            {
                if (!set.Contains(c.campId)) continue;
                c.isCleared = true;
                foreach (var e in c.campEnemies)
                {
                    if (e != null) Destroy(e.gameObject);
                }
                c.campEnemies.Clear();
                c.leaderEnemy = null;
            }
            RecalculateObjectives();
        }

        public bool CanFastTravelTo(string zoneId)
        {
            if (zoneId == "hub") return true;
            if (zoneId == "east") return IsCampCleared("camp_east");
            if (zoneId == "west") return IsCampCleared("camp_west");
            if (zoneId == "north") return IsCampCleared("camp_north");
            if (zoneId == "south") return IsCampCleared("camp_south");
            return false;
        }

        public bool FastTravelToZone(string zoneId)
        {
            if (!CanFastTravelTo(zoneId) || PlayerController.Instance == null) return false;
            Vector2 dest = Vector2.zero;
            switch (zoneId)
            {
                case "hub":   dest = new Vector2(0f, -0.5f); break;
                case "east":  dest = new Vector2(30f, 0f); break;
                case "west":  dest = new Vector2(-30f, 0f); break;
                case "north": dest = new Vector2(0f, 22f); break;
                case "south": dest = new Vector2(0f, -21f); break;
            }
            PlayerController.Instance.transform.position = WorldLandBounds.ClampToDryLand(dest);
            CompanionManager.Instance?.WarpAllNearPlayer();
            UpdateCurrentZone(forceNotify: true);
            return true;
        }
    }
}
