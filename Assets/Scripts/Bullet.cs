using UnityEngine;

/**
 * 子弹（池化复用）。
 *
 * 原版每帧都在做 transform.GetChild(n) + GetComponent<Animation>()，
 * 一局里同时几十颗子弹，这些层级查找纯属浪费。这里在 Awake 里缓存好引用，
 * 逻辑与原来完全一致。
 */
public class Bullet : MonoBehaviour
{
    public bool available = true;
    public bool initialized = false;
    public static int speed = 70;//25, pa 45

    Animation _anim0;
    Animation _anim1;
    GameObject _trail0;
    GameObject _trail1;

    void Awake()
    {
        if (transform.childCount < 2) return;
        var c0 = transform.GetChild(0);
        var c1 = transform.GetChild(1);
        _anim0 = c0.GetComponent<Animation>();
        _anim1 = c1.GetComponent<Animation>();
        _trail0 = c0.childCount > 0 ? c0.GetChild(0).gameObject : null;
        _trail1 = c1.childCount > 0 ? c1.GetChild(0).gameObject : null;
    }

    void Update()
    {
        if (available && initialized)
        {
            available = false;
            initialized = false;
            transform.position = PlaneManager.Instance.firePosition.position;
            if (_anim0 != null) _anim0.Play();
            if (_anim1 != null) _anim1.Play();
        }

        if (!available && transform.position.y > PlaneManager.Instance.boundUp)
        {
            available = true;
            transform.localPosition = new Vector3(-35f, 0f, 0f);
            if (_trail0 != null) _trail0.SetActive(true);
            if (_trail1 != null) _trail1.SetActive(true);
        }
        else if (!available)
        {
            transform.Translate(Vector3.up * Time.deltaTime * speed);
        }
    }

    void PlayBulletLaunchAnimation()
    {
        if (_anim0 != null) _anim0.Play();
        if (_anim1 != null) _anim1.Play();
    }
}
