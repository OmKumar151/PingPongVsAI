using UnityEngine;

// Zooms the camera so the `view` area is always fully on screen,
// whatever the device's shape (phone, tall phone, tablet, ultra-wide).
[ExecuteAlways]
[RequireComponent(typeof(Camera))]
public class CameraFit : MonoBehaviour
{
    [Tooltip("Width and height (world units) that must stay visible")]
    public Vector2 view = new Vector2(18f, 10.4f);

    Camera cam;

    void LateUpdate()
    {
        if (cam == null) cam = GetComponent<Camera>();
        cam.orthographicSize = Mathf.Max(view.y * 0.5f, view.x * 0.5f / cam.aspect);
    }
}
