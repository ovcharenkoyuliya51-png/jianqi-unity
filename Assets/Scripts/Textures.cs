using System.Collections.Generic;
using UnityEngine;

namespace JianQi
{
    /// <summary>程序化水墨贴图：宣纸纹、草地晕染、青灰石纹、青瓦楞、衣纹。
    /// 按参考图（水墨淡彩/宣纸晕染/青灰阵法石台/土路草地晕染）生成，无外部图片资源。</summary>
    public static class InkTex
    {
        static Dictionary<string, Material> _cache = new Dictionary<string, Material>();

        static Texture2D Canvas(int w, int h, System.Func<int, int, Color> px)
        {
            var t = new Texture2D(w, h, TextureFormat.RGBA32, true);
            var cols = new Color[w * h];
            for (int y = 0; y < h; y++) for (int x = 0; x < w; x++) cols[y * w + x] = px(x, y);
            t.SetPixels(cols); t.Apply(true);
            t.wrapMode = TextureWrapMode.Repeat; t.filterMode = FilterMode.Bilinear;
            return t;
        }
        static float Noise(float x, float y, float s) { return Mathf.PerlinNoise(x * s, y * s); }
        static Material WithTex(string key, Texture2D tex, Vector2 tiling, float gloss = 0.08f)
        {
            Material m;
            if (_cache.TryGetValue(key, out m)) return m;
            m = new Material(Shader.Find("Standard"));
            m.mainTexture = tex; m.mainTextureScale = tiling;
            m.SetFloat("_Glossiness", gloss);
            _cache[key] = m; return m;
        }

        /// <summary>草地晕染：鼠尾草绿底 + 墨色晕染斑 + 纸纹颗粒 + 土色斑驳。</summary>
        public static Material GroundGrass
        {
            get
            {
                return WithTex("grass", Canvas(512, 512, (x, y) =>
                {
                    float n1 = Noise(x, y, 0.012f), n2 = Noise(x + 300, y, 0.05f), n3 = Noise(x, y + 300, 0.20f);
                    Color c = Color.Lerp(new Color(0.46f, 0.58f, 0.44f), new Color(0.62f, 0.68f, 0.52f), n1);
                    c = Color.Lerp(c, new Color(0.30f, 0.40f, 0.36f), Mathf.SmoothStep(0.62f, 0.85f, n2) * 0.55f); // 墨晕
                    c = Color.Lerp(c, new Color(0.70f, 0.63f, 0.47f), Mathf.SmoothStep(0.70f, 0.92f, Noise(x + 900, y + 900, 0.02f)) * 0.45f); // 土斑
                    float grain = (n3 - 0.5f) * 0.07f;
                    return new Color(c.r + grain, c.g + grain, c.b + grain);
                }), new Vector2(18, 18));
            }
        }
        /// <summary>黄土路：土黄底 + 晕染边缘感斑驳 + 车辙深纹。</summary>
        public static Material GroundEarth
        {
            get
            {
                return WithTex("earth", Canvas(512, 512, (x, y) =>
                {
                    float n1 = Noise(x, y, 0.02f), n2 = Noise(x + 500, y, 0.09f);
                    Color c = Color.Lerp(new Color(0.68f, 0.58f, 0.42f), new Color(0.78f, 0.69f, 0.52f), n1);
                    c = Color.Lerp(c, new Color(0.52f, 0.46f, 0.36f), Mathf.SmoothStep(0.65f, 0.9f, n2) * 0.4f);
                    float rut = Mathf.Pow(Mathf.Abs(Mathf.Sin(y * 0.055f)), 6f) * 0.08f;
                    return new Color(c.r - rut, c.g - rut, c.b - rut);
                }), new Vector2(10, 10));
            }
        }
        /// <summary>青灰石：石板缝 + 墨色水渍晕染。</summary>
        public static Material StoneTex
        {
            get
            {
                return WithTex("stone", Canvas(512, 512, (x, y) =>
                {
                    float n = Noise(x, y, 0.03f);
                    Color c = Color.Lerp(new Color(0.52f, 0.58f, 0.58f), new Color(0.66f, 0.70f, 0.68f), n);
                    c = Color.Lerp(c, new Color(0.34f, 0.42f, 0.44f), Mathf.SmoothStep(0.66f, 0.9f, Noise(x + 200, y + 700, 0.018f)) * 0.5f);
                    bool seam = (x % 128 < 3) || (y % 128 < 3);
                    if (seam) c *= 0.72f;
                    float grain = (Noise(x, y, 0.3f) - 0.5f) * 0.06f;
                    return new Color(c.r + grain, c.g + grain, c.b + grain);
                }), new Vector2(8, 8));
            }
        }
        /// <summary>青瓦：瓦楞竖纹 + 墨青渐变。</summary>
        public static Material RoofTile
        {
            get
            {
                return WithTex("roof", Canvas(256, 256, (x, y) =>
                {
                    float rib = Mathf.Abs(Mathf.Sin(x * 0.196f)); // 瓦楞
                    Color c = Color.Lerp(new Color(0.20f, 0.32f, 0.35f), new Color(0.36f, 0.50f, 0.50f), rib);
                    float row = (y % 42 < 3) ? 0.78f : 1f;
                    float n = 0.92f + Noise(x, y, 0.06f) * 0.16f;
                    return c * row * n;
                }), new Vector2(6, 3), 0.25f);
            }
        }
        /// <summary>宣纸墙面：纸纹 + 淡墨晕。</summary>
        public static Material PaperWall
        {
            get
            {
                return WithTex("paperwall", Canvas(256, 256, (x, y) =>
                {
                    float n = Noise(x, y, 0.04f);
                    Color c = Color.Lerp(new Color(0.90f, 0.86f, 0.76f), new Color(0.95f, 0.92f, 0.84f), n);
                    c = Color.Lerp(c, new Color(0.78f, 0.80f, 0.76f), Mathf.SmoothStep(0.7f, 0.95f, Noise(x + 400, y, 0.015f)) * 0.35f);
                    float grain = (Noise(x, y, 0.35f) - 0.5f) * 0.04f;
                    return new Color(c.r + grain, c.g + grain, c.b + grain);
                }), new Vector2(3, 2));
            }
        }
        /// <summary>衣袍：底色 + 云纹暗纹 + 下摆墨晕。</summary>
        public static Material Robe(Color baseColor, string key)
        {
            return WithTex("robe_" + key, Canvas(256, 256, (x, y) =>
            {
                float cloud = Mathf.Sin((x + Mathf.Sin(y * 0.08f) * 18f) * 0.11f) * Mathf.Sin(y * 0.09f);
                Color c = baseColor * (0.94f + cloud * 0.07f);
                float hem = Mathf.SmoothStep(70f, 0f, y) * 0.18f; // 下摆墨晕
                c = Color.Lerp(c, new Color(0.25f, 0.30f, 0.32f), hem);
                float grain = (Noise(x, y, 0.3f) - 0.5f) * 0.03f;
                return new Color(c.r + grain, c.g + grain, c.b + grain);
            }), new Vector2(2, 2), 0.12f);
        }
        /// <summary>阵法石台贴图：同心圆环 + 放射分割 + 符文刻痕（参考图圆形阵法盘）。</summary>
        public static Material FormationDisc
        {
            get
            {
                var tex = Canvas(1024, 1024, (x, y) =>
                {
                    float dx = x - 512f, dy = y - 512f;
                    float r = Mathf.Sqrt(dx * dx + dy * dy) / 512f;
                    float ang = Mathf.Atan2(dy, dx);
                    float n = Noise(x, y, 0.02f);
                    Color c = Color.Lerp(new Color(0.54f, 0.60f, 0.60f), new Color(0.68f, 0.71f, 0.68f), n);
                    c = Color.Lerp(c, new Color(0.36f, 0.44f, 0.46f), Mathf.SmoothStep(0.68f, 0.92f, Noise(x + 100, y + 600, 0.014f)) * 0.45f);
                    Color ink = new Color(0.22f, 0.30f, 0.32f);
                    float[] rings = { 0.16f, 0.30f, 0.46f, 0.62f, 0.78f, 0.93f, 0.995f };
                    foreach (var rr in rings) if (Mathf.Abs(r - rr) < 0.008f) c = ink;
                    if (r > 0.30f && r < 0.93f)
                    {
                        float seg = Mathf.Abs(Mathf.Sin(ang * 12f));
                        if (seg < 0.035f) c = Color.Lerp(c, ink, 0.8f); // 放射分割
                    }
                    if (r > 0.63f && r < 0.77f) // 符文带
                    {
                        float cell = Mathf.Floor((ang + Mathf.PI) / (Mathf.PI * 2f) * 36f);
                        float glyph = Noise(cell * 37f, Mathf.Floor(r * 40f) * 13f, 0.9f);
                        if (glyph > 0.62f) c = Color.Lerp(c, ink, 0.75f);
                    }
                    if (r < 0.15f && Mathf.Abs(Mathf.Sin(ang * 2f)) < 0.12f) c = Color.Lerp(c, new Color(0.72f, 0.20f, 0.16f), 0.55f); // 朱砂太极意
                    if (r > 1f) c = new Color(0, 0, 0, 0);
                    return c;
                });
                tex.wrapMode = TextureWrapMode.Clamp;
                return WithTex("formation", tex, Vector2.one);
            }
        }
    }
}
