using System.Collections;
using UnityEngine;

namespace JianQi
{
    public class FloatText : MonoBehaviour
    {
        float _t; TextMesh _tm;
        public static void Spawn(Vector3 pos, string text, Color color, float size = 1.3f)
        {
            var g = new GameObject("FloatText");
            g.transform.position = pos + Random.insideUnitSphere * 0.4f;
            var tm = Build.Label(g.transform, text, Vector3.zero, size, color);
            var ft = g.AddComponent<FloatText>(); ft._tm = tm;
        }
        void Update()
        {
            _t += Time.deltaTime;
            transform.position += Vector3.up * 2.2f * Time.deltaTime;
            var c = _tm.color; c.a = 1f - _t / 1.1f; _tm.color = c;
            if (_t > 1.1f) Destroy(gameObject);
        }
    }

    /// <summary>技能特效升级：粒子/拖尾/冲击环/破风风痕/虚空裂缝/法相虚影。</summary>
    public static class Fx
    {
        public static void Burst(Vector3 pos, Color color, int count = 26, float speed = 6f, float size = 0.22f, float life = 0.7f, float gravity = 0.35f)
        {
            var g = new GameObject("Particles");
            g.transform.position = pos;
            var ps = g.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.duration = 0.25f; main.loop = false; main.startLifetime = life;
            main.startSpeed = speed; main.startSize = size; main.startColor = color;
            main.gravityModifier = gravity; main.simulationSpace = ParticleSystemSimulationSpace.World;
            var emission = ps.emission; emission.rateOverTime = 0;
            emission.SetBursts(new[] { new ParticleSystem.Burst(0f, (short)count) });
            var shape = ps.shape; shape.shapeType = ParticleSystemShapeType.Sphere; shape.radius = 0.35f;
            var renderer = ps.GetComponent<ParticleSystemRenderer>();
            renderer.material = Build.Mat("particle", color, 0.9f, true);
            ps.Play();
            Object.Destroy(g, life + 0.6f);
        }
        public static void Ring(Vector3 pos, Color color, float maxRadius, float dur = 0.55f)
        {
            Game.I.StartCoroutine(RingCo(pos, color, maxRadius, dur));
        }
        static IEnumerator RingCo(Vector3 pos, Color color, float maxRadius, float dur)
        {
            var g = new GameObject("ShockRing");
            g.transform.position = pos + Vector3.up * 0.25f;
            var segs = new GameObject[28];
            for (int i = 0; i < segs.Length; i++)
            {
                float a = i / (float)segs.Length * Mathf.PI * 2f;
                segs[i] = Build.Box(g.transform, "seg", new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)),
                    new Vector3(0.55f, 0.22f, 0.28f), Build.Mat("ring", color, 0.85f, true));
                segs[i].transform.rotation = Quaternion.Euler(0, -a * Mathf.Rad2Deg, 0);
            }
            float t = 0;
            while (t < dur)
            {
                t += Time.deltaTime;
                float r = Mathf.Lerp(0.6f, maxRadius, 1f - Mathf.Pow(1f - t / dur, 2f));
                for (int i = 0; i < segs.Length; i++)
                {
                    float a = i / (float)segs.Length * Mathf.PI * 2f;
                    segs[i].transform.localPosition = new Vector3(Mathf.Cos(a) * r, 0, Mathf.Sin(a) * r);
                }
                yield return null;
            }
            Object.Destroy(g);
        }
        /// <summary>月牙剑气/爪痕/拳罡投射物（带拖尾）。</summary>
        public static void SlashProjectile(Vector3 from, Vector3 dir, Color color, float damage, float speed = 26f, float scale = 1f, Enemy homing = null)
        {
            var g = new GameObject("Slash");
            g.transform.position = from;
            g.transform.rotation = Quaternion.LookRotation(dir);
            for (int i = 0; i < 5; i++)
            {
                float a = (i - 2) * 0.32f;
                Build.Box(g.transform, "arc", new Vector3(Mathf.Sin(a) * 0.85f * scale, Mathf.Cos(a) * 0.85f * scale - 0.4f * scale, 0),
                    new Vector3(0.34f * scale, 0.62f * scale, 0.10f), Build.Mat("slash", color, 0.88f, true),
                    new Vector3(0, 0, -a * Mathf.Rad2Deg));
            }
            var trail = g.AddComponent<TrailRenderer>();
            trail.time = 0.28f; trail.startWidth = 0.85f * scale; trail.endWidth = 0f;
            trail.material = Build.Mat("trail", color, 0.65f, true);
            var pr = g.AddComponent<Projectile>();
            pr.Vel = dir.normalized * speed; pr.Damage = damage; pr.Homing = homing; pr.Pierce = scale > 1.4f;
        }
        public static GameObject MiniSword(Transform parent, Vector3 pos, float scale = 1f, Color? glow = null)
        {
            var g = new GameObject("MiniSword");
            if (parent) g.transform.SetParent(parent, false);
            g.transform.localPosition = pos;
            Build.Box(g.transform, "blade", new Vector3(0, 0, 0.55f * scale), new Vector3(0.13f * scale, 0.05f, 1.25f * scale),
                Build.Mat("blade", new Color(0.85f, 0.90f, 0.92f), 1f, true));
            Build.Cone(g.transform, "tip", new Vector3(0, 0, 1.32f * scale), new Vector3(0.13f * scale, 0.32f * scale, 0.05f),
                Build.Mat("blade", new Color(0.85f, 0.90f, 0.92f), 1f, true), new Vector3(90, 0, 0));
            Build.Box(g.transform, "guard", new Vector3(0, 0, -0.12f * scale), new Vector3(0.42f * scale, 0.09f, 0.16f * scale), Build.Gold);
            Build.Cyl(g.transform, "handle", new Vector3(0, 0, -0.38f * scale), new Vector3(0.10f * scale, 0.42f * scale, 0.10f * scale), Build.Wood, new Vector3(90, 0, 0));
            if (glow.HasValue)
            {
                var trail = g.AddComponent<TrailRenderer>();
                trail.time = 0.3f; trail.startWidth = 0.4f * scale; trail.endWidth = 0f;
                trail.material = Build.Mat("swordtrail", glow.Value, 0.7f, true);
            }
            return g;
        }
        /// <summary>撕裂虚空裂缝：黑紫锯齿裂口+紫电边缘+空间碎片（不是普通门）。</summary>
        public static GameObject VoidTear(Vector3 pos, float yaw, float scale = 1f)
        {
            var g = new GameObject("VoidTear");
            g.transform.position = pos;
            g.transform.rotation = Quaternion.Euler(0, yaw, 0);
            var rnd = new System.Random((int)(pos.x * 10 + pos.z));
            for (int i = 0; i < 9; i++)
            {
                float t = i / 8f;
                float y = Mathf.Lerp(-2.6f, 2.6f, t) * scale;
                float w = Mathf.Sin(t * Mathf.PI) * 1.15f * scale + 0.12f;
                float jag = ((float)rnd.NextDouble() - 0.5f) * 0.5f * scale;
                Build.Box(g.transform, "voidcore", new Vector3(jag, y, 0), new Vector3(w, 0.72f * scale, 0.10f), Build.VoidMat,
                    new Vector3(0, 0, ((float)rnd.NextDouble() - 0.5f) * 36f));
                Build.Box(g.transform, "voidedgeL", new Vector3(jag - w * 0.55f, y, 0.04f), new Vector3(0.13f * scale, 0.78f * scale, 0.08f), Build.PurpleGlow,
                    new Vector3(0, 0, ((float)rnd.NextDouble() - 0.5f) * 50f));
                Build.Box(g.transform, "voidedgeR", new Vector3(jag + w * 0.55f, y, 0.04f), new Vector3(0.13f * scale, 0.78f * scale, 0.08f), Build.PurpleGlow,
                    new Vector3(0, 0, ((float)rnd.NextDouble() - 0.5f) * 50f));
            }
            for (int i = 0; i < 12; i++)
            {
                var shard = Build.Box(g.transform, "shard",
                    new Vector3(((float)rnd.NextDouble() - 0.5f) * 3.4f * scale, ((float)rnd.NextDouble() - 0.5f) * 5.4f * scale, ((float)rnd.NextDouble() - 0.5f) * 0.8f),
                    Vector3.one * (0.16f + (float)rnd.NextDouble() * 0.3f) * scale, Build.PurpleGlow,
                    new Vector3((float)rnd.NextDouble() * 90f, (float)rnd.NextDouble() * 90f, 0));
                shard.AddComponent<Spin>().Speed = 90f + i * 17f;
            }
            Burst(pos, new Color(0.62f, 0.35f, 1f), 30, 5f, 0.2f, 0.8f, -0.1f);
            return g;
        }
        public static void Lightning(Vector3 pos, float height = 42f)
        {
            Game.I.StartCoroutine(LightningCo(pos, height));
        }
        static IEnumerator LightningCo(Vector3 pos, float height)
        {
            var g = new GameObject("Lightning");
            var rnd = new System.Random((int)(pos.x * 31 + pos.z * 17 + Time.time * 100));
            Vector3 p = pos + Vector3.up * height;
            int segs = 12;
            for (int i = 0; i < segs; i++)
            {
                Vector3 next = pos + new Vector3(((float)rnd.NextDouble() - 0.5f) * (segs - i) * 0.55f,
                    height * (1f - (i + 1f) / segs), ((float)rnd.NextDouble() - 0.5f) * (segs - i) * 0.55f);
                if (i == segs - 1) next = pos;
                var seg = Build.Cyl(g.transform, "bolt", (p + next) / 2f,
                    new Vector3(0.34f, Vector3.Distance(p, next), 0.34f),
                    Build.Mat("bolt", new Color(0.75f, 0.88f, 1f), 0.95f, true));
                seg.transform.rotation = Quaternion.FromToRotation(Vector3.up, (next - p).normalized);
                p = next;
            }
            Burst(pos + Vector3.up * 0.5f, new Color(0.75f, 0.88f, 1f), 42, 9f, 0.26f, 0.8f);
            Ring(pos, new Color(0.65f, 0.82f, 1f), 5.5f, 0.45f);
            yield return new WaitForSeconds(0.22f);
            Object.Destroy(g);
        }
    }

    /// <summary>化神法相虚影：背后巨大半透明虚影，自动攻击/放神通，无敌跟随，召唤威压。</summary>
    public class Faxiang : MonoBehaviour
    {
        float _atkCd;
        Transform _armR, _armL;
        void Awake()
        {
            var robe = Build.Mat("faxiang", new Color(0.55f, 0.85f, 0.80f), 0.34f, true);
            var gold = Build.Mat("faxianggold", new Color(0.95f, 0.78f, 0.35f), 0.55f, true);
            Build.Cone(transform, "robe", new Vector3(0, 3.4f, 0), new Vector3(5.2f, 7.2f, 5.2f), robe);
            Build.Capsule(transform, "chest", new Vector3(0, 7.6f, 0), new Vector3(3.4f, 4.4f, 2.6f), robe);
            Build.Cyl(transform, "belt", new Vector3(0, 6.1f, 0), new Vector3(3.1f, 0.7f, 2.4f), gold);
            Build.Sph(transform, "head", new Vector3(0, 10.6f, 0), new Vector3(1.9f, 2.3f, 1.9f), robe);
            Build.Sph(transform, "bun", new Vector3(0, 12.1f, -0.4f), Vector3.one * 1.1f, robe);
            Build.Sph(transform, "eyeL", new Vector3(-0.45f, 10.8f, 0.9f), Vector3.one * 0.22f, gold);
            Build.Sph(transform, "eyeR", new Vector3(0.45f, 10.8f, 0.9f), Vector3.one * 0.22f, gold);
            // 双重光环
            for (int ring = 0; ring < 2; ring++)
            {
                var halo = new GameObject("Halo"); halo.transform.SetParent(transform, false);
                halo.transform.localPosition = new Vector3(0, 10.6f, -0.8f);
                float r = 2.6f + ring * 0.85f;
                for (int i = 0; i < 24; i++)
                {
                    float a = i / 24f * Mathf.PI * 2f;
                    Build.Box(halo.transform, "haloseg", new Vector3(Mathf.Cos(a) * r, Mathf.Sin(a) * r, 0),
                        new Vector3(0.5f, 0.28f, 0.14f), gold);
                }
                halo.AddComponent<Spin>().Axis = Vector3.forward;
                halo.GetComponent<Spin>().Speed = ring == 0 ? 26f : -18f;
            }
            _armL = FaxiangArm(-2.5f, robe, gold);
            _armR = FaxiangArm(2.5f, robe, gold);
            var sword = Fx.MiniSword(_armR, new Vector3(0, -4.6f, 0.6f), 4.2f, new Color(0.55f, 0.9f, 0.85f));
            sword.transform.localRotation = Quaternion.Euler(115, 0, 0);
            for (int i = 0; i < 4; i++)
            {
                var ribbon = Build.Box(transform, "ribbon", new Vector3(-1.8f + i * 1.2f, 5.2f, -1.7f),
                    new Vector3(0.55f, 5.6f, 0.12f), gold, new Vector3(16, 0, (i - 1.5f) * 7f));
            }
            Fx.Burst(transform.position + Vector3.up * 6f, new Color(0.55f, 0.9f, 0.85f), 60, 10f, 0.34f, 1.1f, -0.15f);
            Fx.Ring(transform.position, new Color(0.95f, 0.78f, 0.35f), 13f, 0.8f);
        }
        Transform FaxiangArm(float x, Material robe, Material gold)
        {
            var pivot = new GameObject("FaxiangArm").transform;
            pivot.SetParent(transform, false);
            pivot.localPosition = new Vector3(x, 9.2f, 0);
            Build.Cone(pivot, "sleeve", new Vector3(0, -1.8f, 0), new Vector3(2.5f, 4.2f, 2.5f), robe, new Vector3(180, 0, 0));
            Build.Capsule(pivot, "forearm", new Vector3(0, -3.8f, 0.3f), new Vector3(1.0f, 2.8f, 1.0f), robe);
            Build.Sph(pivot, "hand", new Vector3(0, -5.3f, 0.5f), Vector3.one * 0.95f, robe);
            Build.Cyl(pivot, "cuff", new Vector3(0, -4.7f, 0.4f), new Vector3(1.35f, 0.6f, 1.35f), gold);
            return pivot;
        }
        void Update()
        {
            var g = Game.I; if (g == null) return;
            float dt = Time.deltaTime;
            Vector3 want = g.Player.transform.position - g.Player.transform.forward * 3.4f;
            want.y = g.Player.transform.position.y + Mathf.Sin(Time.time * 1.6f) * 0.35f;
            transform.position = Vector3.Lerp(transform.position, want, 1f - Mathf.Exp(-dt * 4.5f));
            transform.rotation = Quaternion.Slerp(transform.rotation, g.Player.transform.rotation, 1f - Mathf.Exp(-dt * 5f));
            float sway = Mathf.Sin(Time.time * 1.8f) * 7f;
            _armL.localRotation = Quaternion.Euler(sway, 0, 14f);
            _atkCd -= dt;
            var target = g.NearestEnemy(transform.position, 24f);
            if (target != null && _atkCd <= 0)
            {
                _atkCd = 1.55f;
                StartCoroutine(Swing(target));
            }
            else if (_atkCd > 0.9f)
                _armR.localRotation = Quaternion.Euler(Mathf.Lerp(-130f, 35f, 1f - (_atkCd - 0.9f) / 0.65f), 0, -16f);
            else
                _armR.localRotation = Quaternion.Euler(-sway, 0, -14f);
        }
        IEnumerator Swing(Enemy target)
        {
            var g = Game.I;
            g.Audio.Play("skill", 0.9f);
            yield return new WaitForSeconds(0.32f);
            if (target == null) yield break;
            Vector3 from = transform.position + Vector3.up * 8.5f;
            Vector3 dir = (target.transform.position + Vector3.up * 1.3f - from).normalized;
            float dmg = RealmSystem.Attack(g.Data.stage, g.Data.cls) * 2.6f;
            Fx.SlashProjectile(from, dir, new Color(0.55f, 0.95f, 0.88f), dmg, 34f, 2.6f, target);
            // 敌人多或首领时自动范围神通
            int near = 0;
            foreach (var e in g.Enemies) if (Vector3.Distance(e.transform.position, g.Player.transform.position) < 16f) near++;
            if (near >= 3 || target.Boss)
            {
                Fx.Ring(g.Player.transform.position, new Color(0.95f, 0.78f, 0.35f), 15f, 0.7f);
                Fx.Burst(g.Player.transform.position + Vector3.up * 2f, new Color(0.95f, 0.78f, 0.35f), 50, 11f, 0.3f, 0.9f);
                for (int i = g.Enemies.Count - 1; i >= 0; i--)
                {
                    var e = g.Enemies[i];
                    if (Vector3.Distance(e.transform.position, g.Player.transform.position) < 15f)
                        g.DamageEnemy(e, dmg * 0.8f, (e.transform.position - g.Player.transform.position).normalized);
                }
            }
        }
    }

    /// <summary>剑气护体：球盾+金环+八剑环绕，减伤反伤。</summary>
    public class SwordShield : MonoBehaviour
    {
        public float Until;
        GameObject[] _swords = new GameObject[8];
        void Awake()
        {
            var shell = Build.Sph(transform, "shell", new Vector3(0, 1.35f, 0), new Vector3(3.1f, 3.4f, 3.1f),
                Build.Mat("shield", new Color(0.55f, 0.85f, 0.95f), 0.20f, true));
            for (int i = 0; i < 8; i++)
            {
                _swords[i] = Fx.MiniSword(transform, Vector3.zero, 0.85f, new Color(0.55f, 0.85f, 0.95f));
            }
            Fx.Burst(transform.position + Vector3.up * 1.4f, new Color(0.55f, 0.85f, 0.95f), 36, 6f, 0.24f, 0.8f, -0.1f);
        }
        void Update()
        {
            for (int i = 0; i < 8; i++)
            {
                float a = Time.time * 3.4f + i / 8f * Mathf.PI * 2f;
                _swords[i].transform.localPosition = new Vector3(Mathf.Cos(a) * 1.75f, 1.35f + Mathf.Sin(Time.time * 3f + i) * 0.45f, Mathf.Sin(a) * 1.75f);
                _swords[i].transform.localRotation = Quaternion.Euler(0, -a * Mathf.Rad2Deg + 90f, 18f);
            }
            if (Time.time > Until) Destroy(gameObject);
        }
    }
}
