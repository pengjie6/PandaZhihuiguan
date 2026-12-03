using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEngine;

/// <summary>
/// 导出「真正被用到的图片」清单，用于只重绘这些资源。
/// 只读，不改任何资源。
/// </summary>
public static class UiAssetDump
{
    public static void BatchRun()
    {
        var users = new Dictionary<string, HashSet<string>>(StringComparer.OrdinalIgnoreCase);

        var roots = new List<string>();
        roots.AddRange(AssetDatabase.FindAssets("t:Scene", new[] { "Assets" }).Select(AssetDatabase.GUIDToAssetPath));
        roots.AddRange(AssetDatabase.FindAssets("t:Prefab", new[] { "Assets" }).Select(AssetDatabase.GUIDToAssetPath));

        foreach (var root in roots)
        {
            string[] deps;
            try { deps = AssetDatabase.GetDependencies(root, true); }
            catch { continue; }

            foreach (var dep in deps)
            {
                if (!dep.StartsWith("Assets/", StringComparison.OrdinalIgnoreCase)) continue;
                if (dep.StartsWith("Assets/AdSDK/", StringComparison.OrdinalIgnoreCase)) continue;
                if (!users.TryGetValue(dep, out var set))
                {
                    set = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                    users[dep] = set;
                }
                set.Add(root);
            }
        }

        var sb = new StringBuilder();
        sb.AppendLine("{\"textures\":[");
        bool first = true;

        foreach (var kv in users.OrderBy(k => k.Key))
        {
            var path = kv.Key;
            var ext = Path.GetExtension(path).ToLowerInvariant();
            bool isImage = ext == ".png" || ext == ".jpg" || ext == ".jpeg" || ext == ".tga" || ext == ".psd" || ext == ".tif" || ext == ".tiff";
            bool isMat = ext == ".mat";
            if (!isImage && !isMat) continue;

            var importer = AssetImporter.GetAtPath(path) as TextureImporter;

            int w = 0, h = 0;
            string type = "";
            int bl = 0, bb = 0, br = 0, bt = 0;
            float ppu = 100f;
            string spriteMode = "";
            string wrap = "";
            string filter = "";
            bool readable = false;
            string shader = "";
            string mainTex = "";
            string texFormat = "";

            if (isImage)
            {
                var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
                if (tex != null) { w = tex.width; h = tex.height; texFormat = tex.format.ToString(); }
                if (importer != null)
                {
                    type = importer.textureType.ToString();
                    var border = importer.spriteBorder;
                    bl = (int)border.x; bb = (int)border.y; br = (int)border.z; bt = (int)border.w;
                    ppu = importer.spritePixelsPerUnit;
                    spriteMode = importer.spriteImportMode.ToString();
                    wrap = importer.wrapMode.ToString();
                    filter = importer.filterMode.ToString();
                    readable = importer.isReadable;
                }
            }
            else
            {
                var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
                if (mat != null)
                {
                    shader = mat.shader != null ? mat.shader.name : "";
                    if (mat.HasProperty("_MainTex") && mat.mainTexture != null)
                    {
                        mainTex = AssetDatabase.GetAssetPath(mat.mainTexture);
                        if (mat.mainTexture is Texture2D t2) { w = t2.width; h = t2.height; }
                    }
                }
            }

            var userList = kv.Value.ToList();
            userList.Sort();
            if (userList.Count > 6) userList = userList.Take(6).ToList();

            if (!first) sb.AppendLine(",");
            first = false;
            sb.Append("{\"path\":").Append(J(path));
            sb.Append(",\"kind\":").Append(J(isMat ? "material" : "texture"));
            sb.Append(",\"w\":").Append(w).Append(",\"h\":").Append(h);
            sb.Append(",\"texType\":").Append(J(type));
            sb.Append(",\"border\":[").Append(bl).Append(',').Append(bb).Append(',').Append(br).Append(',').Append(bt).Append(']');
            sb.Append(",\"ppu\":").Append(ppu.ToString("0.###"));
            sb.Append(",\"spriteMode\":").Append(J(spriteMode));
            sb.Append(",\"wrap\":").Append(J(wrap));
            sb.Append(",\"filter\":").Append(J(filter));
            sb.Append(",\"readable\":").Append(readable ? "true" : "false");
            sb.Append(",\"shader\":").Append(J(shader));
            sb.Append(",\"mainTex\":").Append(J(mainTex));
            sb.Append(",\"usedBy\":[").Append(string.Join(",", userList.Select(J))).Append(']');
            sb.Append('}');
        }

        sb.AppendLine("]}");

        var outPath = Path.Combine(Directory.GetCurrentDirectory(), "Logs/ui_assets.json");
        File.WriteAllText(outPath, sb.ToString(), new UTF8Encoding(false));
        Debug.Log("[资源清单] 图片=" + users.Keys.Count(p => { var e = Path.GetExtension(p).ToLowerInvariant(); return e == ".png" || e == ".jpg" || e == ".jpeg" || e == ".tga"; }) + " 输出=" + outPath);
    }

    private static string J(string s)
    {
        if (s == null) return "null";
        return "\"" + s.Replace("\\", "\\\\").Replace("\"", "\\\"").Replace("\n", "\\n") + "\"";
    }
}
