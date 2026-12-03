using System.Collections.Generic;
using System.Text;
using UnityEditor;
using UnityEngine;

/**
 * 纹理导入设置批量优化（编辑器工具，只跑一次）。
 *
 * 做的事（都很保守，不改任何美术内容）：
 *   1. 各向异性过滤 16 → 1：2D 精灵没有斜视角度，16x 只是白白增加采样开销。
 *   2. UI 面板图集关掉 mipmap：屏幕上按 1:1 显示用不到，但要多占 33% 显存。
 *   3. 单张纹理上限 1024：2048 的那几张（比如测试图）没必要。
 *   4. Android / WebGL / iOS 三个平台显式指定「压缩 + 自动格式 + 质量 50」，
 *      避免某些平台回退成 RGBA32 未压缩（一张 1024² 就是 4MB）。
 *
 * 想重跑：菜单 Tools/优化/压缩纹理资源。
 */
public static class TextureImportOptimizer
{
    // 版本号改了会重新跑一次（防止只跑一次后又忘了改回来）
    const string SessionKey = "TextureImportOptimizer.v3";

    static readonly string[] Roots = { "Assets/Textures", "Assets/Resources/UI" };

    // 这些是 UI 图集：全屏 1:1 显示，mipmap 纯浪费
    static readonly string[] NoMipNames =
    {
        "TextureInterface.png", "TextureInterface2.png", "Controls.png",
        "Loading.png", "GameLogo.png", "ButtonHomeIcon.png", "ShopBackground.png"
    };

    const int MaxSize = 1024;
    const int CompressionQuality = 50;

    [InitializeOnLoadMethod]
    static void AutoRun()
    {
        if (SessionState.GetBool(SessionKey, false)) return;
        SessionState.SetBool(SessionKey, true);
        EditorApplication.delayCall += () => { Run(true); };
    }

    [MenuItem("Tools/优化/压缩纹理资源")]
    static void RunFromMenu()
    {
        Run(true);
    }

    static void Run(bool reimport)
    {
        var paths = new List<string>();
        foreach (var root in Roots)
        {
            if (!System.IO.Directory.Exists(root)) continue;
            foreach (var guid in AssetDatabase.FindAssets("t:Texture2D", new[] { root }))
                paths.Add(AssetDatabase.GUIDToAssetPath(guid));
        }

        int touched = 0;
        long mipSavedBytes = 0;
        var log = new StringBuilder();
        var touchedList = new List<string>();

        foreach (var path in paths)
        {
            var importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (importer == null || importer.textureType != TextureImporterType.Sprite) continue;

            bool changed = false;
            string name = System.IO.Path.GetFileName(path);

            if (importer.anisoLevel != 1)
            {
                importer.anisoLevel = 1;
                changed = true;
            }

            bool wantsNoMip = System.Array.IndexOf(NoMipNames, name) >= 0;
            if (wantsNoMip && importer.mipmapEnabled)
            {
                int side = Mathf.Min(importer.maxTextureSize, MaxSize);
                mipSavedBytes += (long)(side * side) / 4;   // mip 链约占 1/3，这里按额外 1/4 主图估算
                importer.mipmapEnabled = false;
                changed = true;
            }

            if (importer.maxTextureSize > MaxSize)
            {
                importer.maxTextureSize = MaxSize;
                changed = true;
            }

            // 三个目标平台都显式指定压缩，避免回退成未压缩 RGBA32
            string[] platforms = { "Android", "WebGL", "iPhone" };
            for (int i = 0; i < platforms.Length; i++)
            {
                var ps = importer.GetPlatformTextureSettings(platforms[i]);
                int want = Mathf.Min(importer.maxTextureSize, MaxSize);
                if (ps.overridden && ps.textureCompression == TextureImporterCompression.Compressed
                    && ps.maxTextureSize == want && ps.compressionQuality == CompressionQuality)
                    continue;

                ps.overridden = true;
                ps.maxTextureSize = want;
                ps.textureCompression = TextureImporterCompression.Compressed;
                ps.format = TextureImporterFormat.Automatic;
                ps.compressionQuality = CompressionQuality;
                ps.crunchedCompression = false;     // WebGL 上 crunch 会解成 RGBA32，反而更占内存
                importer.SetPlatformTextureSettings(ps);
                changed = true;
            }

            if (!changed) continue;

            touched++;
            touchedList.Add(name);
            if (reimport) importer.SaveAndReimport();
        }

        log.Append("[TexOpt] 共检查 ").Append(paths.Count).Append(" 张纹理，调整 ").Append(touched).Append(" 张");
        if (mipSavedBytes > 0)
            log.Append("，关闭 mipmap 约省 ").Append((mipSavedBytes / 1024f).ToString("F0")).Append(" KB");
        Debug.Log(log.ToString());
        if (touchedList.Count > 0)
            Debug.Log("[TexOpt] 明细：" + string.Join(", ", touchedList.ToArray()));
    }
}
