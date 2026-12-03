using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// 隐藏主界面右下角那个「FREE 星星」按钮（免费金币入口）。
///
/// 现在主界面已经有「看广告领奖励」（jiliBtn）这个更醒目的入口，
/// 右下角 FREE 按钮功能重复，用户要求直接去掉。
///
/// 处理方式：运行时不改动场景资产，找到它 SetActive(false)。
/// 想恢复：把本文件删掉（或把 kEnabled 改成 false）即可。
/// </summary>
public class RemoveFreeStarButton : MonoBehaviour
{
    const bool kEnabled = true;

    static RemoveFreeStarButton _inst;
    bool _done;
    int _tries;
    float _timer;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Bootstrap()
    {
        if (!kEnabled || _inst != null) return;

        var go = new GameObject("[RemoveFreeStarButton]");
        DontDestroyOnLoad(go);
        _inst = go.AddComponent<RemoveFreeStarButton>();
        SceneManager.sceneLoaded += _inst.OnSceneLoaded;
    }

    void OnDestroy()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
    }

    void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        _done = false;
        _tries = 0;
        _timer = 0f;
    }

    void Update()
    {
        if (_done) return;

        // 场景对象可能还没实例化完，节流重试；最多 3 秒（6 次），之后不再扫描
        _timer += Time.unscaledDeltaTime;
        if (_timer < 0.5f) return;
        _timer = 0f;

        if (++_tries > 6)
        {
            _done = true;
            return;
        }

        if (TryRemove()) _done = true;
    }

    bool TryRemove()
    {
        // 1) 按名字：主界面 FREE 按钮的容器
        Transform holder = FindSceneTransform("FreeCoinsHolder");
        if (holder != null && !InFreeCoinsMenu(holder))
        {
            Hide(holder);
            return true;
        }

        // 2) 兜底：屏幕右下角、名字里带 Free 的按钮
        var buttons = Resources.FindObjectsOfTypeAll<Button>();
        for (int i = 0; i < buttons.Length; i++)
        {
            var b = buttons[i];
            if (b == null || !b.gameObject.scene.IsValid()) continue;
            if (!b.gameObject.activeInHierarchy) continue;

            string n = b.gameObject.name;
            if (n.IndexOf("Free", System.StringComparison.OrdinalIgnoreCase) < 0) continue;
            if (InFreeCoinsMenu(b.transform)) continue;

            Vector2 vp = ViewportOf(b.transform as RectTransform);
            if (vp.x < 0.55f || vp.y > 0.4f) continue;   // 只要右下角那块

            Transform hide = b.transform;
            while (hide.parent != null &&
                   hide.parent.name.IndexOf("Free", System.StringComparison.OrdinalIgnoreCase) >= 0)
            {
                hide = hide.parent;
            }

            Hide(hide);
            return true;
        }

        return false;
    }

    static void Hide(Transform t)
    {
        Debug.Log("[FreeBtn] 已隐藏 FREE 星星按钮: " + PathOf(t));
        t.gameObject.SetActive(false);
    }

    static bool InFreeCoinsMenu(Transform t)
    {
        while (t != null)
        {
            if (t.name == "FreeCoinsMenu") return true;
            t = t.parent;
        }
        return false;
    }

    static Vector2 ViewportOf(RectTransform rt)
    {
        if (rt == null) return Vector2.zero;

        var canvas = rt.GetComponentInParent<Canvas>();
        Camera cam = (canvas != null && canvas.renderMode != RenderMode.ScreenSpaceOverlay)
                     ? canvas.worldCamera
                     : null;

        Vector3 sp = RectTransformUtility.WorldToScreenPoint(cam, rt.position);
        return new Vector2(sp.x / Screen.width, sp.y / Screen.height);
    }

    static Transform FindSceneTransform(string name)
    {
        var all = Resources.FindObjectsOfTypeAll<Transform>();
        for (int i = 0; i < all.Length; i++)
        {
            var t = all[i];
            if (t.name != name || !t.gameObject.scene.IsValid()) continue;
            if (InFreeCoinsMenu(t)) continue;   // 别碰免费金币弹窗里的同名节点
            return t;
        }
        return null;
    }

    static string PathOf(Transform t)
    {
        string p = t.name;
        while (t.parent != null)
        {
            t = t.parent;
            p = t.name + "/" + p;
        }
        return p;
    }
}
