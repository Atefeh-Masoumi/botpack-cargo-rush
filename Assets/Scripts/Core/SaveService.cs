using System;
using UnityEngine;

namespace BotPack.Core
{
    public static class SaveService
    {
        private const string SaveKey = "botpack_cargo_rush_save_v1";
        private static SaveData _cached;

        public static SaveData Data
        {
            get
            {
                if (_cached == null) Load();
                return _cached;
            }
        }

        public static SaveData Load()
        {
            string today = DateTime.UtcNow.ToString("yyyy-MM-dd");
            if (PlayerPrefs.HasKey(SaveKey))
            {
                try
                {
                    _cached = JsonUtility.FromJson<SaveData>(PlayerPrefs.GetString(SaveKey));
                }
                catch
                {
                    _cached = new SaveData();
                }
            }
            if (_cached == null) _cached = new SaveData();

            if (_cached.dayKey != today)
            {
                _cached.dayKey = today;
                _cached.interstitialToday = 0;
                Save();
            }
            return _cached;
        }

        public static void Save()
        {
            if (_cached == null) return;
            PlayerPrefs.SetString(SaveKey, JsonUtility.ToJson(_cached));
            PlayerPrefs.Save();
        }

        public static void ResetAll()
        {
            PlayerPrefs.DeleteKey(SaveKey);
            _cached = new SaveData { dayKey = DateTime.UtcNow.ToString("yyyy-MM-dd") };
            Save();
        }
    }
}
