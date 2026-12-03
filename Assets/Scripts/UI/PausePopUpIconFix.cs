using System.Collections;
using UnityEngine;
using UnityEngine.UI;

/**
 * 暂停弹窗（小憩）里「返回大厅」按钮缺图，原本 Image 的 sprite 为空 → 显示成白色方块。
 * 这里在运行时把从 TextureInterface 图集裁出的 ButtonHome 图标（绿底房子）
 * 赋给该按钮，无需改 prefab / 场景，所有关卡场景都生效。
 */
public static class PausePopUpIconFix
{
    const string IconPath = "UI/ButtonHomeIcon";
    static Sprite cachedIcon;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Init()
    {
        var runner = new GameObject("[PausePopUpIconFix]");
        Object.DontDestroyOnLoad(runner);
        runner.AddComponent<PausePopUpIconRunner>();
    }

    public static IEnumerator ApplyRoutine()
    {
        if (cachedIcon == null)
        {
            cachedIcon = Resources.Load<Sprite>(IconPath);
        }
        if (cachedIcon == null)
        {
            Debug.LogWarning("[PauseIcon] 找不到 Resources/" + IconPath);
            yield break;
        }

        // 弹窗可能稍后才实例化，重试若干次
        for (int attempt = 0; attempt < 60; attempt++)
        {
            Transform t = FindButtonHome(attempt % 20 == 19);
            if (t != null)
            {
                var img = t.GetComponent<Image>();
                if (img != null)
                {
                    if (img.sprite == null)
                    {
                        img.sprite = cachedIcon;
                        img.preserveAspect = false; // 与同排 ButtonResume 一致（拉伸铺满方框）
                        Debug.Log("[PauseIcon] 已为暂停弹窗「返回大厅」补上图标");
                    }
                    yield break;
                }
            }
            yield return new WaitForSeconds(0.25f);
        }
    }

    static Transform FindButtonHome(bool deepScan)
    {
        // 局内：Canvas/PausePopUp/.../ButtonsHolder/ButtonHome
        var canvas = GameObject.Find("Canvas");
        if (canvas != null)
        {
            var t = canvas.transform.Find(
                "PausePopUp/AnimationHolder/PopUpHolder/AnimationHolder/ButtonsHolder/ButtonHome");
            if (t != null) return t;
        }

        if (!deepScan) return null;

        // 兜底：按父级链路找（PopUpHolder/AnimationHolder/ButtonsHolder/ButtonHome）
        foreach (var tr in Object.FindObjectsOfType<Transform>(true))
        {
            if (tr.name != "ButtonHome") continue;
            var holder = tr.parent;
            if (holder == null || holder.name != "ButtonsHolder") continue;
            var anim = holder.parent;
            if (anim == null || anim.name != "AnimationHolder") continue;
            var pop = anim.parent;
            if (pop != null && pop.name == "PopUpHolder") return tr;
        }
        return null;
    }
}

/// <summary>协程宿主（不进场景，运行时自动创建；切场景后自动重新执行一次）。</summary>
public class PausePopUpIconRunner : MonoBehaviour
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
        StartCoroutine(PausePopUpIconFix.ApplyRoutine());
    }

    IEnumerator Start()
    {
        yield return PausePopUpIconFix.ApplyRoutine();
    }
}
