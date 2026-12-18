using System.Collections.Generic;
using UnityEngine;

namespace JianQi
{
    public class Interactable
    {
        public string Id; public string Label; public Vector3 Pos; public float Radius = 3.2f;
        public Interactable(string id, string label, Vector3 pos) { Id = id; Label = label; Pos = pos; }
    }

    /// <summary>气派宗门浮空岛 + 六峰殿宇群 + 山门长阶 + 国家都城 + 野外幽谷。
    /// 画风按参考图：水墨淡彩、青灰阵法石台、土路草地晕染、青瓦建筑、低饱和柔光。</summary>
    public static class World
    {
        public struct Peak { public string Name, Elder, Theme; public Vector3 Center; public float Radius; }
        public static readonly Peak[] Peaks =
        {
            new Peak{Name="剑峰", Elder="凌霄长老", Theme="sword", Center=new Vector3(-95,10,55), Radius=27},
            new Peak{Name="丹峰", Elder="青囊长老", Theme="dan",   Center=new Vector3(-110,14,-15), Radius=27},
            new Peak{Name="器峰", Elder="欧冶长老", Theme="forge", Center=new Vector3(-70,8,-85), Radius=27},
            new Peak{Name="阵峰", Elder="衡阵长老", Theme="array", Center=new Vector3(70,12,-85), Radius=27},
            new Peak{Name="兽峰", Elder="白泽长老", Theme="beast", Center=new Vector3(110,9,-15), Radius=27},
            new Peak{Name="符峰", Elder="朱砂长老", Theme="talisman", Center=new Vector3(95,15,55), Radius=27},
        };
        public static readonly Vector3 MainCenter = Vector3.zero;
        public const float MainRadius = 58f;
        public static readonly Vector3 WildCenter = new Vector3(175, -14, 30);
        public const float WildRadius = 50f;
        public static readonly Vector3 CapitalCenter = new Vector3(0, -36, -195);

        public static float GroundHeight(Vector3 p)
        {
            float best = -80f;
            if (Dist2(p, MainCenter) < MainRadius) best = Mathf.Max(best, 0f);
            foreach (var pk in Peaks) if (Dist2(p, pk.Center) < pk.Radius) best = Mathf.Max(best, pk.Center.y);
            if (Dist2(p, WildCenter) < WildRadius) best = Mathf.Max(best, WildCenter.y);
            // 锁链桥（主岛->六峰）
            foreach (var pk in Peaks)
            {
                Vector3 a = MainCenter + (pk.Center - MainCenter).normalized * (MainRadius - 4);
                a.y = 0;
                Vector3 b = pk.Center - (pk.Center - MainCenter).normalized * (pk.Radius - 4);
                b.y = pk.Center.y;
                float t; float d = SegDist(p, a, b, out t);
                if (d < 3.4f) best = Mathf.Max(best, Mathf.Lerp(a.y, b.y, t) + Mathf.Sin(t * Mathf.PI) * 1.2f);
            }
            // 山门长阶下山
            if (Mathf.Abs(p.x) < 8f && p.z < -54f && p.z > -138f)
                best = Mathf.Max(best, Mathf.Lerp(0f, -36f, (-54f - p.z) / 84f));
            // 都城
            if (Mathf.Abs(p.x - CapitalCenter.x) < 68f && Mathf.Abs(p.z - CapitalCenter.z) < 58f)
                best = Mathf.Max(best, CapitalCenter.y);
            return best;
        }
        static float Dist2(Vector3 a, Vector3 b) { float dx = a.x - b.x, dz = a.z - b.z; return Mathf.Sqrt(dx * dx + dz * dz); }
        static float SegDist(Vector3 p, Vector3 a, Vector3 b, out float t)
        {
            Vector2 pa = new Vector2(p.x - a.x, p.z - a.z), ba = new Vector2(b.x - a.x, b.z - a.z);
            t = Mathf.Clamp01(Vector2.Dot(pa, ba) / Mathf.Max(0.001f, ba.sqrMagnitude));
            Vector2 d = pa - ba * t; return d.magnitude;
        }
        public static bool IsSafeZone(Vector3 p)
        {
            if (Dist2(p, MainCenter) < MainRadius + 6) return true;
            foreach (var pk in Peaks) if (Dist2(p, pk.Center) < pk.Radius + 6) return true;
            if (Mathf.Abs(p.x) < 72f && Mathf.Abs(p.z - CapitalCenter.z) < 62f) return true;
            if (Mathf.Abs(p.x) < 10f && p.z < -50f && p.z > -142f) return true; // 长阶
            return false;
        }

        public static void BuildAll(Transform root)
        {
            BuildEnvironment(root);
            BuildMainIsland(root);
            foreach (var pk in Peaks) BuildPeak(root, pk);
            BuildBridges(root);
            BuildStairsAndCapital(root);
            BuildWild(root);
            SpawnPeople(root);
        }

        static void BuildEnvironment(Transform root)
        {
            RenderSettings.fog = true;
            RenderSettings.fogColor = new Color(0.90f, 0.88f, 0.80f); // 宣纸雾
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogStartDistance = 90f; RenderSettings.fogEndDistance = 420f;
            RenderSettings.ambientLight = new Color(0.62f, 0.64f, 0.60f);
            var sun = new GameObject("Sun");
            sun.transform.SetParent(root, false);
            sun.transform.rotation = Quaternion.Euler(48f, -32f, 0);
            var light = sun.AddComponent<Light>();
            light.type = LightType.Directional; light.intensity = 1.05f;
            light.color = new Color(1f, 0.95f, 0.86f); light.shadows = LightShadows.Soft;
            // 墨色远山剪影
            var rnd = new System.Random(7);
            for (int i = 0; i < 26; i++)
            {
                float a = i / 26f * Mathf.PI * 2f + (float)rnd.NextDouble() * 0.15f;
                float r = 330f + (float)rnd.NextDouble() * 90f;
                float h = 55f + (float)rnd.NextDouble() * 75f;
                var m = Build.Cone(root, "InkMountain", new Vector3(Mathf.Cos(a) * r, -55f + h / 2f, Mathf.Sin(a) * r),
                    new Vector3(90f + (float)rnd.NextDouble() * 70f, h, 90f), Build.Mat("mt" + (i % 3), new Color(0.55f, 0.63f, 0.64f), 0.75f));
                m.transform.rotation = Quaternion.Euler(0, (float)rnd.NextDouble() * 180f, 0);
            }
            // 云海
            for (int i = 0; i < 60; i++)
            {
                float a = (float)rnd.NextDouble() * Mathf.PI * 2f;
                float r = 40f + (float)rnd.NextDouble() * 230f;
                var c = new GameObject("Cloud");
                c.transform.SetParent(root, false);
                c.transform.position = new Vector3(Mathf.Cos(a) * r, -34f + (float)rnd.NextDouble() * 22f, Mathf.Sin(a) * r);
                int puffs = 3 + rnd.Next(3);
                for (int j = 0; j < puffs; j++)
                    Build.Sph(c.transform, "puff", new Vector3(j * 3.2f - puffs * 1.6f, (float)rnd.NextDouble() * 1.2f, (float)rnd.NextDouble() * 3f),
                        new Vector3(7f + (float)rnd.NextDouble() * 6f, 2.2f, 5f + (float)rnd.NextDouble() * 4f), Build.Cloud);
                c.AddComponent<CloudDrift>().Speed = 0.6f + (float)rnd.NextDouble() * 0.9f;
            }
            // 仙鹤
            for (int i = 0; i < 8; i++)
            {
                var crane = BuildCrane(root);
                var cc = crane.AddComponent<Crane>();
                cc.Radius = 65f + i * 9f; cc.Height = 26f + i * 2.5f; cc.Phase = i * 0.8f; cc.Speed = 0.10f + i * 0.008f;
            }
        }
        static GameObject BuildCrane(Transform root)
        {
            var g = new GameObject("Crane"); g.transform.SetParent(root, false);
            Build.Capsule(g.transform, "body", Vector3.zero, new Vector3(0.5f, 0.9f, 0.5f), Build.White, new Vector3(90, 0, 0));
            Build.Capsule(g.transform, "neck", new Vector3(0, 0.25f, 0.8f), new Vector3(0.22f, 0.6f, 0.22f), Build.White, new Vector3(55, 0, 0));
            Build.Sph(g.transform, "head", new Vector3(0, 0.55f, 1.15f), Vector3.one * 0.34f, Build.White);
            Build.Sph(g.transform, "crown", new Vector3(0, 0.72f, 1.15f), Vector3.one * 0.16f, Build.Red);
            var wl = Build.Box(g.transform, "WingL", new Vector3(-1.5f, 0.15f, 0), new Vector3(2.8f, 0.08f, 0.9f), Build.White);
            var wr = Build.Box(g.transform, "WingR", new Vector3(1.5f, 0.15f, 0), new Vector3(2.8f, 0.08f, 0.9f), Build.White);
            wl.name = "WingL"; wr.name = "WingR";
            return g;
        }

        static void IslandBase(Transform root, Vector3 center, float radius, string name)
        {
            var g = new GameObject(name); g.transform.SetParent(root, false); g.transform.position = center;
            // 草地顶（晕染贴图）
            Build.Cyl(g.transform, "top", new Vector3(0, -0.6f, 0), new Vector3(radius * 2f, 1.2f, radius * 2f), InkTex.GroundGrass);
            // 土路环
            Build.Cyl(g.transform, "earthring", new Vector3(0, -0.52f, 0), new Vector3(radius * 1.25f, 1.05f, radius * 1.25f), InkTex.GroundEarth);
            // 岛底岩石锥（浮空岛）
            Build.Cone(g.transform, "underrock", new Vector3(0, -radius * 0.62f, 0), new Vector3(radius * 1.7f, radius * 1.25f, radius * 1.7f),
                Build.StoneDark, new Vector3(180, 0, 0));
            Build.Cone(g.transform, "underrock2", new Vector3(radius * 0.3f, -radius * 0.45f, radius * 0.2f), new Vector3(radius * 0.9f, radius * 0.9f, radius * 0.9f),
                Build.Stone, new Vector3(180, 30, 0));
            // 瀑布
            for (int i = 0; i < 3; i++)
            {
                float a = i * 2.2f + radius * 0.1f;
                var fall = Build.Box(g.transform, "waterfall",
                    new Vector3(Mathf.Cos(a) * radius * 0.92f, -radius * 0.45f, Mathf.Sin(a) * radius * 0.92f),
                    new Vector3(3.2f, radius * 0.95f, 0.35f), Build.Water);
                fall.transform.rotation = Quaternion.Euler(0, -a * Mathf.Rad2Deg + 90f, 0);
            }
            // 悬浮小岩
            var rnd = new System.Random((int)(radius * 10 + center.x));
            for (int i = 0; i < 7; i++)
            {
                float a = (float)rnd.NextDouble() * Mathf.PI * 2f;
                float r = radius + 6f + (float)rnd.NextDouble() * 14f;
                var rock = Build.Cone(g.transform, "floatrock",
                    new Vector3(Mathf.Cos(a) * r, -4f - (float)rnd.NextDouble() * 12f, Mathf.Sin(a) * r),
                    new Vector3(3f + (float)rnd.NextDouble() * 4f, 5f + (float)rnd.NextDouble() * 6f, 3f + (float)rnd.NextDouble() * 4f),
                    Build.Stone, new Vector3(180, (float)rnd.NextDouble() * 180f, 0));
                rock.AddComponent<CloudDrift>().Speed = 0.15f;
            }
        }

        /// <summary>重檐大殿：高台基+柱廊+宣纸墙+发光格窗+青瓦重檐+翘角+牌匾。</summary>
        public static GameObject Hall(Transform root, Vector3 pos, float rotY, float w, float d, float h, int roofLayers, string label)
        {
            var g = new GameObject("Hall_" + label);
            g.transform.SetParent(root, false); g.transform.position = pos; g.transform.rotation = Quaternion.Euler(0, rotY, 0);
            Build.Box(g.transform, "platform", new Vector3(0, 0.5f, 0), new Vector3(w + 3f, 1f, d + 3f), InkTex.StoneTex);
            Build.Box(g.transform, "steps", new Vector3(0, 0.25f, d / 2f + 2.2f), new Vector3(w * 0.5f, 0.5f, 2.4f), InkTex.StoneTex);
            Build.Box(g.transform, "walls", new Vector3(0, 1f + h / 2f, 0), new Vector3(w, h, d), InkTex.PaperWall);
            int pillars = Mathf.Max(4, (int)(w / 3f));
            for (int i = 0; i < pillars; i++)
            {
                float x = -w / 2f + w * i / (pillars - 1f);
                Build.Cyl(g.transform, "pillar", new Vector3(x, 1f + h / 2f, d / 2f + 0.4f), new Vector3(0.55f, h, 0.55f), Build.WoodRed);
                Build.Cyl(g.transform, "pillar", new Vector3(x, 1f + h / 2f, -d / 2f - 0.4f), new Vector3(0.55f, h, 0.55f), Build.WoodRed);
            }
            // 格窗（发光）+ 大门
            for (int i = 0; i < pillars - 1; i++)
            {
                float x = -w / 2f + w * (i + 0.5f) / (pillars - 1f);
                if (Mathf.Abs(x) < w * 0.14f) continue;
                Build.Box(g.transform, "window", new Vector3(x, 1f + h * 0.55f, d / 2f + 0.06f), new Vector3(w / pillars * 0.62f, h * 0.5f, 0.12f), Build.WindowGlow);
            }
            Build.Box(g.transform, "door", new Vector3(0, 1f + h * 0.38f, d / 2f + 0.08f), new Vector3(w * 0.22f, h * 0.76f, 0.16f), Build.Wood);
            Build.Sph(g.transform, "knobL", new Vector3(-w * 0.05f, 1f + h * 0.38f, d / 2f + 0.25f), Vector3.one * 0.28f, Build.Gold);
            Build.Sph(g.transform, "knobR", new Vector3(w * 0.05f, 1f + h * 0.38f, d / 2f + 0.25f), Vector3.one * 0.28f, Build.Gold);
            float roofY = 1f + h;
            for (int layer = 0; layer < roofLayers; layer++)
            {
                float rw = w + 3.4f - layer * 2.6f, rd = d + 3.4f - layer * 2.6f, rh = 1.7f;
                // 双坡屋面
                var s1 = Build.Box(g.transform, "roof", new Vector3(0, roofY + rh * 0.5f, rd * 0.24f), new Vector3(rw, 0.35f, rd * 0.62f), InkTex.RoofTile, new Vector3(26, 0, 0));
                var s2 = Build.Box(g.transform, "roof", new Vector3(0, roofY + rh * 0.5f, -rd * 0.24f), new Vector3(rw, 0.35f, rd * 0.62f), InkTex.RoofTile, new Vector3(-26, 0, 0));
                Build.Box(g.transform, "ridge", new Vector3(0, roofY + rh + 0.15f, 0), new Vector3(rw * 0.92f, 0.4f, 0.7f), Build.Tile);
                // 翘角
                foreach (var sx in new[] { -1f, 1f }) foreach (var sz in new[] { -1f, 1f })
                    Build.Box(g.transform, "eave", new Vector3(sx * rw * 0.5f, roofY + 0.55f, sz * rd * 0.5f),
                        new Vector3(1.6f, 0.28f, 1.6f), InkTex.RoofTile, new Vector3(sz * -22f, 0, sx * 22f));
                if (layer < roofLayers - 1)
                    Build.Box(g.transform, "upperwalls", new Vector3(0, roofY + rh + 0.9f, 0), new Vector3(rw - 3.4f, 1.8f, rd - 3.4f), InkTex.PaperWall);
                roofY += rh + 1.8f;
            }
            // 脊兽
            Build.Sph(g.transform, "ridgebeast", new Vector3(0, roofY - 1.2f, 0), Vector3.one * 0.8f, Build.Gold);
            if (!string.IsNullOrEmpty(label))
            {
                Build.Box(g.transform, "plaque", new Vector3(0, 1f + h - 0.5f, d / 2f + 0.55f), new Vector3(Mathf.Max(3f, label.Length * 1.1f), 1.1f, 0.18f), Build.Ink);
                Build.Label(g.transform, label, new Vector3(0, 1f + h - 0.5f, d / 2f + 0.85f), 1.5f, new Color(0.95f, 0.88f, 0.65f));
            }
            return g;
        }

        public static GameObject Paifang(Transform root, Vector3 pos, float rotY, float w, float h, string label)
        {
            var g = new GameObject("Paifang_" + label);
            g.transform.SetParent(root, false); g.transform.position = pos; g.transform.rotation = Quaternion.Euler(0, rotY, 0);
            foreach (var x in new[] { -w / 2f, -w / 6f, w / 6f, w / 2f })
            {
                Build.Cyl(g.transform, "post", new Vector3(x, h / 2f, 0), new Vector3(0.8f, h, 0.8f), Build.WoodRed);
                Build.Cyl(g.transform, "base", new Vector3(x, 0.5f, 0), new Vector3(1.5f, 1f, 1.5f), InkTex.StoneTex);
            }
            Build.Box(g.transform, "beam1", new Vector3(0, h * 0.72f, 0), new Vector3(w + 2f, 0.7f, 0.7f), Build.Wood);
            Build.Box(g.transform, "beam2", new Vector3(0, h * 0.95f, 0), new Vector3(w * 0.72f, 0.7f, 0.7f), Build.Wood);
            foreach (var seg in new[] { new Vector3(0, h + 0.8f, 0), new Vector3(-w * 0.36f, h * 0.82f, 0), new Vector3(w * 0.36f, h * 0.82f, 0) })
            {
                float rw = seg.x == 0 ? w * 0.8f : w * 0.42f;
                Build.Box(g.transform, "proof", seg + new Vector3(0, 0, 0.9f), new Vector3(rw, 0.3f, 2.2f), InkTex.RoofTile, new Vector3(24, 0, 0));
                Build.Box(g.transform, "proof", seg + new Vector3(0, 0, -0.9f), new Vector3(rw, 0.3f, 2.2f), InkTex.RoofTile, new Vector3(-24, 0, 0));
                Build.Box(g.transform, "pridge", seg + new Vector3(0, 0.55f, 0), new Vector3(rw * 0.9f, 0.35f, 0.55f), Build.Tile);
            }
            Build.Box(g.transform, "plaque", new Vector3(0, h * 0.84f, 0.45f), new Vector3(Mathf.Max(4f, label.Length * 1.3f), 1.4f, 0.2f), Build.Ink);
            Build.Label(g.transform, label, new Vector3(0, h * 0.84f, 0.75f), 2f, new Color(0.95f, 0.88f, 0.65f));
            // 灯笼
            foreach (var x in new[] { -w / 3f, 0f, w / 3f })
            {
                Build.Sph(g.transform, "lantern", new Vector3(x, h * 0.64f, 0), new Vector3(0.85f, 1.05f, 0.85f), Build.Red);
                Build.Cyl(g.transform, "tassel", new Vector3(x, h * 0.64f - 0.8f, 0), new Vector3(0.12f, 0.7f, 0.12f), Build.Gold);
            }
            return g;
        }

        static void Pine(Transform root, Vector3 pos, float s = 1f)
        {
            var g = new GameObject("Pine"); g.transform.SetParent(root, false); g.transform.position = pos;
            Build.Cyl(g.transform, "trunk", new Vector3(0, 1.6f * s, 0), new Vector3(0.45f * s, 3.2f * s, 0.45f * s), Build.Wood, new Vector3(0, 0, 6));
            for (int i = 0; i < 4; i++)
                Build.Cone(g.transform, "needles", new Vector3((i % 2 == 0 ? 0.7f : -0.7f) * s, (3.2f + i * 1.05f) * s, 0),
                    new Vector3((4.6f - i * 0.8f) * s, 1.7f * s, (4.6f - i * 0.8f) * s), Build.Leaf);
        }
        static void Bamboo(Transform root, Vector3 pos)
        {
            var g = new GameObject("Bamboo"); g.transform.SetParent(root, false); g.transform.position = pos;
            var rnd = new System.Random((int)(pos.x * 13 + pos.z * 7));
            for (int i = 0; i < 7; i++)
            {
                float x = (float)rnd.NextDouble() * 2.4f - 1.2f, z = (float)rnd.NextDouble() * 2.4f - 1.2f;
                float h = 4.5f + (float)rnd.NextDouble() * 2.5f;
                Build.Cyl(g.transform, "stalk", new Vector3(x, h / 2f, z), new Vector3(0.16f, h, 0.16f), Build.Bamboo);
                Build.Cone(g.transform, "leaves", new Vector3(x, h + 0.5f, z), new Vector3(1.5f, 1.6f, 1.5f), Build.Leaf);
            }
        }
        static void Rock(Transform root, Vector3 pos, float s)
        {
            var r = Build.Sph(root, "Rock", pos + new Vector3(0, s * 0.3f, 0), new Vector3(s, s * 0.75f, s * 0.85f), InkTex.StoneTex);
            r.transform.rotation = Quaternion.Euler(8, s * 40f, -6);
        }
        static void LanternPost(Transform root, Vector3 pos)
        {
            Build.Cyl(root, "lampost", pos + new Vector3(0, 1.4f, 0), new Vector3(0.22f, 2.8f, 0.22f), Build.StoneDark);
            Build.Box(root, "lampbox", pos + new Vector3(0, 3.1f, 0), new Vector3(0.9f, 0.9f, 0.9f), Build.WindowGlow);
            Build.Cone(root, "lampcap", pos + new Vector3(0, 3.85f, 0), new Vector3(1.5f, 0.7f, 1.5f), Build.Tile);
        }
        static void Banner(Transform root, Vector3 pos, float rotY, string text)
        {
            var g = new GameObject("Banner"); g.transform.SetParent(root, false);
            g.transform.position = pos; g.transform.rotation = Quaternion.Euler(0, rotY, 0);
            Build.Cyl(g.transform, "pole", new Vector3(0, 3.4f, 0), new Vector3(0.22f, 6.8f, 0.22f), Build.Wood);
            Build.Box(g.transform, "cloth", new Vector3(0.85f, 4.6f, 0), new Vector3(1.5f, 3.6f, 0.08f), Build.Mat("banner", new Color(0.62f, 0.18f, 0.16f)));
            Build.Label(g.transform, text, new Vector3(0.85f, 4.6f, 0.15f), 1.1f, new Color(0.96f, 0.90f, 0.72f));
        }
        static void Lion(Transform root, Vector3 pos, float rotY)
        {
            var g = new GameObject("StoneLion"); g.transform.SetParent(root, false);
            g.transform.position = pos; g.transform.rotation = Quaternion.Euler(0, rotY, 0);
            Build.Box(g.transform, "pedestal", new Vector3(0, 0.6f, 0), new Vector3(1.8f, 1.2f, 2.4f), InkTex.StoneTex);
            Build.Capsule(g.transform, "body", new Vector3(0, 1.9f, -0.2f), new Vector3(1.15f, 1.3f, 1.15f), InkTex.StoneTex, new Vector3(35, 0, 0));
            Build.Sph(g.transform, "head", new Vector3(0, 2.9f, 0.75f), Vector3.one * 1.25f, InkTex.StoneTex);
            Build.Sph(g.transform, "mane", new Vector3(0, 2.85f, 0.45f), Vector3.one * 1.55f, Build.Stone);
            Build.Sph(g.transform, "ball", new Vector3(0.55f, 1.45f, 0.95f), Vector3.one * 0.7f, InkTex.StoneTex);
        }

        static void BuildMainIsland(Transform root)
        {
            IslandBase(root, MainCenter, MainRadius, "MainIsland");
            var g = new GameObject("SectMain"); g.transform.SetParent(root, false);
            // 青灰阵法石台（参考图圆形阵法盘）
            Build.Cyl(g.transform, "FormationDisc", new Vector3(0, 0.16f, 6), new Vector3(34f, 0.32f, 34f), InkTex.FormationDisc);
            Build.Cyl(g.transform, "discrim", new Vector3(0, 0.05f, 6), new Vector3(36.5f, 0.18f, 36.5f), InkTex.StoneTex);
            // 安全区淡金光环
            var ring = Build.Cyl(g.transform, "SafeRing", new Vector3(0, 0.25f, 0), new Vector3(MainRadius * 2f, 0.06f, MainRadius * 2f),
                Build.Mat("safering", new Color(0.95f, 0.80f, 0.40f), 0.10f, true));
            // 中轴石阶 + 山门
            for (int i = 0; i < 12; i++)
                Build.Box(g.transform, "axisstep", new Vector3(0, 0.12f + i * 0.05f, 44f - i * 1.7f), new Vector3(13f, 0.24f, 1.8f), InkTex.StoneTex);
            Paifang(g.transform, new Vector3(0, 0, 46), 0, 20f, 11f, "浩然宗");
            Lion(g.transform, new Vector3(-7.5f, 0, 42), 180); Lion(g.transform, new Vector3(7.5f, 0, 42), 180);
            Banner(g.transform, new Vector3(-11, 0, 38), 0, "剑"); Banner(g.transform, new Vector3(11, 0, 38), 0, "气");
            // 主殿群（中轴对称）
            Hall(g.transform, new Vector3(0, 0, -34), 0, 30f, 17f, 9f, 3, "浩然殿");
            Hall(g.transform, new Vector3(-30, 0, -18), 24, 17f, 12f, 6.5f, 2, "藏经阁");
            Hall(g.transform, new Vector3(30, 0, -18), -24, 17f, 12f, 6.5f, 2, "演武殿");
            Hall(g.transform, new Vector3(-34, 0, 14), 55, 14f, 10f, 5.5f, 2, "迎客殿");
            Hall(g.transform, new Vector3(34, 0, 14), -55, 14f, 10f, 5.5f, 2, "议事殿");
            Hall(g.transform, new Vector3(0, 0, -52), 0, 16f, 9f, 5f, 2, "剑气殿");
            // 钟楼鼓楼
            Tower(g.transform, new Vector3(-20, 0, 26), "钟楼", true);
            Tower(g.transform, new Vector3(20, 0, 26), "鼓楼", false);
            // 广场四角亭 + 连廊
            foreach (var p in new[] { new Vector3(-17, 0, -4), new Vector3(17, 0, -4), new Vector3(-17, 0, 20), new Vector3(17, 0, 20) })
                Pavilion(g.transform, p);
            for (int i = 0; i < 9; i++)
            {
                Build.Cyl(g.transform, "corridorpost", new Vector3(-14f, 1.8f, -14f + i * 4f), new Vector3(0.4f, 3.6f, 0.4f), Build.WoodRed);
                Build.Cyl(g.transform, "corridorpost", new Vector3(14f, 1.8f, -14f + i * 4f), new Vector3(0.4f, 3.6f, 0.4f), Build.WoodRed);
            }
            Build.Box(g.transform, "corridorroof", new Vector3(-14f, 3.9f, 2f), new Vector3(3.4f, 0.3f, 36f), InkTex.RoofTile, new Vector3(0, 0, 10));
            Build.Box(g.transform, "corridorroof", new Vector3(14f, 3.9f, 2f), new Vector3(3.4f, 0.3f, 36f), InkTex.RoofTile, new Vector3(0, 0, -10));
            // 大殿前蒲团 18 个
            for (int r = 0; r < 3; r++) for (int c = 0; c < 6; c++)
                Build.Cyl(g.transform, "cushion", new Vector3(-8.5f + c * 3.4f, 0.22f, -20f + r * 3.2f), new Vector3(1.7f, 0.4f, 1.7f),
                    Build.Mat("cushion", new Color(0.72f, 0.62f, 0.42f)));
            // 药圃灵草 + 宝箱石碑 + 传送门
            for (int i = 0; i < 4; i++) HerbPlant(g.transform, new Vector3(-42 + i * 3.5f, 0, 30), "herb_main_" + i);
            Chest(g.transform, new Vector3(40, 0, 34), "chest_main");
            Stele(g.transform, new Vector3(-40, 0, -2), "stele_main", "浩然宗立派千年，剑气长存。");
            Portal(g.transform, new Vector3(48, 0, -6), "portal_wild", "秘境幽谷");
            // 景观
            var rnd = new System.Random(11);
            for (int i = 0; i < 16; i++)
            {
                float a = (float)rnd.NextDouble() * Mathf.PI * 2f, r = 40f + (float)rnd.NextDouble() * 15f;
                var p = new Vector3(Mathf.Cos(a) * r, 0, Mathf.Sin(a) * r);
                if (Mathf.Abs(p.x) < 10f && p.z < -40f) continue;
                if (i % 3 == 0) Bamboo(g.transform, p); else Pine(g.transform, p, 0.9f + (float)rnd.NextDouble() * 0.7f);
            }
            for (int i = 0; i < 10; i++)
            {
                float a = i / 10f * Mathf.PI * 2f;
                LanternPost(g.transform, new Vector3(Mathf.Cos(a) * 20f, 0, 6 + Mathf.Sin(a) * 20f));
                Rock(g.transform, new Vector3(Mathf.Cos(a + 0.4f) * 50f, 0, Mathf.Sin(a + 0.4f) * 50f), 1.6f + (i % 3));
            }
            // 下山山门
            Paifang(g.transform, new Vector3(0, 0, -56), 0, 15f, 9f, "下山入世");
        }
        static void Tower(Transform root, Vector3 pos, string label, bool bell)
        {
            var g = new GameObject(label); g.transform.SetParent(root, false); g.transform.position = pos;
            Build.Box(g.transform, "base", new Vector3(0, 2.2f, 0), new Vector3(7f, 4.4f, 7f), InkTex.StoneTex);
            Build.Box(g.transform, "arch", new Vector3(0, 1.8f, 3.55f), new Vector3(2.6f, 3.6f, 0.2f), Build.Ink);
            for (int i = 0; i < 4; i++)
            {
                float x = i % 2 == 0 ? -3f : 3f, z = i < 2 ? -3f : 3f;
                Build.Cyl(g.transform, "post", new Vector3(x, 7f, z), new Vector3(0.5f, 5.4f, 0.5f), Build.WoodRed);
            }
            if (bell)
            {
                Build.Cyl(g.transform, "bell", new Vector3(0, 7.2f, 0), new Vector3(2.6f, 3f, 2.6f), Build.Mat("bronze", new Color(0.55f, 0.48f, 0.30f), 1f, true));
                Build.Sph(g.transform, "belltop", new Vector3(0, 8.9f, 0), Vector3.one * 1.6f, Build.Mat("bronze", new Color(0.55f, 0.48f, 0.30f)));
            }
            else
            {
                Build.Cyl(g.transform, "drum", new Vector3(0, 7.2f, 0), new Vector3(3f, 2.2f, 3f), Build.Red, new Vector3(90, 0, 0));
                Build.Cyl(g.transform, "drumface", new Vector3(0, 7.2f, 1.15f), new Vector3(2.7f, 0.15f, 2.7f), Build.Paper, new Vector3(90, 0, 0));
            }
            Build.Cone(g.transform, "roof", new Vector3(0, 11.4f, 0), new Vector3(10.5f, 3.6f, 10.5f), InkTex.RoofTile, new Vector3(0, 45, 0));
            Build.Label(g.transform, label, new Vector3(0, 5.2f, 3.9f), 1.6f, new Color(0.95f, 0.88f, 0.65f));
        }
        static void Pavilion(Transform root, Vector3 pos)
        {
            var g = new GameObject("Pavilion"); g.transform.SetParent(root, false); g.transform.position = pos;
            Build.Cyl(g.transform, "base", new Vector3(0, 0.3f, 0), new Vector3(6.5f, 0.6f, 6.5f), InkTex.StoneTex);
            for (int i = 0; i < 6; i++)
            {
                float a = i / 6f * Mathf.PI * 2f;
                Build.Cyl(g.transform, "post", new Vector3(Mathf.Cos(a) * 2.6f, 2.2f, Mathf.Sin(a) * 2.6f), new Vector3(0.38f, 3.8f, 0.38f), Build.WoodRed);
            }
            Build.Cone(g.transform, "roof", new Vector3(0, 5.4f, 0), new Vector3(8.4f, 2.8f, 8.4f), InkTex.RoofTile);
            Build.Sph(g.transform, "finial", new Vector3(0, 7.1f, 0), Vector3.one * 0.55f, Build.Gold);
            Build.Cyl(g.transform, "table", new Vector3(0, 1.1f, 0), new Vector3(1.8f, 0.9f, 1.8f), InkTex.StoneTex);
        }

        static void BuildPeak(Transform root, Peak pk)
        {
            IslandBase(root, pk.Center, pk.Radius, pk.Name);
            var g = new GameObject(pk.Name); g.transform.SetParent(root, false); g.transform.position = pk.Center;
            Vector3 toMain = (MainCenter - pk.Center); toMain.y = 0; toMain.Normalize();
            float rotY = Mathf.Atan2(toMain.x, toMain.z) * Mathf.Rad2Deg;
            // 峰顶雪尖
            Build.Cone(g.transform, "snowpeak", new Vector3(0, 13f, -pk.Radius * 0.55f), new Vector3(17f, 20f, 17f), Build.Stone);
            Build.Cone(g.transform, "snowcap", new Vector3(0, 19.5f, -pk.Radius * 0.55f), new Vector3(8.5f, 8f, 8.5f), Build.White);
            // 长老殿 + 两侧配殿（殿宇群）
            Hall(g.transform, new Vector3(0, 0, -6), rotY, 19f, 13f, 7.5f, 3, pk.Name + "长老殿");
            var side1 = Quaternion.Euler(0, rotY, 0) * new Vector3(-14f, 0, 4f);
            var side2 = Quaternion.Euler(0, rotY, 0) * new Vector3(14f, 0, 4f);
            Hall(g.transform, side1, rotY + 28, 11f, 8.5f, 5f, 2, "");
            Hall(g.transform, side2, rotY - 28, 11f, 8.5f, 5f, 2, "");
            var gatePos = toMain * (pk.Radius - 5f);
            Paifang(g.transform, gatePos, rotY, 13f, 8.5f, pk.Name);
            Banner(g.transform, gatePos + Vector3.Cross(Vector3.up, toMain) * 8f, rotY, pk.Name.Substring(0, 1));
            // 主题景观
            var themePos = Quaternion.Euler(0, rotY, 0) * new Vector3(9f, 0, -14f);
            switch (pk.Theme)
            {
                case "sword":
                    Build.Box(g.transform, "giantblade", themePos + new Vector3(0, 7f, 0), new Vector3(1.1f, 15f, 2.6f),
                        Build.Mat("blade", new Color(0.82f, 0.88f, 0.90f), 1f, true), new Vector3(0, 0, 4));
                    Build.Cone(g.transform, "gianttip", themePos + new Vector3(-0.55f, 15.2f, 0), new Vector3(1.1f, 2.6f, 2.6f),
                        Build.Mat("blade", new Color(0.82f, 0.88f, 0.90f), 1f, true));
                    Build.Box(g.transform, "giantguard", themePos + new Vector3(0.3f, 1.2f, 0), new Vector3(3.4f, 0.6f, 1.2f), Build.Gold);
                    break;
                case "dan":
                    Build.Sph(g.transform, "furnace", themePos + new Vector3(0, 2.6f, 0), new Vector3(5.4f, 5f, 5.4f), Build.Mat("bronze", new Color(0.55f, 0.48f, 0.30f)));
                    Build.Cyl(g.transform, "furnacelid", themePos + new Vector3(0, 5.6f, 0), new Vector3(3.4f, 1f, 3.4f), Build.Gold);
                    Build.Sph(g.transform, "danfire", themePos + new Vector3(0, 1.1f, 2.4f), Vector3.one * 1.7f, Build.Mat("fire", new Color(1f, 0.55f, 0.2f), 0.85f, true));
                    break;
                case "forge":
                    Build.Box(g.transform, "anvil", themePos + new Vector3(0, 1.1f, 0), new Vector3(3.6f, 1.4f, 1.6f), Build.Ink);
                    Build.Cyl(g.transform, "chimney", themePos + new Vector3(-3f, 4f, -2f), new Vector3(1.6f, 8f, 1.6f), InkTex.StoneTex);
                    Build.Sph(g.transform, "forgefire", themePos + new Vector3(0, 0.8f, 2.6f), Vector3.one * 1.9f, Build.Mat("fire", new Color(1f, 0.55f, 0.2f), 0.85f, true));
                    break;
                case "array":
                    for (int i = 0; i < 3; i++)
                    {
                        var ringObj = new GameObject("ArrayRing"); ringObj.transform.SetParent(g.transform, false);
                        ringObj.transform.localPosition = themePos + new Vector3(0, 4.5f, 0);
                        ringObj.transform.localRotation = Quaternion.Euler(70f - i * 25f, i * 40f, 0);
                        for (int j = 0; j < 14; j++)
                        {
                            float a = j / 14f * Mathf.PI * 2f;
                            Build.Box(ringObj.transform, "rune", new Vector3(Mathf.Cos(a) * (3.4f + i), Mathf.Sin(a) * (3.4f + i), 0),
                                new Vector3(0.55f, 0.9f, 0.18f), Build.CyanGlow);
                        }
                        ringObj.AddComponent<Spin>().Axis = Vector3.forward; ringObj.GetComponent<Spin>().Speed = 22f + i * 12f;
                    }
                    break;
                case "beast":
                    Lion(g.transform, themePos, rotY);
                    Lion(g.transform, themePos + Vector3.Cross(Vector3.up, toMain) * 6f, rotY);
                    break;
                case "talisman":
                    for (int i = 0; i < 5; i++)
                    {
                        float a = i / 5f * Mathf.PI * 2f;
                        var p = themePos + new Vector3(Mathf.Cos(a) * 4f, 0, Mathf.Sin(a) * 4f);
                        Build.Cyl(g.transform, "talismanpole", p + new Vector3(0, 3.4f, 0), new Vector3(0.2f, 6.8f, 0.2f), Build.Wood);
                        Build.Box(g.transform, "talismancloth", p + new Vector3(0.7f, 4.8f, 0), new Vector3(1.3f, 3.4f, 0.07f),
                            Build.Mat("talismanpaper", new Color(0.95f, 0.85f, 0.55f)));
                    }
                    break;
            }
            // 灵草/宝箱/石碑/景观
            HerbPlant(g.transform, Quaternion.Euler(0, rotY, 0) * new Vector3(-9f, 0, 10f), "herb_" + pk.Theme + "_a", pk.Center);
            HerbPlant(g.transform, Quaternion.Euler(0, rotY, 0) * new Vector3(11f, 0, 9f), "herb_" + pk.Theme + "_b", pk.Center);
            Chest(g.transform, Quaternion.Euler(0, rotY, 0) * new Vector3(-13f, 0, -8f), "chest_" + pk.Theme, pk.Center);
            var rnd = new System.Random(pk.Name.GetHashCode());
            for (int i = 0; i < 8; i++)
            {
                float a = (float)rnd.NextDouble() * Mathf.PI * 2f, r = 17f + (float)rnd.NextDouble() * 8f;
                var p = new Vector3(Mathf.Cos(a) * r, 0, Mathf.Sin(a) * r);
                if (i % 3 == 0) Bamboo(g.transform, p); else Pine(g.transform, p, 0.85f + (float)rnd.NextDouble() * 0.6f);
            }
            LanternPost(g.transform, gatePos + Vector3.Cross(Vector3.up, toMain) * 5f);
            LanternPost(g.transform, gatePos - Vector3.Cross(Vector3.up, toMain) * 5f);
        }

        static void BuildBridges(Transform root)
        {
            foreach (var pk in Peaks)
            {
                Vector3 a = MainCenter + (pk.Center - MainCenter).normalized * (MainRadius - 4); a.y = 0;
                Vector3 b = pk.Center - (pk.Center - MainCenter).normalized * (pk.Radius - 4); b.y = pk.Center.y;
                var g = new GameObject("ChainBridge_" + pk.Name); g.transform.SetParent(root, false);
                int steps = 26;
                Vector3 side = Vector3.Cross(Vector3.up, (b - a).normalized);
                for (int i = 0; i <= steps; i++)
                {
                    float t = i / (float)steps;
                    Vector3 p = Vector3.Lerp(a, b, t); p.y += Mathf.Sin(t * Mathf.PI) * 1.2f;
                    var plank = Build.Box(g.transform, "plank", p, new Vector3(4.6f, 0.32f, 1.7f), Build.Wood);
                    plank.transform.rotation = Quaternion.LookRotation(b - a) * Quaternion.Euler(0, 90, 0);
                    if (i % 3 == 0)
                    {
                        Build.Cyl(g.transform, "railpost", p + side * 2.2f + Vector3.up * 1.1f, new Vector3(0.28f, 2.2f, 0.28f), Build.WoodRed);
                        Build.Cyl(g.transform, "railpost", p - side * 2.2f + Vector3.up * 1.1f, new Vector3(0.28f, 2.2f, 0.28f), Build.WoodRed);
                    }
                    // 铁链（小节）
                    Build.Sph(g.transform, "chain", p + side * 2.2f + Vector3.up * 2.15f, Vector3.one * 0.34f, Build.Ink);
                    Build.Sph(g.transform, "chain", p - side * 2.2f + Vector3.up * 2.15f, Vector3.one * 0.34f, Build.Ink);
                    Build.Sph(g.transform, "chain", p + side * 2.2f + Vector3.up * 1.2f, Vector3.one * 0.26f, Build.Ink);
                    Build.Sph(g.transform, "chain", p - side * 2.2f + Vector3.up * 1.2f, Vector3.one * 0.26f, Build.Ink);
                }
            }
        }

        static void BuildStairsAndCapital(Transform root)
        {
            var g = new GameObject("StairsCapital"); g.transform.SetParent(root, false);
            // 52级长石阶下山
            for (int i = 0; i < 52; i++)
            {
                float t = i / 51f;
                float z = Mathf.Lerp(-56f, -136f, t), y = Mathf.Lerp(0f, -36f, t);
                Build.Box(g.transform, "longstep", new Vector3(0, y - 0.3f, z), new Vector3(15f, 0.65f, 2.1f), InkTex.StoneTex);
                if (i % 6 == 0)
                {
                    LanternPost(g.transform, new Vector3(-8.6f, y, z));
                    LanternPost(g.transform, new Vector3(8.6f, y, z));
                    Pine(g.transform, new Vector3(-13f - (i % 12), y - 1f, z), 1.1f);
                    Pine(g.transform, new Vector3(13f + (i % 12), y - 1f, z), 1.1f);
                }
            }
            // 都城地面与街道
            Vector3 c = CapitalCenter;
            Build.Box(g.transform, "capitalground", c + new Vector3(0, -0.7f, 0), new Vector3(150f, 1.4f, 130f), InkTex.GroundGrass);
            Build.Box(g.transform, "streetNS", c + new Vector3(0, 0.06f, 0), new Vector3(13f, 0.14f, 116f), InkTex.GroundEarth);
            Build.Box(g.transform, "streetEW", c + new Vector3(0, 0.06f, 6f), new Vector3(136f, 0.14f, 13f), InkTex.GroundEarth);
            Build.Cyl(g.transform, "capitalplaza", c + new Vector3(0, 0.12f, 6f), new Vector3(30f, 0.2f, 30f), InkTex.FormationDisc);
            // 城墙 + 北城门城楼 + 角楼
            float hw = 68f, hd = 58f;
            Build.Box(g.transform, "wallN", c + new Vector3(-hw / 2f - 8f, 4.5f, hd), new Vector3(hw - 14f, 9f, 4f), InkTex.StoneTex);
            Build.Box(g.transform, "wallN", c + new Vector3(hw / 2f + 8f, 4.5f, hd), new Vector3(hw - 14f, 9f, 4f), InkTex.StoneTex);
            Build.Box(g.transform, "wallS", c + new Vector3(0, 4.5f, -hd), new Vector3(hw * 2f, 9f, 4f), InkTex.StoneTex);
            Build.Box(g.transform, "wallW", c + new Vector3(-hw, 4.5f, 0), new Vector3(4f, 9f, hd * 2f), InkTex.StoneTex);
            Build.Box(g.transform, "wallE", c + new Vector3(hw, 4.5f, 0), new Vector3(4f, 9f, hd * 2f), InkTex.StoneTex);
            for (int i = -6; i <= 6; i++)
            {
                Build.Box(g.transform, "merlon", c + new Vector3(i * 10f, 9.8f, hd), new Vector3(3f, 1.6f, 4.4f), InkTex.StoneTex);
                Build.Box(g.transform, "merlon", c + new Vector3(i * 10f, 9.8f, -hd), new Vector3(3f, 1.6f, 4.4f), InkTex.StoneTex);
            }
            Hall(g.transform, c + new Vector3(0, 9f, hd), 0, 22f, 9f, 6f, 2, "浩然都城");
            foreach (var corner in new[] { new Vector3(-hw, 0, hd), new Vector3(hw, 0, hd), new Vector3(-hw, 0, -hd), new Vector3(hw, 0, -hd) })
                Tower(g.transform, c + corner, "角楼", false);
            // 皇宫/官府/商铺民居
            Hall(g.transform, c + new Vector3(0, 0, -42), 0, 36f, 18f, 10f, 3, "皇宫");
            Hall(g.transform, c + new Vector3(-38, 0, -30), 18, 18f, 12f, 6.5f, 2, "官府");
            Hall(g.transform, c + new Vector3(38, 0, -30), -18, 18f, 12f, 6.5f, 2, "礼部");
            string[] shops = { "酒楼", "茶馆", "布庄", "药铺", "铁匠铺", "书坊", "客栈", "粮行" };
            for (int i = 0; i < shops.Length; i++)
            {
                float side = i % 2 == 0 ? -1f : 1f;
                float z = 38f - (i / 2) * 17f;
                Hall(g.transform, c + new Vector3(side * 24f, 0, z), side < 0 ? 90 : -90, 13f, 10f, 5f, 2, shops[i]);
            }
            var rnd = new System.Random(23);
            for (int i = 0; i < 22; i++)
            {
                float x = -58f + (float)rnd.NextDouble() * 116f;
                float z = -50f + (float)rnd.NextDouble() * 100f;
                if (Mathf.Abs(x) < 16f || Mathf.Abs(z - 6f) < 13f || z < -28f) continue;
                Hall(g.transform, c + new Vector3(x, 0, z), (float)rnd.NextDouble() * 40f - 20f,
                    8f + (float)rnd.NextDouble() * 4f, 7f, 3.6f, 1, "");
            }
            // 集市摊位 + 田地水井
            for (int i = 0; i < 8; i++)
            {
                var p = c + new Vector3(-30f + i * 8.5f, 0, 20f);
                Build.Box(g.transform, "stall", p + new Vector3(0, 1f, 0), new Vector3(4.6f, 2f, 3f), Build.Wood);
                Build.Box(g.transform, "stallroof", p + new Vector3(0, 2.9f, 0), new Vector3(5.4f, 0.25f, 3.8f),
                    Build.Mat("stallcloth" + i, Color.HSVToRGB(i / 8f, 0.45f, 0.8f)), new Vector3(12, 0, 0));
                Build.Sph(g.transform, "goods", p + new Vector3(-1f, 2.25f, 0), Vector3.one * 0.8f, Build.Red);
                Build.Sph(g.transform, "goods", p + new Vector3(1f, 2.25f, 0.4f), Vector3.one * 0.8f, Build.Gold);
            }
            for (int i = 0; i < 5; i++)
                Build.Box(g.transform, "field", c + new Vector3(-52f + i * 4f, 0.1f, -48f), new Vector3(3.2f, 0.2f, 16f),
                    Build.Mat("field", new Color(0.55f, 0.66f, 0.38f)));
            Build.Cyl(g.transform, "well", c + new Vector3(16, 0.7f, 26), new Vector3(2.6f, 1.4f, 2.6f), InkTex.StoneTex);
            Stele(g.transform, c + new Vector3(12, 0, 40), "stele_capital", "浩然都城，宗门庇护之下，百姓安居。");
            Chest(g.transform, c + new Vector3(-16, 0, -18), "chest_capital", c);
        }

        static void BuildWild(Transform root)
        {
            IslandBase(root, WildCenter, WildRadius, "WildValley");
            var g = new GameObject("Wild"); g.transform.SetParent(root, false); g.transform.position = WildCenter;
            Portal(g.transform, new Vector3(-38, 0, 0), "portal_back", "返回宗门");
            Stele(g.transform, new Vector3(-30, 0, 8), "stele_wild", "秘境幽谷，妖族出没，量力而行。", WildCenter);
            Chest(g.transform, new Vector3(30, 0, -24), "chest_wild", WildCenter);
            for (int i = 0; i < 4; i++)
                HerbPlant(g.transform, new Vector3(-10 + i * 9f, 0, 26 - i * 4f), "herb_wild_" + i, WildCenter);
            var rnd = new System.Random(31);
            for (int i = 0; i < 20; i++)
            {
                float a = (float)rnd.NextDouble() * Mathf.PI * 2f, r = 14f + (float)rnd.NextDouble() * 32f;
                var p = new Vector3(Mathf.Cos(a) * r, 0, Mathf.Sin(a) * r);
                if (i % 3 == 0) Rock(g.transform, p, 1.8f + (float)rnd.NextDouble() * 2.4f);
                else Pine(g.transform, p, 1f + (float)rnd.NextDouble() * 0.9f);
            }
            // 小溪
            Build.Box(g.transform, "stream", new Vector3(0, 0.12f, -8), new Vector3(80f, 0.15f, 4.5f), Build.Water, new Vector3(0, 18, 0));
        }

        public static void HerbPlant(Transform root, Vector3 localPos, string id, Vector3 worldOffset = default(Vector3))
        {
            var g = new GameObject("Herb"); g.transform.SetParent(root, false); g.transform.localPosition = localPos;
            for (int i = 0; i < 6; i++)
            {
                float a = i / 6f * Mathf.PI * 2f;
                Build.Cone(g.transform, "leaf", new Vector3(Mathf.Cos(a) * 0.45f, 0.55f, Mathf.Sin(a) * 0.45f),
                    new Vector3(0.55f, 1.3f, 0.55f), Build.Mat("herbleaf", new Color(0.35f, 0.75f, 0.45f), 1f, true),
                    new Vector3(Mathf.Sin(a) * 28f, 0, -Mathf.Cos(a) * 28f));
            }
            Build.Sph(g.transform, "herbglow", new Vector3(0, 1.05f, 0), Vector3.one * 0.5f, Build.CyanGlow);
            if (Game.I != null) Game.I.AddInteractable(new Interactable(id, "采集灵草", worldOffset + localPos));
        }
        public static void Chest(Transform root, Vector3 localPos, string id, Vector3 worldOffset = default(Vector3))
        {
            var g = new GameObject("Chest"); g.transform.SetParent(root, false); g.transform.localPosition = localPos;
            Build.Box(g.transform, "chestbody", new Vector3(0, 0.65f, 0), new Vector3(2.2f, 1.3f, 1.5f), Build.WoodRed);
            Build.Cyl(g.transform, "chestlid", new Vector3(0, 1.3f, 0), new Vector3(2.2f, 1.5f, 1.5f), Build.Wood, new Vector3(0, 0, 90));
            Build.Box(g.transform, "chestband", new Vector3(0, 0.9f, 0.78f), new Vector3(0.45f, 1.5f, 0.1f), Build.Gold);
            Build.Sph(g.transform, "chestlock", new Vector3(0, 1.15f, 0.85f), Vector3.one * 0.42f, Build.Gold);
            if (Game.I != null) Game.I.AddInteractable(new Interactable(id, "开启宝箱", worldOffset + localPos));
        }
        public static void Stele(Transform root, Vector3 localPos, string id, string text, Vector3 worldOffset = default(Vector3))
        {
            var g = new GameObject("Stele"); g.transform.SetParent(root, false); g.transform.localPosition = localPos;
            Build.Box(g.transform, "stelebase", new Vector3(0, 0.4f, 0), new Vector3(2.6f, 0.8f, 1.4f), InkTex.StoneTex);
            Build.Box(g.transform, "stelebody", new Vector3(0, 2.3f, 0), new Vector3(1.9f, 3.6f, 0.55f), InkTex.StoneTex);
            Build.Cyl(g.transform, "steletop", new Vector3(0, 4.1f, 0), new Vector3(1.9f, 0.55f, 0.55f), InkTex.StoneTex, new Vector3(90, 0, 0));
            if (Game.I != null)
            {
                Game.I.AddInteractable(new Interactable(id, "阅读石碑", worldOffset + localPos));
                Game.I.SteleTexts[id] = text;
            }
        }
        public static void Portal(Transform root, Vector3 localPos, string id, string label)
        {
            var g = new GameObject("Portal"); g.transform.SetParent(root, false); g.transform.localPosition = localPos;
            for (int i = 0; i < 20; i++)
            {
                float a = i / 20f * Mathf.PI * 2f;
                Build.Sph(g.transform, "portalbead", new Vector3(Mathf.Cos(a) * 2.6f, 3f + Mathf.Sin(a) * 3f, 0),
                    Vector3.one * 0.55f, Build.CyanGlow);
            }
            var disc = Build.Cyl(g.transform, "portaldisc", new Vector3(0, 3f, 0), new Vector3(4.8f, 0.15f, 4.8f),
                Build.Mat("portaldisc", new Color(0.45f, 0.80f, 0.85f), 0.35f, true), new Vector3(90, 0, 0));
            Build.Label(g.transform, label, new Vector3(0, 7.2f, 0), 1.6f, new Color(0.20f, 0.45f, 0.48f));
            g.AddComponent<Spin>().Axis = Vector3.forward; g.GetComponent<Spin>().Speed = 14f;
            if (Game.I != null)
            {
                Vector3 world = localPos;
                if (id == "portal_back") world = WildCenter + localPos;
                Game.I.AddInteractable(new Interactable(id, label, world) { Radius = 4f });
            }
        }

        static void SpawnPeople(Transform root)
        {
            var game = Game.I; if (game == null) return;
            // 玄衡长老（任务）+ 六峰练气八层长老
            game.SpawnNpc(root, "玄衡长老", new Vector3(9, 0, 16), NpcMode.Stand, 7, true, "elder_main");
            foreach (var pk in Peaks)
            {
                Vector3 toMain = (MainCenter - pk.Center); toMain.y = 0; toMain.Normalize();
                game.SpawnNpc(root, pk.Elder, pk.Center + toMain * 8f + new Vector3(0, 0, 0), NpcMode.Stand, 7, true, "elder_" + pk.Theme);
                game.SpawnNpc(root, pk.Name + "弟子", pk.Center + toMain * 13f + Vector3.Cross(Vector3.up, toMain) * 5f, NpcMode.Meditate, 3, false, "");
            }
            // 弟子：扫地4 / 对打6 / 交流4 / 盘坐6（+六峰6 = 26）
            for (int i = 0; i < 4; i++) game.SpawnNpc(root, "扫地弟子", new Vector3(-12 + i * 8f, 0, 24 - (i % 2) * 9f), NpcMode.Sweep, 2, false, "");
            for (int i = 0; i < 3; i++)
            {
                var c = new Vector3(26f, 0, -2f + i * 7f);
                game.SpawnNpc(root, "切磋弟子", c + new Vector3(-1.6f, 0, 0), NpcMode.Spar, 4, false, "", 90f);
                game.SpawnNpc(root, "切磋弟子", c + new Vector3(1.6f, 0, 0), NpcMode.Spar, 4, false, "", -90f);
            }
            for (int i = 0; i < 4; i++) game.SpawnNpc(root, "交流弟子", new Vector3(-20 + (i % 2) * 3f, 0, 8 + (i / 2) * 3.4f), NpcMode.Chat, 3, false, "", i * 90f);
            for (int i = 0; i < 6; i++) game.SpawnNpc(root, "修炼弟子", new Vector3(-8.5f + i * 3.4f, 0, -20f), NpcMode.Meditate, 3, false, "");
            // 药童（护送任务）
            game.SpawnNpc(root, "药童", new Vector3(-38, 0, 26), NpcMode.Stand, 1, false, "herbchild");
            // 都城百姓21：逛街/聊天/摆摊/种田/守门
            var rnd = new System.Random(41);
            for (int i = 0; i < 21; i++)
            {
                Vector3 p; NpcMode mode;
                if (i < 8) { p = CapitalCenter + new Vector3((float)rnd.NextDouble() * 8f - 4f, 0, -34f + i * 10f); mode = NpcMode.Wander; }
                else if (i < 12) { p = CapitalCenter + new Vector3(-26f + (i - 8) * 8.5f, 0, 17.5f); mode = NpcMode.Stand; }
                else if (i < 16) { p = CapitalCenter + new Vector3(-46f + (i - 12) * 5f, 0, -48f); mode = NpcMode.Sweep; }
                else if (i < 19) { p = CapitalCenter + new Vector3(14f + (i - 16) * 3f, 0, 24f); mode = NpcMode.Chat; }
                else { p = CapitalCenter + new Vector3(i == 19 ? -6f : 6f, 0, 54f); mode = NpcMode.Stand; }
                game.SpawnNpc(root, i >= 19 ? "守门兵士" : "百姓", p, mode, 0, false, "");
            }
        }
    }

    public class CloudDrift : MonoBehaviour
    {
        public float Speed = 0.8f;
        void Update()
        {
            transform.position += Vector3.right * Speed * Time.deltaTime;
            if (transform.position.x > 380f) transform.position = new Vector3(-380f, transform.position.y, transform.position.z);
        }
    }
    public class Spin : MonoBehaviour
    {
        public Vector3 Axis = Vector3.up; public float Speed = 30f;
        void Update() { transform.Rotate(Axis, Speed * Time.deltaTime, Space.Self); }
    }
    public class Crane : MonoBehaviour
    {
        public float Radius = 80f, Height = 30f, Phase = 0f, Speed = 0.1f;
        Transform _wl, _wr;
        void Start() { _wl = transform.Find("WingL"); _wr = transform.Find("WingR"); }
        void Update()
        {
            float t = Time.time * Speed + Phase;
            var p = new Vector3(Mathf.Cos(t) * Radius, Height + Mathf.Sin(Time.time * 0.7f + Phase) * 1.6f, Mathf.Sin(t) * Radius);
            var next = new Vector3(Mathf.Cos(t + 0.02f) * Radius, p.y, Mathf.Sin(t + 0.02f) * Radius);
            transform.position = p;
            transform.rotation = Quaternion.LookRotation(next - p);
            float flap = Mathf.Sin(Time.time * 5.2f + Phase * 3f) * 32f;
            if (_wl) _wl.localRotation = Quaternion.Euler(0, 0, flap);
            if (_wr) _wr.localRotation = Quaternion.Euler(0, 0, -flap);
        }
    }
}
