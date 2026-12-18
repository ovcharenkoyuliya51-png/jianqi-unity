using System.Collections.Generic;
using UnityEngine;

namespace JianQi
{
    public enum NpcMode { Stand, Sweep, Spar, Chat, Meditate, Wander }

    /// <summary>精致人物：修长比例、衣袍飘带、发髻发丝、面部、手部、四类别武器各异。
    /// 程序化骨骼动画 + 阻尼平滑：走跑/待机/三段挥砍/施法/翻滚/受击/盘坐/跪伏/飞行。</summary>
    public class Humanoid : MonoBehaviour
    {
        public Transform Hips, Torso, Head, ArmL, ArmR, LegL, LegR, WeaponMount, RibbonL, RibbonR, Skirt;
        public GameObject[] ClassWeapons = new GameObject[4];
        public GameObject Broom;
        public float WalkPhase, AttackTimer, CastTimer, RollTimer, HitTimer, KneelTimer;
        public int Combo;
        public bool Meditating, Flying;
        float _speedSmooth;
        Renderer[] _renderers;
        Color[] _baseColors;

        public static readonly Color[] RobeColors =
        {
            new Color(0.92f, 0.93f, 0.94f), // 剑修白衣
            new Color(0.72f, 0.82f, 0.80f), // 练气者青衣
            new Color(0.30f, 0.16f, 0.20f), // 魔修暗红
            new Color(0.55f, 0.48f, 0.38f), // 武道褐衣
        };
        public static readonly Color[] TrimColors =
        {
            new Color(0.35f, 0.55f, 0.72f), new Color(0.30f, 0.62f, 0.55f),
            new Color(0.80f, 0.20f, 0.20f), new Color(0.85f, 0.65f, 0.30f),
        };

        public static Humanoid Create(Transform parent, string name, int cls, float scale = 1f, bool elder = false, bool citizen = false)
        {
            var root = new GameObject(name);
            if (parent) root.transform.SetParent(parent, false);
            root.transform.localScale = Vector3.one * scale;
            var h = root.AddComponent<Humanoid>();
            Color robe = citizen ? new Color(0.68f, 0.62f, 0.55f) : RobeColors[Mathf.Clamp(cls, 0, 3)];
            if (elder) robe = new Color(0.88f, 0.86f, 0.80f);
            var robeMat = InkTex.Robe(robe, name + cls + elder + citizen);
            var trimMat = Build.Mat("trim" + cls + elder, elder ? Build.Gold.color : TrimColors[Mathf.Clamp(cls, 0, 3)], 1f, elder);

            h.Hips = new GameObject("Hips").transform; h.Hips.SetParent(root.transform, false); h.Hips.localPosition = new Vector3(0, 1.02f, 0);
            // 裙摆（长袍下摆，锥形收分）
            h.Skirt = Build.Cone(h.Hips, "skirt", new Vector3(0, -0.42f, 0), new Vector3(0.95f, 1.15f, 0.95f), robeMat).transform;
            // 腿
            h.LegL = Limb(h.Hips, "LegL", new Vector3(-0.17f, -0.05f, 0), robeMat, true);
            h.LegR = Limb(h.Hips, "LegR", new Vector3(0.17f, -0.05f, 0), robeMat, true);
            // 躯干：收腰长袍
            h.Torso = new GameObject("Torso").transform; h.Torso.SetParent(h.Hips, false); h.Torso.localPosition = new Vector3(0, 0.08f, 0);
            Build.Capsule(h.Torso, "chest", new Vector3(0, 0.42f, 0), new Vector3(0.62f, 0.85f, 0.48f), robeMat);
            Build.Cyl(h.Torso, "belt", new Vector3(0, 0.10f, 0), new Vector3(0.58f, 0.16f, 0.46f), trimMat);
            Build.Box(h.Torso, "collarL", new Vector3(-0.14f, 0.78f, 0.20f), new Vector3(0.30f, 0.42f, 0.08f), trimMat, new Vector3(0, 0, 28));
            Build.Box(h.Torso, "collarR", new Vector3(0.14f, 0.78f, 0.20f), new Vector3(0.30f, 0.42f, 0.08f), trimMat, new Vector3(0, 0, -28));
            Build.Sph(h.Torso, "jade", new Vector3(0.28f, -0.08f, 0.26f), Vector3.one * 0.16f, Build.CyanGlow);
            // 背后飘带
            h.RibbonL = Ribbon(h.Torso, -0.22f, trimMat);
            h.RibbonR = Ribbon(h.Torso, 0.22f, trimMat);
            // 头：面部/发髻/发丝/发簪
            h.Head = new GameObject("Head").transform; h.Head.SetParent(h.Torso, false); h.Head.localPosition = new Vector3(0, 1.02f, 0);
            Build.Sph(h.Head, "face", new Vector3(0, 0.16f, 0), new Vector3(0.46f, 0.54f, 0.46f), Build.Skin);
            Build.Sph(h.Head, "hairtop", new Vector3(0, 0.34f, -0.06f), new Vector3(0.52f, 0.42f, 0.52f), Build.Hair);
            Build.Sph(h.Head, "bun", new Vector3(0, 0.62f, -0.10f), Vector3.one * 0.30f, Build.Hair);
            Build.Cyl(h.Head, "hairpin", new Vector3(0, 0.66f, -0.10f), new Vector3(0.06f, 0.55f, 0.06f), Build.Gold, new Vector3(0, 0, 90));
            Build.Box(h.Head, "hairback", new Vector3(0, -0.12f, -0.24f), new Vector3(0.44f, 0.85f, 0.14f), Build.Hair);
            Build.Box(h.Head, "strandL", new Vector3(-0.24f, 0.02f, 0.14f), new Vector3(0.09f, 0.55f, 0.09f), Build.Hair, new Vector3(0, 0, 5));
            Build.Box(h.Head, "strandR", new Vector3(0.24f, 0.02f, 0.14f), new Vector3(0.09f, 0.55f, 0.09f), Build.Hair, new Vector3(0, 0, -5));
            Build.Sph(h.Head, "eyeL", new Vector3(-0.11f, 0.20f, 0.225f), Vector3.one * 0.055f, Build.Ink);
            Build.Sph(h.Head, "eyeR", new Vector3(0.11f, 0.20f, 0.225f), Vector3.one * 0.055f, Build.Ink);
            if (elder) // 长须
                Build.Cone(h.Head, "beard", new Vector3(0, -0.22f, 0.20f), new Vector3(0.34f, 0.85f, 0.24f), Build.White, new Vector3(180, 0, 0));
            // 手臂（宽袖+手）
            h.ArmL = Arm(h.Torso, "ArmL", -0.42f, robeMat, trimMat);
            h.ArmR = Arm(h.Torso, "ArmR", 0.42f, robeMat, trimMat);
            h.WeaponMount = new GameObject("WeaponMount").transform;
            h.WeaponMount.SetParent(h.ArmR, false); h.WeaponMount.localPosition = new Vector3(0, -0.78f, 0.05f);
            h.BuildWeapons(cls);
            h._renderers = root.GetComponentsInChildren<Renderer>();
            h._baseColors = new Color[h._renderers.Length];
            for (int i = 0; i < h._renderers.Length; i++)
                h._baseColors[i] = h._renderers[i].sharedMaterial != null ? h._renderers[i].sharedMaterial.color : Color.white;
            return h;
        }
        static Transform Limb(Transform parent, string name, Vector3 pos, Material mat, bool leg)
        {
            var pivot = new GameObject(name).transform; pivot.SetParent(parent, false); pivot.localPosition = pos;
            Build.Capsule(pivot, "limb", new Vector3(0, -0.42f, 0), new Vector3(0.26f, 0.75f, 0.26f), mat);
            Build.Box(pivot, "shoe", new Vector3(0, -0.88f, 0.10f), new Vector3(0.24f, 0.14f, 0.42f), Build.Ink);
            return pivot;
        }
        static Transform Arm(Transform parent, string name, float x, Material robe, Material trim)
        {
            var pivot = new GameObject(name).transform; pivot.SetParent(parent, false);
            pivot.localPosition = new Vector3(x, 0.72f, 0);
            Build.Cone(pivot, "sleeve", new Vector3(0, -0.30f, 0), new Vector3(0.55f, 0.85f, 0.55f), robe, new Vector3(180, 0, 0));
            Build.Capsule(pivot, "forearm", new Vector3(0, -0.62f, 0), new Vector3(0.22f, 0.55f, 0.22f), robe);
            Build.Cyl(pivot, "cuff", new Vector3(0, -0.78f, 0), new Vector3(0.30f, 0.16f, 0.30f), trim);
            Build.Sph(pivot, "hand", new Vector3(0, -0.92f, 0.02f), new Vector3(0.20f, 0.26f, 0.20f), Build.Skin);
            return pivot;
        }
        static Transform Ribbon(Transform parent, float x, Material mat)
        {
            var pivot = new GameObject("Ribbon").transform; pivot.SetParent(parent, false);
            pivot.localPosition = new Vector3(x, 0.55f, -0.26f);
            Build.Box(pivot, "ribboncloth", new Vector3(0, -0.55f, -0.10f), new Vector3(0.20f, 1.25f, 0.05f), mat, new Vector3(14, 0, 0));
            return pivot;
        }

        void BuildWeapons(int cls)
        {
            // 0 剑修：长剑+剑鞘（开局只有剑修给剑）
            var sword = new GameObject("Sword"); sword.transform.SetParent(WeaponMount, false);
            sword.transform.localRotation = Quaternion.Euler(90, 0, 0);
            Build.Cyl(sword.transform, "handle", new Vector3(0, 0.05f, 0), new Vector3(0.09f, 0.34f, 0.09f), Build.Wood);
            Build.Box(sword.transform, "guard", new Vector3(0, 0.26f, 0), new Vector3(0.34f, 0.07f, 0.16f), Build.Gold);
            Build.Box(sword.transform, "blade", new Vector3(0, 0.95f, 0), new Vector3(0.11f, 1.35f, 0.035f),
                Build.Mat("blade", new Color(0.85f, 0.90f, 0.92f), 1f, true));
            Build.Cone(sword.transform, "tip", new Vector3(0, 1.72f, 0), new Vector3(0.11f, 0.22f, 0.035f),
                Build.Mat("blade", new Color(0.85f, 0.90f, 0.92f), 1f, true));
            Build.Sph(sword.transform, "tassel", new Vector3(0, -0.20f, 0), Vector3.one * 0.13f, Build.Red);
            ClassWeapons[0] = sword;
            var scabbard = new GameObject("Scabbard"); scabbard.transform.SetParent(Hips, false);
            scabbard.transform.localPosition = new Vector3(-0.38f, 0.05f, -0.12f);
            scabbard.transform.localRotation = Quaternion.Euler(18, 0, 24);
            Build.Cyl(scabbard.transform, "sheath", new Vector3(0, -0.45f, 0), new Vector3(0.13f, 1.15f, 0.13f), Build.Ink);
            // 1 普通练气者：拂尘+背后法印+环绕符纸
            var whisk = new GameObject("Whisk"); whisk.transform.SetParent(WeaponMount, false);
            whisk.transform.localRotation = Quaternion.Euler(70, 0, 0);
            Build.Cyl(whisk.transform, "whiskhandle", new Vector3(0, 0.18f, 0), new Vector3(0.08f, 0.55f, 0.08f), Build.Wood);
            for (int i = 0; i < 7; i++)
            {
                float a = i / 7f * Mathf.PI * 2f;
                Build.Cone(whisk.transform, "strand", new Vector3(Mathf.Cos(a) * 0.13f, 0.85f, Mathf.Sin(a) * 0.13f),
                    new Vector3(0.20f, 1.05f, 0.20f), Build.White, new Vector3(Mathf.Sin(a) * 16f, 0, -Mathf.Cos(a) * 16f));
            }
            ClassWeapons[1] = whisk;
            var seal = new GameObject("Seal"); seal.transform.SetParent(Torso, false);
            seal.transform.localPosition = new Vector3(0, 0.55f, -0.42f);
            for (int i = 0; i < 12; i++)
            {
                float a = i / 12f * Mathf.PI * 2f;
                Build.Box(seal.transform, "sealrune", new Vector3(Mathf.Cos(a) * 0.62f, Mathf.Sin(a) * 0.62f, 0),
                    new Vector3(0.16f, 0.26f, 0.06f), Build.CyanGlow);
            }
            seal.AddComponent<Spin>().Axis = Vector3.forward; seal.GetComponent<Spin>().Speed = 45f;
            ClassWeapons[1] = whisk; // 法印常显于练气者（由 SetClass 控制显隐组）
            _seal = seal;
            // 2 魔修：血刃+背上血幡
            var blood = new GameObject("BloodBlade"); blood.transform.SetParent(WeaponMount, false);
            blood.transform.localRotation = Quaternion.Euler(90, 0, 0);
            Build.Cyl(blood.transform, "bhandle", new Vector3(0, 0.05f, 0), new Vector3(0.10f, 0.36f, 0.10f), Build.Ink);
            Build.Box(blood.transform, "bblade1", new Vector3(0, 0.70f, 0), new Vector3(0.16f, 0.95f, 0.05f), Build.Red, new Vector3(0, 0, 7));
            Build.Box(blood.transform, "bblade2", new Vector3(0.14f, 1.30f, 0), new Vector3(0.14f, 0.55f, 0.05f), Build.Red, new Vector3(0, 0, 26));
            ClassWeapons[2] = blood;
            var banner = new GameObject("BloodBanner"); banner.transform.SetParent(Torso, false);
            banner.transform.localPosition = new Vector3(0.30f, 0.55f, -0.34f);
            banner.transform.localRotation = Quaternion.Euler(0, 0, -12);
            Build.Cyl(banner.transform, "bpole", new Vector3(0, 0.45f, 0), new Vector3(0.07f, 1.9f, 0.07f), Build.Ink);
            Build.Box(banner.transform, "bcloth", new Vector3(0.34f, 0.85f, 0), new Vector3(0.62f, 1.05f, 0.05f),
                Build.Mat("bloodcloth", new Color(0.45f, 0.10f, 0.14f)));
            _banner = banner;
            // 3 武道：双拳拳套+护臂
            var fist = new GameObject("FistR"); fist.transform.SetParent(WeaponMount, false);
            Build.Sph(fist.transform, "gauntlet", new Vector3(0, -0.05f, 0.05f), new Vector3(0.34f, 0.36f, 0.38f),
                Build.Mat("iron", new Color(0.45f, 0.48f, 0.52f), 1f, true));
            for (int i = 0; i < 4; i++)
                Build.Sph(fist.transform, "knuckle", new Vector3(-0.12f + i * 0.08f, -0.08f, 0.24f), Vector3.one * 0.11f, Build.Gold);
            ClassWeapons[3] = fist;
            var fistL = new GameObject("FistL"); fistL.transform.SetParent(ArmL, false);
            fistL.transform.localPosition = new Vector3(0, -0.92f, 0.05f);
            Build.Sph(fistL.transform, "gauntlet", Vector3.zero, new Vector3(0.34f, 0.36f, 0.38f),
                Build.Mat("iron", new Color(0.45f, 0.48f, 0.52f), 1f, true));
            _fistL = fistL;
            // 扫帚（扫地弟子）
            Broom = new GameObject("Broom"); Broom.transform.SetParent(WeaponMount, false);
            Broom.transform.localRotation = Quaternion.Euler(55, 0, 0);
            Build.Cyl(Broom.transform, "broompole", new Vector3(0, 0.4f, 0), new Vector3(0.07f, 1.5f, 0.07f), Build.Wood);
            Build.Cone(Broom.transform, "broomhead", new Vector3(0, 1.35f, 0), new Vector3(0.55f, 0.85f, 0.55f),
                Build.Mat("straw", new Color(0.78f, 0.68f, 0.42f)));
            Broom.SetActive(false);
            SetClass(cls);
        }
        GameObject _seal, _banner, _fistL;
        public void SetClass(int cls)
        {
            for (int i = 0; i < 4; i++) if (ClassWeapons[i]) ClassWeapons[i].SetActive(i == cls);
            if (_seal) _seal.SetActive(cls == 1);
            if (_banner) _banner.SetActive(cls == 2);
            if (_fistL) _fistL.SetActive(cls == 3);
        }

        public void PlayAttack(int combo) { Combo = combo; AttackTimer = 0.34f; }
        public void PlayCast() { CastTimer = 0.55f; }
        public void PlayRoll() { RollTimer = 0.42f; }
        public void PlayHit() { HitTimer = 0.22f; }
        public void Kneel(float dur) { KneelTimer = Mathf.Max(KneelTimer, dur); }

        /// <summary>每帧动画：speed 为移动速度，全部姿态阻尼平滑过渡。</summary>
        public void Animate(float speed, float dt)
        {
            _speedSmooth = Mathf.Lerp(_speedSmooth, speed, dt * 8f);
            WalkPhase += dt * (2.2f + _speedSmooth * 1.55f);
            float run = Mathf.Clamp01(_speedSmooth / 7f);
            float swing = Mathf.Sin(WalkPhase) * (14f + run * 42f) * Mathf.Clamp01(_speedSmooth);
            float bob = Mathf.Abs(Mathf.Sin(WalkPhase)) * 0.09f * Mathf.Clamp01(_speedSmooth);
            float breathe = Mathf.Sin(Time.time * 1.7f) * 1.6f;

            Vector3 hipsPos = new Vector3(0, 1.02f + bob, 0);
            Quaternion hipsRot = Quaternion.Euler(run * 9f, Mathf.Sin(WalkPhase) * 5f * Mathf.Clamp01(_speedSmooth), 0);
            Quaternion armL = Quaternion.Euler(-swing + breathe, 0, 9f);
            Quaternion armR = Quaternion.Euler(swing - breathe, 0, -9f);
            Quaternion legL = Quaternion.Euler(swing * 0.9f, 0, 0);
            Quaternion legR = Quaternion.Euler(-swing * 0.9f, 0, 0);
            Quaternion torso = Quaternion.Euler(run * 7f + breathe * 0.4f, Mathf.Sin(WalkPhase) * -6f * Mathf.Clamp01(_speedSmooth), 0);
            Quaternion head = Quaternion.Euler(-run * 5f, Mathf.Sin(Time.time * 0.6f) * 4f, 0);

            if (Flying)
            {
                hipsPos.y += 0.15f + Mathf.Sin(Time.time * 2f) * 0.06f;
                legL = Quaternion.Euler(6, 0, 3); legR = Quaternion.Euler(-4, 0, -3);
                armL = Quaternion.Euler(-18, 0, 38); armR = Quaternion.Euler(-18, 0, -38);
                torso = Quaternion.Euler(6, 0, 0);
            }
            if (Meditating)
            {
                hipsPos = new Vector3(0, 0.52f + Mathf.Sin(Time.time * 1.4f) * 0.03f, 0);
                legL = Quaternion.Euler(-78, 38, 0); legR = Quaternion.Euler(-78, -38, 0);
                armL = Quaternion.Euler(-32, 0, 26); armR = Quaternion.Euler(-32, 0, -26);
                torso = Quaternion.Euler(3 + Mathf.Sin(Time.time * 1.4f) * 1.5f, 0, 0);
                head = Quaternion.Euler(10, 0, 0);
            }
            if (KneelTimer > 0)
            {
                KneelTimer -= dt;
                hipsPos = new Vector3(0, 0.55f, 0);
                hipsRot = Quaternion.Euler(24, 0, 0);
                legL = Quaternion.Euler(-95, 0, 0); legR = Quaternion.Euler(-95, 0, 0);
                armL = Quaternion.Euler(-58, 0, 12); armR = Quaternion.Euler(-58, 0, -12);
                torso = Quaternion.Euler(38, 0, 0); head = Quaternion.Euler(30, 0, 0);
            }
            if (AttackTimer > 0)
            {
                AttackTimer -= dt;
                float t = 1f - Mathf.Clamp01(AttackTimer / 0.34f);
                float ease = 1f - Mathf.Pow(1f - t, 3f); // easeOutCubic 丝滑
                float arc = Mathf.Sin(ease * Mathf.PI);
                if (Combo == 0) { armR = Quaternion.Euler(Mathf.Lerp(60, -150, ease), -30 * arc, -20); torso = Quaternion.Euler(8, Mathf.Lerp(-38, 42, ease), 0); }
                else if (Combo == 1) { armR = Quaternion.Euler(Mathf.Lerp(-150, 40, ease), 30 * arc, 25); torso = Quaternion.Euler(10, Mathf.Lerp(42, -40, ease), 0); armL = Quaternion.Euler(-70 * arc, 0, 40); }
                else { armR = Quaternion.Euler(Mathf.Lerp(-170, -20, ease), 0, 0); torso = Quaternion.Euler(Mathf.Lerp(-8, 34, ease), 0, 0); hipsPos.z += arc * 0.22f; }
            }
            if (CastTimer > 0)
            {
                CastTimer -= dt;
                float t = 1f - Mathf.Clamp01(CastTimer / 0.55f);
                float arc = Mathf.Sin(Mathf.Clamp01(t) * Mathf.PI);
                armL = Quaternion.Euler(-150 * arc, 0, 30 * arc);
                armR = Quaternion.Euler(-150 * arc, 0, -30 * arc);
                torso = Quaternion.Euler(-10 * arc, 0, 0);
                hipsPos.y += arc * 0.18f;
            }
            if (RollTimer > 0)
            {
                RollTimer -= dt;
                float t = 1f - Mathf.Clamp01(RollTimer / 0.42f);
                hipsRot = Quaternion.Euler(t * 360f, 0, 0);
                hipsPos.y = 0.72f;
                armL = Quaternion.Euler(-110, 0, 20); armR = Quaternion.Euler(-110, 0, -20);
                legL = Quaternion.Euler(-90, 0, 0); legR = Quaternion.Euler(-70, 0, 0);
            }
            if (HitTimer > 0)
            {
                HitTimer -= dt;
                torso = Quaternion.Euler(-16, 0, 8);
                head = Quaternion.Euler(-14, 0, 0);
            }
            float k = 1f - Mathf.Exp(-dt * 14f); // 阻尼
            Hips.localPosition = Vector3.Lerp(Hips.localPosition, hipsPos, k);
            Hips.localRotation = Quaternion.Slerp(Hips.localRotation, hipsRot, k);
            Torso.localRotation = Quaternion.Slerp(Torso.localRotation, torso, k);
            Head.localRotation = Quaternion.Slerp(Head.localRotation, head, k);
            ArmL.localRotation = Quaternion.Slerp(ArmL.localRotation, armL, k);
            ArmR.localRotation = Quaternion.Slerp(ArmR.localRotation, armR, k);
            LegL.localRotation = Quaternion.Slerp(LegL.localRotation, legL, k);
            LegR.localRotation = Quaternion.Slerp(LegR.localRotation, legR, k);
            float ribbonSway = Mathf.Sin(Time.time * 2.6f + WalkPhase * 0.4f) * (6f + run * 16f);
            RibbonL.localRotation = Quaternion.Euler(ribbonSway, 0, 7f + ribbonSway * 0.4f);
            RibbonR.localRotation = Quaternion.Euler(-ribbonSway, 0, -7f - ribbonSway * 0.4f);
            Skirt.localRotation = Quaternion.Euler(Mathf.Sin(WalkPhase) * 3f * Mathf.Clamp01(_speedSmooth), 0, Mathf.Cos(WalkPhase) * 3f * Mathf.Clamp01(_speedSmooth));
        }
    }

    public class ThirdPersonCamera : MonoBehaviour
    {
        public Transform Target;
        public float Yaw = 180f, Pitch = 24f, Distance = 11.5f;
        public float Shake;
        Vector3 _posSmooth;
        void LateUpdate()
        {
            if (!Target) return;
            Yaw += Hud.LookDelta.x * 0.22f;
            Pitch = Mathf.Clamp(Pitch - Hud.LookDelta.y * 0.16f, 4f, 62f);
            Hud.LookDelta = Vector2.zero;
            float scroll = Input.GetAxis("Mouse ScrollWheel");
            if (Mathf.Abs(scroll) > 0.01f) Distance = Mathf.Clamp(Distance - scroll * 6f, 6f, 20f);
            Quaternion rot = Quaternion.Euler(Pitch, Yaw, 0);
            Vector3 want = Target.position + Vector3.up * 2.1f - rot * Vector3.forward * Distance;
            float ground = World.GroundHeight(want) + 0.7f;
            if (want.y < ground) want.y = ground;
            if (_posSmooth == Vector3.zero) _posSmooth = want;
            _posSmooth = Vector3.Lerp(_posSmooth, want, 1f - Mathf.Exp(-Time.deltaTime * 9f));
            Vector3 pos = _posSmooth;
            if (Shake > 0.001f)
            {
                pos += Random.insideUnitSphere * Shake;
                Shake = Mathf.Lerp(Shake, 0f, Time.deltaTime * 6f);
            }
            transform.position = pos;
            transform.LookAt(Target.position + Vector3.up * 2.0f);
        }
    }

    public class PlayerController : MonoBehaviour
    {
        public Humanoid Body;
        public float FlyHeight; // 0=地面
        public int FlyMode; // 0无 1御剑 2凌空
        public bool Meditating;
        Vector3 _vel;
        float _attackCd, _rollCd;
        public float RollIframes;
        GameObject _flySword, _hoverRing;
        GameObject[] _talismans = new GameObject[5];

        void Start()
        {
            // 御剑飞剑（脚下巨剑）
            _flySword = new GameObject("FlySword"); _flySword.transform.SetParent(transform, false);
            _flySword.transform.localPosition = new Vector3(0, 0.18f, 0.3f);
            Build.Box(_flySword.transform, "flyblade", new Vector3(0, 0, 0.7f), new Vector3(0.55f, 0.10f, 3.4f),
                Build.Mat("blade", new Color(0.85f, 0.90f, 0.92f), 1f, true));
            Build.Cone(_flySword.transform, "flytip", new Vector3(0, 0, 2.7f), new Vector3(0.55f, 0.9f, 0.10f),
                Build.Mat("blade", new Color(0.85f, 0.90f, 0.92f), 1f, true), new Vector3(90, 0, 0));
            Build.Box(_flySword.transform, "flyguard", new Vector3(0, 0, -0.9f), new Vector3(1.1f, 0.16f, 0.3f), Build.Gold);
            Build.Cyl(_flySword.transform, "flyhandle", new Vector3(0, 0, -1.45f), new Vector3(0.16f, 0.8f, 0.16f), Build.Wood, new Vector3(90, 0, 0));
            var trail = _flySword.AddComponent<TrailRenderer>();
            trail.time = 0.45f; trail.startWidth = 0.7f; trail.endWidth = 0f;
            trail.material = Build.CyanGlow;
            _flySword.SetActive(false);
            _hoverRing = new GameObject("HoverRing"); _hoverRing.transform.SetParent(transform, false);
            _hoverRing.transform.localPosition = new Vector3(0, 0.15f, 0);
            for (int i = 0; i < 16; i++)
            {
                float a = i / 16f * Mathf.PI * 2f;
                Build.Box(_hoverRing.transform, "ringrune", new Vector3(Mathf.Cos(a) * 1.15f, 0, Mathf.Sin(a) * 1.15f),
                    new Vector3(0.28f, 0.08f, 0.16f), Build.Gold);
            }
            _hoverRing.AddComponent<Spin>().Speed = 70f;
            _hoverRing.SetActive(false);
            for (int i = 0; i < 5; i++)
            {
                _talismans[i] = Build.Box(transform, "Talisman", Vector3.zero, new Vector3(0.34f, 0.62f, 0.04f),
                    Build.Mat("talismanpaper", new Color(0.95f, 0.85f, 0.55f), 1f, true));
                _talismans[i].SetActive(false);
            }
        }
        public void RefreshClassVisuals()
        {
            Body.SetClass(Game.I.Data.cls);
            for (int i = 0; i < 5; i++) _talismans[i].SetActive(Game.I.Data.cls == 1);
            if (FlyMode == 1 && Game.I.Data.cls != 0) SetFlyMode(0);
        }
        public void SetFlyMode(int mode)
        {
            FlyMode = mode;
            _flySword.SetActive(mode == 1);
            _hoverRing.SetActive(mode == 2);
            Body.Flying = mode != 0;
            if (mode == 0) FlyHeight = 0;
            else if (FlyHeight < 2.5f) FlyHeight = 2.5f;
        }

        void Update()
        {
            var g = Game.I;
            if (g == null || g.State != GameState.Playing) { Body.Animate(0, Time.deltaTime); return; }
            float dt = Time.deltaTime;
            _attackCd -= dt; _rollCd -= dt; RollIframes -= dt;

            Vector2 axis = Hud.MoveAxis;
            if (Input.GetKey(KeyCode.W)) axis.y += 1; if (Input.GetKey(KeyCode.S)) axis.y -= 1;
            if (Input.GetKey(KeyCode.A)) axis.x -= 1; if (Input.GetKey(KeyCode.D)) axis.x += 1;
            if (axis.magnitude > 1f) axis.Normalize();

            float camYaw = g.Cam.Yaw * Mathf.Deg2Rad;
            Vector3 forward = new Vector3(Mathf.Sin(camYaw), 0, Mathf.Cos(camYaw));
            Vector3 right = new Vector3(forward.z, 0, -forward.x);
            Vector3 move = forward * axis.y + right * axis.x;
            float speed = (5.6f + g.Data.stage * 0.09f) * (FlyMode != 0 ? 1.85f : 1f);
            if (Meditating && move.magnitude > 0.15f) g.StopMeditate();
            if (!Meditating && move.magnitude > 0.05f)
            {
                Vector3 next = transform.position + move * speed * dt;
                float gh = World.GroundHeight(next);
                if (FlyMode != 0 || gh > -50f) transform.position = next;
                Quaternion wantRot = Quaternion.LookRotation(move.normalized);
                transform.rotation = Quaternion.Slerp(transform.rotation, wantRot, 1f - Mathf.Exp(-dt * 11f));
            }
            // 飞行升降 + 灵力消耗（境界越高上限越高、相对消耗越低）
            if (FlyMode != 0)
            {
                float drain = (FlyMode == 1 ? 3.2f : 1.8f) * Mathf.Pow(0.96f, g.Data.stage);
                g.Mana -= drain * dt;
                if (Hud.Held.Contains("up") || Input.GetKey(KeyCode.Space)) FlyHeight = Mathf.Min(FlyHeight + dt * 7f, 42f);
                if (Hud.Held.Contains("down") || Input.GetKey(KeyCode.C)) FlyHeight = Mathf.Max(FlyHeight - dt * 7f, 0.6f);
                if (g.Mana <= 0) { g.Mana = 0; SetFlyMode(0); g.Toast("灵力耗尽，落地"); }
            }
            float groundY = World.GroundHeight(transform.position);
            if (groundY < -50f) groundY = transform.position.y - FlyHeight;
            float targetY = groundY + FlyHeight;
            var p = transform.position;
            p.y = Mathf.Lerp(p.y, targetY, 1f - Mathf.Exp(-dt * 7f));
            transform.position = p;

            // 符纸环绕（练气者）
            if (g.Data.cls == 1)
                for (int i = 0; i < 5; i++)
                {
                    float a = Time.time * 1.8f + i / 5f * Mathf.PI * 2f;
                    _talismans[i].transform.localPosition = new Vector3(Mathf.Cos(a) * 1.05f, 1.55f + Mathf.Sin(Time.time * 2.4f + i) * 0.16f, Mathf.Sin(a) * 1.05f);
                    _talismans[i].transform.localRotation = Quaternion.Euler(0, -a * Mathf.Rad2Deg, 0);
                }
            Body.Meditating = Meditating;
            Body.Animate(Meditating ? 0 : move.magnitude * speed, dt);
        }

        public bool TryAttack()
        {
            if (_attackCd > 0) return false;
            _attackCd = 0.34f;
            return true;
        }
        public bool TryRoll(Vector3 dir)
        {
            if (_rollCd > 0) return false;
            _rollCd = 0.75f; RollIframes = 0.42f;
            Body.PlayRoll();
            StartCoroutine(RollMove(dir));
            return true;
        }
        System.Collections.IEnumerator RollMove(Vector3 dir)
        {
            float t = 0;
            while (t < 0.42f)
            {
                t += Time.deltaTime;
                Vector3 next = transform.position + dir * 11f * Time.deltaTime;
                if (FlyMode != 0 || World.GroundHeight(next) > -50f) transform.position = next;
                yield return null;
            }
        }
    }

    public class Enemy : MonoBehaviour
    {
        public float Hp, MaxHp, Atk;
        public int Stage;
        public bool Elite, Boss;
        public Humanoid Body;
        public float KneelTimer;
        Vector3 _home;
        float _atkCd, _wanderT;
        Vector3 _wanderDir;
        public void Init(float hp, float atk, int stage, bool elite, bool boss)
        {
            Hp = MaxHp = hp; Atk = atk; Stage = stage; Elite = elite; Boss = boss;
            _home = transform.position;
        }
        void Update()
        {
            var g = Game.I;
            if (g == null || g.State != GameState.Playing) return;
            float dt = Time.deltaTime;
            _atkCd -= dt;
            if (KneelTimer > 0)
            {
                KneelTimer -= dt; Body.Kneel(0.1f); Body.Animate(0, dt); return;
            }
            Vector3 toPlayer = g.Player.transform.position - transform.position; toPlayer.y = 0;
            float dist = toPlayer.magnitude;
            bool playerSafe = World.IsSafeZone(g.Player.transform.position);
            float speed = 0;
            if (!playerSafe && dist < 17f && dist > 2.1f)
            {
                Vector3 next = transform.position + toPlayer.normalized * (Boss ? 3.4f : 4.3f) * dt;
                if (!World.IsSafeZone(next)) { transform.position = next; speed = 4.3f; }
                transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(toPlayer.normalized), dt * 8f);
            }
            else if (dist <= 2.3f && !playerSafe)
            {
                transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(toPlayer.normalized), dt * 8f);
                if (_atkCd <= 0)
                {
                    _atkCd = Boss ? 1.5f : 1.15f;
                    Body.PlayAttack(Random.Range(0, 3));
                    g.Audio.Play("swing", 0.7f);
                    g.DamagePlayer(Atk, this);
                }
            }
            else
            {
                _wanderT -= dt;
                if (_wanderT <= 0) { _wanderT = Random.Range(2f, 4.5f); _wanderDir = Random.insideUnitSphere; _wanderDir.y = 0; _wanderDir.Normalize(); }
                Vector3 next = transform.position + _wanderDir * 1.3f * dt;
                if (Vector3.Distance(next, _home) < 13f && World.GroundHeight(next) > -50f && !World.IsSafeZone(next))
                {
                    transform.position = next; speed = 1.3f;
                    if (_wanderDir != Vector3.zero)
                        transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(_wanderDir), dt * 5f);
                }
            }
            var p = transform.position;
            float gy = World.GroundHeight(p);
            if (gy > -50f) p.y = Mathf.Lerp(p.y, gy, dt * 8f);
            transform.position = p;
            Body.Animate(speed, dt);
        }
    }

    public class Npc : MonoBehaviour
    {
        public string Name; public NpcMode Mode; public int Stage; public bool Elder;
        public Humanoid Body;
        public float KneelTimer;
        public bool Following; // 护送药童
        Vector3 _home; float _wanderT; Vector3 _wanderDir; float _baseYaw;
        TextMesh _mark;
        public void Init(string name, NpcMode mode, int stage, bool elder, float yaw)
        {
            Name = name; Mode = mode; Stage = stage; Elder = elder; _home = transform.position; _baseYaw = yaw;
            transform.rotation = Quaternion.Euler(0, yaw, 0);
            Build.Label(transform, name + (elder ? "\n练气八层" : ""), new Vector3(0, 2.75f, 0), 1.05f,
                elder ? new Color(0.55f, 0.38f, 0.12f) : new Color(0.25f, 0.30f, 0.32f));
            if (mode == NpcMode.Sweep && Body.Broom) Body.Broom.SetActive(true);
            if (mode == NpcMode.Spar) Body.SetClass(0);
        }
        public void SetMark(string s)
        {
            if (_mark == null) _mark = Build.Label(transform, s, new Vector3(0, 3.7f, 0), 2.2f, new Color(0.85f, 0.60f, 0.10f));
            _mark.text = s;
        }
        void Update()
        {
            float dt = Time.deltaTime;
            if (KneelTimer > 0)
            {
                KneelTimer -= dt; Body.Kneel(0.1f); Body.Animate(0, dt); return;
            }
            Body.Meditating = Mode == NpcMode.Meditate;
            float speed = 0;
            var g = Game.I;
            if (Following && g != null)
            {
                Vector3 to = g.Player.transform.position - transform.position; to.y = 0;
                if (to.magnitude > 3.2f)
                {
                    transform.position += to.normalized * 5.2f * dt; speed = 5.2f;
                    transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(to.normalized), dt * 8f);
                }
                var p = transform.position; float gy = World.GroundHeight(p);
                if (gy > -50f) p.y = gy; transform.position = p;
            }
            else if (Mode == NpcMode.Wander)
            {
                _wanderT -= dt;
                if (_wanderT <= 0) { _wanderT = Random.Range(2.5f, 5f); _wanderDir = Random.insideUnitSphere; _wanderDir.y = 0; _wanderDir.Normalize(); }
                Vector3 next = transform.position + _wanderDir * 1.6f * dt;
                if (Vector3.Distance(next, _home) < 16f && World.GroundHeight(next) > -50f)
                {
                    transform.position = next; speed = 1.6f;
                    transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(_wanderDir), dt * 5f);
                }
            }
            else if (Mode == NpcMode.Spar)
            {
                if (Random.value < dt * 0.9f) Body.PlayAttack(Random.Range(0, 3));
                transform.rotation = Quaternion.Euler(0, _baseYaw + Mathf.Sin(Time.time * 1.3f + _home.x) * 14f, 0);
            }
            else if (Mode == NpcMode.Sweep)
            {
                transform.rotation = Quaternion.Euler(0, _baseYaw + Mathf.Sin(Time.time * 0.9f + _home.z) * 34f, 0);
                if (Random.value < dt * 0.7f) Body.PlayAttack(0);
            }
            else if (Mode == NpcMode.Chat)
            {
                transform.rotation = Quaternion.Euler(0, _baseYaw + Mathf.Sin(Time.time * 0.8f + _home.x) * 18f, 0);
                if (Random.value < dt * 0.35f) Body.PlayCast();
            }
            Body.Animate(speed, dt);
        }
    }

    public class Drop : MonoBehaviour
    {
        public string Kind; public int Amount = 1;
        float _t;
        void Update()
        {
            _t += Time.deltaTime;
            transform.Rotate(Vector3.up, 160f * Time.deltaTime);
            var p = transform.position;
            p.y += Mathf.Sin(_t * 4f) * 0.35f * Time.deltaTime;
            transform.position = p;
            var g = Game.I;
            if (g != null && g.State == GameState.Playing &&
                Vector3.Distance(transform.position, g.Player.transform.position + Vector3.up) < 2.2f)
                g.PickupDrop(this);
        }
    }

    public class Projectile : MonoBehaviour
    {
        public Vector3 Vel; public float Damage; public float Life = 2.2f;
        public Enemy Homing; public bool Pierce;
        HashSet<Enemy> _hit = new HashSet<Enemy>();
        void Update()
        {
            float dt = Time.deltaTime; Life -= dt;
            if (Life <= 0) { Destroy(gameObject); return; }
            if (Homing != null)
            {
                Vector3 want = (Homing.transform.position + Vector3.up * 1.3f - transform.position).normalized * Vel.magnitude;
                Vel = Vector3.Lerp(Vel, want, dt * 5.5f);
            }
            transform.position += Vel * dt;
            if (Vel.sqrMagnitude > 0.1f) transform.rotation = Quaternion.LookRotation(Vel.normalized);
            var g = Game.I; if (g == null) return;
            for (int i = g.Enemies.Count - 1; i >= 0; i--)
            {
                var e = g.Enemies[i];
                if (_hit.Contains(e)) continue;
                if (Vector3.Distance(transform.position, e.transform.position + Vector3.up * 1.2f) < 1.5f)
                {
                    _hit.Add(e);
                    g.DamageEnemy(e, Damage, Vel.normalized);
                    if (!Pierce) { Destroy(gameObject); return; }
                }
            }
        }
    }
}
