using System.Collections.Generic;
using UnityEngine;

namespace JianQi
{
    /// <summary>存档状态（PlayerPrefs）。</summary>
    [System.Serializable]
    public class SaveData
    {
        public int cls = 0, stage = 0, kills = 0, wave = 1;
        public float qi = 0;
        public int stones = 0, essence = 0, contribution = 0, pages = 0, herbs = 0, dans = 1, cushions = 1;
        public int[] treasures = new int[3];
        public bool learnedTestA = false;
        public int questIndex = 0, questRound = 0;
        public float volume = 0.8f; public bool muted = false, vibrate = true;
        public bool hasSave = false;
    }

    public static class SaveSystem
    {
        const string Key = "jianqi-unity-save-v15";
        public static SaveData Load()
        {
            string j = PlayerPrefs.GetString(Key, "");
            if (string.IsNullOrEmpty(j)) return new SaveData();
            try { var d = JsonUtility.FromJson<SaveData>(j); if (d.treasures == null || d.treasures.Length != 3) d.treasures = new int[3]; return d; }
            catch { return new SaveData(); }
        }
        public static void Save(SaveData d)
        {
            d.hasSave = true;
            PlayerPrefs.SetString(Key, JsonUtility.ToJson(d));
            PlayerPrefs.Save();
        }
        public static void Clear() { PlayerPrefs.DeleteKey(Key); PlayerPrefs.Save(); }
    }

    /// <summary>水墨淡彩材质与程序化建模工具（无外部美术资源，全部代码生成）。</summary>
    public static class Build
    {
        static Dictionary<string, Material> _mats = new Dictionary<string, Material>();
        public static Material Mat(string name, Color c, float alpha = 1f, bool emissive = false)
        {
            string k = name + alpha + emissive;
            Material m;
            if (_mats.TryGetValue(k, out m)) return m;
            var sh = Shader.Find("Standard");
            m = new Material(sh);
            c.a = alpha; m.color = c;
            m.SetFloat("_Glossiness", 0.15f);
            if (alpha < 1f)
            {
                m.SetFloat("_Mode", 3f);
                m.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
                m.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
                m.SetInt("_ZWrite", 0); m.EnableKeyword("_ALPHABLEND_ON"); m.renderQueue = 3000;
            }
            if (emissive) { m.EnableKeyword("_EMISSION"); m.SetColor("_EmissionColor", c * 0.9f); }
            _mats[k] = m; return m;
        }
        // 参考图配色：宣纸、墨青灰、青瓦、鼠尾草绿、黄土
        public static Material Paper { get { return Mat("paper", new Color(0.93f, 0.89f, 0.80f)); } }
        public static Material Ink { get { return Mat("ink", new Color(0.16f, 0.20f, 0.22f)); } }
        public static Material Stone { get { return Mat("stone", new Color(0.55f, 0.60f, 0.60f)); } }
        public static Material StoneDark { get { return Mat("stoned", new Color(0.36f, 0.42f, 0.44f)); } }
        public static Material Tile { get { return Mat("tile", new Color(0.25f, 0.38f, 0.40f)); } }
        public static Material Wood { get { return Mat("wood", new Color(0.42f, 0.30f, 0.20f)); } }
        public static Material WoodRed { get { return Mat("woodr", new Color(0.55f, 0.22f, 0.16f)); } }
        public static Material Grass { get { return Mat("grass", new Color(0.52f, 0.62f, 0.48f)); } }
        public static Material Earth { get { return Mat("earth", new Color(0.72f, 0.62f, 0.45f)); } }
        public static Material Gold { get { return Mat("gold", new Color(0.85f, 0.68f, 0.30f), 1f, true); } }
        public static Material White { get { return Mat("white", new Color(0.96f, 0.95f, 0.92f)); } }
        public static Material Skin { get { return Mat("skin", new Color(0.92f, 0.76f, 0.62f)); } }
        public static Material Hair { get { return Mat("hair", new Color(0.10f, 0.10f, 0.12f)); } }
        public static Material Red { get { return Mat("red", new Color(0.72f, 0.16f, 0.14f), 1f, true); } }
        public static Material CyanGlow { get { return Mat("cyan", new Color(0.45f, 0.85f, 0.85f), 0.85f, true); } }
        public static Material PurpleGlow { get { return Mat("purple", new Color(0.55f, 0.30f, 0.85f), 0.9f, true); } }
        public static Material VoidMat { get { return Mat("void", new Color(0.05f, 0.02f, 0.10f), 0.92f, true); } }
        public static Material Cloud { get { return Mat("cloud", new Color(0.97f, 0.96f, 0.93f), 0.55f); } }
        public static Material Water { get { return Mat("water", new Color(0.35f, 0.55f, 0.58f), 0.75f, true); } }
        public static Material Leaf { get { return Mat("leaf", new Color(0.30f, 0.48f, 0.34f)); } }
        public static Material Bamboo { get { return Mat("bamboo", new Color(0.45f, 0.62f, 0.42f)); } }
        public static Material WindowGlow { get { return Mat("window", new Color(1f, 0.85f, 0.55f), 1f, true); } }

        public static GameObject Box(Transform parent, string name, Vector3 pos, Vector3 scale, Material mat, Vector3 euler = default(Vector3))
        {
            var g = GameObject.CreatePrimitive(PrimitiveType.Cube);
            g.name = name; if (parent) g.transform.SetParent(parent, false);
            g.transform.localPosition = pos; g.transform.localScale = scale; g.transform.localEulerAngles = euler;
            var col = g.GetComponent<Collider>(); if (col) Object.Destroy(col);
            g.GetComponent<Renderer>().sharedMaterial = mat;
            return g;
        }
        public static GameObject Cyl(Transform parent, string name, Vector3 pos, Vector3 scale, Material mat, Vector3 euler = default(Vector3))
        {
            var g = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            g.name = name; if (parent) g.transform.SetParent(parent, false);
            g.transform.localPosition = pos; g.transform.localScale = scale; g.transform.localEulerAngles = euler;
            var col = g.GetComponent<Collider>(); if (col) Object.Destroy(col);
            g.GetComponent<Renderer>().sharedMaterial = mat;
            return g;
        }
        public static GameObject Sph(Transform parent, string name, Vector3 pos, Vector3 scale, Material mat)
        {
            var g = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            g.name = name; if (parent) g.transform.SetParent(parent, false);
            g.transform.localPosition = pos; g.transform.localScale = scale;
            var col = g.GetComponent<Collider>(); if (col) Object.Destroy(col);
            g.GetComponent<Renderer>().sharedMaterial = mat;
            return g;
        }
        public static GameObject Capsule(Transform parent, string name, Vector3 pos, Vector3 scale, Material mat, Vector3 euler = default(Vector3))
        {
            var g = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            g.name = name; if (parent) g.transform.SetParent(parent, false);
            g.transform.localPosition = pos; g.transform.localScale = scale; g.transform.localEulerAngles = euler;
            var col = g.GetComponent<Collider>(); if (col) Object.Destroy(col);
            g.GetComponent<Renderer>().sharedMaterial = mat;
            return g;
        }
        static Mesh _cone;
        public static GameObject Cone(Transform parent, string name, Vector3 pos, Vector3 scale, Material mat, Vector3 euler = default(Vector3))
        {
            if (_cone == null) _cone = MakeCone(24);
            var g = new GameObject(name);
            if (parent) g.transform.SetParent(parent, false);
            g.transform.localPosition = pos; g.transform.localScale = scale; g.transform.localEulerAngles = euler;
            g.AddComponent<MeshFilter>().sharedMesh = _cone;
            g.AddComponent<MeshRenderer>().sharedMaterial = mat;
            return g;
        }
        static Mesh MakeCone(int seg)
        {
            var verts = new List<Vector3>(); var tris = new List<int>(); var norms = new List<Vector3>();
            verts.Add(new Vector3(0, 0.5f, 0)); norms.Add(Vector3.up);
            for (int i = 0; i <= seg; i++)
            {
                float a = i / (float)seg * Mathf.PI * 2f;
                var p = new Vector3(Mathf.Cos(a) * 0.5f, -0.5f, Mathf.Sin(a) * 0.5f);
                verts.Add(p); norms.Add(new Vector3(p.x, 0.4f, p.z).normalized);
            }
            for (int i = 1; i <= seg; i++) { tris.Add(0); tris.Add(i + 1); tris.Add(i); }
            int center = verts.Count; verts.Add(new Vector3(0, -0.5f, 0)); norms.Add(Vector3.down);
            for (int i = 1; i <= seg; i++) { tris.Add(center); tris.Add(i); tris.Add(i + 1); }
            var mesh = new Mesh(); mesh.vertices = verts.ToArray(); mesh.triangles = tris.ToArray(); mesh.normals = norms.ToArray();
            return mesh;
        }
        public static TextMesh Label(Transform parent, string text, Vector3 pos, float size = 1.2f, Color? color = null)
        {
            var g = new GameObject("Label_" + text);
            if (parent) g.transform.SetParent(parent, false);
            g.transform.localPosition = pos;
            var tm = g.AddComponent<TextMesh>();
            tm.text = text; tm.fontSize = 64; tm.characterSize = size * 0.09f;
            tm.anchor = TextAnchor.MiddleCenter; tm.alignment = TextAlignment.Center;
            tm.color = color.HasValue ? color.Value : new Color(0.15f, 0.18f, 0.20f);
            g.AddComponent<Billboard>();
            return tm;
        }
    }

    public class Billboard : MonoBehaviour
    {
        void LateUpdate()
        {
            var cam = Camera.main; if (!cam) return;
            transform.rotation = Quaternion.LookRotation(transform.position - cam.transform.position);
        }
    }

    /// <summary>合成音效（无音频文件）：挥砍/技能/雷声/提示。</summary>
    public class AudioSynth : MonoBehaviour
    {
        AudioSource _src; Dictionary<string, AudioClip> _clips = new Dictionary<string, AudioClip>();
        void Awake() { _src = gameObject.AddComponent<AudioSource>(); }
        public void Play(string kind, float vol = 1f)
        {
            var g = Game.I; if (g != null && (g.Data.muted)) return;
            float v = vol * (g != null ? g.Data.volume : 0.8f);
            AudioClip c;
            if (!_clips.TryGetValue(kind, out c)) { c = Make(kind); _clips[kind] = c; }
            _src.PlayOneShot(c, Mathf.Clamp01(v));
        }
        AudioClip Make(string kind)
        {
            int rate = 22050; float dur = kind == "thunder" ? 0.9f : kind == "boom" ? 0.7f : 0.28f;
            int n = (int)(rate * dur); var data = new float[n];
            var rnd = new System.Random(kind.GetHashCode());
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)rate, env = Mathf.Exp(-t * (kind == "thunder" ? 4f : 9f));
                float s = 0;
                switch (kind)
                {
                    case "swing": s = Mathf.Sin(2 * Mathf.PI * (900 - 1400 * t) * t) * 0.5f; break;
                    case "hit": s = (float)(rnd.NextDouble() * 2 - 1) * 0.7f + Mathf.Sin(2 * Mathf.PI * 140 * t) * 0.5f; break;
                    case "skill": s = Mathf.Sin(2 * Mathf.PI * (500 + 900 * t) * t) * 0.55f; break;
                    case "boom": s = (float)(rnd.NextDouble() * 2 - 1) * 0.8f + Mathf.Sin(2 * Mathf.PI * 60 * t); break;
                    case "thunder": s = (float)(rnd.NextDouble() * 2 - 1) * (t < 0.08f ? 1f : 0.55f); break;
                    case "pickup": s = Mathf.Sin(2 * Mathf.PI * (880 + 440 * Mathf.Floor(t * 12)) * t) * 0.45f; break;
                    case "break": s = Mathf.Sin(2 * Mathf.PI * (392 + 784 * t) * t) * 0.6f; break;
                    case "void": s = Mathf.Sin(2 * Mathf.PI * (200 + 1600 * t * t) * t) * 0.6f; break;
                    default: s = Mathf.Sin(2 * Mathf.PI * 660 * t) * 0.4f; break;
                }
                data[i] = Mathf.Clamp(s * env, -1f, 1f);
            }
            var clip = AudioClip.Create(kind, n, 1, rate, false);
            clip.SetData(data, 0); return clip;
        }
    }
}
