using UnityEngine;

// The ball. Bounces off walls on its own (bouncy physics material).
// When it hits a paddle it is sent out along the paddle's facing direction,
// angled by where it hit: centre = straight, edge = steep.
[RequireComponent(typeof(Rigidbody2D), typeof(AudioSource))]
public class Ball : MonoBehaviour
{
    public float startSpeed = 7f;
    public float speedUpPerHit = 0.4f;
    public float maxSpeed = 18f;
    [Range(10f, 80f)] public float maxBounceAngle = 55f;

    [Header("Look (set by the equipped skin)")]
    [Tooltip("The ball picture: a child object, so it can squash without changing the collider")]
    public SpriteRenderer body;
    public SpriteRenderer glow;
    [Tooltip("How much the ball squashes on impact (0 = never)")]
    [Range(0f, 0.5f)] public float squashAmount = 0.3f;

    [Header("Effects")]
    public AudioClip paddleSound;
    public AudioClip wallSound;
    public ParticleSystem sparks;
    public TrailRenderer trail;

    public Vector2 Velocity => rb.linearVelocity;
    // The paddle that hit the ball last (null right after a serve)
    public Paddle LastPaddle { get; private set; }

    Rigidbody2D rb;
    AudioSource audioSource;
    float speed;
    Color trailColor = Color.white;
    float squash;          // 1 right after an impact, back to 0 quickly
    bool squashSideways;   // squash along X (side hit) or Y (top/bottom hit)

    void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        audioSource = GetComponent<AudioSource>();
        speed = startSpeed;
    }

    public void ResetBall()
    {
        rb.linearVelocity = Vector2.zero;
        rb.position = Vector2.zero;
        transform.position = Vector3.zero;
        speed = startSpeed;
        LastPaddle = null;
        squash = 0f;
        if (body != null && body.transform != transform) body.transform.localScale = Vector3.one;
        if (trail != null) trail.Clear();
        TintTrail(trailColor);
    }

    public void SetSkin(Color ballColor, Color trail, Sprite shape)
    {
        if (body != null)
        {
            body.color = ballColor;
            if (shape != null) body.sprite = shape;
        }
        if (glow != null) glow.color = new Color(ballColor.r, ballColor.g, ballColor.b, glow.color.a);
        trailColor = trail;
        TintTrail(trail);
    }

    void TintTrail(Color c)
    {
        if (trail == null) return;
        trail.startColor = new Color(c.r, c.g, c.b, 0.7f);
        trail.endColor = new Color(c.r, c.g, c.b, 0f);
    }

    public void Serve(Vector2 direction)
    {
        rb.linearVelocity = direction.normalized * speed;
    }

    // Squash and stretch on the picture only (the collider stays round)
    void Update()
    {
        if (body == null || body.transform == transform || squash <= 0f) return;
        squash = Mathf.MoveTowards(squash, 0f, Time.deltaTime * 8f);
        float flat = 1f - squashAmount * squash, wide = 1f + squashAmount * 0.7f * squash;
        body.transform.localScale = squashSideways ? new Vector3(flat, wide, 1f) : new Vector3(wide, flat, 1f);
    }

    void OnCollisionEnter2D(Collision2D collision)
    {
        Vector2 point = collision.GetContact(0).point;
        Vector2 normal = collision.GetContact(0).normal;
        squash = 1f;
        squashSideways = Mathf.Abs(normal.x) > Mathf.Abs(normal.y);
        Paddle paddle = collision.collider.GetComponent<Paddle>();

        if (paddle != null)
        {
            Transform p = paddle.transform;
            float hit = Vector2.Dot(transform.position - p.position, p.right) / paddle.HalfLength;
            float angle = Mathf.Clamp(hit, -1f, 1f) * maxBounceAngle * Mathf.Deg2Rad;
            Vector2 dir = (Vector2)p.up * Mathf.Cos(angle) + (Vector2)p.right * Mathf.Sin(angle);

            speed = Mathf.Min(speed + speedUpPerHit, maxSpeed);
            rb.linearVelocity = dir * speed;

            LastPaddle = paddle;
            paddle.Flash();
            Play(paddleSound, 1f + (speed - startSpeed) * 0.04f);
            Sparks(point, paddle.color, 16);
            if (GameManager.Instance != null) GameManager.Instance.OnPaddleHit(paddle, speed >= maxSpeed);
        }
        else
        {
            // Keep the speed exact after a wall bounce
            rb.linearVelocity = rb.linearVelocity.normalized * speed;
            Play(wallSound, 1f);
            Sparks(point, Color.white, 6);
        }
    }

    void Play(AudioClip clip, float pitch)
    {
        if (clip == null) return;
        audioSource.pitch = pitch;
        audioSource.PlayOneShot(clip);
    }

    void Sparks(Vector2 point, Color color, int count)
    {
        if (sparks == null) return;
        ParticleSystem.EmitParams e = new ParticleSystem.EmitParams
        {
            position = point,
            startColor = color,
            applyShapeToPosition = true
        };
        sparks.Emit(e, count);
    }
}
