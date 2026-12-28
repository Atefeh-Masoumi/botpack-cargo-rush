using System.Collections.Generic;
using BotPack.Core;
using UnityEngine;

namespace BotPack.Visuals
{
    /// <summary>
    /// Generates crisp anti-aliased 2D Isometric Toy-Factory sprites procedurally at runtime/editor.
    /// Zero external PNGs needed — replace any sprite later with Figma/Aseprite art seamlessly!
    /// </summary>
    public static class IsometricSpriteFactory
    {
        private static readonly Dictionary<string, Sprite> CubeCache = new Dictionary<string, Sprite>();
        private static readonly Dictionary<string, Sprite> BotCache = new Dictionary<string, Sprite>();
        private static Sprite _roundedRect;
        private static Sprite _roundedCard3D;
        private static Sprite _shadowCircle;
        private static Sprite _iceOverlay;
        private static Sprite _whiteCircle;
        private static Sprite _bgGradient;

        public static Sprite GetIsometricCube(string colorKey)
        {
            if (CubeCache.TryGetValue(colorKey, out var cached) && cached != null) return cached;
            var pal = GamePalette.Get(colorKey);

            int size = 128;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            tex.filterMode = FilterMode.Bilinear;
            tex.wrapMode = TextureWrapMode.Clamp;

            // Define isometric cube hexagon vertices
            Vector2 cx = new Vector2(size * 0.5f, size * 0.54f);
            float rx = size * 0.44f;
            float ry = size * 0.25f;
            float h = size * 0.36f;

            Vector2 top = new Vector2(cx.x, cx.y + ry);
            Vector2 right = new Vector2(cx.x + rx, cx.y);
            Vector2 bottom = new Vector2(cx.x, cx.y - ry);
            Vector2 left = new Vector2(cx.x - rx, cx.y);
            Vector2 leftDown = left - new Vector2(0, h);
            Vector2 bottomDown = bottom - new Vector2(0, h);
            Vector2 rightDown = right - new Vector2(0, h);

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    Vector2 p = new Vector2(x + 0.5f, y + 0.5f);
                    Color outCol = Color.clear;

                    if (PointInQuad(p, top, right, bottom, left))
                    {
                        float grad = Mathf.InverseLerp(bottom.y, top.y, p.y);
                        outCol = Color.Lerp(pal.Main, pal.Light, 0.32f + grad * 0.52f);
                        // Gloss rim along upper edge
                        if (Mathf.Abs(DistToSegment(p, top, left)) < 3.2f || Mathf.Abs(DistToSegment(p, top, right)) < 3.2f)
                            outCol = Color.Lerp(outCol, Color.white, 0.45f);
                    }
                    else if (PointInQuad(p, left, bottom, bottomDown, leftDown))
                    {
                        float grad = Mathf.InverseLerp(bottomDown.y, left.y, p.y);
                        outCol = Color.Lerp(pal.Dark, pal.Main, 0.35f + grad * 0.55f);
                    }
                    else if (PointInQuad(p, bottom, right, rightDown, bottomDown))
                    {
                        float grad = Mathf.InverseLerp(bottomDown.y, right.y, p.y);
                        outCol = Color.Lerp(pal.Dark * 0.78f, pal.Dark, 0.4f + grad * 0.5f);
                        outCol.a = 1f;
                    }

                    // Soft dark outer bevel edge
                    if (outCol.a > 0f)
                    {
                        float minEdge = Mathf.Min(
                            DistToSegment(p, left, leftDown),
                            Mathf.Min(
                                DistToSegment(p, leftDown, bottomDown),
                                Mathf.Min(DistToSegment(p, bottomDown, rightDown), DistToSegment(p, right, rightDown))
                            )
                        );
                        if (minEdge < 1.8f) outCol = Color.Lerp(pal.Dark * 0.65f, outCol, minEdge / 1.8f);
                        outCol.a = 1f;
                    }

                    tex.SetPixel(x, y, outCol);
                }
            }

            tex.Apply();
            var sp = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.46f), 100f);
            CubeCache[colorKey] = sp;
            return sp;
        }

        public static Sprite GetBotSprite(string colorKey)
        {
            if (BotCache.TryGetValue(colorKey, out var cached) && cached != null) return cached;
            var pal = GamePalette.Get(colorKey);
            int s = 96;
            var tex = new Texture2D(s, s, TextureFormat.RGBA32, false);
            tex.filterMode = FilterMode.Bilinear;

            for (int y = 0; y < s; y++)
            {
                for (int x = 0; x < s; x++)
                {
                    float nx = (x - s * 0.5f) / (s * 0.36f);
                    float ny = (y - s * 0.48f) / (s * 0.33f);
                    float d = Mathf.Pow(Mathf.Abs(nx), 2.8f) + Mathf.Pow(Mathf.Abs(ny), 2.8f);

                    Color c = Color.clear;
                    // Little antenna ball on top
                    float antD = Vector2.Distance(new Vector2(x, y), new Vector2(s * 0.5f, s * 0.87f));
                    if (antD < 6.5f) c = Color.Lerp(pal.Light, Color.white, 0.55f);
                    else if (Mathf.Abs(x - s * 0.5f) < 2.2f && y > s * 0.72f && y < s * 0.85f) c = Color.white;

                    if (d <= 1.18f)
                    {
                        // White crisp outline
                        c = Color.white;
                    }
                    if (d <= 0.96f)
                    {
                        float shade = Mathf.Clamp01((ny + 1f) * 0.5f);
                        c = Color.Lerp(pal.Dark, pal.Light, 0.28f + shade * 0.62f);

                        // Dark visor screen
                        float vx = Mathf.Abs(nx) / 0.68f;
                        float vy = Mathf.Abs(ny - 0.12f) / 0.32f;
                        if (vx * vx * vx + vy * vy * vy < 1f)
                        {
                            c = GamePalette.Hex("#1A2738");
                            // Cute twin glowing LED eyes
                            float eyeL = Vector2.Distance(new Vector2(nx, ny), new Vector2(-0.26f, 0.12f));
                            float eyeR = Vector2.Distance(new Vector2(nx, ny), new Vector2(0.26f, 0.12f));
                            if (eyeL < 0.14f || eyeR < 0.14f) c = GamePalette.Hex("#78FFF1");
                        }
                    }

                    tex.SetPixel(x, y, c);
                }
            }

            tex.Apply();
            var sp = Sprite.Create(tex, new Rect(0, 0, s, s), new Vector2(0.5f, 0.5f), 100f);
            BotCache[colorKey] = sp;
            return sp;
        }

        public static Sprite GetIceOverlay()
        {
            if (_iceOverlay != null) return _iceOverlay;
            int s = 128;
            var tex = new Texture2D(s, s, TextureFormat.RGBA32, false);
            tex.filterMode = FilterMode.Bilinear;
            for (int y = 0; y < s; y++)
            {
                for (int x = 0; x < s; x++)
                {
                    float dx = (x - s * 0.5f) / (s * 0.45f);
                    float dy = (y - s * 0.5f) / (s * 0.44f);
                    float d = Mathf.Pow(Mathf.Abs(dx), 3.2f) + Mathf.Pow(Mathf.Abs(dy), 3.2f);
                    Color c = Color.clear;
                    if (d < 1.0f)
                    {
                        float rim = Mathf.Clamp01((d - 0.65f) / 0.35f);
                        c = new Color(0.75f, 0.96f, 1f, 0.38f + rim * 0.45f);
                        // Diagonal shine stripe
                        if (Mathf.Abs((dx + dy) - 0.2f) < 0.18f && dy > 0f)
                            c = new Color(1f, 1f, 1f, 0.72f);
                    }
                    tex.SetPixel(x, y, c);
                }
            }
            tex.Apply();
            _iceOverlay = Sprite.Create(tex, new Rect(0, 0, s, s), new Vector2(0.5f, 0.5f), 100f);
            return _iceOverlay;
        }

        public static Sprite GetShadowCircle()
        {
            if (_shadowCircle != null) return _shadowCircle;
            int s = 64;
            var tex = new Texture2D(s, s, TextureFormat.RGBA32, false);
            tex.filterMode = FilterMode.Bilinear;
            for (int y = 0; y < s; y++)
            {
                for (int x = 0; x < s; x++)
                {
                    float d = Vector2.Distance(new Vector2(x, y), new Vector2(s * 0.5f, s * 0.5f)) / (s * 0.5f);
                    float a = Mathf.Clamp01(1f - d) * 0.32f;
                    tex.SetPixel(x, y, new Color(0.1f, 0.15f, 0.24f, a));
                }
            }
            tex.Apply();
            _shadowCircle = Sprite.Create(tex, new Rect(0, 0, s, s), new Vector2(0.5f, 0.5f), 100f);
            return _shadowCircle;
        }

        public static Sprite GetWhiteCircle()
        {
            if (_whiteCircle != null) return _whiteCircle;
            int s = 64;
            var tex = new Texture2D(s, s, TextureFormat.RGBA32, false);
            tex.filterMode = FilterMode.Bilinear;
            for (int y = 0; y < s; y++)
            {
                for (int x = 0; x < s; x++)
                {
                    float d = Vector2.Distance(new Vector2(x, y), new Vector2(s * 0.5f, s * 0.5f));
                    float a = Mathf.Clamp01(s * 0.48f - d);
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
                }
            }
            tex.Apply();
            _whiteCircle = Sprite.Create(tex, new Rect(0, 0, s, s), new Vector2(0.5f, 0.5f), 100f);
            return _whiteCircle;
        }

        /// <summary>9-slice rounded rectangle sprite for crisp modern UI cards, pills & buttons.</summary>
        public static Sprite GetRoundedSprite()
        {
            if (_roundedRect != null) return _roundedRect;
            int s = 64;
            float r = 18f;
            var tex = new Texture2D(s, s, TextureFormat.RGBA32, false);
            tex.filterMode = FilterMode.Bilinear;
            for (int y = 0; y < s; y++)
            {
                for (int x = 0; x < s; x++)
                {
                    float d = SdRoundedBox(new Vector2(x + 0.5f - s * 0.5f, y + 0.5f - s * 0.5f),
                                           new Vector2(s * 0.5f - r - 1f, s * 0.5f - r - 1f), r);
                    float a = Mathf.Clamp01(1f - d);
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
                }
            }
            tex.Apply();
            _roundedRect = Sprite.Create(tex, new Rect(0, 0, s, s), new Vector2(0.5f, 0.5f), 100f, 0,
                                         SpriteMeshType.FullRect, new Vector4(20, 20, 20, 20));
            return _roundedRect;
        }

        /// <summary>9-slice glossy 3D-lip button/card sprite (great for tactile Cargo Pods & CTAs).</summary>
        public static Sprite GetRoundedCard3D()
        {
            if (_roundedCard3D != null) return _roundedCard3D;
            int s = 80;
            float r = 20f;
            var tex = new Texture2D(s, s, TextureFormat.RGBA32, false);
            tex.filterMode = FilterMode.Bilinear;
            for (int y = 0; y < s; y++)
            {
                for (int x = 0; x < s; x++)
                {
                    float d = SdRoundedBox(new Vector2(x + 0.5f - s * 0.5f, y + 0.5f - s * 0.5f),
                                           new Vector2(s * 0.5f - r - 1f, s * 0.5f - r - 1f), r);
                    if (d > 1f) { tex.SetPixel(x, y, Color.clear); continue; }
                    float a = Mathf.Clamp01(1f - d);
                    float v = (float)y / s;
                    float shade = v < 0.16f ? 0.78f : (v > 0.78f ? 1.0f : Mathf.Lerp(0.92f, 1.0f, v));
                    tex.SetPixel(x, y, new Color(shade, shade, shade, a));
                }
            }
            tex.Apply();
            _roundedCard3D = Sprite.Create(tex, new Rect(0, 0, s, s), new Vector2(0.5f, 0.5f), 100f, 0,
                                           SpriteMeshType.FullRect, new Vector4(22, 22, 22, 22));
            return _roundedCard3D;
        }

        public static Sprite GetBackgroundGradient()
        {
            if (_bgGradient != null) return _bgGradient;
            int w = 4, h = 256;
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            tex.wrapMode = TextureWrapMode.Clamp;
            for (int y = 0; y < h; y++)
            {
                float t = (float)y / (h - 1);
                Color c = Color.Lerp(GamePalette.BgBottom, GamePalette.BgTop, t);
                for (int x = 0; x < w; x++) tex.SetPixel(x, y, c);
            }
            tex.Apply();
            _bgGradient = Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 100f);
            return _bgGradient;
        }

        private static float SdRoundedBox(Vector2 p, Vector2 b, float r)
        {
            Vector2 q = new Vector2(Mathf.Abs(p.x) - b.x, Mathf.Abs(p.y) - b.y);
            return new Vector2(Mathf.Max(q.x, 0f), Mathf.Max(q.y, 0f)).magnitude + Mathf.Min(Mathf.Max(q.x, q.y), 0f) - r;
        }

        private static bool PointInQuad(Vector2 p, Vector2 a, Vector2 b, Vector2 c, Vector2 d)
        {
            return PointInTri(p, a, b, c) || PointInTri(p, a, c, d);
        }

        private static bool PointInTri(Vector2 p, Vector2 a, Vector2 b, Vector2 c)
        {
            float d1 = Cross(p, a, b);
            float d2 = Cross(p, b, c);
            float d3 = Cross(p, c, a);
            bool hasNeg = (d1 < 0) || (d2 < 0) || (d3 < 0);
            bool hasPos = (d1 > 0) || (d2 > 0) || (d3 > 0);
            return !(hasNeg && hasPos);
        }

        private static float Cross(Vector2 p1, Vector2 p2, Vector2 p3)
        {
            return (p1.x - p3.x) * (p2.y - p3.y) - (p2.x - p3.x) * (p1.y - p3.y);
        }

        private static float DistToSegment(Vector2 p, Vector2 a, Vector2 b)
        {
            Vector2 ab = b - a;
            float t = Mathf.Clamp01(Vector2.Dot(p - a, ab) / Mathf.Max(0.0001f, ab.sqrMagnitude));
            return Vector2.Distance(p, a + ab * t);
        }
    }
}
