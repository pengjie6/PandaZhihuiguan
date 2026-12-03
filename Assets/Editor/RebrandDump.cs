using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// 一次性排查：找出主菜单里用 PandaCommanderTexture 拼出来的字母 logo，输出层级与世界坐标。
/// 只读，不保存任何资源。
/// </summary>
public static class RebrandDump
{
    public static void BatchRun()
    {
        var sb = new StringBuilder();
        var scene = EditorSceneManager.OpenScene("Assets/Scenes/MainScene.unity", OpenSceneMode.Single);

        foreach (var root in scene.GetRootGameObjects())
        {
            foreach (var img in root.GetComponentsInChildren<Image>(true))
            {
                var sp = img.sprite;
                if (sp == null) continue;
                var texPath = AssetDatabase.GetAssetPath(sp.texture);
                if (!texPath.Contains("PandaCommanderTexture")) continue;

                var rt = img.rectTransform;
                var c = rt.TransformPoint(rt.rect.center);
                sb.AppendLine($"{HierarchyPath(root, img.transform)}|sprite={sp.name}|tex={Path.GetFileName(texPath)}|world={c.x:0.#},{c.y:0.#}|size={rt.rect.width:0.#}x{rt.rect.height:0.#}|scale={rt.lossyScale.x:0.###}|active={img.gameObject.activeInHierarchy}");
            }
        }

        var outPath = Path.Combine(Directory.GetCurrentDirectory(), "Logs/logo_dump.txt");
        File.WriteAllText(outPath, sb.ToString(), new UTF8Encoding(false));
        Debug.Log("[Logo排查] 行数=" + sb.ToString().Split('\n').Length + " -> " + outPath);
    }

    private static string HierarchyPath(GameObject root, Transform t)
    {
        var chain = new List<string>();
        var cur = t;
        while (cur != null)
        {
            chain.Insert(0, cur.name);
            if (cur == root.transform) break;
            cur = cur.parent;
        }
        return string.Join("/", chain);
    }
}
