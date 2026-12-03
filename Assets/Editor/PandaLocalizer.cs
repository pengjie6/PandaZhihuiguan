// 熊猫指挥官 - 全项目中文化 + 字体统一工具
// 用法（Editor 菜单）：工具/熊猫中文化/...
// 用法（命令行）：-batchmode -quit -executeMethod PandaLocalizer.BatchDump / BatchApply
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

public static class PandaLocalizer
{
    public const string FONT_PATH = "Assets/AdSDK/Font/DroidSansFallback.ttf";
    public const string DUMP_PATH = "Logs/panda_texts.json";
    public const string DICT_PATH = "panda_translations.json";
    public const string REPORT_PATH = "Logs/panda_report.json";

    [Serializable]
    public class Item
    {
        public string asset;
        public string path;
        public string text;
        public string font;
        public int size;
    }

    [Serializable]
    public class ItemList
    {
        public List<Item> items = new List<Item>();
    }

    [Serializable]
    public class Pair
    {
        public string en;
        public string zh;
    }

    [Serializable]
    public class DictFile
    {
        public List<Pair> entries = new List<Pair>();
    }

    [Serializable]
    public class Unmatched
    {
        public string asset;
        public string path;
        public string text;
    }

    [Serializable]
    public class Report
    {
        public int totalTexts;
        public int changedTexts;
        public int fontChanged;
        public int skippedPrefabs;
        public List<Unmatched> unmatched = new List<Unmatched>();
        public List<string> errors = new List<string>();
    }

    // ---------------- 菜单 ----------------

    [MenuItem("工具/熊猫中文化/1. 导出全部英文文本", false, 1)]
    public static void MenuDump()
    {
        Dump();
        EditorUtility.DisplayDialog("完成", "文本已导出到 " + DUMP_PATH, "好");
    }

    [MenuItem("工具/熊猫中文化/2. 应用中文 + 统一字体", false, 2)]
    public static void MenuApply()
    {
        var r = Apply();
        EditorUtility.DisplayDialog("完成",
            string.Format("共发现 {0} 处文本，替换 {1} 处，改字体 {2} 处，未匹配 {3} 条。\n报告：" + REPORT_PATH,
                r.totalTexts, r.changedTexts, r.fontChanged, r.unmatched.Count), "好");
    }

    [MenuItem("工具/熊猫中文化/3. 一键执行（导出 + 应用）", false, 3)]
    public static void MenuOneClick()
    {
        Dump();
        MenuApply();
    }

    // 命令行入口
    public static void BatchDump()
    {
        try { Dump(); }
        catch (Exception e) { Debug.LogError("[PandaLocalizer] Dump 失败: " + e); throw; }
    }

    public static void BatchApply()
    {
        try { Apply(); }
        catch (Exception e) { Debug.LogError("[PandaLocalizer] Apply 失败: " + e); throw; }
    }

    /// <summary>
    /// 兜底方案：直接修改 prefab 资源对象再 SaveAssets。
    /// 用于 SaveAsPrefabAsset 返回 false 的几个预制体。
    /// </summary>
    public static void BatchApplyDirect()
    {
        var font = AssetDatabase.LoadAssetAtPath<Font>(FONT_PATH);
        if (font == null) throw new Exception("找不到字体：" + FONT_PATH);
        var map = LoadMap();

        string[] paths =
        {
            "Assets/Prefab/Canvas/Canvas.prefab",
            "Assets/Prefab/Canvas/NativeAds.prefab",
            "Assets/Prefab/PopUpHolderNoVideo.prefab",
            "Assets/Prefabs/GameplayStages/Canvas.prefab",
            "Assets/Prefabs/Spajanje/PandaPanel.prefab",
            "Assets/Prefabs/DailyRewardHolder.prefab",
            "Assets/Prefabs/Canvas.prefab",
        };

        var report = new Report();
        foreach (var path in paths)
        {
            var main = AssetDatabase.LoadMainAssetAtPath(path) as GameObject;
            if (main == null) { Debug.Log("[Direct] 读不到 " + path); continue; }
            Debug.Log("[Direct] " + path + " type=" + PrefabUtility.GetPrefabAssetType(main) +
                      " instanceStatus=" + PrefabUtility.GetPrefabInstanceStatus(main));

            var texts = main.GetComponentsInChildren<Text>(true);
            int changed = 0, fontChanged = 0;
            foreach (var t in texts)
            {
                report.totalTexts++;
                var so = new SerializedObject(t);
                var pText = so.FindProperty("m_Text");
                if (pText == null) continue;
                var pFontData = so.FindProperty("m_FontData");
                var pFont = pFontData != null ? pFontData.FindPropertyRelative("m_Font") : null;
                if (pFont != null && (pFont.objectReferenceValue as Font) != font)
                {
                    pFont.objectReferenceValue = font;
                    fontChanged++;
                }
                string cur = pText.stringValue, zh;
                if (!string.IsNullOrEmpty(cur) && Lookup(map, cur, out zh))
                {
                    if (zh != cur) { pText.stringValue = zh; changed++; }
                }
                else if (NeedsTranslation(cur))
                {
                    report.unmatched.Add(new Unmatched { asset = path, path = HierarchyPath(t.transform), text = cur });
                }
                so.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(t);
            }
            EditorUtility.SetDirty(main);
            AssetDatabase.SaveAssets();
            Debug.Log("[Direct] " + path + " texts=" + texts.Length + " 改文本=" + changed + " 改字体=" + fontChanged);
        }

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Directory.CreateDirectory("Logs");
        File.WriteAllText(REPORT_PATH, JsonUtility.ToJson(report, true), new UTF8Encoding(false));
        Debug.Log("[Direct] 完成 未匹配 " + report.unmatched.Count);
    }

    public static void BatchDiagnose()
    {
        string[] paths =
        {
            "Assets/Prefabs/GameplayStages/Canvas.prefab",
            "Assets/Prefab/Canvas/Canvas.prefab",
            "Assets/Prefabs/Spajanje/PandaPanel.prefab",
            "Assets/Prefabs/DailyRewardHolder.prefab",
        };
        foreach (var path in paths)
        {
            GameObject root = null;
            try
            {
                root = PrefabUtility.LoadPrefabContents(path);
                var texts = root.GetComponentsInChildren<Text>(true);
                Debug.Log("[诊断] " + path + " assetType=" + PrefabUtility.GetPrefabAssetType(root) + " texts=" + texts.Length);
                int i = 0;
                foreach (var t in texts)
                {
                    if (++i > 3) break;
                    var so = new SerializedObject(t);
                    var pText = so.FindProperty("m_Text");
                    Debug.Log("[诊断]   " + t.name + " status=" + PrefabUtility.GetPrefabInstanceStatus(t) +
                              " partOfInstance=" + PrefabUtility.IsPartOfPrefabInstance(t) +
                              " hasProp=" + (pText != null) + " val=" + (pText != null ? pText.stringValue : "NULL"));
                    if (pText != null)
                    {
                        pText.stringValue = "测试文本";
                        bool ok = so.ApplyModifiedPropertiesWithoutUndo();
                        Debug.Log("[诊断]      apply=" + ok + " t.text=" + t.text);
                        if (PrefabUtility.IsPartOfPrefabInstance(t))
                            PrefabUtility.RecordPrefabInstancePropertyModifications(t);
                    }
                }
            }
            catch (Exception e)
            {
                Debug.Log("[诊断] " + path + " 异常: " + e);
            }
            finally
            {
                if (root != null) PrefabUtility.UnloadPrefabContents(root);
            }
        }
    }

    // ---------------- 导出 ----------------

    static List<string> PrefabPaths()
    {
        return AssetDatabase.FindAssets("t:Prefab", new[] { "Assets" })
            .Select(AssetDatabase.GUIDToAssetPath)
            .Where(p => p.EndsWith(".prefab", StringComparison.OrdinalIgnoreCase))
            .OrderBy(p => p)
            .ToList();
    }

    static List<string> ScenePaths()
    {
        return AssetDatabase.FindAssets("t:Scene", new[] { "Assets" })
            .Select(AssetDatabase.GUIDToAssetPath)
            .Where(p => p.EndsWith(".unity", StringComparison.OrdinalIgnoreCase))
            .OrderBy(p => p)
            .ToList();
    }

    static bool IsModelPrefab(string path)
    {
        var main = AssetDatabase.LoadMainAssetAtPath(path) as GameObject;
        if (main == null) return false;
        return PrefabUtility.GetPrefabAssetType(main) == PrefabAssetType.Model;
    }

    public static void Dump()
    {
        var list = new ItemList();
        int skipped = 0;

        foreach (var path in PrefabPaths())
        {
            if (IsModelPrefab(path))
            {
                skipped++;
                continue;
            }

            GameObject root = null;
            try
            {
                root = PrefabUtility.LoadPrefabContents(path);
                foreach (var t in root.GetComponentsInChildren<Text>(true))
                {
                    list.items.Add(new Item
                    {
                        asset = path,
                        path = HierarchyPath(t.transform),
                        text = t.text,
                        font = t.font != null ? t.font.name : "(none)",
                        size = t.fontSize
                    });
                }
            }
            catch (Exception e)
            {
                Debug.LogWarning("[PandaLocalizer] dump prefab 失败 " + path + " : " + e.Message);
            }
            finally
            {
                if (root != null) PrefabUtility.UnloadPrefabContents(root);
            }
        }

        foreach (var path in ScenePaths())
        {
            try
            {
                EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
                foreach (var t in UnityEngine.Object.FindObjectsOfType<Text>(true))
                {
                    list.items.Add(new Item
                    {
                        asset = path,
                        path = HierarchyPath(t.transform),
                        text = t.text,
                        font = t.font != null ? t.font.name : "(none)",
                        size = t.fontSize
                    });
                }
            }
            catch (Exception e)
            {
                Debug.LogWarning("[PandaLocalizer] dump scene 失败 " + path + " : " + e.Message);
            }
        }

        Directory.CreateDirectory("Logs");
        File.WriteAllText(DUMP_PATH, JsonUtility.ToJson(list, true), new UTF8Encoding(false));
        Debug.Log("[PandaLocalizer] dump 完成，条目 " + list.items.Count + "，跳过模型 prefab " + skipped);
    }

    // ---------------- 应用 ----------------

    public static Report Apply()
    {
        var font = AssetDatabase.LoadAssetAtPath<Font>(FONT_PATH);
        if (font == null) throw new Exception("找不到字体：" + FONT_PATH);

        var map = new Dictionary<string, string>(StringComparer.Ordinal);
        if (File.Exists(DICT_PATH))
        {
            var dict = JsonUtility.FromJson<DictFile>(File.ReadAllText(DICT_PATH));
            if (dict != null && dict.entries != null)
            {
                foreach (var p in dict.entries)
                {
                    if (string.IsNullOrEmpty(p.en)) continue;
                    if (!map.ContainsKey(p.en)) map.Add(p.en, p.zh);
                }
            }
        }
        Debug.Log("[PandaLocalizer] 词典条目: " + map.Count);

        var report = new Report();
        int skipped = 0;

        foreach (var path in PrefabPaths())
        {
            if (IsModelPrefab(path)) { skipped++; continue; }

            GameObject root = null;
            try
            {
                root = PrefabUtility.LoadPrefabContents(path);
                var texts = root.GetComponentsInChildren<Text>(true);
                if (texts.Length == 0) continue;

                bool any = false;
                foreach (var t in texts)
                {
                    bool modified;
                    if (LocalizeText(t, font, map, report, path, out modified)) any |= modified;
                }

                if (any)
                {
                    // 有些旧预制体上挂着已丢失的脚本，Unity 会拒绝保存（missing script）。
                    // 这些组件本来就没有任何行为，先清掉再保存。
                    int removed = RemoveMissingScripts(root);
                    if (removed > 0)
                        Debug.Log("[PandaLocalizer] " + path + " 清掉缺失脚本组件 " + removed + " 个");

                    bool ok;
                    PrefabUtility.SaveAsPrefabAsset(root, path, out ok);
                    Debug.Log("[PandaLocalizer] 保存 prefab " + path + " ok=" + ok);
                }
            }
            catch (Exception e)
            {
                report.errors.Add(path + " : " + e.Message);
                Debug.LogWarning("[PandaLocalizer] prefab 失败 " + path + " : " + e);
            }
            finally
            {
                if (root != null) PrefabUtility.UnloadPrefabContents(root);
            }
        }

        foreach (var path in ScenePaths())
        {
            try
            {
                var scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
                var texts = UnityEngine.Object.FindObjectsOfType<Text>(true);
                if (texts.Length == 0) continue;

                bool any = false;
                foreach (var t in texts)
                {
                    bool modified;
                    if (LocalizeText(t, font, map, report, path, out modified)) any |= modified;
                }

                if (any)
                {
                    EditorSceneManager.MarkSceneDirty(scene);
                    EditorSceneManager.SaveScene(scene);
                }
            }
            catch (Exception e)
            {
                report.errors.Add(path + " : " + e.Message);
                Debug.LogWarning("[PandaLocalizer] scene 失败 " + path + " : " + e);
            }
        }

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();

        report.skippedPrefabs = skipped;
        Directory.CreateDirectory("Logs");
        File.WriteAllText(REPORT_PATH, JsonUtility.ToJson(report, true), new UTF8Encoding(false));
        Debug.Log(string.Format("[PandaLocalizer] 完成 文本{0} 替换{1} 字体{2} 未匹配{3} 错误{4}",
            report.totalTexts, report.changedTexts, report.fontChanged, report.unmatched.Count, report.errors.Count));
        return report;
    }

    /// <summary>
    /// 通过 SerializedObject 修改 Text，保证 prefab 实例的改动会被记录成 override 并真正落盘。
    /// </summary>
    static bool LocalizeText(Text t, Font font, Dictionary<string, string> map, Report report, string assetPath, out bool modified)
    {
        modified = false;
        report.totalTexts++;

        var so = new SerializedObject(t);
        var pText = so.FindProperty("m_Text");
        if (pText == null) return false;

        var pFontData = so.FindProperty("m_FontData");
        var pFont = pFontData != null ? pFontData.FindPropertyRelative("m_Font") : null;
        if (pFont != null && (pFont.objectReferenceValue as Font) != font)
        {
            pFont.objectReferenceValue = font;
            report.fontChanged++;
        }

        string cur = pText.stringValue;
        string zh;
        if (!string.IsNullOrEmpty(cur) && Lookup(map, cur, out zh))
        {
            if (zh != cur) { pText.stringValue = zh; report.changedTexts++; }
        }
        else if (NeedsTranslation(cur))
        {
            report.unmatched.Add(new Unmatched { asset = assetPath, path = HierarchyPath(t.transform), text = cur });
        }

        modified = so.ApplyModifiedPropertiesWithoutUndo();
        if (modified && PrefabUtility.IsPartOfPrefabInstance(t))
        {
            // 记录成 prefab override，否则场景/父 prefab 保存时会把改动丢掉
            PrefabUtility.RecordPrefabInstancePropertyModifications(t);
        }
        return true;
    }

    // ---------------- 工具 ----------------

    static int RemoveMissingScripts(GameObject root)
    {
        int removed = 0;
        foreach (var tr in root.GetComponentsInChildren<Transform>(true))
        {
            removed += GameObjectUtility.RemoveMonoBehavioursWithMissingScript(tr.gameObject);
        }
        return removed;
    }

    static Dictionary<string, string> LoadMap()
    {
        var map = new Dictionary<string, string>(StringComparer.Ordinal);
        if (!File.Exists(DICT_PATH)) return map;
        var dict = JsonUtility.FromJson<DictFile>(File.ReadAllText(DICT_PATH));
        if (dict != null && dict.entries != null)
        {
            foreach (var p in dict.entries)
            {
                if (string.IsNullOrEmpty(p.en)) continue;
                if (!map.ContainsKey(p.en)) map.Add(p.en, p.zh);
            }
        }
        return map;
    }

    static bool Lookup(Dictionary<string, string> map, string raw, out string zh)
    {
        zh = null;
        if (map.TryGetValue(raw, out zh)) return true;
        string trimmed = raw.Trim();
        if (trimmed != raw && map.TryGetValue(trimmed, out zh)) return true;
        foreach (var kv in map)
        {
            if (string.Equals(kv.Key, trimmed, StringComparison.OrdinalIgnoreCase))
            {
                zh = kv.Value;
                return true;
            }
        }
        return false;
    }

    static bool NeedsTranslation(string s)
    {
        if (string.IsNullOrEmpty(s)) return false;
        bool hasLatin = false;
        foreach (char c in s)
        {
            if (IsCjk(c)) return false;          // 已经是中文
            if ((c >= 'a' && c <= 'z') || (c >= 'A' && c <= 'Z')) hasLatin = true;
        }
        return hasLatin;
    }

    static bool IsCjk(char c)
    {
        return (c >= 0x4E00 && c <= 0x9FFF) || (c >= 0x3000 && c <= 0x303F) ||
               (c >= 0xFF00 && c <= 0xFFEF) || (c >= 0x3400 && c <= 0x4DBF);
    }

    static string HierarchyPath(Transform t)
    {
        var stack = new List<string>();
        while (t != null)
        {
            stack.Add(t.name);
            t = t.parent;
        }
        stack.Reverse();
        return string.Join("/", stack.ToArray());
    }
}
