using System;
using System.Collections.Generic;

namespace BotPack.Core
{
    [Serializable]
    public class LevelBlueprint
    {
        public int levelNumber = 1;
        public string name = "Sunny Heart";
        public bool isBoss = false;
        public int chunkSize = 4;
        public int linkedPairs = 0;
        public int mysteryCount = 0;
        public float iceRatio = 0f;
        public int vipCount = 0;
        public string[] grid;
    }

    public class CubeCell
    {
        public int Row;
        public int Col;
        public string ColorKey;
        public int Hp;
        public int MaxHp;
        public bool IsExposed;

        public bool IsAlive => Hp > 0;
    }

    public class PodData
    {
        public int Uid;
        public string ColorKey;
        public int Capacity;
        public int Remaining;
        public float Priority;
        public bool IsMystery;
        public string[] MysteryHint = new string[2];
        public int LinkGroup; // 0 = unlinked
        public bool IsVip;
        public float VipTimeLeft;
    }

    public class RuntimeLevelData
    {
        public int LevelNumber;
        public string Name;
        public bool IsBoss;
        public int Rows;
        public int Cols;
        public CubeCell[,] Grid;
        public List<PodData>[] Columns = new List<PodData>[3];
        public int TotalHp;
        public int CollectedHp;

        public RuntimeLevelData()
        {
            for (int i = 0; i < 3; i++) Columns[i] = new List<PodData>();
        }
    }

    [Serializable]
    public class SaveData
    {
        public int level = 1;
        public int coins = 200;
        public int bolts = 0;
        public int streak = 0;
        public int magnetCount = 1;
        public int grabCount = 1;
        public int shuffleCount = 1;
        public bool noAds = false;
        public int rvViews = 0;
        public int interstitialViews = 0;
        public int interstitialToday = 0;
        public long lastInterstitialUnixSec = 0;
        public string dayKey = "";
        public List<string> harborBuilt = new List<string>();
    }
}
