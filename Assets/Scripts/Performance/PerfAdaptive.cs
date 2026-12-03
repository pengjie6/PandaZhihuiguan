using System.Text;
using UnityEngine;

/**
 * 局内自适应降级 + 性能日志。
 *
 * 逻辑很克制：
 *   - 每次进场景 6 秒后统计一次对象数量（精灵/粒子/Canvas），只统计一次，避免扫描本身造成卡顿。
 *   - 之后每 10 秒输出一次平均帧率，方便看改动有没有效果。
 *   - 只有当平均帧率长时间低于 45 时，才把粒子的最大数量压到原来的 60%
 *     （爆炸类特效最吃填充率，这一步能明显救低端机），且只降级一次，不会越降越狠。
 *
 * 不想让它自动降级：把 kAllowDegrade 改成 false，只保留日志。
 */
public class PerfAdaptive : MonoBehaviour
{
    const bool kAllowDegrade = true;
    const float kLowFps = 45f;

    static PerfAdaptive _instance;

    float _accum;
    int _frames;
    float _logTimer;
    float _statTimer;
    bool _statsDone;
    bool _degraded;
    int _lowCount;
    float _sinceSceneLoad;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Install()
    {
        if (_instance != null) return;
        var go = new GameObject("[PerfAdaptive]");
        UnityEngine.Object.DontDestroyOnLoad(go);
        _instance = go.AddComponent<PerfAdaptive>();
        UnityEngine.SceneManagement.SceneManager.sceneLoaded += (s, m) => _instance.ResetStats();
    }

    void ResetStats()
    {
        _statsDone = false;
        _statTimer = 0f;
        _accum = 0f;
        _frames = 0;
        _logTimer = 0f;
        _lowCount = 0;
        _sinceSceneLoad = 0f;
    }

    void Update()
    {
        float dt = Time.unscaledDeltaTime;
        if (dt <= 0f) return;

        _accum += dt;
        _frames++;
        _logTimer += dt;
        _statTimer += dt;
        _sinceSceneLoad += dt;

        if (!_statsDone && _statTimer >= 6f)
        {
            _statsDone = true;
            DumpStats();
        }

        if (_logTimer >= 10f)
        {
            float fps = _frames / Mathf.Max(0.0001f, _accum);
            _logTimer = 0f;
            _accum = 0f;
            _frames = 0;

            Debug.Log("[Perf] 平均帧率 " + fps.ToString("F1") + " FPS");

            // 进场景前 8 秒多半是加载/首帧编译的假低帧，不计入判定；
            // 连续两次采样都低于阈值才降级，避免把一次加载卡顿误判成性能不足。
            if (_sinceSceneLoad < 8f)
            {
                _lowCount = 0;
            }
            else if (fps < kLowFps)
            {
                _lowCount++;
                if (kAllowDegrade && !_degraded && _lowCount >= 2)
                {
                    _degraded = true;
                    Degrade();
                }
            }
            else
            {
                _lowCount = 0;
            }
        }
    }

    static void DumpStats()
    {
        var sprites = UnityEngine.Object.FindObjectsOfType<SpriteRenderer>();
        var particles = UnityEngine.Object.FindObjectsOfType<ParticleSystem>();
        var canvases = UnityEngine.Object.FindObjectsOfType<Canvas>();

        int activeParticles = 0;
        for (int i = 0; i < particles.Length; i++)
            if (particles[i].isPlaying) activeParticles++;

        var sb = new StringBuilder();
        sb.Append("[Perf] 场景统计：SpriteRenderer=").Append(sprites.Length)
          .Append("，粒子系统=").Append(particles.Length).Append("（播放中 ").Append(activeParticles).Append("）")
          .Append("，Canvas=").Append(canvases.Length)
          .Append("，托管内存=").Append((System.GC.GetTotalMemory(false) / 1024).ToString()).Append(" KB")
          .Append("，分辨率=").Append(Screen.width).Append("x").Append(Screen.height);
        Debug.Log(sb.ToString());
    }

    /// <summary>帧率偏低时把粒子最大数量压到 60%，只做一次。</summary>
    static void Degrade()
    {
        var particles = UnityEngine.Object.FindObjectsOfType<ParticleSystem>(true);
        int changed = 0;
        for (int i = 0; i < particles.Length; i++)
        {
            var main = particles[i].main;
            int cap = Mathf.Max(40, Mathf.RoundToInt(main.maxParticles * 0.6f));
            if (main.maxParticles > cap)
            {
                main.maxParticles = cap;
                changed++;
            }

            // 关闭粒子碰撞/触发，这两项在移动端代价很高，游戏里也没用到
            var col = particles[i].collision;
            if (col.enabled) col.enabled = false;
            var trg = particles[i].trigger;
            if (trg.enabled) trg.enabled = false;
        }

        Debug.Log("[Perf] 帧率偏低，已降低 " + changed + " 个粒子系统的最大粒子数（仅此一次）");
    }
}
