using System;
using System.Collections.Generic;
using UnityEngine;

namespace CozyVet
{
    [Serializable]
    public class PlacedDecor
    {
        public string id;
        public Vector2 position;
    }

    /// <summary>Klinikteki bir eşyanın takılı stili ve satın alınmış stilleri.</summary>
    [Serializable]
    public class RoomChoice
    {
        public string slot;
        public int style;
        public List<int> owned = new List<int>();
    }

    /// <summary>Gün başında kaydedilen ilerleme (PlayerPrefs içinde JSON).</summary>
    [Serializable]
    public class SaveData
    {
        const string Key = "CozyVet.Save";

        public int day = 1;
        public int paws = 250;
        public int totalTreated;
        public bool sound = true;
        [Tooltip("Satın alınmış tedavi araçları")]
        public List<ToolType> tools = new List<ToolType> { ToolType.Cimbiz, ToolType.Tarak };
        public List<PlacedDecor> decor = new List<PlacedDecor>();
        public List<RoomChoice> room = new List<RoomChoice>();
        [Tooltip("Gün bitti, oyuncu kliniği düzenliyor (yeni gün henüz başlamadı)")]
        public bool dayOver;

        public static SaveData Load()
        {
            string json = PlayerPrefs.GetString(Key, "");
            return string.IsNullOrEmpty(json) ? new SaveData() : JsonUtility.FromJson<SaveData>(json);
        }

        public void Save()
        {
            PlayerPrefs.SetString(Key, JsonUtility.ToJson(this));
            PlayerPrefs.Save();
        }

        public static void Clear() => PlayerPrefs.DeleteKey(Key);
    }
}
