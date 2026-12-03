using System;
using System.Collections.Generic;
using UnityEngine;

/**
 * 场景：全部场景
 * 用途：游戏逻辑与广告之间的唯一入口，内部只对接抖音小游戏 SDK（TTSDK）。
 *
 * 原来的 AdMob + Unity Ads 两套实现已整体移除，本类只做三件事：
 *   1. 保证场景里存在一个 AdManager（AdSDK 里的抖音实现），没有就自动创建；
 *   2. 把 ShowInterstitial / ShowVideoReward 转发给抖音的插屏与激励视频；
 *   3. 广告结果回调到 FreeCoins（主界面免费金币）或 PopUpHandler（局内继续游戏）。
 *
 * 对外方法签名保持与原版完全一致，调用方（FreeCoins / PopUpHandler / LevelGenerator /
 * MenuManager / PlaneManager）不需要改动。
 */
public class AdsManager : MonoBehaviour
{
    private const string DefaultRewardedAdUnitId = "f32bf9970ah83mq1kg";
    private const string DefaultInterstitialAdUnitId = "dk217ga5e5b48uo4gh";

    [Header("抖音小游戏")]
    [Tooltip("抖音小游戏 AppID。只用于转化回传埋点，广告本身按广告位 ID 播放。")]
    public string appId = "";

    [Tooltip("激励视频广告位 ID（可填多个，每次随机取一个）。留空则使用 AdManager 上的配置或默认值。")]
    public List<string> rewardedAdUnitIds = new List<string>();

    [Tooltip("插屏广告位 ID（可填多个，每次随机取一个）。留空则使用 AdManager 上的配置或默认值。")]
    public List<string> interstitialAdUnitIds = new List<string>();

    private static AdsManager instance;

    public static AdsManager Instance
    {
        get
        {
            if (instance == null)
            {
                instance = FindObjectOfType<AdsManager>();
            }

            return instance;
        }
    }

    void Awake()
    {
        if (instance != null && instance != this)
        {
            // 场景里已有常驻实例（通常是上一个场景带过来的），销毁重复的那个
            enabled = false;
            Destroy(gameObject);
            return;
        }

        instance = this;
        gameObject.name = GetType().Name;

        if (transform.parent != null)
        {
            transform.SetParent(null, true);
        }

        DontDestroyOnLoad(gameObject);

        EnsurePlatformManager();
    }

    /// <summary>
    /// 首个场景加载完成后兜底：万一场景里没有挂 AdsManager，也能让广告正常工作。
    /// 放在 AfterSceneLoad 是为了让场景里配置过的实例优先，避免覆盖已有配置。
    /// </summary>
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Bootstrap()
    {
        if (Instance != null)
        {
            return;
        }

        var go = new GameObject("AdsManager");
        go.AddComponent<AdsManager>();
        Debug.Log("[广告] 场景中没有 AdsManager，已自动创建");
    }

    /// <summary>
    /// 确保抖音广告平台实例存在。场景里已经手工摆好 AdManager 时直接复用，不重复创建。
    /// </summary>
    private void EnsurePlatformManager()
    {
        if (AdManager.Instance != null)
        {
            return;
        }

        var go = new GameObject("AdManager");
        var ad = go.AddComponent<AdManager>();

        // AddComponent 会立刻执行 AdManager.Awake，但 Start 要等到下一帧，
        // 所以这里赋值仍然来得及生效。
        ad.adPlatformType = AdPlatformType.TickTok;
        ad.AppId = string.IsNullOrEmpty(appId) ? "" : appId.Trim();
        ad.videoAdIdList = BuildAdIdList(rewardedAdUnitIds, DefaultRewardedAdUnitId);
        ad.interAdIdList = BuildAdIdList(interstitialAdUnitIds, DefaultInterstitialAdUnitId);

        if (string.IsNullOrEmpty(ad.AppId))
        {
            Debug.LogWarning("[广告] 未配置抖音小游戏 AppID，广告可正常播放，但激活/关键行为回传不可用");
        }
    }

    private static List<string> BuildAdIdList(List<string> configured, string fallback)
    {
        var list = new List<string>();
        if (configured != null)
        {
            foreach (var id in configured)
            {
                if (!string.IsNullOrWhiteSpace(id))
                {
                    list.Add(id.Trim());
                }
            }
        }

        if (list.Count == 0)
        {
            list.Add(fallback);
        }

        return list;
    }

    #region 插屏广告

    /// <summary>插屏最小间隔（秒）。抖音侧本身有 30 秒限制，这里再放宽一点，避免同一流程内重复弹。</summary>
    private const float InterstitialCooldown = 45f;
    private static float lastInterstitialTime = -999f;

    /// <summary>
    /// 播放插屏广告。抖音侧有 15 秒冷启动与 30 秒间隔限制，不满足条件时会自动跳过。
    /// </summary>
    public void ShowInterstitial()
    {
        if (Time.realtimeSinceStartup - lastInterstitialTime < InterstitialCooldown)
        {
            Debug.Log("[广告] 插屏间隔不足 " + InterstitialCooldown + " 秒，本次跳过");
            return;
        }

        var ad = AdManager.Instance;
        if (ad == null)
        {
            Debug.LogWarning("[广告] 抖音广告平台未初始化，插屏跳过");
            return;
        }

        lastInterstitialTime = Time.realtimeSinceStartup;
        ad.ShowInterstitialAd();
    }

    #endregion

    #region 激励视频

    /// <summary>
    /// 查询激励视频是否可看。
    /// 抖音 SDK 的激励视频没有「已就绪」查询接口，show() 时会自动触发加载，
    /// 所以这里只要平台实例在就认为可点，真正失败时由 OnRewardedFailed 兜底切到「暂无视频」提示。
    /// </summary>
    public void IsVideoRewardAvailable()
    {
        bool available = AdManager.Instance != null;
        if (!available)
        {
            Debug.LogWarning("[广告] 抖音广告平台未初始化，激励视频不可用");
        }

        NotifyRewardedAvailable(available);
    }

    /// <summary>
    /// 播放激励视频。参数 ID 是旧接口留下来的，抖音按广告位 ID 播放，这里不再使用。
    /// </summary>
    public void ShowVideoReward(int ID)
    {
        var ad = AdManager.Instance;
        if (ad == null)
        {
            Debug.LogWarning("[广告] 抖音广告平台未初始化，激励视频跳过");
            NotifyRewardedUnavailable();
            return;
        }

        ad.ShowRewardedVideoAd(OnRewardedCompleted, OnRewardedFailed);
    }

    private void OnRewardedCompleted()
    {
        var freeCoins = FindFreeCoins();
        if (freeCoins != null)
        {
            freeCoins.WatchVideoReward("empty");
            return;
        }

        var popUp = FindPopUpHandler();
        if (popUp != null)
        {
            popUp.WatchVideoCompleted("empty");
        }
    }

    private void OnRewardedFailed(string message)
    {
        Debug.LogWarning("[广告] 激励视频失败：" + message);
        NotifyRewardedUnavailable();
    }

    private void NotifyRewardedAvailable(bool available)
    {
        var freeCoins = FindFreeCoins();
        if (freeCoins != null)
        {
            freeCoins.WatchVideoAvailableCallback(available);
            return;
        }

        var popUp = FindPopUpHandler();
        if (popUp != null)
        {
            popUp.IsKeepPlayingVideoAvailable(available);
        }
    }

    private void NotifyRewardedUnavailable()
    {
        var freeCoins = FindFreeCoins();
        if (freeCoins != null)
        {
            freeCoins.WatchVideoAvailableCallback(false);
            return;
        }

        var popUp = FindPopUpHandler();
        if (popUp != null)
        {
            popUp.IsKeepPlayingVideoAvailable(false);
        }
    }

    private static FreeCoins FindFreeCoins()
    {
        var menu = GameObject.Find("Canvas/FreeCoinsMenu");
        return menu != null ? menu.GetComponent<FreeCoins>() : null;
    }

    private static PopUpHandler FindPopUpHandler()
    {
        var canvas = GameObject.Find("Canvas");
        return canvas != null ? canvas.GetComponent<PopUpHandler>() : null;
    }

    #endregion
}
