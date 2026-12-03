using UnityEngine;

/**
 * 局内性能引导：在场景加载前把手机上「用不到但一直烧性能」的开关全部关掉。
 *
 * 只做全局质量/渲染设置，不碰任何美术资源与逻辑，因此不会改变画面构图，
 * 只是把原生默认开启的 MSAA、各向异性过滤、实时阴影、HDR 这些 2D 游戏里没用
 * 却要按像素付费的开销去掉，主要改善抖音小游戏（WebGL）的掉帧与发烫。
 *
 * 若哪天觉得画面变糙，把下面某个开关改回 true 即可。
 */
public static class PerfBootstrap
{
    // === 想恢复某项默认行为，把对应项改成 false ===
    const bool kLockFrameRate = true;   // 锁定目标帧率，避免忽快忽慢
    const bool kDisableAAMip = true;    // 关 MSAA / 各向异性
    const bool kDisableShadows = true;  // 关实时阴影（2D 用不上）
    public const bool kDisableHDR = true; // 关相机 HDR / MSAA

    // 目标帧率，抖音小游戏 60 足够，低端机掉帧时可降到 45
    const int kTargetFrameRate = 60;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Init()
    {
        if (kLockFrameRate)
        {
            // vSync 必须先关，否则 targetFrameRate 在移动端不生效
            QualitySettings.vSyncCount = 0;
            Application.targetFrameRate = kTargetFrameRate;
        }

        if (kDisableAAMip)
        {
            QualitySettings.antiAliasing = 0;
            QualitySettings.anisotropicFiltering = AnisotropicFiltering.Disable;
        }

        if (kDisableShadows)
        {
            QualitySettings.shadows = ShadowQuality.Disable;
            QualitySettings.shadowDistance = 0f;
            QualitySettings.shadowCascades = 0;
        }

        // 2D 精灵不需要软粒子与反射探针，关掉可省不少实时开销
        QualitySettings.softParticles = false;
        QualitySettings.realtimeReflectionProbes = false;

        Debug.Log("[Perf] 目标帧率 " + Application.targetFrameRate
                  + "，AA=" + QualitySettings.antiAliasing
                  + "，阴影=" + QualitySettings.shadows
                  + "，各向异性=" + QualitySettings.anisotropicFiltering);
    }
}

/// <summary>
/// 相机级的省电设置（HDR / MSAA / 深度纹理）。每次切场景新相机都会自动套用。
/// </summary>
public class CameraPerfGuard : MonoBehaviour
{
    static CameraPerfGuard _instance;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Install()
    {
        if (_instance != null) return;
        var go = new GameObject("[CameraPerfGuard]");
        Object.DontDestroyOnLoad(go);
        _instance = go.AddComponent<CameraPerfGuard>();
        UnityEngine.SceneManagement.SceneManager.sceneLoaded += OnSceneLoaded;
    }

    static void OnSceneLoaded(UnityEngine.SceneManagement.Scene s, UnityEngine.SceneManagement.LoadSceneMode m)
    {
        Apply();
    }

    void Start()
    {
        Apply();
    }

    static void Apply()
    {
        var cams = Camera.allCameras;
        for (int i = 0; i < cams.Length; i++)
        {
            var c = cams[i];
            if (c == null) continue;
            if (PerfBootstrap.kDisableHDR)
            {
                c.allowHDR = false;
                c.allowMSAA = false;
            }
        }
    }
}
