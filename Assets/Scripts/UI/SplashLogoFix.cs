using System.Collections;
using UnityEngine;
using UnityEngine.UI;

/**
 * 加载页（Splash）顶部补一个游戏标题字「轻玩拾趣 静享时光」。
 *
 * 图是楷体手写风 + 墨绿描边 + 柔和投影，配色取自竹林背景，
 * 淡入显示，不用改场景文件，运行到 Splash 场景时自动插入。
 */
public static class SplashLogoFix
{
    const string LogoPath = "UI/GameLogo";

    // 标题宽度占画布宽度的比例、距顶部的高度比例
    const float kWidthRatio = 0.74f;
    const float kTopOffsetRatio = 0.045f;
    const float kTargetAlpha = 0.97f;

    static Sprite _sprite;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Init()
    {
        var runner = new GameObject("[SplashLogoFix]");
        Object.DontDestroyOnLoad(runner);
        runner.AddComponent<SplashLogoFixRunner>();
    }

    public static IEnumerator ApplyRoutine()
    {
        for (int i = 0; i < 60; i++)
        {
            var scene = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
            if (scene.name.ToLower().IndexOf("splash") < 0) yield break;

            if (_sprite == null) _sprite = Resources.Load<Sprite>(LogoPath);
            if (_sprite == null)
            {
                Debug.LogWarning("[SplashLogo] 找不到 Resources/" + LogoPath);
                yield break;
            }

            GameObject canvasGo = GameObject.Find("Canvas");
            Transform panel = canvasGo != null ? canvasGo.transform.Find("Panel") : null;

            if (panel != null)
            {
                if (panel.Find("GameLogo") != null) yield break; // 已存在
                Build(panel);
                yield break;
            }

            yield return new WaitForSeconds(0.1f);
        }
    }

    static void Build(Transform panel)
    {
        var panelRt = panel as RectTransform;
        float panelW = panelRt != null && panelRt.rect.width > 1f ? panelRt.rect.width : Screen.width;
        float panelH = panelRt != null && panelRt.rect.height > 1f ? panelRt.rect.height : Screen.height;

        var go = new GameObject("GameLogo", typeof(RectTransform), typeof(Image));
        go.layer = panel.gameObject.layer;

        var rt = (RectTransform)go.transform;
        rt.SetParent(panel, false);
        rt.anchorMin = new Vector2(0.5f, 1f);
        rt.anchorMax = new Vector2(0.5f, 1f);
        rt.pivot = new Vector2(0.5f, 1f);

        float w = panelW * kWidthRatio;
        float h = w * _sprite.rect.height / _sprite.rect.width;
        rt.sizeDelta = new Vector2(w, h);
        rt.anchoredPosition = new Vector2(0f, -panelH * kTopOffsetRatio);

        var img = go.GetComponent<Image>();
        img.sprite = _sprite;
        img.preserveAspect = true;
        img.raycastTarget = false;
        img.color = new Color(1f, 1f, 1f, 0f);

        go.AddComponent<SplashLogoFader>().Init(img, kTargetAlpha);
        rt.SetAsLastSibling();

        // 进度条原本是纯白方块（sprite 为空），改成和标题同色系的暖米色，避免突兀
        Transform bar = panel.Find("ProgressBar");
        if (bar != null)
        {
            var barImg = bar.GetComponent<Image>();
            if (barImg != null) barImg.color = new Color(0.976f, 0.941f, 0.816f, 1f);
        }

        Debug.Log("[SplashLogo] 已在加载页顶部插入标题，尺寸 " + w.ToString("F0") + "x" + h.ToString("F0"));
    }
}

/// <summary>标题淡入。</summary>
public class SplashLogoFader : MonoBehaviour
{
    Image _img;
    float _target;
    float _elapsed;
    const float kDuration = 0.9f;

    public void Init(Image img, float target)
    {
        _img = img;
        _target = target;
    }

    void Update()
    {
        if (_img == null) return;
        _elapsed += Time.unscaledDeltaTime;
        float t = Mathf.Clamp01(_elapsed / kDuration);
        var c = _img.color;
        c.a = Mathf.SmoothStep(0f, _target, t);
        _img.color = c;
        if (t >= 1f) enabled = false;
    }
}

/// <summary>协程宿主（常驻，切场景后重新执行一次）。</summary>
public class SplashLogoFixRunner : MonoBehaviour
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
        StartCoroutine(SplashLogoFix.ApplyRoutine());
    }

    IEnumerator Start()
    {
        yield return SplashLogoFix.ApplyRoutine();
    }
}
