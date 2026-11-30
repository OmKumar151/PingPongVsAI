using System.Collections.Generic;
using UnityEngine;

// One paddle. Works on any side of the arena: it slides along its own X axis
// (transform.right) and hits the ball out along its Y axis (transform.up).
// Rotate the object to put it on another side.
//
// Human: touch the paddle (or anywhere in its lane) and drag.
// CPU:   tick "Is Cpu" and it follows the ball by itself.
[RequireComponent(typeof(Rigidbody2D), typeof(BoxCollider2D))]
public class Paddle : MonoBehaviour
{
    public Color color = Color.cyan;
    public SpriteRenderer body;
    public SpriteRenderer glow;

    [Header("Movement")]
    [Tooltip("How far it can slide from its start position, each way")]
    public float range = 3.5f;

    [Header("Touch")]
    [Tooltip("How far in front of the paddle a finger can grab it")]
    public float grabFront = 1.2f;
    [Tooltip("How far behind the paddle a finger can grab it")]
    public float grabBehind = 3f;

    [Header("CPU")]
    public bool isCpu;
    public float cpuSpeed = 6f;
    [Tooltip("Seconds between CPU decisions (higher = slower reactions)")]
    public float cpuReaction = 0.15f;
    [Tooltip("Aim error, as a fraction of the paddle length")]
    public float cpuError = 0.5f;

    public float HalfLength { get; private set; }

    // How strong the glow is, set by the equipped theme (0 = flat look)
    public static float GlowStrength = 1f;

    const int NoFinger = int.MinValue, MouseFinger = -1;
    static readonly HashSet<int> claimedFingers = new HashSet<int>();

    Rigidbody2D rb;
    Vector2 home;
    float target;        // wanted offset from home along transform.right
    int finger = NoFinger;
    float thinkTimer;
    float flash;
    Ball ball;
    Camera cam;

    void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        home = transform.position;
        BoxCollider2D box = GetComponent<BoxCollider2D>();
        HalfLength = box.size.x * 0.5f * transform.lossyScale.x;
        ball = FindFirstObjectByType<Ball>();
        cam = Camera.main;
        ApplyColor();
    }

    void OnValidate() => ApplyColor();

    void OnDisable() => ReleaseFinger();

    public void ResetPaddle()
    {
        ReleaseFinger();
        target = 0f;
        transform.position = home;
        if (rb != null) rb.position = home;
    }

    public void Flash() => flash = 1f;

    public void SetColor(Color c)
    {
        color = c;
        ApplyColor();
    }

    void Update()
    {
        if (Time.timeScale == 0f) return; // paused

        if (isCpu) ThinkCpu();
        else ReadTouch();

        flash = Mathf.MoveTowards(flash, 0f, Time.deltaTime * 5f);
        if (glow != null) glow.color = WithAlpha(color, (0.45f + 0.55f * flash) * GlowStrength);
        if (body != null) body.color = Color.Lerp(color, Color.white, flash * 0.7f);
    }

    void FixedUpdate()
    {
        float current = Offset(rb.position);
        float next = isCpu ? Mathf.MoveTowards(current, target, cpuSpeed * Time.fixedDeltaTime) : target;
        next = Mathf.Clamp(next, -range, range);
        rb.MovePosition(home + (Vector2)transform.right * next);
    }

    // ---------------------------------------------------------------- touch

    void ReadTouch()
    {
        if (Input.touchCount > 0)
        {
            for (int i = 0; i < Input.touchCount; i++)
            {
                Touch t = Input.GetTouch(i);
                Vector2 p = cam.ScreenToWorldPoint(t.position);

                if (t.phase == TouchPhase.Began) TryGrab(t.fingerId, p);
                if (t.fingerId != finger) continue;

                if (t.phase == TouchPhase.Ended || t.phase == TouchPhase.Canceled) ReleaseFinger();
                else target = Offset(p);
            }
        }
        else
        {
            // Mouse, so it can be tested in the editor
            Vector2 p = cam.ScreenToWorldPoint(Input.mousePosition);
            if (Input.GetMouseButtonDown(0)) TryGrab(MouseFinger, p);
            if (finger == MouseFinger)
            {
                if (Input.GetMouseButton(0)) target = Offset(p);
                else ReleaseFinger();
            }
        }
    }

    void TryGrab(int id, Vector2 worldPoint)
    {
        if (finger != NoFinger || claimedFingers.Contains(id)) return;

        Vector2 rel = worldPoint - home;
        float along = Vector2.Dot(rel, transform.right);
        float depth = Vector2.Dot(rel, transform.up);

        bool inLane = Mathf.Abs(along) <= range + HalfLength && depth >= -grabBehind && depth <= grabFront;
        if (!inLane) return;

        finger = id;
        claimedFingers.Add(id);
    }

    void ReleaseFinger()
    {
        if (finger != NoFinger) claimedFingers.Remove(finger);
        finger = NoFinger;
    }

    // ---------------------------------------------------------------- CPU

    void ThinkCpu()
    {
        thinkTimer -= Time.deltaTime;
        if (thinkTimer > 0f || ball == null) return;
        thinkTimer = cpuReaction;

        Vector2 up = transform.up;
        Vector2 vel = ball.Velocity;
        float approachSpeed = -Vector2.Dot(vel, up);

        if (approachSpeed < 0.1f)
        {
            target = 0f; // ball going away: drift back to the middle
            return;
        }

        // Where will the ball cross our line?
        Vector2 rel = (Vector2)ball.transform.position - home;
        float time = Vector2.Dot(rel, up) / approachSpeed;
        float along = Vector2.Dot(rel + vel * time, transform.right);

        // Fold the path back in for side-wall bounces
        float limit = range + HalfLength;
        along = -limit + Mathf.PingPong(along + limit, limit * 2f);

        target = along + Random.Range(-1f, 1f) * cpuError * HalfLength;
    }

    // ---------------------------------------------------------------- helpers

    float Offset(Vector2 worldPoint) => Vector2.Dot(worldPoint - home, transform.right);

    void ApplyColor()
    {
        if (body != null) body.color = color;
        if (glow != null) glow.color = WithAlpha(color, 0.45f * GlowStrength);
    }

    static Color WithAlpha(Color c, float a) => new Color(c.r, c.g, c.b, a);
}
