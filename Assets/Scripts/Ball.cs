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
    public SpriteRenderer body;
    public SpriteRenderer glow;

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

    void OnCollisionEnter2D(Collision2D collision)
    {
        Vector2 point = collision.GetContact(0).point;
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
            if (GameManager.Instance != null) GameManager.Instance.OnPaddleHit(speed >= maxSpeed);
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
