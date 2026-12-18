using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace JianQi.EditorTools
{
    /// <summary>一键打包安卓 APK：菜单 JianQi/Build Android APK。
    /// 需 Unity 已装 Android Build Support（含 SDK/NDK/JDK）。</summary>
    public static class BuildAndroid
    {
        [MenuItem("JianQi/Build Android APK")]
        public static void Build()
        {
            PlayerSettings.companyName = "JianQi";
            PlayerSettings.productName = "剑气";
            PlayerSettings.SetApplicationIdentifier(BuildTargetGroup.Android, "com.john.jianqi");
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.LandscapeLeft;
            PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel24;
            PlayerSettings.Android.targetSdkVersion = AndroidSdkVersions.AndroidApiLevelAuto;
            PlayerSettings.SetScriptingBackend(BuildTargetGroup.Android, ScriptingImplementation.IL2CPP);
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
            var scenes = new[] { "Assets/Scenes/Main.unity" };
            string path = EditorUtility.SaveFilePanel("保存 APK", "", "jianqi.apk", "apk");
            if (string.IsNullOrEmpty(path)) return;
            var report = BuildPipeline.BuildPlayer(scenes, path, BuildTarget.Android, BuildOptions.None);
            if (report.summary.result == BuildResult.Succeeded)
                EditorUtility.DisplayDialog("打包成功", "APK 已生成：\n" + path, "好");
            else
                EditorUtility.DisplayDialog("打包失败", "请确认已安装 Android Build Support 模块，查看 Console 报错。", "好");
        }

        [MenuItem("JianQi/Play From Empty Scene")]
        public static void PlayHint()
        {
            EditorUtility.DisplayDialog("运行方式",
                "打开 Assets/Scenes/Main.unity 点 Play 即可。\n世界、人物、HUD 全部由代码生成，不用摆场景。", "好");
        }
    }
}
