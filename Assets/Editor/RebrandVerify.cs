using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>最终校验：logo 是否就位、是否还有残留旧文案、图片尺寸是否与导入设置一致。</summary>
public static class RebrandVerify
{
    public static void BatchRun()
    {
        var sb = new StringBuilder();
        var scene = EditorSceneManager.OpenScene("Assets/Scenes/MainScene.unity", OpenSceneMode.Single);

        var holder = GameObject.Find("Canvas/MainMenu/PandaCommanderLogoHolder/AnimationHolder");
        sb.AppendLine("logo holder: " + (holder != null));
        if (holder != null)
        {
            var title = holder.transform.Find("QingwanTitle");
            sb.AppendLine("QingwanTitle: " + (title != null ? "存在 " + ((RectTransform)title).sizeDelta : "缺失"));
            if (title != null)
            {
                var img = title.GetComponent<Image>();
                sb.AppendLine("  sprite=" + (img.sprite != null ? img.sprite.name : "null") + "  alpha=" + img.color.a);
            }
            var letters = holder.GetComponentsInChildren<Image>(true).Count(i => i.sprite == null);
            sb.AppendLine("  无 sprite 的 Image 数（原字母）: " + letters);
        }

        // 残留旧文案
        string[] bad = { "关卡", "陆斗师傅", "布拉祖特", "泽伦克斯", "格兹贝克", "斯皮茨帕兹", "纳兹格尔", "莫努克", "图拉贡", "克鲁姆", "吉克瑟缪克", "维兹玛兹", "熊猫" };
        int hits = 0;
        foreach (var t in Object.FindObjectsOfType<Text>(true))
        {
            if (string.IsNullOrEmpty(t.text)) continue;
            foreach (var b in bad)
            {
                if (t.text.Contains(b))
                {
                    if (hits < 25) sb.AppendLine("残留: " + t.name + " => " + t.text.Replace("\n", "\\n"));
                    hits++;
                    break;
                }
            }
        }
        sb.AppendLine("残留旧文案条数: " + hits);

        // 图片尺寸 vs 文件
        string[] tex = { "Assets/Textures/HomeScreenBackgroundTexture.png", "Assets/Textures/ShopBackground.png", "Assets/Textures/SplashScreenFinal.jpg", "Assets/Textures/TextureInterface.png" };
        foreach (var p in tex)
        {
            var t2 = AssetDatabase.LoadAssetAtPath<Texture2D>(p);
            sb.AppendLine(p + " => " + (t2 != null ? t2.width + "x" + t2.height : "缺失"));
        }

        var outPath = Path.Combine(Directory.GetCurrentDirectory(), "Logs/rebrand_verify.txt");
        File.WriteAllText(outPath, sb.ToString(), new UTF8Encoding(false));
        Debug.Log("[校验] 完成");
    }
}
