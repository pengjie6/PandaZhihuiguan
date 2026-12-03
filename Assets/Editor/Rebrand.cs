using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// 品牌替换：把主菜单里用字母拼的 PANDA COMMANDER logo 换成「轻玩拾趣 · 静享时光」中文标题。
/// 做法：保留金属底框与辉光（动画不受影响），把字母 Image 的 sprite 清空 + 透明度归零，
/// 再在同一个父节点下放一张中文标题图，位置/尺寸直接抄原字母底板，坐标系不用换算。
/// </summary>
public static class Rebrand
{
    private const string LogoPath = "Assets/Textures/QingwanTitle.png";
    private const string MainScene = "Assets/Scenes/MainScene.unity";

    public static void Apply()
    {
        ConfigureLogoImporter();

        var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(LogoPath);
        if (sprite == null)
        {
            Debug.LogError("[品牌] 找不到标题图：" + LogoPath);
            return;
        }

        var scene = EditorSceneManager.OpenScene(MainScene, OpenSceneMode.Single);
        var holder = GameObject.Find("Canvas/MainMenu/PandaCommanderLogoHolder/AnimationHolder");
        if (holder == null)
        {
            Debug.LogError("[品牌] 主菜单 logo 节点没找到");
            return;
        }

        // 1. 隐藏原字母（含子级辉光）
        int hidden = 0;
        foreach (var groupName in new[] { "PandaText", "CommanderText", "LowerTextHolder/AirCombatTextHolder" })
        {
            var t = holder.transform.Find(groupName);
            if (t == null) continue;
            foreach (var img in t.GetComponentsInChildren<Image>(true))
            {
                img.sprite = null;
                var c = img.color;
                c.a = 0f;
                img.color = c;
                hidden++;
            }
        }

        // 2. 摆新标题，尺寸/位置抄 SilverMetal 底板
        var plate = holder.transform.Find("BodyHolder/SilverMetal") as RectTransform;
        var existing = holder.transform.Find("QingwanTitle");
        GameObject go = existing != null ? existing.gameObject : new GameObject("QingwanTitle", typeof(RectTransform), typeof(Image));
        go.transform.SetParent(holder.transform, false);

        var rt = go.GetComponent<RectTransform>();
        var img2 = go.GetComponent<Image>();
        img2.sprite = sprite;
        img2.preserveAspect = true;
        img2.raycastTarget = false;

        if (plate != null)
        {
            rt.anchorMin = plate.anchorMin;
            rt.anchorMax = plate.anchorMax;
            rt.pivot = plate.pivot;
            rt.anchoredPosition = plate.anchoredPosition;
            rt.localScale = plate.localScale;
            rt.localRotation = plate.localRotation;
            float w = plate.rect.width * 0.86f;
            rt.sizeDelta = new Vector2(w, w * 520f / 1200f);
        }
        else
        {
            rt.sizeDelta = new Vector2(400f, 173f);
        }
        go.transform.SetAsLastSibling();

        // 3. 顺手修掉上次中文化误改的 FPS 文本
        var fps = GameObject.Find("Canvas/FPSText");
        if (fps != null)
        {
            var txt = fps.GetComponent<Text>();
            if (txt != null && txt.text == "价格") txt.text = "";
        }

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        AssetDatabase.SaveAssets();

        // 4. 游戏名
        PlayerSettings.productName = "轻玩拾趣静享时光";

        Debug.Log($"[品牌] 完成：隐藏字母 {hidden} 个，标题已放入 {MainScene}");
    }

    private static void ConfigureLogoImporter()
    {
        var ti = AssetImporter.GetAtPath(LogoPath) as TextureImporter;
        if (ti == null)
        {
            AssetDatabase.ImportAsset(LogoPath, ImportAssetOptions.ForceUpdate);
            ti = AssetImporter.GetAtPath(LogoPath) as TextureImporter;
        }
        if (ti == null) return;

        ti.textureType = TextureImporterType.Sprite;
        ti.spriteImportMode = SpriteImportMode.Single;
        ti.alphaIsTransparency = true;
        ti.mipmapEnabled = false;
        ti.maxTextureSize = 2048;
        ti.textureCompression = TextureImporterCompression.CompressedHQ;
        ti.spritePixelsPerUnit = 100f;
        ti.SaveAndReimport();
        Debug.Log("[品牌] 标题图导入设置已配置");
    }
}
