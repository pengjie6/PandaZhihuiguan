using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 界面「过大 / 被裁切」修复（纯运行时，不改任何场景与预制体资产）。
///
/// 病因：CanvasScaler 用 ScaleWithScreenSize + MatchWidthOrHeight（偏高度）时，
///       画布的逻辑宽度 = 屏幕宽 / scaleFactor，会比设计稿宽度更窄；
///       而菜单根节点在 Menu.Awake 里被设成 offsetMax = offsetMin = 0（拉伸铺满画布），
///       里面的内容按设计稿尺寸摆放，于是左右两侧被推出屏幕 —— 看起来就是「界面明显变大了」。
///
/// 处理：把所有 ScaleWithScreenSize 的 CanvasScaler 改成 Expand（取宽、高比例中较小的一档），
///       保证设计稿宽度一定完整落在屏幕内，任何机型都不再裁切。
///       因为 Expand 的缩放值 = min(宽比, 高比) ≤ 原来的缩放值，所以只会缩小，不会放大。
///
/// 调节：ExtraScale = 1 表示「刚好占满宽度」；想整体再小一档就改成 0.92、0.85…
///       想完全关掉本脚本，把 Enabled 改成 false 即可。
/// </summary>
public class UIScreenFitFix : MonoBehaviour
{
    /// <summary>总开关，false 时本脚本完全不生效。</summary>
    public const bool Enabled = true;

    /// <summary>整体 UI 额外缩放：1 = 只做「不裁切」修正；0.9 = 在修正基础上再缩小 10%。</summary>
    public const float ExtraScale = 1.0f;

    /// <summary>是否在控制台打印一次诊断信息（画布尺寸、各菜单在屏幕上的实际像素宽高）。</summary>
    public const bool LogDiagnostics = true;

    private readonly HashSet<int> _handled = new HashSet<int>();
    private float _nextScan;
    private float _elapsed;
    private bool _reported;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Bootstrap()
    {
        if (!Enabled) return;
        GameObject go = new GameObject("[UIScreenFitFix]");
        DontDestroyOnLoad(go);
        go.AddComponent<UIScreenFitFix>();
    }

    private void Start()
    {
        ScanScalers();
    }

    private void Update()
    {
        _elapsed += Time.unscaledDeltaTime;

        if (Time.unscaledTime >= _nextScan)
        {
            // 前 15 秒频繁扫描（覆盖 Resources 里动态加载的弹窗画布），之后降频
            _nextScan = Time.unscaledTime + (_elapsed < 15f ? 0.5f : 2f);
            ScanScalers();
        }

        if (!_reported && _elapsed >= 3f)
        {
            _reported = true;
            if (LogDiagnostics) Report();
        }
    }

    private void ScanScalers()
    {
        CanvasScaler[] scalers = Resources.FindObjectsOfTypeAll<CanvasScaler>();
        for (int i = 0; i < scalers.Length; i++)
        {
            CanvasScaler scaler = scalers[i];
            if (scaler == null) continue;
            // 只处理场景里的实例，跳过工程目录里的预制体资源
            if (!scaler.gameObject.scene.IsValid()) continue;

            int id = scaler.GetInstanceID();
            if (_handled.Contains(id)) continue;
            _handled.Add(id);

            if (scaler.uiScaleMode != CanvasScaler.ScaleMode.ScaleWithScreenSize) continue;
            if (scaler.screenMatchMode == CanvasScaler.ScreenMatchMode.Expand &&
                Mathf.Approximately(ExtraScale, 1f))
                continue; // 本来就是 Expand，无需处理

            CanvasScaler.ScreenMatchMode oldMode = scaler.screenMatchMode;
            float oldMatch = scaler.matchWidthOrHeight;
            Vector2 oldRef = scaler.referenceResolution;

            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
            if (!Mathf.Approximately(ExtraScale, 1f))
            {
                float k = Mathf.Max(0.1f, ExtraScale);
                scaler.referenceResolution = new Vector2(oldRef.x / k, oldRef.y / k);
            }

            Canvas canvas = scaler.GetComponent<Canvas>();
            string canvasName = canvas != null ? canvas.name : scaler.gameObject.name;
            Debug.Log(string.Format(
                "[UIFit] 画布 {0}：参考分辨率 {1}x{2}，原匹配模式 {3}(match={4:0.00}) → 已改为 Expand，屏幕 {5}x{6}",
                canvasName, oldRef.x, oldRef.y, oldMode, oldMatch, Screen.width, Screen.height));
        }
    }

    private void Report()
    {
        Debug.Log(string.Format("[UIFit] === 屏幕 {0}x{1}，dpi={2:0} ===", Screen.width, Screen.height, Screen.dpi));

        Canvas[] canvases = Resources.FindObjectsOfTypeAll<Canvas>();
        for (int i = 0; i < canvases.Length; i++)
        {
            Canvas c = canvases[i];
            if (c == null || !c.gameObject.scene.IsValid()) continue;
            RectTransform rt = c.transform as RectTransform;
            string size = rt != null ? string.Format("{0:0}x{1:0}", rt.rect.width, rt.rect.height) : "?";
            Debug.Log(string.Format("[UIFit] 画布 {0} 模式={1} scaleFactor={2:0.000} 逻辑尺寸={3}",
                c.name, c.renderMode, c.scaleFactor, size));
        }

        // 截图里反馈过的三个界面，看它们现在在屏幕上到底占多少像素
        ReportPanel("SettingsMenu");
        ReportPanel("DailyRewardHolder");
        ReportPanel("ShopMenu");
        ReportPanel("MainMenu");
    }

    private void ReportPanel(string panelName)
    {
        RectTransform[] rects = Resources.FindObjectsOfTypeAll<RectTransform>();
        for (int i = 0; i < rects.Length; i++)
        {
            RectTransform rt = rects[i];
            if (rt == null || rt.name != panelName) continue;
            if (!rt.gameObject.scene.IsValid()) continue;

            Canvas canvas = rt.GetComponentInParent<Canvas>();
            float sf = canvas != null ? canvas.scaleFactor : 1f;
            float pxW = rt.rect.width * sf;
            float pxH = rt.rect.height * sf;
            string flag = (pxW > Screen.width + 1f || pxH > Screen.height + 1f) ? "  <-- 超出屏幕" : "";
            Debug.Log(string.Format("[UIFit] 面板 {0}：逻辑 {1:0}x{2:0}，屏幕像素 {3:0}x{4:0}{5}",
                panelName, rt.rect.width, rt.rect.height, pxW, pxH, flag));
            break;
        }
    }
}
