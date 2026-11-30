using UnityEngine;

// Shrinks this UI rect to the screen's safe area, so buttons never sit
// under a notch, camera hole or rounded corner.
[RequireComponent(typeof(RectTransform))]
public class SafeArea : MonoBehaviour
{
    Rect applied;

    void Update()
    {
        Rect safe = Screen.safeArea;
        if (safe == applied || Screen.width == 0 || Screen.height == 0) return;
        applied = safe;

        RectTransform rt = (RectTransform)transform;
        rt.anchorMin = new Vector2(safe.xMin / Screen.width, safe.yMin / Screen.height);
        rt.anchorMax = new Vector2(safe.xMax / Screen.width, safe.yMax / Screen.height);
        rt.offsetMin = rt.offsetMax = Vector2.zero;
    }
}
