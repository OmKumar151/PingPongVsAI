using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
using TMPro;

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
    [Tooltip("How far off the CPU aims, as a fraction of the paddle half length. Above about 1.2 it can miss.")]
    public float cpuError = 0.5f;
    [Tooltip("0 = hits with the middle of the paddle. Up to 0.8 = hits with the edges for steep, tricky angles")]
    [Range(0f, 0.8f)] public float cpuEdgeAim = 0f;
    [Tooltip("Chance per incoming shot that the CPU misjudges it and misses. Lets an accurate CPU still be beaten")]
    [Range(0f, 0.3f)] public float cpuMissChance = 0f;

    [Header("Colour-blind marker")]
    [Tooltip("Shape on the paddle (circle, star, square, diamond) so teams differ by more than colour")]
    public SpriteRenderer marker;

    [Header("Touch hint (first match of each mode)")]
    [Tooltip("Child object: the drag zone and the DRAG label")]
    public GameObject touchHint;
    public SpriteRenderer hintZone;
    public TMP_Text hintText;
    [Tooltip("Seconds the hint stays up if the player doesn't touch the paddle")]
    public float hintSeconds = 6f;

    [Header("Power-up effects")]
    [Tooltip("Top speed while slowed by the Heavy Paddle power-up")]
    public float heavySpeed = 3f;

    // Half the paddle's length right now (changes with Big / Tiny Paddle)
    public float HalfLength => baseHalf * size;

    // How strong the glow is, set by the equipped theme (0 = flat look)
    public static float GlowStrength = 0f;

    const int NoFinger = int.MinValue, MouseFinger = -1;
    static readonly HashSet<int> claimedFingers = new HashSet<int>();

    Rigidbody2D rb;
    Vector2 home;
    Vector3 baseScale;
    float baseHalf;
    float target;        // wanted offset from home along transform.right
    int finger = NoFinger;
    float thinkTimer;
    bool approaching;
    float aimOffset;
    bool misjudged;      // this shot: the CPU goes the wrong way and misses
    float flash;
    Ball ball;
    Camera cam;

    // Power-up effects: size multiplier and seconds left on each effect
    float size = 1f, sizeTimer, frozenTimer, reversedTimer, heavyTimer;
    float hintTimer;
    Vector3 markerScale = Vector3.one;

    void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        home = transform.position;
        baseScale = transform.localScale;
        if (marker != null) markerScale = marker.transform.localScale;
        BoxCollider2D box = GetComponent<BoxCollider2D>();
        baseHalf = box.size.x * 0.5f * transform.lossyScale.x;
        ball = FindAnyObjectByType<Ball>();
        cam = Camera.main;
        ApplyColor();
    }

    void OnValidate() => ApplyColor();

    void OnDisable() => ReleaseFinger();

    public void ResetPaddle()
    {
        ReleaseFinger();
        ClearEffects();
        target = 0f;
        approaching = false;
        transform.position = home;
        if (rb != null) rb.position = home;
    }

    public void Flash() => flash = 1f;

    // Shows this player's drag zone. upright: text reads normally (1 Player);
    // otherwise it faces this paddle's player across the table.
    public void ShowHint(bool show, bool upright)
    {
        if (touchHint == null) return;
        bool on = show && !isCpu;
        touchHint.SetActive(on);
        if (!on) return;
        hintTimer = hintSeconds;

        // Cover the whole lane a finger can grab (see TryGrab), in local units
        Vector3 s = transform.lossyScale;
        if (hintZone != null)
        {
            hintZone.size = new Vector2((range + baseHalf) * 2f / s.x, (grabBehind + grabFront) / s.y);
            hintZone.transform.localPosition = new Vector3(0f, (grabFront - grabBehind) * 0.5f / s.y, 0f);
            hintZone.color = WithAlpha(color, 0.25f);
        }
        if (hintText != null)
        {
            hintText.transform.localPosition = new Vector3(0f, 0.75f / s.y, 0f);
            hintText.transform.rotation = upright ? Quaternion.identity : transform.rotation;
        }
    }

    void HideHint()
    {
        hintTimer = 0f;
        if (touchHint != null && touchHint.activeSelf) touchHint.SetActive(false);
    }

    public void SetColor(Color c)
    {
        color = c;
        ApplyColor();
    }

    // ---------------------------------------------------------------- power-ups

    public void SetSize(float multiplier, float seconds)
    {
        size = multiplier;
        sizeTimer = seconds;
        ApplySize();
    }

    public void Freeze(float seconds) => frozenTimer = seconds;
    public void Reverse(float seconds) => reversedTimer = seconds;
    public void MakeHeavy(float seconds) => heavyTimer = seconds;

    public void ClearEffects()
    {
        size = 1f;
        sizeTimer = frozenTimer = reversedTimer = heavyTimer = 0f;
        ApplySize();
    }

    void ApplySize()
    {
        if (baseScale == Vector3.zero) return; // not awake yet
        transform.localScale = new Vector3(baseScale.x * size, baseScale.y, baseScale.z);
        // Keep the marker's shape when the paddle stretches (Big / Tiny Paddle)
        if (marker != null) marker.transform.localScale = new Vector3(markerScale.x / size, markerScale.y, 1f);
    }

    void TickEffects(float dt)
    {
        frozenTimer = Mathf.Max(0f, frozenTimer - dt);
        reversedTimer = Mathf.Max(0f, reversedTimer - dt);
        heavyTimer = Mathf.Max(0f, heavyTimer - dt);
        if (sizeTimer > 0f)
        {
            sizeTimer -= dt;
            if (sizeTimer <= 0f) { size = 1f; ApplySize(); }
        }
    }

    // ---------------------------------------------------------------- update

    void Update()
    {
        if (Time.timeScale == 0f) return; // paused

        TickEffects(Time.deltaTime);
        if (isCpu) ThinkCpu();
        else ReadTouch();

        if (hintTimer > 0f)
        {
            hintTimer -= Time.deltaTime;
            if (hintTimer <= 0f) HideHint();
            else if (hintZone != null) hintZone.color = WithAlpha(color, 0.18f + 0.12f * Mathf.Sin(Time.time * 5f));
        }

        flash = Mathf.MoveTowards(flash, 0f, Time.deltaTime * 5f);
        if (glow != null) glow.color = WithAlpha(color, (0.45f + 0.55f * flash) * GlowStrength);
        if (body != null) body.color = Color.Lerp(EffectColor(), Color.white, flash * 0.7f);
    }

    // Shows which effect is on the paddle
    Color EffectColor()
    {
        if (frozenTimer > 0f) return new Color(0.75f, 0.95f, 1f);
        if (heavyTimer > 0f) return Color.Lerp(color, Color.black, 0.45f);
        if (reversedTimer > 0f && Mathf.Repeat(Time.time * 4f, 1f) < 0.5f) return Color.Lerp(color, Color.white, 0.5f);
        return color;
    }

    void FixedUpdate()
    {
        if (frozenTimer > 0f) return;

        float current = Offset(rb.position);
        float next = target;
        if (isCpu)
        {
            float speed = heavyTimer > 0f || reversedTimer > 0f ? cpuSpeed * 0.5f : cpuSpeed;
            next = Mathf.MoveTowards(current, target, speed * Time.fixedDeltaTime);
        }
        else if (heavyTimer > 0f)
        {
            next = Mathf.MoveTowards(current, target, heavySpeed * Time.fixedDeltaTime);
        }

        // A bigger paddle stops sooner, so its ends stay inside the same lane
        float reach = Mathf.Max(0f, range + baseHalf - HalfLength);
        next = Mathf.Clamp(next, -reach, reach);
        rb.MovePosition(home + (Vector2)transform.right * next);
    }

    // ---------------------------------------------------------------- touch

    // Uses the Input System package (the only input handling Android supports)
    void ReadTouch()
    {
        Touchscreen screen = Touchscreen.current;
        bool anyTouch = false, fingerStillDown = false;
        if (screen != null)
        {
            foreach (TouchControl t in screen.touches)
            {
                bool down = t.press.isPressed;
                if (!down && !t.press.wasReleasedThisFrame) continue;
                anyTouch = true;

                int id = t.touchId.ReadValue();
                Vector2 p = cam.ScreenToWorldPoint(t.position.ReadValue());

                if (t.press.wasPressedThisFrame) TryGrab(id, p);
                if (id != finger) continue;

                if (down) { target = FingerOffset(p); fingerStillDown = true; }
                else ReleaseFinger();
            }
        }

        // A finger whose release was missed: let go, so the paddle is never stuck
        if (finger != NoFinger && finger != MouseFinger && !fingerStillDown) ReleaseFinger();
        if (anyTouch) return;

        // Mouse, so it can be tested in the editor
        Mouse mouse = Mouse.current;
        if (mouse == null) return;
        Vector2 m = cam.ScreenToWorldPoint(mouse.position.ReadValue());
        if (mouse.leftButton.wasPressedThisFrame) TryGrab(MouseFinger, m);
        if (finger == MouseFinger)
        {
            if (mouse.leftButton.isPressed) target = FingerOffset(m);
            else ReleaseFinger();
        }
    }

    // Reversed controls: the paddle goes the opposite way to your finger
    float FingerOffset(Vector2 p) => reversedTimer > 0f ? -Offset(p) : Offset(p);

    void TryGrab(int id, Vector2 worldPoint)
    {
        if (finger != NoFinger || claimedFingers.Contains(id)) return;

        Vector2 rel = worldPoint - home;
        float along = Vector2.Dot(rel, transform.right);
        float depth = Vector2.Dot(rel, transform.up);

        bool inLane = Mathf.Abs(along) <= range + baseHalf && depth >= -grabBehind && depth <= grabFront;
        if (!inLane) return;

        finger = id;
        claimedFingers.Add(id);
        HideHint(); // they've got it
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
            approaching = false;
            target = 0f; // ball going away: drift back to the middle
            return;
        }

        // Pick how far off to aim ONCE per incoming shot. (Re-rolling it every
        // think made the misses average out, so even Easy hardly ever missed.)
        if (!approaching)
        {
            approaching = true;
            aimOffset = Random.Range(-1f, 1f) * cpuError * baseHalf;
            // Tricky players hit with an edge of the paddle, sending the ball off at a steep angle
            if (cpuEdgeAim > 0f) aimOffset += (Random.value < 0.5f ? -1f : 1f) * cpuEdgeAim * baseHalf;
            misjudged = Random.value < cpuMissChance;
        }

        // Where will the ball cross our line?
        Vector2 rel = (Vector2)ball.transform.position - home;
        float time = Vector2.Dot(rel, up) / approachSpeed;
        float along = Vector2.Dot(rel + vel * time, transform.right);

        // Fold the path back in for side-wall bounces
        float limit = range + baseHalf;
        along = -limit + Mathf.PingPong(along + limit, limit * 2f);

        // A misjudged shot: stop well short of the ball, on the side away from
        // the wall (a target past the end of the lane would be clamped back in reach)
        target = misjudged ? along - (along >= 0f ? 1f : -1f) * 2.5f * baseHalf : along + aimOffset;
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
