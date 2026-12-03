using System;
using System.Globalization;
using UnityEngine;

/// <summary>
/// 每日签到改成「按自然日」：一个日历日只能签一次，而不是每次登录都能签。
///
/// 背景：原来的 DailyRewards 只认 PlayerPrefs["VremeQuit"]（退出时间），
///       而 WebGL / 抖音小游戏里进程经常被直接杀掉，OnApplicationPause / OnApplicationQuit 不一定触发，
///       VremeQuit 一直停在上一次的老时间 → 每次启动都被判定成「隔了很多天」→ 天天弹签到。
///
/// 做法（不改 DailyRewards 一行代码）：
///   1. 启动最开始（BeforeSceneLoad，早于 DailyRewards.Start）自己记一个「上次签到日期」；
///   2. 用这个日期推算应该写进 VremeQuit 的时间，让 DailyRewards 走到我们想要的分支：
///        今天已签   → VremeQuit = 今天   （天差 0，DailyRewards 不弹窗）
///        昨天签过   → VremeQuit = 昨天   （天差 1，正常推进到第 2/3/4…天）
///        断签或首次 → VremeQuit = 前天   （天差 2，DailyRewards 的 >1 分支会把进度重置回第 1 天）
///   3. 只有签到面板真的弹出来（DailyRewards.dailyRewardActive == true）才把「今天」记为已签，
///      这样万一某个场景没有签到面板，也不会白扣一天。
///
/// 想临时停用：把 Enabled 改成 false。想清档重来：删掉 PlayerPrefs 里的 PD_SignLastDate。
/// </summary>
public class DailySignInFix : MonoBehaviour
{
    /// <summary>总开关。</summary>
    public const bool Enabled = true;

    /// <summary>上次成功签到的日期，格式 yyyyMMdd。</summary>
    public const string KeyLastClaim = "PD_SignLastDate";

    /// <summary>本次启动待确认的签到日期（面板弹出后才落盘）。</summary>
    public const string KeyPending = "PD_SignPendingDate";

    /// <summary>DailyRewards 自己使用的时间戳键，不要改名。</summary>
    public const string KeyQuitTime = "VremeQuit";

    private const string DateFormat = "yyyyMMdd";
    private const string TimeFormat = "yyyy/MM/dd HH:mm:ss";
    private const float WatchSeconds = 30f;

    private float _elapsed;
    private bool _done;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Bootstrap()
    {
        if (!Enabled) return;

        PrepareGate();

        GameObject go = new GameObject("[DailySignInFix]");
        DontDestroyOnLoad(go);
        go.AddComponent<DailySignInFix>();
    }

    /// <summary>在 DailyRewards.Start 之前摆好 VremeQuit，决定今天到底给不给签到。</summary>
    private static void PrepareGate()
    {
        DateTime today = DateTime.Now.Date;

        int dayDiff;
        DateTime lastClaim;
        if (TryParseCompact(PlayerPrefs.GetString(KeyLastClaim, string.Empty), out lastClaim))
        {
            dayDiff = (int)(today - lastClaim.Date).TotalDays;
        }
        else
        {
            dayDiff = int.MaxValue; // 从没签过
        }

        DateTime quitTime;
        if (dayDiff == 0)
        {
            // 今天已经签过 → 天差 0，DailyRewards 不会弹窗
            quitTime = today;
            PlayerPrefs.DeleteKey(KeyPending);
        }
        else if (dayDiff == 1)
        {
            // 昨天签的 → 天差 1，正常推进下一天
            quitTime = today.AddDays(-1);
            PlayerPrefs.SetString(KeyPending, today.ToString(DateFormat, CultureInfo.InvariantCulture));
        }
        else
        {
            // 首次或断签 → 天差 2，DailyRewards 会把进度重置回第 1 天
            quitTime = today.AddDays(-2);
            PlayerPrefs.SetString(KeyPending, today.ToString(DateFormat, CultureInfo.InvariantCulture));
        }

        PlayerPrefs.SetString(KeyQuitTime, quitTime.ToString(TimeFormat, CultureInfo.InvariantCulture));
        PlayerPrefs.Save();

        string state = dayDiff == 0 ? "今天已签，不弹窗"
                     : dayDiff == 1 ? "隔了一天，给第 " + (PlayerPrefs.GetInt("LevelReward", 0) + 1) + " 天"
                     : "首次/断签，重置为第 1 天";
        Debug.Log(string.Format("[SignIn] 上次签到={0}，距今天数={1} → {2}（VremeQuit={3}）",
            dayDiff == int.MaxValue ? "无" : lastClaim.ToString("yyyy-MM-dd"),
            dayDiff == int.MaxValue ? "-" : dayDiff.ToString(),
            state, quitTime.ToString(TimeFormat, CultureInfo.InvariantCulture)));
    }

    private static bool TryParseCompact(string text, out DateTime result)
    {
        result = default(DateTime);
        if (string.IsNullOrEmpty(text) || text.Length < 8) return false;
        return DateTime.TryParseExact(text, DateFormat, CultureInfo.InvariantCulture,
            DateTimeStyles.None, out result);
    }

    /// <summary>把「今天」记为已签，并同步 VremeQuit，保证同一天再进游戏不会再弹签到。</summary>
    public static void MarkClaimedToday()
    {
        string today = DateTime.Now.Date.ToString(DateFormat, CultureInfo.InvariantCulture);
        PlayerPrefs.SetString(KeyLastClaim, today);
        PlayerPrefs.DeleteKey(KeyPending);
        PlayerPrefs.SetString(KeyQuitTime, DateTime.Now.ToString(TimeFormat, CultureInfo.InvariantCulture));
        PlayerPrefs.Save();
        Debug.Log("[SignIn] 今日签到已记录：" + today + "，今天不会再弹签到面板");
    }

    private void Update()
    {
        if (_done) return;

        _elapsed += Time.unscaledDeltaTime;
        if (_elapsed > WatchSeconds)
        {
            _done = true;
            return;
        }

        // DailyRewards 只在真正弹出签到面板的那一刻把这个开关置为 true
        if (!DailyRewards.dailyRewardActive) return;

        string pending = PlayerPrefs.GetString(KeyPending, string.Empty);
        string today = DateTime.Now.Date.ToString(DateFormat, CultureInfo.InvariantCulture);
        if (pending == today)
        {
            MarkClaimedToday();
        }

        _done = true;
    }
}
