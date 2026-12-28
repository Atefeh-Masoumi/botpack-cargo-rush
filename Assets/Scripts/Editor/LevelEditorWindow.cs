#if UNITY_EDITOR
using System.IO;
using BotPack.Core;
using UnityEditor;
using UnityEngine;

namespace BotPack.EditorTools
{
    /// <summary>
    /// Visual Pixel-Art Level Editor window: BotPack -> Pixel Level Editor
    /// Paint sculptures directly in Unity and export level_XXX.json into Assets/Resources/Levels!
    /// </summary>
    public class LevelEditorWindow : EditorWindow
    {
        private int _levelNumber = 9;
        private string _levelName = "Custom Sculpture";
        private int _rows = 8;
        private int _cols = 8;
        private int _chunkSize = 5;
        private int _linkedPairs = 1;
        private int _mysteryCount = 1;
        private float _iceRatio = 0.1f;
        private int _vipCount = 1;
        private bool _isBoss;
        private string _brush = "R";
        private string[,] _cells;

        [MenuItem("BotPack/Pixel Level Editor", priority = 2)]
        public static void Open()
        {
            var win = GetWindow<LevelEditorWindow>("BotPack Level Editor");
            win.minSize = new Vector2(420, 560);
            win.InitGrid();
        }

        private void InitGrid()
        {
            if (_cells == null || _cells.GetLength(0) != _rows || _cells.GetLength(1) != _cols)
            {
                _cells = new string[_rows, _cols];
                for (int r = 0; r < _rows; r++)
                    for (int c = 0; c < _cols; c++)
                        _cells[r, c] = ".";
            }
        }

        private void OnGUI()
        {
            InitGrid();
            GUILayout.Label("BotPack: Pixel Sculpture Level Editor", EditorStyles.boldLabel);
            _levelNumber = EditorGUILayout.IntField("Level Number", _levelNumber);
            _levelName = EditorGUILayout.TextField("Name", _levelName);
            _isBoss = EditorGUILayout.Toggle("Is Boss Level", _isBoss);

            EditorGUILayout.BeginHorizontal();
            int newR = EditorGUILayout.IntSlider("Rows", _rows, 5, 12);
            int newC = EditorGUILayout.IntSlider("Cols", _cols, 5, 12);
            EditorGUILayout.EndHorizontal();
            if (newR != _rows || newC != _cols) { _rows = newR; _cols = newC; InitGrid(); }

            _chunkSize = EditorGUILayout.IntSlider("Pod Chunk Size", _chunkSize, 3, 8);
            _linkedPairs = EditorGUILayout.IntSlider("Linked Pairs", _linkedPairs, 0, 3);
            _mysteryCount = EditorGUILayout.IntSlider("Mystery Pods", _mysteryCount, 0, 4);
            _iceRatio = EditorGUILayout.Slider("Ice Ratio", _iceRatio, 0f, 0.35f);
            _vipCount = EditorGUILayout.IntSlider("VIP Orders", _vipCount, 0, 3);

            GUILayout.Space(8);
            GUILayout.Label("Brush Palette:", EditorStyles.miniBoldLabel);
            EditorGUILayout.BeginHorizontal();
            foreach (var kv in GamePalette.Colors)
            {
                GUI.backgroundColor = kv.Value.Main;
                if (GUILayout.Button(_brush == kv.Key ? $"[{kv.Key}]" : kv.Key, GUILayout.Height(30)))
                    _brush = kv.Key;
            }
            GUI.backgroundColor = Color.white;
            if (GUILayout.Button(_brush == "." ? "[ERASE]" : "ERASE", GUILayout.Height(30)))
                _brush = ".";
            EditorGUILayout.EndHorizontal();

            GUILayout.Space(10);
            for (int r = 0; r < _rows; r++)
            {
                EditorGUILayout.BeginHorizontal();
                for (int c = 0; c < _cols; c++)
                {
                    string k = _cells[r, c];
                    GUI.backgroundColor = k == "." ? new Color(0.88f, 0.88f, 0.88f) : GamePalette.Get(k).Main;
                    if (GUILayout.Button("", GUILayout.Width(32), GUILayout.Height(32)))
                    {
                        _cells[r, c] = _brush;
                    }
                }
                EditorGUILayout.EndHorizontal();
            }
            GUI.backgroundColor = Color.white;

            GUILayout.Space(14);
            if (GUILayout.Button("Save Level JSON to Assets/Resources/Levels", GUILayout.Height(38)))
            {
                SaveJson();
            }
        }

        private void SaveJson()
        {
            string[] lines = new string[_rows];
            for (int r = 0; r < _rows; r++)
            {
                char[] chars = new char[_cols];
                for (int c = 0; c < _cols; c++) chars[c] = _cells[r, c][0];
                lines[r] = new string(chars);
            }

            var bp = new LevelBlueprint
            {
                levelNumber = _levelNumber,
                name = _levelName,
                isBoss = _isBoss,
                chunkSize = _chunkSize,
                linkedPairs = _linkedPairs,
                mysteryCount = _mysteryCount,
                iceRatio = _iceRatio,
                vipCount = _vipCount,
                grid = lines
            };

            string dir = "Assets/Resources/Levels";
            if (!Directory.Exists(dir)) Directory.CreateDirectory(dir);
            string path = $"{dir}/level_{_levelNumber:000}.json";
            File.WriteAllText(path, JsonUtility.ToJson(bp, true));
            AssetDatabase.Refresh();
            EditorUtility.DisplayDialog("Saved!", $"Exported {path}", "OK");
        }
    }
}
#endif
