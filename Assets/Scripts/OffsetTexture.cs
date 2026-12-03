using UnityEngine;

/**
 * 背景贴图滚动。
 *
 * 原来每帧调 8 次 GetComponent<Renderer>()，并且反复读写 material 属性，
 * 在手机上（尤其 WebGL）是白白的每帧开销。这里把 Renderer/Material 缓存下来，
 * 每帧只在本地算一次偏移再写回。
 */
public class OffsetTexture : MonoBehaviour
{
    // Use this for initialization
    public float offsetSpeedX = 0;
    public float offsetSpeedY = 25;

    Renderer _renderer;
    Material _material;
    Vector2 _offset;

    void Awake()
    {
        _renderer = GetComponent<Renderer>();
        if (_renderer != null) _material = _renderer.material;
    }

    // Update is called once per frame
    void Update()
    {
        if (_material == null) return;

        _offset = _material.mainTextureOffset;
        if (_offset.y >= 1f || _offset.x >= 1f)
            _offset = Vector2.zero;

        if (offsetSpeedX != 0)
            _offset.x += Time.deltaTime / offsetSpeedX;
        if (offsetSpeedY != 0)
            _offset.y += Time.deltaTime / offsetSpeedY;

        _material.mainTextureOffset = _offset;
    }
}
