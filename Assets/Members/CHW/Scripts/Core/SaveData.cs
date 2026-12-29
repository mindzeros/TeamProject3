using System;
using System.Collections.Generic;
using UnityEngine;

namespace CellGame
{
    /// <summary>판이 끝나도 남는 저장 데이터. 연구 데이터(재화)와 연구한 노드, 미리 사 둔 뽑기권.</summary>
    [Serializable]
    public class SaveData
    {
        const string Key = "CellGame.Save";

        /// <summary>노드 하나를 여러 단계까지 올리던 예전 연구의 저장. 불러올 때 쓴 연구 데이터를 돌려주고 비운다.</summary>
        [Serializable]
        public class Entry { public string id; public int level; }

        public int currency;
        /// <summary>미리 사 둔 뽑기권. 다음 판을 시작하면 전부 들고 들어간다.</summary>
        public int tickets;
        /// <summary>연구한 노드의 id.</summary>
        public List<string> research = new List<string>();
        public List<Entry> upgrades = new List<Entry>();
        public float masterVolume = 1f;
        public float bgmVolume = 0.7f;
        public float sfxVolume = 0.8f;
        /// <summary>카메라 흔들림을 켜 두었는지.</summary>
        public bool shake = true;
        /// <summary>빛 반짝임을 켜 두었는지.</summary>
        public bool flash = true;

        public static SaveData Load()
        {
            string json = PlayerPrefs.GetString(Key, "");
            if (string.IsNullOrEmpty(json)) json = OldNameSave.Read();
            if (string.IsNullOrEmpty(json)) return new SaveData();
            var save = JsonUtility.FromJson<SaveData>(json) ?? new SaveData();
            save.RefundOldResearch();
            return save;
        }

        /// <summary>예전 연구의 id, 첫 값, 단계마다 오르던 값.</summary>
        static readonly (string id, int first, int step)[] OldResearch =
        {
            ("Absorb", 70, 50), ("Boss", 120, 80), ("Bullet", 70, 50), ("Cooldown", 60, 45), ("Growth", 40, 30), ("Luck", 100, 70), ("Point", 80, 80), ("Recover", 180, 120),
            ("Resist", 50, 35), ("Reward", 60, 40), ("Speed", 40, 30), ("StageTicket", 160, 120), ("StartSize", 30, 25), ("Strike", 80, 55), ("Ticket", 80, 80), ("Xp", 70, 50),
        };

        void RefundOldResearch()
        {
            if (upgrades.Count == 0) return;
            foreach (var e in upgrades)
                foreach (var old in OldResearch)
                    for (int i = 0; old.id == e.id && i < e.level; i++) currency += old.first + old.step * i;
            upgrades.Clear();
            Save();
        }

        public void Save()
        {
            PlayerPrefs.SetString(Key, JsonUtility.ToJson(this));
            PlayerPrefs.Save();
        }

        public bool Has(MetaUpgradeData data) => research.Contains(data.id);

        /// <summary>앞 노드를 하나라도 연구했거나 앞 노드가 없으면 연구할 수 있다. 이미 연구한 노드는 늘 열려 있다.</summary>
        public bool IsOpen(MetaUpgradeData data)
        {
            if (data.requires.Count == 0 || Has(data)) return true;
            foreach (var r in data.requires) if (r != null && Has(r)) return true;
            return false;
        }

        /// <summary>무엇인지 짐작할 수 있는지. 열린 노드의 바로 다음 노드까지만 보이고, 그 너머는 아직 알 수 없다.</summary>
        public bool IsSeen(MetaUpgradeData data)
        {
            if (IsOpen(data)) return true;
            foreach (var r in data.requires) if (r != null && IsOpen(r)) return true;
            return false;
        }

        /// <summary>연구를 전부 처음으로 되돌리고, 연구 데이터도 0으로 비운다. 미리 사 둔 뽑기권은 남는다.</summary>
        public void ResetResearch()
        {
            currency = 0;
            research.Clear();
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
            if (Has(data) || !IsOpen(data) || currency < data.cost) return false;
            currency -= data.cost;
            research.Add(data.id);
            Save();
            return true;
        }
    }
}
