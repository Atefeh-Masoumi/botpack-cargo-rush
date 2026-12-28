using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace BotPack.Core
{
    public static class LevelBuilder
    {
        private static readonly int[,] Dirs = { { 1, 0 }, { -1, 0 }, { 0, 1 }, { 0, -1 } };

        public static LevelBlueprint LoadBlueprint(int levelNumber)
        {
            var assets = Resources.LoadAll<TextAsset>("Levels")
                .OrderBy(t => t.name)
                .ToArray();

            if (assets.Length == 0)
            {
                return CreateFallbackBlueprint(levelNumber);
            }

            int idx = (levelNumber - 1) % assets.Length;
            var bp = JsonUtility.FromJson<LevelBlueprint>(assets[idx].text);
            if (bp == null || bp.grid == null || bp.grid.Length == 0)
            {
                return CreateFallbackBlueprint(levelNumber);
            }
            return bp;
        }

        public static RuntimeLevelData Build(int levelNumber)
        {
            var assetsCount = Mathf.Max(1, Resources.LoadAll<TextAsset>("Levels").Length);
            int cycle = (levelNumber - 1) / assetsCount;
            var bp = LoadBlueprint(levelNumber);

            int rows = bp.grid.Length;
            int cols = bp.grid.Max(r => r.Length);

            var data = new RuntimeLevelData
            {
                LevelNumber = levelNumber,
                Name = cycle > 0 ? $"{bp.name} +{cycle}" : bp.name,
                IsBoss = bp.isBoss || (levelNumber % 10 == 0),
                Rows = rows,
                Cols = cols,
                Grid = new CubeCell[rows, cols]
            };

            var totalHpByColor = new Dictionary<string, int>();
            var rng = new System.Random(levelNumber * 7919 + cycle * 31);

            for (int r = 0; r < rows; r++)
            {
                for (int c = 0; c < cols; c++)
                {
                    char ch = c < bp.grid[r].Length ? bp.grid[r][c] : '.';
                    string key = ch.ToString();
                    if (ch == '.' || !GamePalette.Colors.ContainsKey(key)) continue;

                    bool isInterior = r > 0 && r < rows - 1 && c > 0 && c < cols - 1;
                    float iceChance = Mathf.Min(0.32f, bp.iceRatio + cycle * 0.05f);
                    bool isIce = isInterior && rng.NextDouble() < iceChance;
                    int hp = isIce ? 2 : 1;

                    data.Grid[r, c] = new CubeCell
                    {
                        Row = r,
                        Col = c,
                        ColorKey = key,
                        Hp = hp,
                        MaxHp = hp
                    };

                    if (!totalHpByColor.ContainsKey(key)) totalHpByColor[key] = 0;
                    totalHpByColor[key] += hp;
                    data.TotalHp += hp;
                }
            }

            // Compute fair outer-layer priority so solvable colors appear earlier
            var layerPriority = ComputeLayerPriority(data.Grid, rows, cols);

            // Split EXACT HP per color into pods => 100% mathematically solvable!
            int chunk = Mathf.Min(8, bp.chunkSize + cycle);
            var pods = new List<PodData>();
            int uid = 1;

            foreach (var kv in totalHpByColor)
            {
                int rem = kv.Value;
                while (rem > 0)
                {
                    int cap = rem > chunk + 2 ? chunk : rem;
                    if (rem > chunk && rem <= chunk + 2)
                        cap = Mathf.CeilToInt(rem / 2f);

                    pods.Add(new PodData
                    {
                        Uid = uid++,
                        ColorKey = kv.Key,
                        Capacity = cap,
                        Remaining = cap,
                        Priority = (layerPriority.ContainsKey(kv.Key) ? layerPriority[kv.Key] : 0f) + (float)rng.NextDouble() * 1.4f
                    });
                    rem -= cap;
                }
            }

            pods = pods.OrderBy(p => p.Priority).ToList();

            // Distribute evenly across 3 queue columns
            for (int i = 0; i < pods.Count; i++)
            {
                data.Columns[i % 3].Add(pods[i]);
            }

            // Linked pods (adjacent columns, shallow rows)
            int linkedLeft = bp.linkedPairs + (cycle > 0 ? 1 : 0);
            int linkId = 1;
            for (int row = 0; row < 4 && linkedLeft > 0; row++)
            {
                int startCol = rng.NextDouble() < 0.5 ? 0 : 1;
                if (row < data.Columns[startCol].Count && row < data.Columns[startCol + 1].Count)
                {
                    var p1 = data.Columns[startCol][row];
                    var p2 = data.Columns[startCol + 1][row];
                    if (p1.LinkGroup == 0 && p2.LinkGroup == 0)
                    {
                        p1.LinkGroup = linkId;
                        p2.LinkGroup = linkId;
                        linkId++;
                        linkedLeft--;
                    }
                }
            }

            // Fair mystery pods (2-color hint always includes true color!)
            var presentColors = totalHpByColor.Keys.ToList();
            int mysteryLeft = bp.mysteryCount;
            if (presentColors.Count >= 2)
            {
                for (int i = pods.Count - 1; i >= 0 && mysteryLeft > 0; i--)
                {
                    var p = pods[i];
                    if (p.LinkGroup == 0 && !p.IsVip)
                    {
                        var decoys = presentColors.Where(k => k != p.ColorKey).ToList();
                        string decoy = decoys[rng.Next(decoys.Count)];
                        p.IsMystery = true;
                        p.MysteryHint = rng.NextDouble() < 0.5
                            ? new[] { p.ColorKey, decoy }
                            : new[] { decoy, p.ColorKey };
                        mysteryLeft--;
                    }
                }
            }

            // VIP golden orders (optional timed 3x bonus, zero fail penalty)
            int vipLeft = bp.vipCount;
            for (int i = 1; i < pods.Count && vipLeft > 0; i += 3)
            {
                var p = pods[i];
                if (!p.IsMystery && p.LinkGroup == 0)
                {
                    p.IsVip = true;
                    p.VipTimeLeft = 22f;
                    vipLeft--;
                }
            }

            RefreshExposure(data);
            return data;
        }

        public static void RefreshExposure(RuntimeLevelData data)
        {
            var sim = new string[data.Rows, data.Cols];
            for (int r = 0; r < data.Rows; r++)
                for (int c = 0; c < data.Cols; c++)
                {
                    var cell = data.Grid[r, c];
                    if (cell != null)
                    {
                        cell.IsExposed = false;
                        if (cell.IsAlive) sim[r, c] = cell.ColorKey;
                    }
                }

            var exposed = FindExposed(sim, data.Rows, data.Cols);
            foreach (var coord in exposed)
            {
                var cell = data.Grid[coord.x, coord.y];
                if (cell != null) cell.IsExposed = true;
            }
        }

        private static Dictionary<string, float> ComputeLayerPriority(CubeCell[,] grid, int rows, int cols)
        {
            var sim = new string[rows, cols];
            for (int r = 0; r < rows; r++)
                for (int c = 0; c < cols; c++)
                    if (grid[r, c] != null) sim[r, c] = grid[r, c].ColorKey;

            var sums = new Dictionary<string, float>();
            var counts = new Dictionary<string, int>();

            for (int layer = 0; layer < 20; layer++)
            {
                var exposed = FindExposed(sim, rows, cols);
                if (exposed.Count == 0) break;
                foreach (var pos in exposed)
                {
                    string key = sim[pos.x, pos.y];
                    if (!sums.ContainsKey(key)) { sums[key] = 0f; counts[key] = 0; }
                    sums[key] += layer;
                    counts[key]++;
                    sim[pos.x, pos.y] = null;
                }
            }

            var res = new Dictionary<string, float>();
            foreach (var k in sums.Keys) res[k] = sums[k] / Mathf.Max(1, counts[k]);
            return res;
        }

        private static List<Vector2Int> FindExposed(string[,] matrix, int rows, int cols)
        {
            var visited = new bool[rows + 2, cols + 2];
            var q = new Queue<Vector2Int>();
            var result = new HashSet<Vector2Int>();

            visited[0, 0] = true;
            q.Enqueue(new Vector2Int(0, 0));

            while (q.Count > 0)
            {
                var p = q.Dequeue();
                for (int i = 0; i < 4; i++)
                {
                    int nr = p.x + Dirs[i, 0];
                    int nc = p.y + Dirs[i, 1];
                    if (nr < 0 || nr >= rows + 2 || nc < 0 || nc >= cols + 2 || visited[nr, nc]) continue;

                    int gr = nr - 1;
                    int gc = nc - 1;
                    bool inside = gr >= 0 && gr < rows && gc >= 0 && gc < cols;
                    if (inside && matrix[gr, gc] != null)
                    {
                        result.Add(new Vector2Int(gr, gc));
                    }
                    else
                    {
                        visited[nr, nc] = true;
                        q.Enqueue(new Vector2Int(nr, nc));
                    }
                }
            }

            return result.ToList();
        }

        private static LevelBlueprint CreateFallbackBlueprint(int levelNumber)
        {
            return new LevelBlueprint
            {
                levelNumber = levelNumber,
                name = "Starter Heart",
                chunkSize = 4,
                grid = new[]
                {
                    ".RR.RR.",
                    "RRRRRRR",
                    "RYYYYYR",
                    ".RBBBR.",
                    "..RBR..",
                    "...R..."
                }
            };
        }
    }
}
