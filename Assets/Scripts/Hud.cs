using System.Collections.Generic;
using UnityEngine;

namespace JianQi
{
    /// <summary>横屏 HUD：按 2048x921 参考尺寸分区排布，固定宽高不压缩，零重叠零出屏。
    /// 右上两排功能键 / 右下战斗键完整在屏 / 左下摇杆+功法四技能 / 中下互动键。</summary>
    public class Hud : MonoBehaviour
    {
        public static Vector2 MoveAxis;
        public static Vector2 LookDelta;
        public static HashSet<string> Held = new HashSet<string>();
        public static string OpenPanel = "";
        int _joyTouch = -1, _lookTouch = -1;
        Vector2 _joyCenter, _joyPos, _lookLast;
        GUIStyle _btn, _btnSmall, _label, _title, _panel, _bar;
        Texture2D _white;

        void Awake()
        {
            _white = new Texture2D(1, 1); _white.SetPixel(0, 0, Color.white); _white.Apply();
        }
        void MakeStyles(float s)
        {
            _btn = new GUIStyle(GUI.skin.button)
            {
                fontSize = Mathf.RoundToInt(34 * s),
                fontStyle = FontStyle.Bold,
                alignment = TextAnchor.MiddleCenter,
                wordWrap = true,
            };
            _btn.normal.textColor = new Color(0.96f, 0.93f, 0.85f);
            _btnSmall = new GUIStyle(_btn) { fontSize = Mathf.RoundToInt(29 * s) };
            _label = new GUIStyle(GUI.skin.label)
            {
                fontSize = Mathf.RoundToInt(30 * s),
                fontStyle = FontStyle.Bold,
                wordWrap = true,
            };
            _label.normal.textColor = new Color(0.16f, 0.20f, 0.22f);
            _title = new GUIStyle(_label) { fontSize = Mathf.RoundToInt(92 * s), alignment = TextAnchor.MiddleCenter };
            _panel = new GUIStyle(GUI.skin.box) { fontSize = Mathf.RoundToInt(30 * s), wordWrap = true, alignment = TextAnchor.UpperLeft };
            _panel.normal.textColor = new Color(0.18f, 0.22f, 0.24f);
            _bar = new GUIStyle(GUI.skin.label) { fontSize = Mathf.RoundToInt(25 * s), alignment = TextAnchor.MiddleCenter, fontStyle = FontStyle.Bold };
            _bar.normal.textColor = Color.white;
        }
        void FillRect(Rect r, Color c)
        {
            var old = GUI.color; GUI.color = c;
            GUI.DrawTexture(r, _white);
            GUI.color = old;
        }
        void Bar(Rect r, float frac, Color c, string text)
        {
            FillRect(r, new Color(0.12f, 0.14f, 0.15f, 0.72f));
            FillRect(new Rect(r.x + 2, r.y + 2, (r.width - 4) * Mathf.Clamp01(frac), r.height - 4), c);
            GUI.Label(r, text, _bar);
        }
        bool Btn(Rect r, string text, bool small = false)
        {
            FillRect(r, new Color(0.16f, 0.20f, 0.22f, 0.78f));
            return GUI.Button(r, text, small ? _btnSmall : _btn);
        }

        void Update()
        {
            var g = Game.I;
            if (g == null || g.State != GameState.Playing) { MoveAxis = Vector2.zero; return; }
            float W = Screen.width, H = Screen.height;
            // 触摸：左下摇杆 / 右半屏拖视角
            MoveAxis = Vector2.zero;
            bool joyActive = false;
            for (int i = 0; i < Input.touchCount; i++)
            {
                var t = Input.GetTouch(i);
                Vector2 pos = new Vector2(t.position.x, H - t.position.y); // GUI 坐标
                if (t.phase == TouchPhase.Began)
                {
                    if (pos.x < W * 0.34f && pos.y > H * 0.52f && _joyTouch < 0)
                    { _joyTouch = t.fingerId; _joyCenter = pos; _joyPos = pos; }
                    else if (pos.x > W * 0.38f && pos.y < H * 0.62f && _lookTouch < 0)
                    { _lookTouch = t.fingerId; _lookLast = pos; }
                }
                else if (t.phase == TouchPhase.Moved || t.phase == TouchPhase.Stationary)
                {
                    if (t.fingerId == _joyTouch)
                    {
                        _joyPos = pos;
                        Vector2 d = (pos - _joyCenter) / (H * 0.11f);
                        MoveAxis = new Vector2(Mathf.Clamp(d.x, -1, 1), Mathf.Clamp(-d.y, -1, 1));
                        joyActive = true;
                    }
                    else if (t.fingerId == _lookTouch)
                    {
                        LookDelta += pos - _lookLast;
                        _lookLast = pos;
                    }
                }
                else if (t.phase == TouchPhase.Ended || t.phase == TouchPhase.Canceled)
                {
                    if (t.fingerId == _joyTouch) _joyTouch = -1;
                    if (t.fingerId == _lookTouch) _lookTouch = -1;
                }
            }
            if (!joyActive && Input.GetMouseButton(0))
            {
                Vector2 pos = new Vector2(Input.mousePosition.x, H - Input.mousePosition.y);
                if (_joyTouch == -2 || (pos.x < W * 0.34f && pos.y > H * 0.52f && _lookTouch != -2))
                {
                    if (_joyTouch != -2) { _joyTouch = -2; _joyCenter = pos; }
                    _joyPos = pos;
                    Vector2 d = (pos - _joyCenter) / (H * 0.11f);
                    MoveAxis = new Vector2(Mathf.Clamp(d.x, -1, 1), Mathf.Clamp(-d.y, -1, 1));
                }
                else if (pos.x > W * 0.38f && pos.y < H * 0.62f)
                {
                    if (_lookTouch != -2) { _lookTouch = -2; _lookLast = pos; }
                    LookDelta += pos - _lookLast;
                    _lookLast = pos;
                }
            }
            if (!Input.GetMouseButton(0)) { if (_joyTouch == -2) _joyTouch = -1; if (_lookTouch == -2) _lookTouch = -1; }
            // 键盘快捷键
            if (Input.GetKeyDown(KeyCode.J)) g.PlayerAttack();
            if (Input.GetKeyDown(KeyCode.K)) g.ClassSkill();
            if (Input.GetKeyDown(KeyCode.LeftShift)) g.Dodge();
            if (Input.GetKeyDown(KeyCode.L)) g.TryBreakthrough();
            if (Input.GetKeyDown(KeyCode.E)) g.Interact();
            if (Input.GetKeyDown(KeyCode.F)) { if (g.Data.cls == 0 && g.Data.stage >= RealmSystem.Zhuji) g.ToggleFlySword(); else g.ToggleHover(); }
            if (Input.GetKeyDown(KeyCode.U) || Input.GetKeyDown(KeyCode.V)) g.Pressure();
            if (Input.GetKeyDown(KeyCode.G)) g.ToggleFaxiang();
            if (Input.GetKeyDown(KeyCode.T)) g.VoidTeleport();
            if (Input.GetKeyDown(KeyCode.Alpha1)) g.TestA1_OpenHeavenGate();
            if (Input.GetKeyDown(KeyCode.Alpha2)) g.TestA2_TenThousandSwords();
            if (Input.GetKeyDown(KeyCode.Alpha3)) g.TestA3_VoidSlash();
            if (Input.GetKeyDown(KeyCode.Alpha4)) g.TestA4_SwordShield();
            if (Input.GetKeyDown(KeyCode.B)) OpenPanel = OpenPanel == "bag" ? "" : "bag";
            if (Input.GetKeyDown(KeyCode.Escape)) OpenPanel = OpenPanel == "pause" ? "" : "pause";
        }

        void OnGUI()
        {
            var g = Game.I; if (g == null) return;
            float W = Screen.width, H = Screen.height;
            float s = Mathf.Min(W / 2048f, H / 921f);
            if (s <= 0) s = 0.5f;
            MakeStyles(s);
            // 墨色晕染暗角（四边）
            FillRect(new Rect(0, 0, W, H * 0.045f), new Color(0.16f, 0.20f, 0.22f, 0.20f));
            FillRect(new Rect(0, H * 0.955f, W, H * 0.045f), new Color(0.16f, 0.20f, 0.22f, 0.20f));
            FillRect(new Rect(0, 0, W * 0.02f, H), new Color(0.16f, 0.20f, 0.22f, 0.16f));
            FillRect(new Rect(W * 0.98f, 0, W * 0.02f, H), new Color(0.16f, 0.20f, 0.22f, 0.16f));

            if (g.State == GameState.Splash) { DrawSplash(g, W, H, s); return; }
            if (g.State == GameState.Menu) { DrawMenu(g, W, H, s); return; }
            if (g.State == GameState.ClassSelect) { DrawClassSelect(g, W, H, s); return; }
            DrawGameHud(g, W, H, s);
            if (g.State == GameState.Dead)
            {
                FillRect(new Rect(0, 0, W, H), new Color(0.10f, 0.08f, 0.10f, 0.55f));
                GUI.Label(new Rect(W * 0.25f, H * 0.30f, W * 0.5f, H * 0.16f), "陨 落", _title);
                GUI.Label(new Rect(W * 0.25f, H * 0.46f, W * 0.5f, H * 0.08f),
                    RealmSystem.Name(g.Data.stage) + " · 击杀 " + g.Data.kills, new GUIStyle(_label) { alignment = TextAnchor.MiddleCenter });
                if (Btn(new Rect(W * 0.38f, H * 0.58f, W * 0.24f, H * 0.11f), "回宗门重修")) g.Respawn();
            }
        }

        void DrawSplash(Game g, float W, float H, float s)
        {
            FillRect(new Rect(0, 0, W, H), new Color(0.93f, 0.90f, 0.82f, 0.92f));
            GUI.Label(new Rect(W * 0.2f, H * 0.24f, W * 0.6f, H * 0.22f), "剑 气", _title);
            GUI.Label(new Rect(W * 0.2f, H * 0.47f, W * 0.6f, H * 0.09f), "浩 然 天 下",
                new GUIStyle(_label) { alignment = TextAnchor.MiddleCenter, fontSize = Mathf.RoundToInt(52 * s) });
            FillRect(new Rect(W * 0.465f, H * 0.58f, W * 0.07f, W * 0.07f), new Color(0.72f, 0.18f, 0.15f, 0.9f));
            GUI.Label(new Rect(W * 0.465f, H * 0.58f, W * 0.07f, W * 0.07f), "剑",
                new GUIStyle(_label) { alignment = TextAnchor.MiddleCenter, fontSize = Mathf.RoundToInt(64 * s) });
            if (Btn(new Rect(W * 0.38f, H * 0.76f, W * 0.24f, H * 0.11f), "进入浩然天下"))
                g.State = GameState.Menu;
        }
        void DrawMenu(Game g, float W, float H, float s)
        {
            FillRect(new Rect(W * 0.30f, H * 0.10f, W * 0.40f, H * 0.80f), new Color(0.94f, 0.91f, 0.84f, 0.88f));
            GUI.Label(new Rect(W * 0.32f, H * 0.13f, W * 0.36f, H * 0.14f), "剑气 · 浩然天下",
                new GUIStyle(_title) { fontSize = Mathf.RoundToInt(58 * s) });
            GUI.Label(new Rect(W * 0.32f, H * 0.27f, W * 0.36f, H * 0.07f),
                RealmSystem.ClassNames[g.Data.cls] + " · " + RealmSystem.Name(g.Data.stage) + " · " + g.SectRank,
                new GUIStyle(_label) { alignment = TextAnchor.MiddleCenter });
            float bw = W * 0.30f, bh = H * 0.105f, bx = W * 0.35f;
            GUI.enabled = g.Data.hasSave;
            if (Btn(new Rect(bx, H * 0.37f, bw, bh), "继续游戏")) g.StartGame(false);
            GUI.enabled = true;
            if (Btn(new Rect(bx, H * 0.50f, bw, bh), "新游戏")) g.StartGame(true);
            if (Btn(new Rect(bx, H * 0.63f, bw, bh), "选择道途")) g.State = GameState.ClassSelect;
            if (Btn(new Rect(bx, H * 0.76f, bw, bh), "设置")) OpenPanel = "settings";
            if (OpenPanel == "settings") DrawSettings(g, W, H, s, true);
        }
        void DrawClassSelect(Game g, float W, float H, float s)
        {
            FillRect(new Rect(0, H * 0.06f, W, H * 0.88f), new Color(0.94f, 0.91f, 0.84f, 0.90f));
            GUI.Label(new Rect(W * 0.25f, H * 0.08f, W * 0.5f, H * 0.11f), "选择道途",
                new GUIStyle(_title) { fontSize = Mathf.RoundToInt(64 * s) });
            string[] desc =
            {
                "剑修\n开局给剑\n筑基御剑飞行\n技能：剑气三连月牙",
                "普通练气者\n拂尘法印符纸环绕\n技能：灵爆五符追踪",
                "魔修\n血刃血幡\n技能：血煞红雾吸血",
                "武道\n双拳拳套\n技能：拳罡冲击波",
            };
            for (int i = 0; i < 4; i++)
            {
                float x = W * (0.045f + i * 0.235f);
                bool selected = g.Data.cls == i;
                FillRect(new Rect(x, H * 0.24f, W * 0.215f, H * 0.46f),
                    selected ? new Color(0.85f, 0.78f, 0.58f, 0.95f) : new Color(0.88f, 0.86f, 0.80f, 0.92f));
                GUI.Label(new Rect(x + W * 0.012f, H * 0.27f, W * 0.19f, H * 0.40f), desc[i],
                    new GUIStyle(_label) { alignment = TextAnchor.UpperCenter, fontSize = Mathf.RoundToInt(34 * s) });
                if (Btn(new Rect(x + W * 0.02f, H * 0.60f, W * 0.175f, H * 0.085f), selected ? "当前道途" : "选择" + RealmSystem.ClassNames[i], true))
                    g.SetClass(i);
            }
            if (Btn(new Rect(W * 0.38f, H * 0.78f, W * 0.24f, H * 0.105f), "开始游戏")) g.StartGame(false);
            if (Btn(new Rect(W * 0.045f, H * 0.78f, W * 0.16f, H * 0.105f), "返回", true)) g.State = GameState.Menu;
        }

        void DrawGameHud(Game g, float W, float H, float s)
        {
            // 左上状态
            float sw = W * 0.29f;
            GUI.Label(new Rect(W * 0.018f, H * 0.012f, sw, H * 0.055f),
                RealmSystem.Name(g.Data.stage) + " · " + RealmSystem.ClassNames[g.Data.cls] + "  击杀" + g.Data.kills + "·第" + g.Data.wave + "波",
                new GUIStyle(_label) { fontSize = Mathf.RoundToInt(36 * s) });
            Bar(new Rect(W * 0.018f, H * 0.072f, sw, H * 0.042f), g.Hp / g.MaxHp,
                new Color(0.78f, 0.32f, 0.30f), Mathf.CeilToInt(g.Hp) + " / " + Mathf.CeilToInt(g.MaxHp));
            float need = RealmSystem.QiRequired(g.Data.stage);
            Bar(new Rect(W * 0.018f, H * 0.120f, sw, H * 0.040f), g.Data.qi / need,
                new Color(0.45f, 0.75f, 0.65f), "灵气 " + Mathf.FloorToInt(g.Data.qi) + " / " + Mathf.FloorToInt(need));
            Bar(new Rect(W * 0.018f, H * 0.166f, sw, H * 0.040f), g.Mana / g.MaxMana,
                new Color(0.30f, 0.55f, 0.95f), "灵力 " + Mathf.FloorToInt(g.Mana) + " / " + Mathf.CeilToInt(g.MaxMana));
            GUI.Label(new Rect(W * 0.018f, H * 0.212f, sw + W * 0.05f, H * 0.045f),
                "灵石" + g.Data.stones + " 精血" + g.Data.essence + " 贡献" + g.Data.contribution + " 残页" + g.Data.pages +
                " 天材地宝" + (g.Data.treasures[0] + g.Data.treasures[1] + g.Data.treasures[2]) + "/3",
                new GUIStyle(_label) { fontSize = Mathf.RoundToInt(27 * s) });
            // 左侧任务追踪
            var questRect = new Rect(W * 0.018f, H * 0.27f, W * 0.235f, H * 0.20f);
            FillRect(questRect, new Color(0.16f, 0.20f, 0.22f, 0.68f));
            var qStyle = new GUIStyle(_label) { fontSize = Mathf.RoundToInt(29 * s) };
            qStyle.normal.textColor = new Color(0.95f, 0.92f, 0.82f);
            var elder = g.FindNpc("玄衡长老");
            string dist = elder != null ? "↑ 玄衡长老·" + Mathf.RoundToInt(Vector3.Distance(g.Player.transform.position, elder.transform.position)) + "米" : "";
            GUI.Label(new Rect(questRect.x + W * 0.012f, questRect.y + H * 0.012f, questRect.width - W * 0.024f, questRect.height),
                "宗门任务\n" + g.QuestTitle + " " + g.QuestProgress + "/" + g.QuestTarget + "\n" + g.QuestDesc + "\n" + dist, qStyle);
            if (GUI.Button(questRect, "", GUIStyle.none)) OpenPanel = OpenPanel == "quest" ? "" : "quest";

            // 右上第一排：功法 背包 测试 任务 暂停 静音
            string[] top1 = { "功法", "背包", "测试", "任务", "暂停", g.Data.muted ? "有声" : "静音" };
            string[] top1Panel = { "skill", "bag", "test", "quest", "pause", "" };
            float bw = W * 0.070f, bh = H * 0.082f, gap = W * 0.008f;
            float x0 = W - gap - top1.Length * (bw + gap);
            for (int i = 0; i < top1.Length; i++)
            {
                if (Btn(new Rect(x0 + i * (bw + gap), H * 0.014f, bw, bh), top1[i], true))
                {
                    if (top1[i] == "静音" || top1[i] == "有声") { g.Data.muted = !g.Data.muted; g.Save(); }
                    else OpenPanel = OpenPanel == top1Panel[i] ? "" : top1Panel[i];
                }
            }
            // 右上第二排：御剑 凌空 法相 挪移（+升降）
            bool swordUnlocked = g.Data.cls == 0 && g.Data.stage >= RealmSystem.Zhuji;
            bool hoverUnlocked = g.Data.stage >= RealmSystem.Yuanying;
            bool huashen = g.Data.stage >= RealmSystem.Huashen;
            string[] top2 =
            {
                (swordUnlocked ? "" : "🔒") + (g.Player.FlyMode == 1 ? "落地" : "御剑"),
                (hoverUnlocked ? "" : "🔒") + (g.Player.FlyMode == 2 ? "落地" : "凌空"),
                (huashen ? "" : "🔒") + (g.FaxiangActive ? "收法相" : "法相"),
                (huashen ? "" : "🔒") + "挪移",
            };
            float bw2 = W * 0.074f;
            float x2 = W - gap - top2.Length * (bw2 + gap);
            for (int i = 0; i < top2.Length; i++)
            {
                var r = new Rect(x2 + i * (bw2 + gap), H * 0.014f + bh + H * 0.012f, bw2, bh);
                if (i == 0 && g.Player.FlyMode == 1) FillRect(r, new Color(0.25f, 0.55f, 0.85f, 0.85f));
                if (i == 1 && g.Player.FlyMode == 2) FillRect(r, new Color(0.25f, 0.55f, 0.85f, 0.85f));
                if (Btn(r, top2[i], true))
                {
                    if (i == 0) g.ToggleFlySword();
                    else if (i == 1) g.ToggleHover();
                    else if (i == 2) g.ToggleFaxiang();
                    else g.VoidTeleport();
                }
            }
            if (g.Player.FlyMode != 0)
            {
                float y = H * 0.014f + (bh + H * 0.012f) * 2f;
                var upR = new Rect(W - gap - (bw2 + gap) * 2f, y, bw2, bh * 0.9f);
                var dnR = new Rect(W - gap - (bw2 + gap), y, bw2, bh * 0.9f);
                Held.Remove("up"); Held.Remove("down");
                if (GUI.RepeatButton(upR, "升", _btnSmall)) Held.Add("up");
                if (GUI.RepeatButton(dnR, "降", _btnSmall)) Held.Add("down");
            }
            // 提示 / 首领血条（两排按钮之下居中）
            if (g.ToastVisible)
            {
                var tr = new Rect(W * 0.33f, H * 0.205f, W * 0.34f, H * 0.062f);
                FillRect(tr, new Color(0.14f, 0.17f, 0.19f, 0.78f));
                GUI.Label(tr, g.ToastText, new GUIStyle(_bar) { fontSize = Mathf.RoundToInt(30 * s), wordWrap = true });
            }
            var boss = g.BossEnemy();
            if (boss != null)
                Bar(new Rect(W * 0.33f, H * 0.275f, W * 0.34f, H * 0.045f), boss.Hp / boss.MaxHp,
                    new Color(0.80f, 0.20f, 0.18f), "大妖首领·" + RealmSystem.Name(boss.Stage));

            // 左下摇杆
            Vector2 joyBase = _joyTouch >= 0 || _joyTouch == -2 ? _joyCenter : new Vector2(W * 0.085f, H * 0.82f);
            float joyR = H * 0.105f;
            FillRect(new Rect(joyBase.x - joyR, joyBase.y - joyR, joyR * 2, joyR * 2), new Color(0.16f, 0.20f, 0.22f, 0.35f));
            Vector2 knob = _joyTouch != -1 ? _joyPos : joyBase;
            Vector2 kd = knob - joyBase;
            if (kd.magnitude > joyR * 0.72f) knob = joyBase + kd.normalized * joyR * 0.72f;
            FillRect(new Rect(knob.x - joyR * 0.42f, knob.y - joyR * 0.42f, joyR * 0.84f, joyR * 0.84f), new Color(0.92f, 0.90f, 0.84f, 0.75f));
            // 功法四技能（摇杆右侧一排）
            string[] skillNames = { "开天门", "万剑", "裂空", "护体" };
            string[] skillSub = { "灵力45", "灵力30", "灵力18", "灵力15" };
            float skw = W * 0.062f, skh = H * 0.105f;
            for (int i = 0; i < 4; i++)
            {
                var r = new Rect(W * 0.185f + i * (skw + W * 0.010f), H - H * 0.022f - skh, skw, skh);
                string label = (g.Data.learnedTestA ? "" : "🔒") + skillNames[i] + "\n" +
                    (g.TestACd[i] > 0 ? Mathf.CeilToInt(g.TestACd[i]) + "秒" : skillSub[i]);
                if (Btn(r, label, true))
                {
                    if (i == 0) g.TestA1_OpenHeavenGate();
                    else if (i == 1) g.TestA2_TenThousandSwords();
                    else if (i == 2) g.TestA3_VoidSlash();
                    else g.TestA4_SwordShield();
                }
            }
            // 中下互动键
            var interact = g.NearestInteractable();
            if (interact != null && g.State == GameState.Playing)
            {
                if (Btn(new Rect(W * 0.445f, H * 0.80f, W * 0.11f, H * 0.095f), interact.Label, true))
                    g.Interact();
            }
            // 右下战斗五键（完整在屏内）
            float atkW = W * 0.096f, atkH = H * 0.20f;
            if (Btn(new Rect(W - W * 0.018f - atkW, H - H * 0.022f - atkH, atkW, atkH), "攻击"))
                g.PlayerAttack();
            float cw = W * 0.072f, ch = H * 0.115f;
            float cx = W - W * 0.018f - atkW - W * 0.012f - cw * 2f - W * 0.010f;
            float cy = H - H * 0.022f - ch * 2f - H * 0.014f;
            if (Btn(new Rect(cx, cy, cw, ch), RealmSystem.ClassSkillNames[g.Data.cls], true)) g.ClassSkill();
            if (Btn(new Rect(cx + cw + W * 0.010f, cy, cw, ch), "闪避", true)) g.Dodge();
            if (Btn(new Rect(cx, cy + ch + H * 0.014f, cw, ch), "突破", true)) g.TryBreakthrough();
            if (Btn(new Rect(cx + cw + W * 0.010f, cy + ch + H * 0.014f, cw, ch),
                (g.Data.stage >= RealmSystem.Huashen ? "" : "🔒") + "威压", true)) g.Pressure();

            // 对话框
            if (!string.IsNullOrEmpty(g.DialogueText))
            {
                var dr = new Rect(W * 0.24f, H * 0.66f, W * 0.52f, H * 0.20f);
                FillRect(dr, new Color(0.94f, 0.91f, 0.84f, 0.94f));
                GUI.Label(new Rect(dr.x + W * 0.02f, dr.y + H * 0.015f, dr.width - W * 0.04f, dr.height - H * 0.03f),
                    g.DialogueName + "：\n" + g.DialogueText, _label);
                if (Btn(new Rect(dr.x + dr.width - W * 0.11f, dr.y + dr.height - H * 0.075f, W * 0.09f, H * 0.06f), "关闭", true))
                    g.DialogueText = "";
            }
            // 面板
            if (OpenPanel == "bag") DrawBag(g, W, H, s);
            else if (OpenPanel == "quest") DrawQuest(g, W, H, s);
            else if (OpenPanel == "test") DrawTest(g, W, H, s);
            else if (OpenPanel == "skill") DrawSkill(g, W, H, s);
            else if (OpenPanel == "pause" || OpenPanel == "settings") DrawSettings(g, W, H, s, false);
        }

        Rect PanelRect(float W, float H) { return new Rect(W * 0.24f, H * 0.14f, W * 0.52f, H * 0.72f); }
        void PanelBg(Rect r, string title, float W, float H, float s)
        {
            FillRect(r, new Color(0.94f, 0.91f, 0.84f, 0.96f));
            GUI.Label(new Rect(r.x + W * 0.02f, r.y + H * 0.015f, r.width * 0.7f, H * 0.08f), title,
                new GUIStyle(_label) { fontSize = Mathf.RoundToInt(44 * s) });
            if (Btn(new Rect(r.x + r.width - W * 0.10f, r.y + H * 0.015f, W * 0.08f, H * 0.075f), "关闭", true))
            {
                OpenPanel = "";
                if (Game.I.State == GameState.Paused) Game.I.State = GameState.Menu;
            }
        }
        void DrawBag(Game g, float W, float H, float s)
        {
            var r = PanelRect(W, H); PanelBg(r, "背包 · " + g.SectRank, W, H, s);
            var items = new[]
            {
                new[]{"cushion","蒲团","x1 点击盘坐修炼"},
                new[]{"herb","灵草","x"+g.Data.herbs+" 点击使用回血回灵"},
                new[]{"dan","回血丹","x"+g.Data.dans+" 点击使用回40%血"},
                new[]{"stone","灵石","x"+g.Data.stones+" 耗5炼化回灵力"},
                new[]{"essence","妖族精血","x"+g.Data.essence+" 点击炼化攻击+25%"},
                new[]{"page","功法残页","x"+g.Data.pages+" 每5张伤害+5%(当前+"+Mathf.RoundToInt((g.PageBonus-1)*100)+"%)"},
                new[]{"contrib","宗门贡献","x"+g.Data.contribution+" "+g.SectRank},
                new[]{"treasure","天材地宝","九叶灵芝"+g.Data.treasures[0]+" 玄天灵髓"+g.Data.treasures[1]+" 凤凰羽"+g.Data.treasures[2]},
                new[]{"testa","测试A功法", g.Data.learnedTestA ? "已学习" : "点击学习四技能"},
            };
            for (int i = 0; i < items.Length; i++)
            {
                float x = r.x + W * 0.02f + (i % 3) * W * 0.165f;
                float y = r.y + H * 0.12f + (i / 3) * H * 0.19f;
                var cell = new Rect(x, y, W * 0.155f, H * 0.17f);
                FillRect(cell, new Color(0.88f, 0.85f, 0.78f, 0.95f));
                GUI.Label(new Rect(cell.x + W * 0.008f, cell.y + H * 0.01f, cell.width - W * 0.016f, cell.height),
                    items[i][1] + "\n" + items[i][2], new GUIStyle(_label) { fontSize = Mathf.RoundToInt(27 * s) });
                if (GUI.Button(cell, "", GUIStyle.none))
                {
                    if (items[i][0] == "cushion") { g.UseItem("cushion"); OpenPanel = ""; }
                    else if (items[i][0] == "testa") g.UseItem("testa");
                    else if (items[i][0] == "page" || items[i][0] == "contrib" || items[i][0] == "treasure") { }
                    else g.UseItem(items[i][0]);
                }
            }
        }
        void DrawQuest(Game g, float W, float H, float s)
        {
            var r = PanelRect(W, H); PanelBg(r, "宗门任务", W, H, s);
            GUI.Label(new Rect(r.x + W * 0.03f, r.y + H * 0.14f, r.width - W * 0.06f, H * 0.5f),
                "当前：" + g.QuestTitle + "（" + g.QuestProgress + "/" + g.QuestTarget + "）\n" + g.QuestDesc +
                "\n\n完成找玄衡长老交付。五类轮换：清剿妖族/采集灵草/探索秘境/巡逻宗门/护送药童。" +
                "\n奖励：灵石、宗门贡献、功法残页、妖族精血。" +
                "\n宗门身份：" + g.SectRank + "（贡献 " + g.Data.contribution + "）", _label);
        }
        Vector2 _testScroll;
        void DrawTest(Game g, float W, float H, float s)
        {
            var r = PanelRect(W, H); PanelBg(r, "测试面板 · 随意切境界", W, H, s);
            var view = new Rect(r.x + W * 0.02f, r.y + H * 0.12f, r.width - W * 0.04f, H * 0.42f);
            _testScroll = GUI.BeginScrollView(view, _testScroll, new Rect(0, 0, view.width - W * 0.02f, H * 0.085f * 12f));
            for (int i = 0; i < RealmSystem.Names.Count; i++)
            {
                float x = (i % 4) * (view.width / 4f);
                float y = (i / 4) * H * 0.085f;
                var cell = new Rect(x, y, view.width / 4f - W * 0.008f, H * 0.078f);
                if (i == g.Data.stage) FillRect(cell, new Color(0.55f, 0.75f, 0.60f, 0.9f));
                if (Btn(cell, RealmSystem.Names[i], true))
                {
                    g.Data.stage = i;
                    g.ResetVitals();
                    g.Toast("境界切换：" + RealmSystem.Names[i]);
                    g.Save();
                }
            }
            GUI.EndScrollView();
            float by = r.y + H * 0.58f;
            if (Btn(new Rect(r.x + W * 0.02f, by, W * 0.15f, H * 0.09f), "灵气填满", true)) g.Data.qi = RealmSystem.QiRequired(g.Data.stage);
            if (Btn(new Rect(r.x + W * 0.185f, by, W * 0.15f, H * 0.09f), "灵力填满", true)) g.Mana = g.MaxMana;
            if (Btn(new Rect(r.x + W * 0.35f, by, W * 0.15f, H * 0.09f), "气血填满", true)) g.Hp = g.MaxHp;
            if (Btn(new Rect(r.x + W * 0.02f, by + H * 0.11f, W * 0.23f, H * 0.09f), "发天材地宝", true))
            { for (int i = 0; i < 3; i++) g.Data.treasures[i] = 1; g.Toast("三件天材地宝已发"); }
            if (Btn(new Rect(r.x + W * 0.27f, by + H * 0.11f, W * 0.23f, H * 0.09f), "学习测试A功法", true)) g.LearnTestA();
        }
        void DrawSkill(Game g, float W, float H, float s)
        {
            var r = PanelRect(W, H); PanelBg(r, "功法", W, H, s);
            GUI.Label(new Rect(r.x + W * 0.03f, r.y + H * 0.13f, r.width - W * 0.06f, H * 0.42f),
                "测试A功法" + (g.Data.learnedTestA ? "（已学习）" : "（未学习）") +
                "\n1. 一剑开天门：云散巨剑破云砸地，大范围重创" +
                "\n2. 万剑归宗：借周围人的剑/凭空凝剑悬浮齐射" +
                "\n3. 裂空斩：剑刃撕破虚空，裂缝射剑刃" +
                "\n4. 剑气护体：减伤65%并反伤6秒" +
                "\n\n道途技能：" + RealmSystem.ClassSkillNames[g.Data.cls] +
                "\n化神：威压/法相虚影/挪移撕裂虚空", _label);
            if (!g.Data.learnedTestA)
                if (Btn(new Rect(r.x + W * 0.14f, r.y + H * 0.58f, W * 0.24f, H * 0.10f), "学习测试A功法"))
                    g.LearnTestA();
        }
        void DrawSettings(Game g, float W, float H, float s, bool fromMenu)
        {
            var r = PanelRect(W, H); PanelBg(r, fromMenu ? "设置" : "暂停", W, H, s);
            GUI.Label(new Rect(r.x + W * 0.03f, r.y + H * 0.14f, r.width - W * 0.06f, H * 0.10f),
                RealmSystem.ClassNames[g.Data.cls] + " · " + RealmSystem.Name(g.Data.stage) + "\n" + RealmSystem.NextHint(g.Data.stage), _label);
            GUI.Label(new Rect(r.x + W * 0.03f, r.y + H * 0.26f, W * 0.14f, H * 0.07f), "音量", _label);
            g.Data.volume = GUI.HorizontalSlider(new Rect(r.x + W * 0.17f, r.y + H * 0.285f, W * 0.26f, H * 0.05f), g.Data.volume, 0f, 1f);
            g.Data.muted = GUI.Toggle(new Rect(r.x + W * 0.03f, r.y + H * 0.35f, W * 0.20f, H * 0.07f), g.Data.muted, "静音");
            g.Data.vibrate = GUI.Toggle(new Rect(r.x + W * 0.25f, r.y + H * 0.35f, W * 0.20f, H * 0.07f), g.Data.vibrate, "震动");
            if (!fromMenu)
            {
                if (Btn(new Rect(r.x + W * 0.03f, r.y + H * 0.46f, W * 0.21f, H * 0.10f), "继续游戏", true)) OpenPanel = "";
                if (Btn(new Rect(r.x + W * 0.27f, r.y + H * 0.46f, W * 0.21f, H * 0.10f), "回主菜单", true))
                { OpenPanel = ""; g.Save(); g.State = GameState.Menu; }
            }
            if (Btn(new Rect(r.x + W * 0.03f, r.y + H * 0.59f, W * 0.21f, H * 0.10f), "保存", true)) { g.Save(); g.Toast("已存档"); }
            if (Btn(new Rect(r.x + W * 0.27f, r.y + H * 0.59f, W * 0.21f, H * 0.10f), "清除存档", true)) g.ClearSave();
        }
    }
}
