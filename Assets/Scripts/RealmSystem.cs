using System.Collections.Generic;

namespace JianQi
{
    /// <summary>统一境界：练气十五层；筑基/结丹/元婴/化神/炼虚/合体/大乘/渡劫各分初期/中期/后期/大圆满，共47阶段。
    /// 修炼类别不变：剑修、普通练气者、魔修、武道，四类共用同一套境界。</summary>
    public static class RealmSystem
    {
        public static readonly string[] ClassNames = { "剑修", "普通练气者", "魔修", "武道" };
        public static readonly string[] ClassSkillNames = { "剑气", "灵爆", "血煞", "拳罡" };
        public static readonly string[] TreasureNames = { "九叶灵芝", "玄天灵髓", "凤凰羽" };

        static List<string> _names;
        public static List<string> Names
        {
            get
            {
                if (_names != null) return _names;
                _names = new List<string>();
                string[] cn = { "一", "二", "三", "四", "五", "六", "七", "八", "九", "十", "十一", "十二", "十三", "十四", "十五" };
                for (int i = 0; i < 15; i++) _names.Add("练气" + cn[i] + "层");
                string[] majors = { "筑基", "结丹", "元婴", "化神", "炼虚", "合体", "大乘", "渡劫" };
                string[] subs = { "初期", "中期", "后期", "大圆满" };
                foreach (var m in majors) foreach (var s in subs) _names.Add(m + s);
                return _names; // 15 + 8*4 = 47
            }
        }

        public static int MaxStage { get { return Names.Count - 1; } }
        public static string Name(int stage)
        {
            if (stage < 0) stage = 0; if (stage > MaxStage) stage = MaxStage;
            return Names[stage];
        }
        // 关键阶段下标
        public const int Zhuji = 15;      // 筑基初期：剑修可御剑
        public const int Yuanying = 23;   // 元婴初期：可凌空
        public const int YuanyingFull = 26;
        public const int Huashen = 27;    // 化神初期：威压/法相/挪移，之后突破渡雷劫

        public static float QiRequired(int stage) // 从 stage 突破到 stage+1 所需灵气
        {
            float b = 60f * UnityEngine.Mathf.Pow(1.32f, stage);
            if ((stage + 1) % 4 == 3 && stage >= 14) b *= 2.2f; // 大境界门槛
            return UnityEngine.Mathf.Round(b);
        }
        public static float MaxHp(int stage, int cls)
        {
            float b = 120f * UnityEngine.Mathf.Pow(1.22f, stage);
            if (cls == 3) b *= 1.35f; if (cls == 2) b *= 1.1f;
            return UnityEngine.Mathf.Round(b);
        }
        public static float Attack(int stage, int cls)
        {
            float b = 14f * UnityEngine.Mathf.Pow(1.20f, stage);
            if (cls == 0) b *= 1.15f; if (cls == 1) b *= 0.95f;
            return b;
        }
        public static float MaxMana(int stage) // 灵力随境界涨
        {
            return UnityEngine.Mathf.Round(60f * UnityEngine.Mathf.Pow(1.18f, stage));
        }
        public static bool NeedsTreasure(int stage) { return stage == YuanyingFull; } // 元婴大圆满->化神需天材地宝
        public static bool NeedsTribulation(int stage) { return stage >= Huashen; }   // 化神之后突破渡雷劫
        public static string NextHint(int stage)
        {
            if (stage >= MaxStage) return "已至渡劫大圆满";
            string s = "下一境：" + Name(stage + 1);
            if (NeedsTreasure(stage)) s += "（需九叶灵芝、玄天灵髓、凤凰羽）";
            else if (NeedsTribulation(stage)) s += "（需渡九道雷劫）";
            return s;
        }
    }
}
