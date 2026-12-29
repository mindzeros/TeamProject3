using System;
using System.Collections.Generic;
using UnityEngine;

namespace CellGame
{
    /// <summary>판이 끝나도 남는 저장 데이터. 연구 데이터(재화)와 연구 노드 레벨, 미리 사 둔 뽑기권.</summary>
    [Serializable]
    public class SaveData
    {
        const string Key = "CellGame.Save";

        [Serializable]
        public class Entry { public string id; public int level; }

        public int currency;
        /// <summary>미리 사 둔 뽑기권. 다음 판을 시작하면 전부 들고 들어간다.</summary>
        public int tickets;
        public List<Entry> upgrades = new List<Entry>();
        public float bgmVolume = 0.7f;
        public float sfxVolume = 0.8f;

        public static SaveData Load()
        {
            string json = PlayerPrefs.GetString(Key, "");
            if (string.IsNullOrEmpty(json)) return new SaveData();
            return JsonUtility.FromJson<SaveData>(json) ?? new SaveData();
        }

        public void Save()
        {
            PlayerPrefs.SetString(Key, JsonUtility.ToJson(this));
            PlayerPrefs.Save();
        }

        public int LevelOf(MetaUpgradeData data)
        {
            // 단계 수를 줄이기 전에 연구해 둔 저장도 지금 있는 단계까지만 친다
            foreach (var e in upgrades) if (e.id == data.id) return Mathf.Min(e.level, data.maxLevel);
            return 0;
        }

        /// <summary>앞 노드를 하나라도 연구했거나 앞 노드가 없으면 연구할 수 있다. 이미 연구한 노드는 늘 열려 있다.</summary>
        public bool IsOpen(MetaUpgradeData data)
        {
            if (data.requires.Count == 0 || LevelOf(data) > 0) return true;
            foreach (var r in data.requires) if (r != null && LevelOf(r) > 0) return true;
            return false;
        }

        /// <summary>연구를 전부 처음으로 되돌리고, 쓴 연구 데이터를 돌려준다.</summary>
        public void ResetResearch(List<MetaUpgradeData> all)
        {
            foreach (var e in upgrades)
            {
                var data = all.Find(d => d != null && d.id == e.id);
                for (int i = 0; data != null && i < e.level; i++) currency += data.CostAt(i);
            }
            upgrades.Clear();
            Save();
        }

        public bool CanBuyTicket(GameConfig config) => tickets < config.ticketStock && currency >= config.TicketCostAt(tickets);

        public bool TryBuyTicket(GameConfig config)
        {
            if (!CanBuyTicket(config)) return false;
            currency -= config.TicketCostAt(tickets);
            tickets++;
            Save();
            return true;
        }

        /// <summary>사 둔 뽑기권을 전부 꺼낸다.</summary>
        public int TakeTickets()
        {
            int count = tickets;
            tickets = 0;
            if (count > 0) Save();
            return count;
        }

        public bool TryBuy(MetaUpgradeData data)
        {
            int level = LevelOf(data);
            if (level >= data.maxLevel || !IsOpen(data)) return false;
            int cost = data.CostAt(level);
            if (currency < cost) return false;

            currency -= cost;
            var entry = upgrades.Find(e => e.id == data.id);
            if (entry == null) upgrades.Add(new Entry { id = data.id, level = 1 });
            else entry.level++;
            Save();
            return true;
        }
    }
}
