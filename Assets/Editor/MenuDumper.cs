using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using System.Text;
using System.IO;

/// <summary>
/// 诊断工具：编辑器加载后（含 Play 模式）把当前场景的相机、SpriteRenderer、UI Image、
/// 以及 Panda/Fox/Avatar/Sensei 相关对象的状态导出到 .workbuddy/menu_dump.txt
/// 用于排查"主界面狐狸不显示"问题。每次会话只导出一次。
/// </summary>
[InitializeOnLoad]
public static class MenuDumper
{
    static string _lastKey = null;
    static float _pendingAt = -1f;
    static int _dumps = 0;
    static double _nextTick = 0;
    const string kAutoPlay = "MenuDumper.AutoPlay.v5";

    // 狐狸显示问题已解决，诊断工具改为「手动触发」，不再自动进 Play、不再每 10 秒写文件。
    // 需要时用菜单 Tools/诊断/导出场景快照。
    const bool kAutoRun = false;

    static MenuDumper()
    {
        if (!kAutoRun) return;
        EditorApplication.update += Tick;
    }

    [MenuItem("Tools/诊断/导出场景快照")]
    static void DumpManually()
    {
        Dump();
    }

    static void Tick()
    {
        if (!kAutoRun) return;
        if (EditorApplication.timeSinceStartup < _nextTick) return;
        _nextTick = EditorApplication.timeSinceStartup + 10.0;

        // 本会话只自动进一次 Play：Splash 场景停 20 秒后自动运行游戏（用于无人工验证）
        if (!EditorApplication.isPlaying && !EditorApplication.isCompiling &&
            !SessionState.GetBool(kAutoPlay, false) &&
            EditorApplication.timeSinceStartup > 20.0 &&
            UnityEngine.SceneManagement.SceneManager.GetActiveScene().name == "Splash")
        {
            SessionState.SetBool(kAutoPlay, true);
            Debug.Log("[MenuDumper] 20 秒无操作，自动进入 Play 模式验证主界面狐狸…");
            EditorApplication.isPlaying = true;
            return;
        }

        _lastKey = UnityEngine.SceneManagement.SceneManager.GetActiveScene().path + "|" + Application.isPlaying;
        Dump();
    }

    static string SpriteName(Sprite s)
    {
        if (s == null) return "null";
        string p = AssetDatabase.GetAssetPath(s);
        return s.name + " [" + p + "]";
    }

    static void Dump()
    {
        _dumps++;

        try
        {
            StringBuilder sb = new StringBuilder();
            sb.AppendLine("=== scene=" + UnityEngine.SceneManagement.SceneManager.GetActiveScene().path +
                          " isPlaying=" + Application.isPlaying +
                          " time=" + System.DateTime.Now.ToString("HH:mm:ss"));

            foreach (var cam in Object.FindObjectsOfType<Camera>(true))
            {
                sb.AppendLine("CAMERA " + cam.name +
                              " enabled=" + cam.enabled +
                              " mask=" + cam.cullingMask +
                              " depth=" + cam.depth +
                              " clear=" + cam.clearFlags +
                              " ortho=" + cam.orthographic +
                              " orthoSize=" + cam.orthographicSize.ToString("F2") +
                              " rect=" + cam.rect +
                              " aspect=" + cam.aspect.ToString("F3") +
                              " pos=" + cam.transform.position.ToString("F2"));
            }

            foreach (var cv in Object.FindObjectsOfType<Canvas>(true))
            {
                sb.AppendLine("CANVAS " + cv.name + " mode=" + cv.renderMode +
                              " sortingOrder=" + cv.sortingOrder + " enabled=" + cv.enabled);
            }

            var mainCam = Camera.main;
            Plane[] planes = mainCam != null ? GeometryUtility.CalculateFrustumPlanes(mainCam) : null;

            foreach (var t in Object.FindObjectsOfType<Transform>(true))
            {
                var go = t.gameObject;
                string low = go.name.ToLower();
                bool interesting = low.Contains("panda") || low.Contains("fox") ||
                                   low.Contains("avatar") || low.Contains("sensei") ||
                                   low.Contains("standee") || low.Contains("boss");

                string path = go.name;
                var p = t.parent;
                while (p != null) { path = p.name + "/" + path; p = p.parent; }

                var sr = go.GetComponent<SpriteRenderer>();
                if (sr != null)
                {
                    sb.AppendLine("SR " + path +
                                  " activeSelf=" + go.activeSelf +
                                  " activeInHier=" + go.activeInHierarchy +
                                  " rendEnabled=" + sr.enabled +
                                  " goLayer=" + LayerMask.LayerToName(go.layer) + "(" + go.layer + ")" +
                                  " sprite=" + SpriteName(sr.sprite) +
                                  " sortLayer=" + sr.sortingLayerName +
                                  " order=" + sr.sortingOrder +
                                  " color=" + sr.color +
                                  " visible=" + sr.isVisible +
                                  " pos=" + t.position.ToString("F2") +
                                  " lossyScale=" + t.lossyScale.ToString("F3") +
                                  " wboundsSize=" + sr.bounds.size.ToString("F2") +
                                  " inCamView=" + (planes != null && GeometryUtility.TestPlanesAABB(planes, sr.bounds)));
                    continue;
                }

                var img = go.GetComponent<Image>();
                if (img != null)
                {
                    sb.AppendLine("IMG " + path +
                                  " activeSelf=" + go.activeSelf +
                                  " activeInHier=" + go.activeInHierarchy +
                                  " sprite=" + SpriteName(img.sprite) +
                                  " color=" + img.color +
                                  " rect=" + ((RectTransform)t).rect.size.ToString("F0"));
                    continue;
                }

                if (interesting)
                {
                    sb.AppendLine("OBJ " + path +
                                  " activeSelf=" + go.activeSelf +
                                  " activeInHier=" + go.activeInHierarchy +
                                  " pos=" + t.position.ToString("F2"));
                }
            }

            string dir = Path.Combine(Application.dataPath, "..", ".workbuddy");
            if (!Directory.Exists(dir)) Directory.CreateDirectory(dir);
            string file = Path.Combine(dir, "menu_dump.txt");
            File.WriteAllText(file, sb.ToString());

            // Play 模式额外追加一份历史记录（不被后续快照覆盖），方便事后分析
            if (Application.isPlaying)
            {
                string hist = Path.Combine(dir, "menu_dump_history.txt");
                try
                {
                    if (File.Exists(hist) && new FileInfo(hist).Length > 400 * 1024) File.Delete(hist);
                    string block = "[captured " + System.DateTime.Now.ToString("HH:mm:ss") + "]\n" + sb.ToString() + "\n";
                    File.AppendAllText(hist, block);
                }
                catch { }
            }

            Debug.Log("[MenuDumper] 已导出诊断: " + file + "  行数=" + sb.ToString().Split('\n').Length);
        }
        catch (System.Exception e)
        {
            Debug.LogError("[MenuDumper] 失败: " + e);
        }
    }
}
