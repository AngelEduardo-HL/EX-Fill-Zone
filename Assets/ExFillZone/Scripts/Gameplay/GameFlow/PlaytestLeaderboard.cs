using System;
using System.Collections.Generic;
using ExFillZone.Gameplay.Inventory;
using ExFillZone.Gameplay.Loot;
using UnityEngine;

namespace ExFillZone.Gameplay.GameFlow
{
    public static class PlaytestLeaderboard
    {
        [Serializable] public sealed class Entry { public string username; public int money; }
        [Serializable] private sealed class SaveData { public List<Entry> entries = new List<Entry>(); }
        private const string Key = "EXFillZone.Playtest.Leaderboard.v1";
        private static string username;
        private static CharacterInventory inventory;
        private static bool captured, recorded;
        public static bool HasCaptured => captured;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetSession() { username = null; inventory = null; captured = recorded = false; }

        public static void Begin(string name)
        {
            username = name.Trim();
            inventory = null;
            captured = recorded = false;
            RunLoot.Reset();
        }

        public static void BeginMatch()
        {
            captured = recorded = false;
            RunLoot.Reset();
        }

        public static void BindInventory(CharacterInventory character) => inventory = character;

        public static void Capture()
        {
            if (captured) return;
            captured = true;
            if (inventory != null) RunLoot.SetExtractedTotal(inventory.TotalValue);
            else Debug.LogWarning("[Leaderboard] Extraction without bound inventory.");
        }

        private static SaveData Load()
        {
            try { return JsonUtility.FromJson<SaveData>(PlayerPrefs.GetString(Key, "{}")) ?? new SaveData(); }
            catch (Exception e) { Debug.LogWarning("[Leaderboard] " + e.Message); return new SaveData(); }
        }

        public static List<Entry> Read()
        {
            List<Entry> entries = Load().entries ?? new List<Entry>();
            entries.RemoveAll(e => e == null || string.IsNullOrWhiteSpace(e.username));
            entries.Sort((a,b) => { int score = b.money.CompareTo(a.money); return score != 0 ? score : string.Compare(a.username,b.username,StringComparison.OrdinalIgnoreCase); });
            return entries;
        }

        public static void RecordVictory()
        {
            if (!captured || recorded || string.IsNullOrWhiteSpace(username)) return;
            recorded = true;
            List<Entry> entries = Read();
            Entry existing = entries.Find(e => string.Equals(e.username, username, StringComparison.OrdinalIgnoreCase));
            if (existing == null) entries.Add(new Entry { username = username, money = RunLoot.TotalMoney });
            else existing.money = Mathf.Max(existing.money, RunLoot.TotalMoney);
            PlayerPrefs.SetString(Key, JsonUtility.ToJson(new SaveData { entries = entries }));
            PlayerPrefs.Save();
        }
    }
}
