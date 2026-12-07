using UnityEngine;

// Zooms the camera so the `view` area is always fully on screen,
// whatever the device's shape (phone, tall phone, tablet, ultra-wide).
// Also shakes the camera for big moments (smashes, goals).
[ExecuteAlways]
[RequireComponent(typeof(Camera))]
public class CameraFit : MonoBehaviour
{
    [Tooltip("Width and height (world units) that must stay visible")]
    public Vector2 view = new Vector2(18f, 11.4f);
    [Tooltip("How fast a shake dies down (world units per second)")]
    public float shakeFade = 1.5f;

    static CameraFit active;
    Camera cam;
    Vector3 home;
    bool hasHome;
    float shake;

    void OnEnable() => active = this;

    // Shakes the game camera (strength in world units, e.g. 0.3)
    public static void Shake(float strength)
    {
        if (active != null) active.shake = Mathf.Max(active.shake, strength);
    }

    void LateUpdate()
    {
        if (cam == null) cam = GetComponent<Camera>();
        cam.orthographicSize = Mathf.Max(view.y * 0.5f, view.x * 0.5f / cam.aspect);

        if (!Application.isPlaying) return;
        if (!hasHome) { home = transform.position; hasHome = true; }

        // Real time, so it settles even during a hit-stop or pause
        shake = Mathf.MoveTowards(shake, 0f, shakeFade * Time.unscaledDeltaTime);
        transform.position = home + (Vector3)(Random.insideUnitCircle * shake);
    }
}
