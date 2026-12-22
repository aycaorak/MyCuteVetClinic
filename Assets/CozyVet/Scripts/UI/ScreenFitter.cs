using UnityEngine;

namespace CozyVet
{
    /// <summary>Görseller 16:9 çizildiği için daha uzun telefonlarda görüntüyü ortalar, kenarlara şerit bırakır.</summary>
    [RequireComponent(typeof(Camera))]
    public class ScreenFitter : MonoBehaviour
    {
        const float TargetAspect = 16f / 9f;
        Camera cam;
        int width, height;

        void Awake() => cam = GetComponent<Camera>();

        void Update()
        {
            if (width == Screen.width && height == Screen.height) return;
            width = Screen.width;
            height = Screen.height;
            float ratio = (float)width / height / TargetAspect;
            cam.rect = ratio > 1f
                ? new Rect((1f - 1f / ratio) / 2f, 0f, 1f / ratio, 1f)
                : new Rect(0f, (1f - ratio) / 2f, 1f, ratio);
        }
    }
}
