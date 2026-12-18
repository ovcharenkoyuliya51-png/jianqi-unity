using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace JianQi
{
    public enum GameState { Splash, Menu, ClassSelect, Playing, Paused, Dead }

    /// <summary>《剑气》Unity 版主逻辑：菜单/道途/宗门任务/战斗/境界/雷劫/威压/法相/挪移/测试A功法/背包/存档。
    /// RuntimeInitializeOnLoad 自动启动：空场景 Play 也能玩，不用摆场景。</summary>
    public class Game : MonoBehaviour
    {
        public static Game I;
        public SaveData Data;
        public GameState State = GameState.Splash;
        public PlayerController Player;
        public ThirdPersonCamera Cam;
        public AudioSynth Audio;
        public List<Enemy> Enemies = new List<Enemy>();
        public List<Npc> Npcs = new List<Npc>();
        public List<Interactable> Interactables = new List<Interactable>();
        public Dictionary<string, string> SteleTexts = new Dictionary<string, string>();
        public HashSet<string> OpenedChests = new HashSet<string>();
        public HashSet<string> VisitedElders = new HashSet<string>();

        public float Hp, Mana;
        public string ToastText = ""; float _toastUntil;
        public string DialogueText = ""; public string DialogueName = "";
        int _combo; float _comboReset;
        float _classSkillCd, _pressureCd, _faxiangCd, _teleportCd;
        public float[] TestACd = new float[4];
        Faxiang _faxiang;
        SwordShield _shield;
        float _shieldUntil;
        float _essenceBuffUntil;
        float _spawnTimer = 8f;
        bool _tribulationActive;
        // 任务
        public string QuestTitle = "", QuestDesc = "";
        public int QuestProgress, QuestTarget;
        Vector3 _questTargetPos; bool _questHasPos;
        int _patrolStep;
        Npc _herbChild;
        Transform _worldRoot, _actorRoot;
        float _saveTimer;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void AutoStart()
        {
            if (I != null) return;
            var g = new GameObject("JianQiGame");
            DontDestroyOnLoad(g);
            g.AddComponent<Game>();
        }

        void Awake()
        {
            I = this;
            Application.targetFrameRate = 60;
            Screen.orientation = ScreenOrientation.LandscapeLeft;
            Data = SaveSystem.Load();
            Audio = gameObject.AddComponent<AudioSynth>();
            _worldRoot = new GameObject("World").transform;
            _actorRoot = new GameObject("Actors").transform;
            World.BuildAll(_worldRoot);
            // 玩家
            var body = Humanoid.Create(_actorRoot, "Player", Data.cls, 1.06f);
            Player = body.gameObject.AddComponent<PlayerController>();
            Player.Body = body;
            Player.transform.position = new Vector3(0, 0, 30f);
            Player.transform.rotation = Quaternion.Euler(0, 180f, 0);
            // 相机
            var camGo = Camera.main != null ? Camera.main.gameObject : new GameObject("Main Camera");
            if (camGo.GetComponent<Camera>() == null) camGo.AddComponent<Camera>();
            camGo.tag = "MainCamera";
            var cam = camGo.GetComponent<Camera>();
            cam.backgroundColor = new Color(0.93f, 0.90f, 0.82f); // 宣纸天空
            cam.farClipPlane = 650f; cam.fieldOfView = 58f;
            Cam = camGo.AddComponent<ThirdPersonCamera>();
            Cam.Target = Player.transform; Cam.Yaw = 180f;
            // HUD
            gameObject.AddComponent<Hud>();
            ResetVitals();
            RefreshQuest(false);
            Player.RefreshClassVisuals();
        }
        public void ResetVitals()
        {
            Hp = RealmSystem.MaxHp(Data.stage, Data.cls);
            Mana = RealmSystem.MaxMana(Data.stage);
        }
        public float MaxHp { get { return RealmSystem.MaxHp(Data.stage, Data.cls); } }
        public float MaxMana { get { return RealmSystem.MaxMana(Data.stage); } }
        public void Toast(string s) { ToastText = s; _toastUntil = Time.time + 3.2f; }
        public bool ToastVisible { get { return Time.time < _toastUntil; } }
        public void Save() { SaveSystem.Save(Data); }

        void Update()
        {
            float dt = Time.deltaTime;
            for (int i = 0; i < 4; i++) TestACd[i] = Mathf.Max(0, TestACd[i] - dt);
            _classSkillCd = Mathf.Max(0, _classSkillCd - dt);
            _pressureCd = Mathf.Max(0, _pressureCd - dt);
            _faxiangCd = Mathf.Max(0, _faxiangCd - dt);
            _teleportCd = Mathf.Max(0, _teleportCd - dt);
            if (State != GameState.Playing) return;
            // 灵气/灵力回复（盘坐更快）
            float qiGain = (0.55f + Data.stage * 0.16f) * dt * (Player.Meditating ? 6f : 1f);
            Data.qi += qiGain;
            Mana = Mathf.Min(MaxMana, Mana + (2.2f + Data.stage * 0.35f) * dt * (Player.Meditating ? 4f : 1f));
            if (Player.Meditating) Hp = Mathf.Min(MaxHp, Hp + MaxHp * 0.012f * dt);
            // 法相耗灵
            if (_faxiang != null)
            {
                Mana -= 2.4f * dt;
                if (Mana <= 0) { Mana = 0; DismissFaxiang(); Toast("灵力耗尽，法相消散"); }
            }
            // 刷怪：宗门/都城安全区不刷；接清剿任务出宗门才刷，野外偶尔一小队
            _spawnTimer -= dt;
            bool inWild = Vector3.Distance(Player.transform.position, World.WildCenter) < World.WildRadius + 8f;
            if (_spawnTimer <= 0)
            {
                _spawnTimer = inWild ? 14f : 26f;
                if (inWild && Enemies.Count < 9)
                    SpawnWave(Data.wave, QuestTitle.Contains("清剿") ? 4 : 2);
            }
            // 护送到达判定
            if (_herbChild != null && _herbChild.Following)
            {
                var elder = FindNpc("玄衡长老");
                if (elder != null && Vector3.Distance(_herbChild.transform.position, elder.transform.position) < 6f)
                {
                    _herbChild.Following = false;
                    QuestProgress = QuestTarget;
                    Toast("药童已送到玄衡长老处，回去交任务");
                }
            }
            _saveTimer += dt;
            if (_saveTimer > 12f) { _saveTimer = 0; Save(); }
        }

        // ---------- 交互 ----------
        public void AddInteractable(Interactable it) { Interactables.Add(it); }
        public Interactable NearestInteractable()
        {
            Interactable best = null; float bd = 999f;
            foreach (var it in Interactables)
            {
                float d = Vector3.Distance(Player.transform.position, it.Pos);
                if (d < it.Radius && d < bd) { bd = d; best = it; }
            }
            // 长老/药童对话
            foreach (var n in Npcs)
            {
                if (!n.Elder && n.Name != "药童") continue;
                float d = Vector3.Distance(Player.transform.position, n.transform.position);
                if (d < 3.6f && d < bd)
                {
                    bd = d;
                    best = new Interactable(n.Elder ? "talk_elder" : "talk_child", "与" + n.Name + "对话", n.transform.position);
                    _talkTarget = n;
                }
            }
            return best;
        }
        Npc _talkTarget;
        public void Interact()
        {
            var it = NearestInteractable();
            if (it == null) return;
            StopMeditate();
            if (it.Id == "talk_elder") { TalkElder(_talkTarget); return; }
            if (it.Id == "talk_child")
            {
                if (QuestTitle.Contains("护送") && QuestProgress < QuestTarget)
                {
                    _herbChild = _talkTarget; _herbChild.Following = true;
                    Toast("药童跟上来了，护送他到玄衡长老处");
                }
                else ShowDialogue("药童", "师兄师姐，山上灵草可多了，背包里点灵草就能吃。");
                return;
            }
            if (it.Id.StartsWith("herb_"))
            {
                Data.herbs++; Audio.Play("pickup");
                Fx.Burst(it.Pos + Vector3.up, new Color(0.45f, 0.95f, 0.55f), 22, 4f, 0.2f, 0.7f, -0.2f);
                FloatText.Spawn(it.Pos + Vector3.up * 2f, "灵草+1", new Color(0.25f, 0.65f, 0.35f));
                if (QuestTitle.Contains("采集")) QuestProgress = Mathf.Min(QuestTarget, QuestProgress + 1);
                Interactables.Remove(it);
                StartCoroutine(RespawnHerb(it));
                Save(); return;
            }
            if (it.Id.StartsWith("chest_"))
            {
                if (OpenedChests.Contains(it.Id)) { Toast("宝箱已经开过了"); return; }
                OpenedChests.Add(it.Id);
                int stones = Random.Range(18, 42); Data.stones += stones; Data.dans++; Data.pages++;
                GiveTreasureIfNeeded();
                Audio.Play("pickup"); Fx.Burst(it.Pos + Vector3.up * 1.5f, new Color(0.95f, 0.78f, 0.35f), 44, 7f, 0.26f, 0.9f);
                Toast("开箱：灵石+" + stones + " 回血丹+1 功法残页+1");
                Save(); return;
            }
            if (it.Id.StartsWith("stele_"))
            {
                string t; SteleTexts.TryGetValue(it.Id, out t);
                ShowDialogue("石碑", t ?? "字迹斑驳。");
                if (QuestTitle.Contains("巡逻")) AdvancePatrol(it.Pos);
                return;
            }
            if (it.Id == "portal_wild")
            {
                Player.transform.position = World.WildCenter + new Vector3(-32f, 0, 0);
                Player.FlyHeight = 0;
                Audio.Play("void"); Fx.Burst(Player.transform.position + Vector3.up * 2f, new Color(0.5f, 0.85f, 0.9f), 40, 7f, 0.26f, 0.9f);
                Toast("秘境幽谷（野外有妖族，小心）");
                if (QuestTitle.Contains("探索")) QuestProgress = QuestTarget;
                return;
            }
            if (it.Id == "portal_back")
            {
                Player.transform.position = new Vector3(44f, 0, -6f);
                Player.FlyHeight = 0;
                Audio.Play("void");
                Toast("回到宗门");
                return;
            }
        }
        IEnumerator RespawnHerb(Interactable it)
        {
            yield return new WaitForSeconds(45f);
            Interactables.Add(it);
        }
        void AdvancePatrol(Vector3 pos)
        {
            QuestProgress = Mathf.Min(QuestTarget, QuestProgress + 1);
            Toast("巡逻点 " + QuestProgress + "/" + QuestTarget);
        }
        public void ShowDialogue(string name, string text) { DialogueName = name; DialogueText = text; }
        void TalkElder(Npc elder)
        {
            if (elder == null) return;
            if (!VisitedElders.Contains(elder.Name) && elder.Name != "玄衡长老")
            {
                VisitedElders.Add(elder.Name);
                Data.contribution += 12; Data.qi += 40f;
                Toast("首次拜见" + elder.Name + "：贡献+12 灵气+40");
            }
            if (elder.Name == "玄衡长老")
            {
                if (QuestProgress >= QuestTarget && QuestTarget > 0)
                {
                    CompleteQuest();
                    ShowDialogue("玄衡长老", "做得好。奖励已入背包，下一桩任务也交给你了。");
                }
                else ShowDialogue("玄衡长老", "当前任务「" + QuestTitle + "」：" + QuestDesc + "（" + QuestProgress + "/" + QuestTarget + "）");
            }
            else ShowDialogue(elder.Name, ElderLine(elder.Name));
            Audio.Play("pickup", 0.6f);
            Save();
        }
        string ElderLine(string name)
        {
            switch (name)
            {
                case "凌霄长老": return "剑修筑基便可御剑。剑心通明，一剑开天门亦非妄言。";
                case "青囊长老": return "灵草采了放背包，点使用回血回灵。炼丹之事，下一步再教你。";
                case "欧冶长老": return "好剑需好材。装备打造，下一步开炉。";
                case "衡阵长老": return "宗门大阵护山，安全区内妖族不敢进。";
                case "白泽长老": return "妖族精血有奇效，背包里炼化可短时增攻。";
                case "朱砂长老": return "符纸环绕，灵爆追踪。功法残页集齐可增伤。";
                default: return "好好修炼。";
            }
        }
        public Npc FindNpc(string name)
        {
            foreach (var n in Npcs) if (n.Name == name) return n;
            return null;
        }
        public void SpawnNpc(Transform parent, string name, Vector3 pos, NpcMode mode, int stage, bool elder, string id, float yaw = 180f)
        {
            bool citizen = name == "百姓" || name == "守门兵士";
            int cls = elder ? 0 : (name.Contains("切磋") ? 0 : Random.Range(0, 4));
            var body = Humanoid.Create(parent, name, cls, elder ? 1.08f : citizen ? 0.98f : 1.02f, elder, citizen);
            body.transform.position = pos;
            var npc = body.gameObject.AddComponent<Npc>();
            npc.Body = body;
            npc.Init(name, mode, stage, elder, yaw);
            Npcs.Add(npc);
            if (name == "药童") _herbChild = npc;
        }

        // ---------- 任务 ----------
        static readonly string[] QuestTitles = { "清剿妖族", "采集灵草", "探索秘境", "巡逻宗门", "护送药童" };
        public void RefreshQuest(bool announce)
        {
            int idx = ((Data.questIndex % 5) + 5) % 5;
            QuestTitle = QuestTitles[idx];
            int round = Data.questRound;
            switch (idx)
            {
                case 0: QuestTarget = 4 + round * 2; QuestDesc = "去秘境幽谷击杀妖族"; break;
                case 1: QuestTarget = 3 + round; QuestDesc = "在宗门山上采集灵草（进背包）"; break;
                case 2: QuestTarget = 1; QuestDesc = "通过东侧传送门探索秘境幽谷"; break;
                case 3: QuestTarget = 3; QuestDesc = "巡逻山门、凉亭、药庐（读石碑/到点互动）"; break;
                default: QuestTarget = 1; QuestDesc = "护送药童到玄衡长老处"; break;
            }
            QuestProgress = 0; _patrolStep = 0;
            var elder = FindNpc("玄衡长老");
            if (elder) elder.SetMark("!");
            if (announce) Toast("新任务：" + QuestTitle);
        }
        void CompleteQuest()
        {
            int stones = 30 + Data.questRound * 14;
            int contrib = 16 + Data.questRound * 6;
            Data.stones += stones; Data.contribution += contrib; Data.pages++; Data.essence++;
            Audio.Play("break");
            Toast("任务完成：灵石+" + stones + " 贡献+" + contrib + " 残页+1 精血+1");
            Data.questIndex++;
            if (Data.questIndex % 5 == 0) { Data.questRound++; OpenedChests.Clear(); Toast("新一轮宗门任务，宝箱已刷新"); }
            RefreshQuest(true);
            Save();
        }
        public string SectRank
        {
            get
            {
                if (Data.contribution >= 420) return "真传弟子";
                if (Data.contribution >= 220) return "核心弟子";
                if (Data.contribution >= 90) return "内门弟子";
                return "外门弟子";
            }
        }
        public float PageBonus { get { return 1f + Mathf.Min(0.25f, (Data.pages / 5) * 0.05f); } }

        // ---------- 战斗 ----------
        public Enemy NearestEnemy(Vector3 from, float maxDist)
        {
            Enemy best = null; float bd = maxDist;
            foreach (var e in Enemies)
            {
                float d = Vector3.Distance(from, e.transform.position);
                if (d < bd) { bd = d; best = e; }
            }
            return best;
        }
        public void PlayerAttack()
        {
            if (State != GameState.Playing || Player.Meditating || Hud.OpenPanel != "") return;
            if (!Player.TryAttack()) return;
            _combo = Time.time > _comboReset ? 0 : (_combo + 1) % 3;
            _comboReset = Time.time + 0.85f;
            Player.Body.PlayAttack(_combo);
            Audio.Play("swing");
            float dmg = RealmSystem.Attack(Data.stage, Data.cls) * PageBonus *
                        (Time.time < _essenceBuffUntil ? 1.25f : 1f) * (1f + _combo * 0.22f);
            Vector3 from = Player.transform.position + Vector3.up * 1.5f;
            Vector3 dir = Player.transform.forward;
            var target = NearestEnemy(Player.transform.position, 16f);
            if (target != null) dir = (target.transform.position + Vector3.up * 1.2f - from).normalized;
            switch (Data.cls)
            {
                case 0: // 剑修月牙剑气
                    Fx.SlashProjectile(from, dir, new Color(0.65f, 0.85f, 1f), dmg, 30f, 1f + _combo * 0.18f);
                    break;
                case 1: // 练气者符光
                    Fx.SlashProjectile(from, dir, new Color(0.45f, 0.95f, 0.75f), dmg * 0.92f, 27f, 0.85f, target);
                    break;
                case 2: // 魔修血煞爪痕+吸血
                    Fx.SlashProjectile(from, dir, new Color(0.95f, 0.25f, 0.25f), dmg, 28f, 1.05f);
                    break;
                default: // 武道贴身拳罡
                    Fx.Ring(Player.transform.position + dir * 1.6f, new Color(0.95f, 0.75f, 0.35f), 3.2f, 0.35f);
                    Fx.Burst(from + dir * 1.6f, new Color(0.95f, 0.75f, 0.35f), 18, 6f, 0.24f, 0.5f);
                    for (int i = Enemies.Count - 1; i >= 0; i--)
                    {
                        var e = Enemies[i];
                        Vector3 to = e.transform.position - Player.transform.position;
                        if (to.magnitude < 3.6f && Vector3.Angle(dir, to) < 75f)
                            DamageEnemy(e, dmg * 1.15f, to.normalized);
                    }
                    break;
            }
        }
        public void ClassSkill()
        {
            if (State != GameState.Playing || _classSkillCd > 0) return;
            float cost = 14f;
            if (Mana < cost) { Toast("灵力不足"); return; }
            Mana -= cost; _classSkillCd = 5f;
            Player.Body.PlayCast();
            Audio.Play("skill");
            float dmg = RealmSystem.Attack(Data.stage, Data.cls) * 2.1f * PageBonus;
            Vector3 from = Player.transform.position + Vector3.up * 1.6f;
            var target = NearestEnemy(Player.transform.position, 26f);
            Vector3 dir = target != null ? (target.transform.position + Vector3.up * 1.2f - from).normalized : Player.transform.forward;
            switch (Data.cls)
            {
                case 0:
                    for (int i = -1; i <= 1; i++)
                        Fx.SlashProjectile(from, Quaternion.Euler(0, i * 13f, 0) * dir, new Color(0.65f, 0.85f, 1f), dmg, 32f, 1.35f);
                    break;
                case 1:
                    for (int i = 0; i < 5; i++)
                    {
                        float a = i / 5f * Mathf.PI * 2f;
                        Vector3 p = Player.transform.position + new Vector3(Mathf.Cos(a) * 1.1f, 1.7f, Mathf.Sin(a) * 1.1f);
                        Fx.SlashProjectile(p, dir, new Color(0.45f, 0.95f, 0.75f), dmg * 0.55f, 29f, 0.8f, target);
                    }
                    break;
                case 2:
                    Fx.Burst(from + dir * 2f, new Color(0.85f, 0.20f, 0.25f), 46, 8f, 0.32f, 0.9f, 0.1f);
                    for (int i = Enemies.Count - 1; i >= 0; i--)
                    {
                        var e = Enemies[i];
                        if (Vector3.Distance(e.transform.position, Player.transform.position) < 8.5f)
                        {
                            DamageEnemy(e, dmg, (e.transform.position - Player.transform.position).normalized);
                            Hp = Mathf.Min(MaxHp, Hp + dmg * 0.18f); // 吸血
                        }
                    }
                    break;
                default:
                    Fx.Ring(Player.transform.position, new Color(0.95f, 0.75f, 0.35f), 8f, 0.55f);
                    Cam.Shake = Mathf.Max(Cam.Shake, 0.22f);
                    for (int i = Enemies.Count - 1; i >= 0; i--)
                    {
                        var e = Enemies[i];
                        Vector3 to = e.transform.position - Player.transform.position;
                        if (to.magnitude < 7.5f) DamageEnemy(e, dmg * 1.1f, to.normalized, 5f);
                    }
                    break;
            }
        }
        public void Dodge()
        {
            if (State != GameState.Playing) return;
            Vector3 dir = Player.transform.forward;
            if (Player.TryRoll(dir)) Audio.Play("swing", 0.6f);
        }
        public void DamageEnemy(Enemy e, float dmg, Vector3 dir, float knock = 1.6f)
        {
            if (e == null || e.Hp <= 0) return;
            e.Hp -= dmg;
            e.Body.PlayHit();
            e.transform.position += dir * knock * 0.28f;
            Audio.Play("hit", 0.8f);
            Fx.Burst(e.transform.position + Vector3.up * 1.4f, new Color(0.85f, 0.35f, 0.30f), 14, 5f, 0.2f, 0.55f);
            FloatText.Spawn(e.transform.position + Vector3.up * 2.6f, Mathf.RoundToInt(dmg).ToString(), new Color(0.85f, 0.30f, 0.20f), 1.25f);
            if (Data.cls == 2) Hp = Mathf.Min(MaxHp, Hp + dmg * 0.05f);
            if (e.Hp <= 0) OnEnemyKilled(e);
        }
        void OnEnemyKilled(Enemy e)
        {
            Enemies.Remove(e);
            Data.kills++;
            Data.qi += 26f + e.Stage * 7f;
            Fx.Burst(e.transform.position + Vector3.up * 1.4f, new Color(0.65f, 0.45f, 0.85f), 48, 8f, 0.3f, 1f);
            Audio.Play("boom", 0.7f);
            SpawnDrop(e.transform.position, "stone", Random.Range(4, 13));
            if (Random.value < 0.20f) SpawnDrop(e.transform.position, "essence", 1); // 妖族精血20%
            if (Random.value < 0.35f) SpawnDrop(e.transform.position, "dan", 1);
            if (e.Boss || (e.Elite && Random.value < 0.4f)) GiveTreasureIfNeeded(true);
            if (QuestTitle.Contains("清剿")) QuestProgress = Mathf.Min(QuestTarget, QuestProgress + 1);
            if (e.Boss)
            {
                Data.wave++;
                Toast("大妖首领已斩！第" + Data.wave + "波");
                GiveTreasureIfNeeded(true);
            }
            Destroy(e.gameObject);
            Save();
        }
        void GiveTreasureIfNeeded(bool announce = false)
        {
            for (int i = 0; i < 3; i++)
                if (Data.treasures[i] <= 0)
                {
                    Data.treasures[i] = 1;
                    Toast("获得天材地宝：" + RealmSystem.TreasureNames[i]);
                    Audio.Play("break");
                    return;
                }
        }
        public void DamagePlayer(float dmg, Enemy attacker)
        {
            if (State != GameState.Playing || Player.RollIframes > 0) return;
            if (World.IsSafeZone(Player.transform.position)) return; // 安全区不扣血
            bool shielded = Time.time < _shieldUntil;
            float real = shielded ? dmg * 0.35f : dmg; // 剑气护体减伤65%
            Hp -= real;
            Player.Body.PlayHit();
            Cam.Shake = Mathf.Max(Cam.Shake, 0.18f);
            Audio.Play("hit");
            if (Data.vibrate) Handheld.Vibrate();
            FloatText.Spawn(Player.transform.position + Vector3.up * 2.7f, "-" + Mathf.RoundToInt(real), new Color(0.9f, 0.25f, 0.2f));
            if (shielded && attacker != null)
            {
                DamageEnemy(attacker, RealmSystem.Attack(Data.stage, Data.cls) * 1.4f,
                    (attacker.transform.position - Player.transform.position).normalized, 5f); // 反伤击退
                FloatText.Spawn(attacker.transform.position + Vector3.up * 3f, "反伤", new Color(0.4f, 0.75f, 0.95f));
            }
            if (Hp <= 0)
            {
                Hp = 0; State = GameState.Dead;
                DismissFaxiang();
                if (_shield) Destroy(_shield.gameObject);
                Player.SetFlyMode(0);
            }
        }
        public void Respawn()
        {
            Player.transform.position = new Vector3(0, 0, 30f);
            Player.SetFlyMode(0);
            foreach (var e in Enemies) Destroy(e.gameObject);
            Enemies.Clear();
            ResetVitals();
            State = GameState.Playing;
            Toast("在宗门广场醒来");
        }
        void SpawnDrop(Vector3 pos, string kind, int amount)
        {
            var g = new GameObject("Drop_" + kind);
            g.transform.position = pos + Vector3.up * 0.9f + Random.insideUnitSphere * 0.6f;
            Color c = kind == "stone" ? new Color(0.55f, 0.85f, 0.95f) : kind == "essence" ? new Color(0.9f, 0.25f, 0.3f) : new Color(0.95f, 0.8f, 0.4f);
            Build.Sph(g.transform, "orb", Vector3.zero, Vector3.one * 0.55f, Build.Mat("drop" + kind, c, 0.92f, true));
            Build.Cyl(g.transform, "beam", new Vector3(0, 1.1f, 0), new Vector3(0.16f, 2.2f, 0.16f), Build.Mat("drop" + kind, c, 0.5f, true));
            var d = g.AddComponent<Drop>(); d.Kind = kind; d.Amount = amount;
        }
        public void PickupDrop(Drop d)
        {
            Audio.Play("pickup");
            if (d.Kind == "stone") { Data.stones += d.Amount; FloatText.Spawn(d.transform.position, "灵石+" + d.Amount, new Color(0.3f, 0.7f, 0.9f)); }
            else if (d.Kind == "essence") { Data.essence++; FloatText.Spawn(d.transform.position, "妖族精血+1", new Color(0.9f, 0.3f, 0.3f)); Toast("妖族精血入背包"); }
            else { Data.dans++; FloatText.Spawn(d.transform.position, "回血丹+1", new Color(0.85f, 0.65f, 0.25f)); }
            Destroy(d.gameObject);
            Save();
        }

        public void SpawnWave(int wave, int count)
        {
            bool bossWave = wave % 5 == 0;
            for (int i = 0; i < count; i++)
            {
                float a = Random.value * Mathf.PI * 2f;
                float r = Random.Range(12f, 34f);
                Vector3 pos = World.WildCenter + new Vector3(Mathf.Cos(a) * r, 0, Mathf.Sin(a) * r);
                bool boss = bossWave && i == 0;
                bool elite = !boss && wave % 3 == 0 && i == 0;
                SpawnEnemy(pos, boss, elite);
            }
            if (bossWave) Toast("大妖首领现身秘境幽谷！");
        }
        void SpawnEnemy(Vector3 pos, bool boss, bool elite)
        {
            int stage = Mathf.Clamp(Data.stage + Random.Range(-1, 3) + (boss ? 3 : elite ? 2 : 0), 0, RealmSystem.MaxStage);
            float scale = boss ? 2.15f : elite ? 1.45f : 1.08f;
            var body = Humanoid.Create(_actorRoot, boss ? "大妖首领" : elite ? "精英妖族" : "妖族", 2, scale);
            body.transform.position = pos;
            // 妖族特征：角/红眼/利爪/尾
            Build.Cone(body.Head, "hornL", new Vector3(-0.30f, 0.62f, 0), new Vector3(0.20f, 0.75f, 0.20f), Build.Ink, new Vector3(0, 0, 24));
            Build.Cone(body.Head, "hornR", new Vector3(0.30f, 0.62f, 0), new Vector3(0.20f, 0.75f, 0.20f), Build.Ink, new Vector3(0, 0, -24));
            Build.Sph(body.Head, "redeyeL", new Vector3(-0.11f, 0.20f, 0.26f), Vector3.one * 0.09f, Build.Red);
            Build.Sph(body.Head, "redeyeR", new Vector3(0.11f, 0.20f, 0.26f), Vector3.one * 0.09f, Build.Red);
            Build.Capsule(body.Hips, "tail", new Vector3(0, -0.1f, -0.75f), new Vector3(0.20f, 1.1f, 0.20f), Build.Ink, new Vector3(58, 0, 0));
            Build.Label(body.transform, (boss ? "大妖首领·" : elite ? "精英·" : "") + RealmSystem.Name(stage),
                new Vector3(0, 3.1f, 0), 1.15f, boss ? new Color(0.85f, 0.2f, 0.15f) : new Color(0.45f, 0.25f, 0.45f));
            var e = body.gameObject.AddComponent<Enemy>();
            e.Body = body;
            float hp = RealmSystem.MaxHp(stage, 2) * (boss ? 7.5f : elite ? 2.8f : 1.15f);
            float atk = RealmSystem.Attack(stage, 2) * (boss ? 1.9f : elite ? 1.35f : 0.9f);
            e.Init(hp, atk, stage, elite, boss);
            Enemies.Add(e);
            Fx.Burst(pos + Vector3.up * 1.5f, new Color(0.55f, 0.35f, 0.75f), 26, 6f, 0.26f, 0.8f);
        }
        public Enemy BossEnemy()
        {
            foreach (var e in Enemies) if (e.Boss) return e;
            return null;
        }

        // ---------- 突破/雷劫/威压/飞行/法相/挪移 ----------
        public void TryBreakthrough()
        {
            if (State != GameState.Playing || _tribulationActive) return;
            if (Data.stage >= RealmSystem.MaxStage) { Toast("已至渡劫大圆满"); return; }
            float need = RealmSystem.QiRequired(Data.stage);
            if (Data.qi < need) { Toast("灵气不足 " + Mathf.FloorToInt(Data.qi) + "/" + Mathf.FloorToInt(need)); return; }
            if (RealmSystem.NeedsTreasure(Data.stage))
            {
                var missing = new List<string>();
                for (int i = 0; i < 3; i++) if (Data.treasures[i] <= 0) missing.Add(RealmSystem.TreasureNames[i]);
                if (missing.Count > 0) { Toast("入化神需天材地宝，还差：" + string.Join("、", missing.ToArray())); return; }
            }
            if (RealmSystem.NeedsTribulation(Data.stage))
            {
                StartCoroutine(Tribulation());
                return;
            }
            DoBreakthrough();
        }
        void DoBreakthrough()
        {
            Data.qi -= RealmSystem.QiRequired(Data.stage);
            if (RealmSystem.NeedsTreasure(Data.stage))
                for (int i = 0; i < 3; i++) Data.treasures[i] = 0;
            Data.stage++;
            ResetVitals();
            Audio.Play("break");
            Fx.Burst(Player.transform.position + Vector3.up * 2f, new Color(0.95f, 0.82f, 0.40f), 80, 9f, 0.3f, 1.3f, -0.25f);
            Fx.Ring(Player.transform.position, new Color(0.95f, 0.82f, 0.40f), 10f, 0.9f);
            Cam.Shake = Mathf.Max(Cam.Shake, 0.25f);
            Toast("突破！" + RealmSystem.Name(Data.stage));
            if (Data.stage == RealmSystem.Zhuji && Data.cls == 0) Toast("筑基！剑修可御剑飞行");
            if (Data.stage == RealmSystem.Yuanying) Toast("元婴！可凌空飞行");
            if (Data.stage == RealmSystem.Huashen) Toast("化神！解锁威压、法相、挪移");
            Save();
        }
        IEnumerator Tribulation()
        {
            _tribulationActive = true;
            Toast("雷劫降临！九道天雷，躲开蓝圈");
            Audio.Play("thunder");
            int hits = 0;
            for (int i = 0; i < 9; i++)
            {
                Vector3 target = Player.transform.position + new Vector3(Random.Range(-3.5f, 3.5f), 0, Random.Range(-3.5f, 3.5f));
                target.y = World.GroundHeight(target);
                if (target.y < -50f) target.y = Player.transform.position.y;
                var warn = Build.Cyl(null, "TribWarn", target + Vector3.up * 0.2f, new Vector3(5.4f, 0.12f, 5.4f),
                    Build.Mat("tribwarn", new Color(0.45f, 0.70f, 1f), 0.45f, true));
                Toast("雷劫 " + (i + 1) + "/9");
                yield return new WaitForSeconds(0.85f);
                Destroy(warn);
                Fx.Lightning(target);
                Audio.Play("thunder");
                Cam.Shake = Mathf.Max(Cam.Shake, 0.35f);
                if (Data.vibrate) Handheld.Vibrate();
                Vector3 pp = Player.transform.position; pp.y = target.y;
                if (Vector3.Distance(pp, target) < 2.7f)
                {
                    hits++;
                    Hp -= MaxHp * 0.12f;
                    Player.Body.PlayHit();
                    FloatText.Spawn(Player.transform.position + Vector3.up * 3f, "天雷劈中 " + hits + "/4", new Color(0.5f, 0.75f, 1f), 1.5f);
                    if (Hp <= 0) { Hp = MaxHp * 0.05f; }
                }
                yield return new WaitForSeconds(0.55f);
            }
            _tribulationActive = false;
            if (hits >= 4)
            {
                Data.qi *= 0.25f;
                Toast("渡劫失败，灵气被劈散大半");
                Audio.Play("boom");
            }
            else DoBreakthrough();
            Save();
        }
        public void Pressure()
        {
            if (Data.stage < RealmSystem.Huashen) { Toast("化神期解锁威压"); return; }
            if (_pressureCd > 0) return;
            _pressureCd = 8f;
            Player.Body.PlayCast();
            Audio.Play("boom", 0.8f);
            Fx.Ring(Player.transform.position, new Color(0.95f, 0.78f, 0.35f), 19f, 0.8f);
            Cam.Shake = Mathf.Max(Cam.Shake, 0.3f);
            int count = 0;
            foreach (var e in Enemies)
                if (e.Stage < Data.stage && Vector3.Distance(e.transform.position, Player.transform.position) < 19f)
                { e.KneelTimer = 5f; FloatText.Spawn(e.transform.position + Vector3.up * 3f, "威压跪伏", new Color(0.85f, 0.65f, 0.2f)); count++; }
            foreach (var n in Npcs)
                if (n.Stage < Data.stage && Vector3.Distance(n.transform.position, Player.transform.position) < 19f)
                { n.KneelTimer = 5f; count++; }
            Toast("威压释放，" + count + " 人跪伏");
        }
        public void ToggleFlySword()
        {
            if (Data.cls != 0) { Toast("只有剑修可御剑飞行"); return; }
            if (Data.stage < RealmSystem.Zhuji) { Toast("剑修到筑基期可御剑飞行"); return; }
            if (Player.FlyMode == 1) { Player.SetFlyMode(0); Toast("收剑落地"); }
            else { Player.SetFlyMode(1); Audio.Play("skill"); Toast("御剑飞行（耗灵力）"); StopMeditate(); }
        }
        public void ToggleHover()
        {
            if (Data.stage < RealmSystem.Yuanying) { Toast("元婴期可凌空飞行"); return; }
            if (Player.FlyMode == 2) { Player.SetFlyMode(0); Toast("收势落地"); }
            else { Player.SetFlyMode(2); Audio.Play("skill"); Toast("凌空飞行"); StopMeditate(); }
        }
        public void ToggleFaxiang()
        {
            if (Data.stage < RealmSystem.Huashen) { Toast("化神期解锁法相"); return; }
            if (_faxiang != null) { DismissFaxiang(); Toast("收起法相"); return; }
            if (_faxiangCd > 0) return;
            _faxiangCd = 2f;
            var g = new GameObject("Faxiang");
            g.transform.position = Player.transform.position - Player.transform.forward * 3.4f;
            g.transform.rotation = Player.transform.rotation;
            _faxiang = g.AddComponent<Faxiang>();
            Player.Body.PlayCast();
            Audio.Play("boom", 0.9f);
            Cam.Shake = Mathf.Max(Cam.Shake, 0.4f);
            // 召唤威压
            foreach (var e in Enemies)
                if (e.Stage < Data.stage && Vector3.Distance(e.transform.position, Player.transform.position) < 20f) e.KneelTimer = 5f;
            foreach (var n in Npcs)
                if (n.Stage < Data.stage && Vector3.Distance(n.transform.position, Player.transform.position) < 20f) n.KneelTimer = 5f;
            Toast("法相虚影降临，低境界者跪伏");
        }
        void DismissFaxiang()
        {
            if (_faxiang != null)
            {
                Fx.Burst(_faxiang.transform.position + Vector3.up * 6f, new Color(0.55f, 0.9f, 0.85f), 40, 8f, 0.3f, 0.9f, -0.1f);
                Destroy(_faxiang.gameObject);
                _faxiang = null;
            }
        }
        public bool FaxiangActive { get { return _faxiang != null; } }
        public void VoidTeleport()
        {
            if (Data.stage < RealmSystem.Huashen) { Toast("化神期解锁挪移"); return; }
            if (_teleportCd > 0) return;
            if (Mana < 14f) { Toast("灵力不足"); return; }
            Mana -= 14f; _teleportCd = 3.5f;
            StartCoroutine(VoidTeleportCo());
        }
        IEnumerator VoidTeleportCo()
        {
            Vector3 from = Player.transform.position;
            Vector3 dir = Player.transform.forward; dir.y = 0; dir.Normalize();
            Vector3 dest = from + dir * 22f;
            float gy = World.GroundHeight(dest);
            if (gy < -50f)
            {
                // 落点在虚空则缩短距离找落点
                for (float d = 18f; d > 6f; d -= 3f)
                {
                    dest = from + dir * d;
                    gy = World.GroundHeight(dest);
                    if (gy > -50f) break;
                }
            }
            float yaw = Player.transform.eulerAngles.y;
            var tear1 = Fx.VoidTear(from + dir * 1.6f + Vector3.up * 2.6f, yaw, 1.15f);
            Audio.Play("void");
            Cam.Shake = Mathf.Max(Cam.Shake, 0.28f);
            yield return new WaitForSeconds(0.32f);
            Player.transform.position = new Vector3(dest.x, (gy > -50f ? gy : from.y) + Player.FlyHeight, dest.z);
            var tear2 = Fx.VoidTear(Player.transform.position - dir * 1.6f + Vector3.up * 2.6f, yaw, 1.15f);
            Audio.Play("void", 0.8f);
            Toast("挪移·撕裂虚空");
            yield return new WaitForSeconds(0.75f);
            Destroy(tear1); Destroy(tear2);
        }

        // ---------- 测试A功法四技能 ----------
        public void LearnTestA()
        {
            if (Data.learnedTestA) { Toast("已学习测试A功法"); return; }
            Data.learnedTestA = true;
            Audio.Play("break");
            Toast("学会测试A功法：一剑开天门/万剑归宗/裂空斩/剑气护体");
            Save();
        }
        bool SpendTestA(int idx, float cost, float cd)
        {
            if (!Data.learnedTestA) { Hud.OpenPanel = "skill"; Toast("先学习测试A功法"); return false; }
            if (TestACd[idx] > 0) return false;
            if (Mana < cost) { Toast("灵力不足"); return false; }
            Mana -= cost; TestACd[idx] = cd;
            Player.Body.PlayCast();
            return true;
        }
        public void TestA1_OpenHeavenGate() // 一剑开天门
        {
            if (!SpendTestA(0, 45f, 18f)) return;
            StartCoroutine(OpenHeavenGateCo());
        }
        IEnumerator OpenHeavenGateCo()
        {
            var target = NearestEnemy(Player.transform.position, 42f);
            Vector3 center = target != null ? target.transform.position
                : Player.transform.position + Player.transform.forward * 14f;
            float gy = World.GroundHeight(center); if (gy < -50f) gy = center.y;
            center.y = gy;
            Toast("一剑开天门！");
            Audio.Play("skill");
            // 云层消散：云环推开
            var cloudRing = new GameObject("CloudRing");
            for (int i = 0; i < 14; i++)
            {
                float a = i / 14f * Mathf.PI * 2f;
                Build.Sph(cloudRing.transform, "cloudpuff",
                    center + new Vector3(Mathf.Cos(a) * 7f, 30f, Mathf.Sin(a) * 7f),
                    new Vector3(7f, 2.4f, 5f), Build.Cloud);
            }
            var warn = Build.Cyl(null, "GateWarn", center + Vector3.up * 0.25f, new Vector3(18f, 0.14f, 18f),
                Build.Mat("gatewarn", new Color(0.95f, 0.78f, 0.35f), 0.4f, true));
            // 巨剑自云中穿越
            var sword = new GameObject("HeavenSword");
            sword.transform.position = center + Vector3.up * 46f;
            Build.Box(sword.transform, "gblade", new Vector3(0, 4f, 0), new Vector3(1.7f, 13f, 0.4f),
                Build.Mat("blade", new Color(0.88f, 0.92f, 0.95f), 1f, true));
            Build.Cone(sword.transform, "gtip", new Vector3(0, -3.6f, 0), new Vector3(1.7f, 2.4f, 0.4f),
                Build.Mat("blade", new Color(0.88f, 0.92f, 0.95f), 1f, true), new Vector3(180, 0, 0));
            Build.Box(sword.transform, "gguard", new Vector3(0, 10.8f, 0), new Vector3(5.2f, 0.8f, 1.1f), Build.Gold);
            Build.Cyl(sword.transform, "ghandle", new Vector3(0, 12.6f, 0), new Vector3(0.55f, 3.2f, 0.55f), Build.Wood);
            var trail = sword.AddComponent<TrailRenderer>();
            trail.time = 0.55f; trail.startWidth = 3.2f; trail.endWidth = 0f;
            trail.material = Build.Mat("gatetrail", new Color(0.85f, 0.92f, 1f), 0.65f, true);
            float t = 0;
            while (t < 1f)
            {
                t += Time.deltaTime / 0.85f;
                float ease = t * t; // 加速穿越，破风感
                sword.transform.position = center + Vector3.up * Mathf.Lerp(46f, 4.6f, ease);
                cloudRing.transform.localScale = Vector3.one * (1f + t * 1.6f);
                if (t > 0.55f && t < 0.62f) Audio.Play("void");
                Cam.Shake = Mathf.Max(Cam.Shake, t * 0.22f);
                yield return null;
            }
            Destroy(warn);
            Audio.Play("boom");
            Cam.Shake = 0.65f;
            if (Data.vibrate) Handheld.Vibrate();
            Fx.Ring(center, new Color(0.95f, 0.82f, 0.40f), 13f, 0.8f);
            Fx.Burst(center + Vector3.up * 1.5f, new Color(0.90f, 0.85f, 0.70f), 90, 13f, 0.38f, 1.2f);
            FloatText.Spawn(center + Vector3.up * 7f, "巨剑砸地，山摇地动", new Color(0.85f, 0.65f, 0.2f), 1.9f);
            float dmg = RealmSystem.Attack(Data.stage, Data.cls) * 6.5f * PageBonus;
            for (int i = Enemies.Count - 1; i >= 0; i--)
            {
                var e = Enemies[i];
                Vector3 to = e.transform.position - center;
                if (to.magnitude < 9.5f) DamageEnemy(e, dmg, to.normalized, 7f);
            }
            yield return new WaitForSeconds(1.15f);
            float rise = 0;
            while (rise < 1f)
            {
                rise += Time.deltaTime / 0.8f;
                sword.transform.position += Vector3.up * Time.deltaTime * 34f;
                yield return null;
            }
            Destroy(sword); Destroy(cloudRing);
        }
        public void TestA2_TenThousandSwords() // 万剑归宗
        {
            if (!SpendTestA(1, 30f, 12f)) return;
            StartCoroutine(TenThousandCo());
        }
        IEnumerator TenThousandCo()
        {
            Toast("万剑归宗！");
            Audio.Play("skill");
            var target = NearestEnemy(Player.transform.position, 40f);
            // 借周围切磋弟子的剑（离手悬浮，射完归还的表现：弟子武器暂时隐藏）
            var borrowed = new List<Npc>();
            foreach (var n in Npcs)
            {
                if (borrowed.Count >= 6) break;
                if (n.Mode == NpcMode.Spar && Vector3.Distance(n.transform.position, Player.transform.position) < 26f)
                {
                    borrowed.Add(n);
                    if (n.Body.ClassWeapons[0]) n.Body.ClassWeapons[0].SetActive(false);
                    FloatText.Spawn(n.transform.position + Vector3.up * 3f, "剑被御走", new Color(0.5f, 0.7f, 0.9f));
                }
            }
            int count = 18;
            var swords = new GameObject[count];
            Vector3 center = Player.transform.position + Vector3.up * 2.2f;
            for (int i = 0; i < count; i++)
            {
                swords[i] = Fx.MiniSword(null, center, 1.15f, new Color(0.70f, 0.88f, 1f));
            }
            float t = 0;
            while (t < 0.85f)
            {
                t += Time.deltaTime;
                center = Player.transform.position + Vector3.up * 2.2f;
                for (int i = 0; i < count; i++)
                {
                    if (swords[i] == null) continue;
                    Vector3 want;
                    if (i < 10) // 身周一圈
                    {
                        float a = Time.time * 1.6f + i / 10f * Mathf.PI * 2f;
                        want = center + new Vector3(Mathf.Cos(a) * 3.1f, Mathf.Sin(Time.time * 3f + i) * 0.3f, Mathf.Sin(a) * 3.1f);
                    }
                    else // 背后扇面
                    {
                        float spread = (i - 13.5f) * 0.30f;
                        Vector3 back = Quaternion.Euler(0, spread * Mathf.Rad2Deg, 0) * (-Player.transform.forward);
                        want = center + back * 3.4f + Vector3.up * (0.6f + Mathf.Abs(i - 13.5f) * 0.42f);
                    }
                    swords[i].transform.position = Vector3.Lerp(swords[i].transform.position, want, Time.deltaTime * 9f);
                    Vector3 aim = target != null ? target.transform.position + Vector3.up * 1.3f
                        : Player.transform.position + Player.transform.forward * 18f;
                    swords[i].transform.rotation = Quaternion.Slerp(swords[i].transform.rotation,
                        Quaternion.LookRotation((aim - swords[i].transform.position).normalized), Time.deltaTime * 8f);
                }
                yield return null;
            }
            float dmgEach = RealmSystem.Attack(Data.stage, Data.cls) * 0.85f * PageBonus;
            for (int i = 0; i < count; i++)
            {
                if (swords[i] != null)
                {
                    Vector3 aim = target != null ? target.transform.position + Vector3.up * 1.3f
                        : Player.transform.position + Player.transform.forward * 20f;
                    Vector3 dir = (aim - swords[i].transform.position).normalized;
                    var pr = swords[i].AddComponent<Projectile>();
                    pr.Vel = dir * 38f; pr.Damage = dmgEach; pr.Homing = target; pr.Life = 2.4f;
                }
                Audio.Play("swing", 0.45f);
                yield return new WaitForSeconds(0.07f);
            }
            yield return new WaitForSeconds(1.2f);
            foreach (var n in borrowed)
                if (n.Body.ClassWeapons[0]) n.Body.ClassWeapons[0].SetActive(true);
        }
        public void TestA3_VoidSlash() // 裂空斩
        {
            if (!SpendTestA(2, 18f, 7f)) return;
            StartCoroutine(VoidSlashCo());
        }
        IEnumerator VoidSlashCo()
        {
            Toast("裂空斩！");
            Audio.Play("void");
            Vector3 from = Player.transform.position + Vector3.up * 1.6f;
            Vector3 dir = Player.transform.forward;
            var target = NearestEnemy(Player.transform.position, 30f);
            if (target != null) dir = (target.transform.position + Vector3.up * 1.2f - from).normalized;
            Fx.SlashProjectile(from, dir, new Color(0.70f, 0.45f, 1f),
                RealmSystem.Attack(Data.stage, Data.cls) * 2.4f * PageBonus, 34f, 2.1f);
            Cam.Shake = Mathf.Max(Cam.Shake, 0.3f);
            // 周围虚空破碎，裂缝射剑刃
            var tears = new List<GameObject>();
            for (int i = 0; i < 5; i++)
            {
                float a = i / 5f * Mathf.PI * 2f + Random.value;
                Vector3 p = Player.transform.position + new Vector3(Mathf.Cos(a) * 5.5f, 2.6f, Mathf.Sin(a) * 5.5f);
                tears.Add(Fx.VoidTear(p, Random.Range(0f, 360f), 0.85f));
            }
            yield return new WaitForSeconds(0.38f);
            foreach (var tear in tears)
            {
                Vector3 aim = target != null ? target.transform.position + Vector3.up * 1.3f
                    : Player.transform.position + Player.transform.forward * 18f;
                Vector3 d = (aim - tear.transform.position).normalized;
                Fx.SlashProjectile(tear.transform.position, d, new Color(0.75f, 0.55f, 1f),
                    RealmSystem.Attack(Data.stage, Data.cls) * 1.05f * PageBonus, 36f, 1.0f, target);
                Audio.Play("swing", 0.55f);
                yield return new WaitForSeconds(0.13f);
            }
            yield return new WaitForSeconds(0.8f);
            foreach (var tear in tears) Destroy(tear);
        }
        public void TestA4_SwordShield() // 剑气护体
        {
            if (!SpendTestA(3, 15f, 14f)) return;
            if (_shield) Destroy(_shield.gameObject);
            var g = new GameObject("SwordShield");
            g.transform.SetParent(Player.transform, false);
            _shield = g.AddComponent<SwordShield>();
            _shield.Until = Time.time + 6f;
            _shieldUntil = Time.time + 6f;
            Audio.Play("skill");
            Toast("剑气护体：减伤65%并反伤，持续6秒");
        }

        // ---------- 背包使用 ----------
        public void UseItem(string kind)
        {
            switch (kind)
            {
                case "herb":
                    if (Data.herbs <= 0) { Toast("没有灵草，去宗门山上采"); return; }
                    Data.herbs--; Hp = Mathf.Min(MaxHp, Hp + MaxHp * 0.25f); Mana = Mathf.Min(MaxMana, Mana + MaxMana * 0.25f);
                    Toast("服用灵草，气血灵力恢复"); break;
                case "dan":
                    if (Data.dans <= 0) { Toast("没有回血丹"); return; }
                    Data.dans--; Hp = Mathf.Min(MaxHp, Hp + MaxHp * 0.40f);
                    Toast("服用回血丹"); break;
                case "stone":
                    if (Data.stones < 5) { Toast("灵石不足5"); return; }
                    Data.stones -= 5; Mana = Mathf.Min(MaxMana, Mana + MaxMana * 0.45f);
                    Toast("炼化灵石回复灵力"); break;
                case "essence":
                    if (Data.essence <= 0) { Toast("没有妖族精血"); return; }
                    Data.essence--; _essenceBuffUntil = Time.time + 30f;
                    Toast("炼化精血，攻击+25%持续30秒"); break;
                case "cushion":
                    StartMeditate(); return;
                case "testa":
                    LearnTestA(); return;
            }
            Audio.Play("pickup");
            Save();
        }
        public void StartMeditate()
        {
            if (Player.FlyMode != 0) Player.SetFlyMode(0);
            Player.Meditating = true;
            Toast("蒲团放下，盘坐修炼（移动/攻击起身）");
            Audio.Play("pickup", 0.6f);
        }
        public void StopMeditate()
        {
            if (Player.Meditating) Player.Meditating = false;
        }

        // ---------- 流程 ----------
        public void StartGame(bool newGame)
        {
            if (newGame)
            {
                int cls = Data.cls;
                Data = new SaveData { cls = cls };
                OpenedChests.Clear(); VisitedElders.Clear();
                foreach (var e in Enemies) Destroy(e.gameObject);
                Enemies.Clear();
                DismissFaxiang();
                Player.SetFlyMode(0);
                Player.transform.position = new Vector3(0, 0, 30f);
                RefreshQuest(false);
            }
            Player.RefreshClassVisuals();
            ResetVitals();
            State = GameState.Playing;
            Save();
            Toast(RealmSystem.ClassNames[Data.cls] + "·" + RealmSystem.Name(Data.stage) + "，宗门安全区自由探索");
        }
        public void SetClass(int cls)
        {
            Data.cls = cls;
            Player.RefreshClassVisuals();
            ResetVitals();
        }
        public void ClearSave()
        {
            SaveSystem.Clear();
            Data = new SaveData();
            Player.RefreshClassVisuals();
            ResetVitals();
            RefreshQuest(false);
            Toast("存档已清除");
        }
    }
}
