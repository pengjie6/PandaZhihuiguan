using System.Collections;
using UnityEngine;

/**
 * 主界面布局修正（运行时处理，不改二进制场景，避免破坏序列化引用）。
 *
 * 只保留一件事：侧边栏引导弹窗 cebianPanel 太大，把它的内容区 box 等比缩小。
 *
 * 注意：cebianBtn（侧边悬浮球）和 jiliBtn（看广告领奖励）**不再改动位置**。
 * 上一版把它们强行停靠到屏幕左下/右下角，结果压住了齿轮设置按钮和 FREE 星星，
 * 而场景里原本的位置（左侧中段 / 标题下方）本身就是合适的，现已恢复原状。
 *
 * 数值都在下面常量里，想改大小直接改这里。
 */
public static class MainMenuLayoutFix
{
    // 侧边栏弹窗内容区缩放（1 = 原始大小）
    const float kPanelScale = 0.78f;

    static bool _panelDone;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Init()
    {
        var runner = new GameObject("[MainMenuLayoutFix]");
        Object.DontDestroyOnLoad(runner);
        runner.AddComponent<MainMenuLayoutFixRunner>();
    }

    public static IEnumerator ApplyRoutine()
    {
        _panelDone = false;

        // 场景对象可能还没实例化完，重试几轮
        for (int attempt = 0; attempt < 60; attempt++)
        {
            _panelDone = ShrinkSidebarPanel();
            if (_panelDone) yield break;

            yield return new WaitForSeconds(attempt < 10 ? 0.2f : 0.6f);
        }
    }

    static bool ShrinkSidebarPanel()
    {
        if (_panelDone) return true;

        Transform panel = FindByName("cebianPanel");
        if (panel == null) return false;

        Transform box = FindByName("box", panel);
        if (box == null) return false;

        box.localScale = new Vector3(kPanelScale, kPanelScale, 1f);
        Debug.Log("[MenuLayout] 侧边栏弹窗已缩放到 " + kPanelScale);
        return true;
    }

    static Transform FindByName(string name, Transform root = null)
    {
        var all = Object.FindObjectsOfType<Transform>(true);
        for (int i = 0; i < all.Length; i++)
        {
            if (all[i].name != name) continue;
            if (root != null && all[i] != root && !all[i].IsChildOf(root)) continue;
            return all[i];
        }
        return null;
    }
}

/// <summary>协程宿主（常驻，切场景后重新执行一次）。</summary>
public class MainMenuLayoutFixRunner : MonoBehaviour
{
    void Awake()
    {
        DontDestroyOnLoad(gameObject);
        UnityEngine.SceneManagement.SceneManager.sceneLoaded += OnSceneLoaded;
    }

    void OnDestroy()
    {
        UnityEngine.SceneManagement.SceneManager.sceneLoaded -= OnSceneLoaded;
    }

    void OnSceneLoaded(UnityEngine.SceneManagement.Scene scene, UnityEngine.SceneManagement.LoadSceneMode mode)
    {
        StartCoroutine(MainMenuLayoutFix.ApplyRoutine());
    }

    IEnumerator Start()
    {
        yield return MainMenuLayoutFix.ApplyRoutine();
    }
}
