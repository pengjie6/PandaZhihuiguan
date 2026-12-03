using UnityEngine;

/// <summary>
/// 让 cebianBtn（侧边悬浮球）和 jiliBtn（看广告领奖励）只在主界面显示。
///
/// 这两个按钮是独立于主菜单面板的悬浮元素，之前打开商店 / 设置 / 金币 / 侧边栏引导
/// 等界面时仍然浮在最上面，挡住内容。这里运行时按「当前菜单」自动显隐：
///   - 当前菜单是 MainMenu      → 显示
///   - 打开了任何别的菜单       → 隐藏
///   - 激励视频确认框 / 侧边栏弹窗打开 → 隐藏
///
/// 用 CanvasGroup 控制而不是 SetActive，避免打断按钮自己的入场动画，
/// 同时 blocksRaycasts=false 保证隐藏期间点不到。不改任何场景资产。
/// </summary>
public class MainMenuButtonsVisibility : MonoBehaviour
{
    // 检测间隔（秒，不受 timeScale 影响，暂停时也能正确切换）
    const float kCheckInterval = 0.15f;
    // 连续几次判定「应显示」才真正显示，避开菜单关闭动画期间的闪烁
    const int kShowConfirmTicks = 2;

    static MainMenuButtonsVisibility _inst;

    MenuManager _mgr;
    GameObject _cebianGo, _jiliGo;
    CanvasGroup _cebianCg, _jiliCg;

    bool _visible = true;
    int _showTicks;
    float _timer;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Bootstrap()
    {
        if (_inst != null) return;

        var go = new GameObject("[MainMenuButtonsVisibility]");
        DontDestroyOnLoad(go);
        _inst = go.AddComponent<MainMenuButtonsVisibility>();
        UnityEngine.SceneManagement.SceneManager.sceneLoaded += _inst.OnSceneLoaded;
    }

    void OnDestroy()
    {
        UnityEngine.SceneManagement.SceneManager.sceneLoaded -= OnSceneLoaded;
    }

    void OnSceneLoaded(UnityEngine.SceneManagement.Scene scene, UnityEngine.SceneManagement.LoadSceneMode mode)
    {
        _mgr = null;
        _cebianGo = null;
        _jiliGo = null;
        _cebianCg = null;
        _jiliCg = null;
        _visible = true;
        _showTicks = 0;
        _timer = 0f;
    }

    void Update()
    {
        _timer += Time.unscaledDeltaTime;
        if (_timer < kCheckInterval) return;
        _timer = 0f;
        Tick();
    }

    void Tick()
    {
        if (_cebianGo == null) _cebianGo = FindSceneObject("cebianBtn");
        if (_jiliGo == null) _jiliGo = FindSceneObject("jiliBtn");
        if (_cebianGo == null && _jiliGo == null) return;

        if (_mgr == null) _mgr = FindObjectOfType<MenuManager>();

        if (WantShow())
        {
            _showTicks++;
            if (!_visible && _showTicks >= kShowConfirmTicks)
            {
                _visible = true;
                Apply(true);
                Debug.Log("[BtnVis] 回到主界面，显示 cebianBtn / jiliBtn");
            }
        }
        else
        {
            _showTicks = 0;
            if (_visible)
            {
                _visible = false;
                Apply(false);
                Debug.Log("[BtnVis] 切换到别的界面，隐藏 cebianBtn / jiliBtn");
            }
        }
    }

    /// <summary>是否应该显示这两个悬浮按钮。</summary>
    bool WantShow()
    {
        // 找不到 MenuManager 时保守显示（避免因为结构变化把按钮永久藏掉）
        if (_mgr != null)
        {
            var cur = _mgr.CurrentMenu;
            if (cur == null) return false;
            if (cur.gameObject.name != "MainMenu") return false;
        }

        // 激励视频确认框 / 侧边栏引导是独立 Canvas 弹窗，打开时也把按钮收起来
        if (AnyAdOverlayOpen()) return false;

        return true;
    }

    /// <summary>AdConfirm / AdSliderBar / AdError 这几个 Resources 弹窗是否正开着。</summary>
    static bool AnyAdOverlayOpen()
    {
        var canvases = UnityEngine.Object.FindObjectsOfType<Canvas>();
        for (int i = 0; i < canvases.Length; i++)
        {
            string n = canvases[i].gameObject.name;
            if (n.StartsWith("AdConfirm") || n.StartsWith("AdSliderBar") || n.StartsWith("AdError"))
                return true;
        }
        return false;
    }

    void Apply(bool visible)
    {
        SetVisible(_cebianGo, ref _cebianCg, visible);
        SetVisible(_jiliGo, ref _jiliCg, visible);
    }

    static void SetVisible(GameObject go, ref CanvasGroup cg, bool visible)
    {
        if (go == null) return;

        if (cg == null) cg = go.GetComponent<CanvasGroup>();
        if (cg == null) cg = go.AddComponent<CanvasGroup>();

        cg.alpha = visible ? 1f : 0f;
        cg.blocksRaycasts = visible;
        cg.interactable = visible;
    }

    /// <summary>在当前已加载场景里按名字找对象（含未激活对象）。</summary>
    static GameObject FindSceneObject(string name)
    {
        var all = Resources.FindObjectsOfTypeAll<Transform>();
        for (int i = 0; i < all.Length; i++)
        {
            var t = all[i];
            if (t.name == name && t.gameObject.scene.IsValid())
                return t.gameObject;
        }
        return null;
    }
}
