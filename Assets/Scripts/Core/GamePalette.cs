using System.Collections.Generic;
using UnityEngine;

namespace BotPack.Core
{
    public struct PaletteColor
    {
        public string Key;
        public string DisplayName;
        public Color Main;
        public Color Light;
        public Color Dark;
        public string Symbol; // Color-blind friendly glyph
    }

    public static class GamePalette
    {
        public static readonly Dictionary<string, PaletteColor> Colors = new Dictionary<string, PaletteColor>
        {
            ["R"] = new PaletteColor
            {
                Key = "R", DisplayName = "Coral",
                Main = Hex("#FF5964"), Light = Hex("#FF949B"), Dark = Hex("#C63440"), Symbol = "●"
            },
            ["B"] = new PaletteColor
            {
                Key = "B", DisplayName = "Sky",
                Main = Hex("#2D9BF0"), Light = Hex("#7FC8FF"), Dark = Hex("#196EB2"), Symbol = "◆"
            },
            ["G"] = new PaletteColor
            {
                Key = "G", DisplayName = "Mint",
                Main = Hex("#2EC4B6"), Light = Hex("#80EAE0"), Dark = Hex("#1B8A80"), Symbol = "▲"
            },
            ["Y"] = new PaletteColor
            {
                Key = "Y", DisplayName = "Sunny",
                Main = Hex("#FFBE0B"), Light = Hex("#FFE278"), Dark = Hex("#C58D00"), Symbol = "★"
            },
            ["P"] = new PaletteColor
            {
                Key = "P", DisplayName = "Berry",
                Main = Hex("#8338EC"), Light = Hex("#BC8AFF"), Dark = Hex("#581DAF"), Symbol = "■"
            },
            ["O"] = new PaletteColor
            {
                Key = "O", DisplayName = "Peach",
                Main = Hex("#FF7F2A"), Light = Hex("#FFB888"), Dark = Hex("#C7530D"), Symbol = "◎"
            }
        };

        // Shared modern toy-factory UI theme colors
        public static readonly Color BgTop = Hex("#FFFDF8");
        public static readonly Color BgBottom = Hex("#EFE6D8");
        public static readonly Color Surface = Hex("#FFFFFF");
        public static readonly Color TrayBg = Hex("#E2D8C7");
        public static readonly Color Ink = Hex("#1F2D3D");
        public static readonly Color Muted = Hex("#6C7D8F");
        public static readonly Color Accent = Hex("#FF7034");
        public static readonly Color Teal = Hex("#1CA69B");
        public static readonly Color Gold = Hex("#FFBE0B");
        public static readonly Color Danger = Hex("#FF4D5A");
        public static readonly Color ConveyorSlate = Hex("#2C4257");
        public static readonly Color ConveyorNeon = Hex("#4CE0D2");

        public static PaletteColor Get(string key)
        {
            if (key != null && Colors.TryGetValue(key, out var col)) return col;
            return Colors["B"];
        }

        public static Color Hex(string hex)
        {
            if (ColorUtility.TryParseHtmlString(hex, out var c)) return c;
            return Color.white;
        }
    }
}
