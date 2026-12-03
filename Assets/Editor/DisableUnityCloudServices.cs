#if UNITY_EDITOR
using System;
using System.Reflection;
using System.Text;
using UnityEditor;
using UnityEngine;

/// <summary>
/// 一次性关闭 Unity 云端服务（Analytics / Crash Reporting / Performance Reporting）。
///
/// 背景：抖音小游戏运行时，Unity 这几项服务会主动请求
///   config.uca.cloud.unity3d.com / api.uca.cloud.unity3d.com
///   cdp.cloud.unity3d.com / cdp.cloud.unity.cn
/// 这些域名不在小游戏请求白名单里，控制台会刷一片 errNo:21100 红字。
/// 本项目完全不需要这些上报，直接关掉即可，控制台就干净了。
///
/// 编译后自动执行一次；执行完本文件可以删掉。
/// </summary>
[InitializeOnLoad]
public static class DisableUnityCloudServices
{
    const string kDone = "DisableUnityCloudServices.Done.v1";

    static DisableUnityCloudServices()
    {
        EditorApplication.delayCall += Run;
    }

    static void Run()
    {
        if (SessionState.GetBool(kDone, false)) return;
        SessionState.SetBool(kDone, true);

        // 1) 走官方 API 关掉（内存态，随后被第 2 步持久化）
        bool apiAnalytics = SetStaticBool("UnityEditor.Analytics.AnalyticsSettings", "enabled", false);
        bool apiCrash = SetStaticBool("UnityEditor.CrashReporting.CrashReportingSettings", "enabled", false);
        bool apiPerf = SetStaticBool("UnityEditor.PerformanceReportingSettings", "enabled", false)
                       || SetStaticBool("UnityEditor.PerformanceReporting.PerformanceReportingSettings", "enabled", false);

        // 2) 直接改 ProjectSettings/UnityConnectSettings.asset，确保落到配置文件
        int changed = ApplyAssetFix();

        Debug.Log(string.Format(
            "[CloudOff] 完成。API: analytics={0} crash={1} perf={2}；配置文件关闭开关 {3} 项。",
            apiAnalytics, apiCrash, apiPerf, changed));
    }

    static bool SetStaticBool(string typeName, string propName, bool value)
    {
        try
        {
            Type t = Type.GetType(typeName + ", UnityEditor");
            if (t == null)
            {
                foreach (Assembly asm in AppDomain.CurrentDomain.GetAssemblies())
                {
                    t = asm.GetType(typeName);
                    if (t != null) break;
                }
            }
            if (t == null) return false;

            PropertyInfo p = t.GetProperty(propName,
                BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static);
            if (p == null || !p.CanWrite) return false;

            p.SetValue(null, value, null);
            return true;
        }
        catch (Exception e)
        {
            Debug.LogWarning("[CloudOff] " + typeName + " 设置失败: " + e.Message);
            return false;
        }
    }

    static int ApplyAssetFix()
    {
        UnityEngine.Object[] objs =
            AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/UnityConnectSettings.asset");
        if (objs == null || objs.Length == 0)
        {
            Debug.LogWarning("[CloudOff] 读不到 UnityConnectSettings.asset，请在 Project Settings 里手动关闭。");
            return 0;
        }

        SerializedObject so = new SerializedObject(objs[0]);
        SerializedProperty it = so.GetIterator();
        StringBuilder before = new StringBuilder();
        int changed = 0;

        while (it.NextVisible(true))
        {
            if (it.propertyType != SerializedPropertyType.Boolean) continue;

            string path = it.propertyPath;
            before.Append(path).Append('=').Append(it.boolValue).Append("; ");

            bool target =
                path.StartsWith("UnityAnalyticsSettings.", StringComparison.Ordinal) ||
                path.StartsWith("CrashReportingSettings.", StringComparison.Ordinal) ||
                path.StartsWith("PerformanceReportingSettings.", StringComparison.Ordinal);

            if (target && it.boolValue)
            {
                it.boolValue = false;
                changed++;
            }
        }

        so.ApplyModifiedProperties();
        AssetDatabase.SaveAssets();

        Debug.Log("[CloudOff] 修改前: " + before);
        return changed;
    }
}
#endif
