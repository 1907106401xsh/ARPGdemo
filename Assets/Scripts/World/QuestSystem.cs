using System;
using System.Collections.Generic;
using UnityEngine;
using TinySwordsARPG.Audio;
using TinySwordsARPG.Core;
using TinySwordsARPG.Inventory;
using TinySwordsARPG.World;

namespace TinySwordsARPG.World
{
    public enum QuestGoalKind
    {
        CollectWood,
        CollectOre,
        CatchFish,
        ClearEastCamp,
        ClearNorthCamp,
        ClearSouthBoss
    }

    public enum QuestState
    {
        Available = 0,
        Active = 1,
        ReadyToClaim = 2,
        Completed = 3
    }

    [Serializable]
    public class QuestEntry
    {
        public string questId;
        public QuestGoalKind goalKind;
        public int targetCount;
        public int currentCount;
        public int rewardGold;
        public int rewardXp;
        public ItemData rewardItem;
        public int rewardItemCount = 1;
        public Sprite giverAvatar;
        public QuestState state = QuestState.Available;

        public string LocalizedTitle => L10n.Get($"{questId}_title", questId);
        public string LocalizedDialogue => L10n.Get($"{questId}_desc", "");
        public string LocalizedObjective => L10n.Format($"{questId}_obj", currentCount, targetCount);
    }

    public class QuestSystem : MonoBehaviour
    {
        public static QuestSystem Instance { get; private set; }

        [SerializeField] private List<QuestEntry> quests = new List<QuestEntry>();

        public IReadOnlyList<QuestEntry> Quests => quests;

        public event Action OnQuestsChanged;
        public event Action<string> OnQuestBanner;

        private void Awake()
        {
            Instance = this;
        }

        private void Start()
        {
            if (OpenWorldDirector.Instance != null)
            {
                OpenWorldDirector.Instance.OnCampCleared += HandleCampCleared;
            }
            // Start with first lumber quest active so HUD tracker shows an immediate clear goal!
            if (quests.Count > 0 && quests[0].state == QuestState.Available)
            {
                quests[0].state = QuestState.Active;
            }
            OnQuestsChanged?.Invoke();
        }

        private void OnDestroy()
        {
            if (OpenWorldDirector.Instance != null)
            {
                OpenWorldDirector.Instance.OnCampCleared -= HandleCampCleared;
            }
        }

        public void ConfigureQuests(List<QuestEntry> list)
        {
            quests = list;
        }

        public void AcceptQuest(int index)
        {
            if (index < 0 || index >= quests.Count) return;
            QuestEntry q = quests[index];
            if (q.state != QuestState.Available) return;

            q.state = QuestState.Active;
            SyncExistingProgress(q);
            AudioManager.Instance?.PlayUIClick();
            OnQuestsChanged?.Invoke();
        }

        public bool ClaimReward(int index)
        {
            if (index < 0 || index >= quests.Count) return false;
            QuestEntry q = quests[index];
            if (q.state != QuestState.ReadyToClaim) return false;

            q.state = QuestState.Completed;
            if (q.rewardGold > 0) GameManager.Instance?.AddGold(q.rewardGold, grantXp: false);
            if (q.rewardXp > 0) GameManager.Instance?.AddXp(q.rewardXp);
            if (q.rewardItem != null) InventorySystem.Instance?.AddItem(q.rewardItem, q.rewardItemCount, silent: true);

            AudioManager.Instance?.PlayLevelUp();
            OnQuestBanner?.Invoke(L10n.Format("quest_completed_fmt", q.LocalizedTitle));
            OnQuestsChanged?.Invoke();
            SaveSystem.Instance?.SaveGame(silent: true);
            return true;
        }

        public void ReportProgress(QuestGoalKind kind, int delta = 1)
        {
            bool changed = false;
            foreach (QuestEntry q in quests)
            {
                if (q.goalKind != kind) continue;
                if (q.state == QuestState.Completed) continue;

                q.currentCount = Mathf.Min(q.targetCount, q.currentCount + delta);
                if (q.state == QuestState.Active && q.currentCount >= q.targetCount)
                {
                    q.state = QuestState.ReadyToClaim;
                    OnQuestBanner?.Invoke(L10n.Format("quest_ready_fmt", q.LocalizedTitle));
                    AudioManager.Instance?.PlayPickupGold(1.1f);
                }
                changed = true;
            }
            if (changed) OnQuestsChanged?.Invoke();
        }

        public QuestEntry GetPrimaryTrackedQuest()
        {
            foreach (QuestEntry q in quests) if (q.state == QuestState.ReadyToClaim) return q;
            foreach (QuestEntry q in quests) if (q.state == QuestState.Active) return q;
            return null;
        }

        public void RestoreQuestStates(int[] states, int[] counts)
        {
            if (states == null || counts == null) return;
            for (int i = 0; i < quests.Count && i < states.Length && i < counts.Length; i++)
            {
                quests[i].state = (QuestState)Mathf.Clamp(states[i], 0, 3);
                quests[i].currentCount = Mathf.Clamp(counts[i], 0, quests[i].targetCount);
            }
            OnQuestsChanged?.Invoke();
        }

        private void HandleCampCleared(string campId)
        {
            if (campId == "camp_east") ReportProgress(QuestGoalKind.ClearEastCamp, 1);
            else if (campId == "camp_north") ReportProgress(QuestGoalKind.ClearNorthCamp, 1);
            else if (campId == "camp_south") ReportProgress(QuestGoalKind.ClearSouthBoss, 1);
        }

        private void SyncExistingProgress(QuestEntry q)
        {
            if (OpenWorldDirector.Instance != null)
            {
                if (q.goalKind == QuestGoalKind.ClearEastCamp && OpenWorldDirector.Instance.IsCampCleared("camp_east")) q.currentCount = 1;
                if (q.goalKind == QuestGoalKind.ClearNorthCamp && OpenWorldDirector.Instance.IsCampCleared("camp_north")) q.currentCount = 1;
                if (q.goalKind == QuestGoalKind.ClearSouthBoss && OpenWorldDirector.Instance.IsCampCleared("camp_south")) q.currentCount = 1;
            }
            if (q.currentCount >= q.targetCount) q.state = QuestState.ReadyToClaim;
        }
    }
}
