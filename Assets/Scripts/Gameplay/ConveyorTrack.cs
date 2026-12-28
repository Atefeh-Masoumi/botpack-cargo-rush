using UnityEngine;

namespace BotPack.Gameplay
{
    /// <summary>
    /// Smooth rounded-rectangle isometric conveyor ring around the pixel sculpture.
    /// Bots sample normalized perimeter coordinate t in [0, 1).
    /// </summary>
    public class ConveyorTrack : MonoBehaviour
    {
        public Vector2 Center = new Vector2(0f, 1.0f);
        public float HalfWidth = 3.2f;
        public float HalfHeight = 1.9f;
        public float CornerRadius = 0.65f;

        private LineRenderer _railBg;
        private LineRenderer _railDash;
        private float _dashOffset;

        public void Configure(Vector2 center, float halfWidth, float halfHeight)
        {
            Center = center;
            HalfWidth = Mathf.Max(1.6f, halfWidth);
            HalfHeight = Mathf.Max(1.2f, halfHeight);
            CornerRadius = Mathf.Min(0.75f, Mathf.Min(HalfWidth, HalfHeight) * 0.45f);
            EnsureRenderers();
            RebuildVisual();
        }

        private void EnsureRenderers()
        {
            if (_railBg == null)
            {
                var bgGo = new GameObject("RailBody");
                bgGo.transform.SetParent(transform, false);
                _railBg = bgGo.AddComponent<LineRenderer>();
                _railBg.loop = true;
                _railBg.useWorldSpace = true;
                _railBg.startWidth = 0.48f;
                _railBg.endWidth = 0.48f;
                _railBg.numCornerVertices = 6;
                _railBg.sortingOrder = 1;
                _railBg.material = new Material(Shader.Find("Sprites/Default"));
                _railBg.startColor = _railBg.endColor = Core.GamePalette.ConveyorSlate;
            }

            if (_railDash == null)
            {
                var dashGo = new GameObject("RailNeon");
                dashGo.transform.SetParent(transform, false);
                _railDash = dashGo.AddComponent<LineRenderer>();
                _railDash.loop = true;
                _railDash.useWorldSpace = true;
                _railDash.startWidth = 0.09f;
                _railDash.endWidth = 0.09f;
                _railDash.numCornerVertices = 6;
                _railDash.sortingOrder = 2;
                _railDash.material = new Material(Shader.Find("Sprites/Default"));
                _railDash.startColor = _railDash.endColor = Core.GamePalette.ConveyorNeon;
            }
        }

        public void SetFeverVisual(bool active)
        {
            if (_railBg != null)
            {
                Color bg = active ? Core.GamePalette.Hex("#FF7F2A") : Core.GamePalette.ConveyorSlate;
                _railBg.startColor = _railBg.endColor = bg;
            }
            if (_railDash != null)
            {
                Color neon = active ? Core.GamePalette.Hex("#FFE066") : Core.GamePalette.ConveyorNeon;
                _railDash.startColor = _railDash.endColor = neon;
            }
        }

        private void RebuildVisual()
        {
            int samples = 72;
            _railBg.positionCount = samples;
            _railDash.positionCount = samples;
            for (int i = 0; i < samples; i++)
            {
                Vector3 pt = GetPoint((float)i / samples);
                _railBg.SetPosition(i, new Vector3(pt.x, pt.y, 0f));
                _railDash.SetPosition(i, new Vector3(pt.x, pt.y, -0.05f));
            }
        }

        public Vector3 GetPoint(float t)
        {
            t = Mathf.Repeat(t, 1f);
            float w = HalfWidth * 2f;
            float h = HalfHeight * 2f;
            float r = CornerRadius;
            float straightW = Mathf.Max(0.01f, w - 2f * r);
            float straightH = Mathf.Max(0.01f, h - 2f * r);
            float arcLen = Mathf.PI * r * 0.5f;
            float perim = 2f * straightW + 2f * straightH + 4f * arcLen;
            float d = t * perim;

            float left = Center.x - HalfWidth;
            float right = Center.x + HalfWidth;
            float bottom = Center.y - HalfHeight;
            float top = Center.y + HalfHeight;

            if (d < straightW) return new Vector3(left + r + d, top, 0f);
            d -= straightW;
            if (d < arcLen)
            {
                float a = Mathf.PI * 0.5f - (d / arcLen) * Mathf.PI * 0.5f;
                return new Vector3(right - r + Mathf.Cos(a) * r, top - r + Mathf.Sin(a) * r, 0f);
            }
            d -= arcLen;
            if (d < straightH) return new Vector3(right, top - r - d, 0f);
            d -= straightH;
            if (d < arcLen)
            {
                float a = -(d / arcLen) * Mathf.PI * 0.5f;
                return new Vector3(right - r + Mathf.Cos(a) * r, bottom + r + Mathf.Sin(a) * r, 0f);
            }
            d -= arcLen;
            if (d < straightW) return new Vector3(right - r - d, bottom, 0f);
            d -= straightW;
            if (d < arcLen)
            {
                float a = -Mathf.PI * 0.5f - (d / arcLen) * Mathf.PI * 0.5f;
                return new Vector3(left + r + Mathf.Cos(a) * r, bottom + r + Mathf.Sin(a) * r, 0f);
            }
            d -= arcLen;
            if (d < straightH) return new Vector3(left, bottom + r + d, 0f);
            d -= straightH;
            float aLast = Mathf.PI - (d / arcLen) * Mathf.PI * 0.5f;
            return new Vector3(left + r + Mathf.Cos(aLast) * r, top - r + Mathf.Sin(aLast) * r, 0f);
        }

        private void Update()
        {
            _dashOffset += Time.deltaTime;
            if (_railDash != null && _railDash.positionCount > 0)
            {
                float pulse = 0.075f + Mathf.Sin(_dashOffset * 5f) * 0.015f;
                _railDash.startWidth = _railDash.endWidth = pulse;
            }
        }
    }
}
