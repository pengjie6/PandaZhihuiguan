using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// 主界面「看广告领奖励」悬浮按钮（jiliBtn）点击逻辑。
///
/// 背景：场景里该按钮的 onClick 持久化调用指向了无效对象（SetActive 的 target 是动画数据对象），
/// 点击时找不到有效面板。这里不改二进制场景，运行时重新绑定。
///
/// 现在的行为：点击 → 弹「激励视频确认框」（AdConfirm）→ 确认后播放抖音激励视频
/// → 看完发放 500 星星（FreeCoins.watchVideoReward）。
/// 之前错误地打开了 FreeCoinsMenu（领奖商店页），已改掉。
/// </summary>
public class JiliButtonFix : MonoBehaviour
{
    private static bool bootstrapped;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Bootstrap()
    {
        if (bootstrapped) return;
        bootstrapped = true;

        var go = new GameObject("[JiliButtonFix]");
        DontDestroyOnLoad(go);
        var fix = go.AddComponent<JiliButtonFix>();
        fix.TryBind();

        SceneManager.sceneLoaded += fix.OnSceneLoaded;
    }

    private void OnDestroy()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
    }

    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        TryBind();
    }

    private void TryBind()
    {
        var btnGo = FindSceneObject("jiliBtn");
        if (btnGo == null) return;

        var btn = btnGo.GetComponent<Button>();
        if (btn == null) return;

        // 清掉指向错误对象的持久调用，重新绑定（同对象上其它脚本的监听不受影响）
        btn.onClick = new Button.ButtonClickedEvent();
        btn.onClick.AddListener(OpenAdConfirm);
        Debug.Log("[JiliButtonFix] 已绑定 jiliBtn 点击 -> 激励视频确认框 AdConfirm");
    }

    /// <summary>点击悬浮按钮：先弹确认框，用户点「确认」才播广告。</summary>
    private void OpenAdConfirm()
    {
        if (SoundManager.Instance != null)
        {
            SoundManager.Instance.Play_ButtonClick();
        }

        AdConfirm.Show(GrantReward);
    }

    /// <summary>激励视频看完后发奖：加星星、存档、刷新界面上的星星数字。</summary>
    private void GrantReward()
    {
        int reward = FreeCoins.watchVideoReward;
        Shop.stars += reward;
        PlayerPrefs.SetInt("Stars", Shop.stars);
        PlayerPrefs.Save();

        RefreshStarTexts();

        Debug.Log("[JiliButtonFix] 激励视频完成，发放 " + reward + " 星星，当前共 " + Shop.stars);
    }

    /// <summary>把界面上所有星星计数器刷新到最新值（名字里带 StarsNumber 的都刷新）。</summary>
    private static void RefreshStarTexts()
    {
        var texts = Resources.FindObjectsOfTypeAll<Text>();
        string value = Shop.stars.ToString();
        for (int i = 0; i < texts.Length; i++)
        {
            var t = texts[i];
            if (t == null || !t.gameObject.scene.IsValid()) continue;   // 只要场景里的，不要预制体资源

            bool isStarText = ContainsStarsNumber(t.gameObject.name);

            // 星星文本通常嵌在 StarsNumber/AnimationHolder/... 下面，向上找三层
            for (int depth = 1; !isStarText && depth <= 3; depth++)
            {
                Transform p = t.transform;
                for (int up = 0; up < depth && p != null; up++) p = p.parent;
                if (p == null) break;
                isStarText = ContainsStarsNumber(p.name);
            }

            if (isStarText) t.text = value;
        }
    }

    private static bool ContainsStarsNumber(string name)
    {
        return !string.IsNullOrEmpty(name)
               && name.IndexOf("StarsNumber", System.StringComparison.OrdinalIgnoreCase) >= 0;
    }

    /// <summary>在当前已加载场景里按名字找对象（含未激活对象）。</summary>
    private static GameObject FindSceneObject(string name)
    {
        var all = Resources.FindObjectsOfTypeAll<Transform>();
        for (int i = 0; i < all.Length; i++)
        {
            var t = all[i];
            if (t.name == name && t.gameObject.scene.IsValid())
            {
                return t.gameObject;
            }
        }
        return null;
    }
}
