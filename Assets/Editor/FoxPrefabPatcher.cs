using UnityEditor;
using UnityEngine;
using System.Collections.Generic;

/// <summary>
/// 把主界面熊猫（HomeScreenHOLDER.prefab 里 PandaHOLDER 下的 50 个 SpriteRenderer 分件）
/// 整体替换为一张完整国风小狐狸立绘。直接修改 prefab 资产，运行时零依赖。
/// [InitializeOnLoad] 自动执行一次；用 SessionState 防止同会话重复。
/// 立绘：Assets/Resources/FoxStandee.png（单图 Sprite，已抠透明背景）。
/// </summary>
[InitializeOnLoad]
public static class FoxPrefabPatcher
{
    const string kDone = "FoxPrefabPatcher.Done.v6";
    const string kPrefab = "Assets/Prefabs/HomeScreenHOLDER.prefab";
    const string kFoxTex = "Assets/Resources/FoxStandee.png";

    static FoxPrefabPatcher()
    {
        EditorApplication.delayCall += Patch;
    }

    static void Patch()
    {
        if (SessionState.GetBool(kDone, false)) return;
        SessionState.SetBool(kDone, true);

        Sprite fox = AssetDatabase.LoadAssetAtPath<Sprite>(kFoxTex);
        if (fox == null)
        {
            Debug.LogError("[FoxPatch] 加载狐狸立绘失败: " + kFoxTex);
            return;
        }

        GameObject root = PrefabUtility.LoadPrefabContents(kPrefab);
        try
        {
            Transform panda = null;
            Transform[] all = root.GetComponentsInChildren<Transform>(true);
            foreach (Transform t in all)
            {
                if (t.name == "PandaHOLDER") { panda = t; break; }
            }
            if (panda == null)
            {
                Debug.LogError("[FoxPatch] prefab 中找不到 PandaHOLDER");
                return;
            }

            // 防重复：已有狐狸先移除
            Transform existing = panda.Find("FoxStandee");
            if (existing != null)
                Object.DestroyImmediate(existing.gameObject, true);

            SpriteRenderer[] srs = panda.GetComponentsInChildren<SpriteRenderer>(true);
            Bounds b = new Bounds();
            bool has = false;
            int maxOrder = -1000;
            string layerName = "Default";
            // 关键修复：主相机 cullingMask=32 只渲染 UI(5) 层。场景实例里熊猫分件都在 UI 层
            // （prefab 里是 Default，场景有覆盖），所以狐狸必须显式放 UI 层，不能用 prefab 分件的层。
            int goLayer = LayerMask.NameToLayer("UI");
            if (goLayer < 0) goLayer = 0;
            int disabled = 0;
            foreach (SpriteRenderer sr in srs)
            {
                string n = sr.gameObject.name;
                if (n == "FoxStandee") continue;
                // 保留落地阴影（接地感），其余分件全部关渲染
                if (n.Contains("Shadow")) continue;
                if (sr.sortingOrder > maxOrder)
                {
                    maxOrder = sr.sortingOrder;
                    layerName = sr.sortingLayerName;
                }
                if (!has) { b = sr.bounds; has = true; }
                else b.Encapsulate(sr.bounds);
                sr.enabled = false;
                disabled++;
            }
            if (!has)
            {
                Debug.LogError("[FoxPatch] PandaHOLDER 下没有可用的分件 SpriteRenderer");
                return;
            }

            GameObject go = new GameObject("FoxStandee", typeof(SpriteRenderer));
            go.transform.SetParent(panda, false);
            go.layer = goLayer; // 关键：与熊猫分件同层，否则被主相机 culling mask 剔除
            SpriteRenderer r = go.GetComponent<SpriteRenderer>();
            r.sprite = fox;
            // 必须与场景分件同 sortingOrder（0）。主界面所有场景精灵都是 order=0，
            // Canvas UI 在其后渲染；一旦设成 order+1 就会盖住按钮和「歇脚处」等弹窗。
            r.sortingOrder = maxOrder;
            r.sortingLayerName = layerName;

            // 定位/缩放：全部相对熊猫包围盒计算（prefab 空间坐标与场景世界坐标不同，不能写死数值）
            // 缩小到 78%，整体右移 14% 宽度、脚底抬高 1 单位，避开底部播放键/齿轮/FREE 按钮
            const float kSizeFactor = 0.78f;
            float sh = fox.bounds.size.y;
            float foxH = b.size.y * kSizeFactor;
            float scale = sh > 0.001f ? foxH / sh : 1f;
            float parentScale = panda.lossyScale.x > 0.001f ? panda.lossyScale.x : 1f;
            go.transform.localScale = Vector3.one * (scale / parentScale);
            float cx = b.center.x + b.size.x * 0.14f;
            float feetY = b.min.y + 1.0f;
            go.transform.localPosition = panda.InverseTransformPoint(
                new Vector3(cx, feetY + foxH * 0.5f, b.center.z));

            PrefabUtility.SaveAsPrefabAsset(root, kPrefab);
            Debug.Log("[FoxPatch] 完成：狐狸写入 prefab，layer=" + LayerMask.LayerToName(goLayer) +
                      "(" + goLayer + ")，禁用分件 " + disabled +
                      "，bounds=" + b.size.ToString("F2") +
                      "，scale=" + scale.ToString("F3") +
                      "，center=" + b.center.ToString("F2"));
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }
    }
}
