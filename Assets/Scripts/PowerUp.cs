using UnityEngine;

// A power-up token on the table (Abilities mode). The ball picks it up and
// the effect goes to whoever hit the ball last. Green tokens help them,
// red tokens hurt them, so aim for the green and steer clear of the red.
// Each effect is its own prefab in Assets/Prefabs/PowerUps.
[RequireComponent(typeof(Collider2D))]
public class PowerUp : MonoBehaviour
{
    public enum Effect
    {
        // Good
        BigPaddle,     // your paddle grows
        Shield,        // a wall covers your goal for a while
        FreezeRivals,  // everyone else's paddles freeze
        // Bad
        TinyPaddle,    // your paddle shrinks
        HeavyPaddle,   // your paddle moves slowly
        Reversed,      // your paddle moves the opposite way to your finger
    }

    public Effect effect;
    public string title = "BIG PADDLE";
    [Tooltip("How long the effect lasts, in seconds")]
    public float duration = 7f;
    [Tooltip("How long the token stays on the table if nobody takes it")]
    public float lifetime = 10f;
    public SpriteRenderer token;

    public bool IsGood => effect <= Effect.FreezeRivals;

    float age;
    Vector3 baseScale;

    void Awake() => baseScale = transform.localScale;

    void Update()
    {
        age += Time.deltaTime;
        if (age >= lifetime) { Destroy(gameObject); return; }

        // Pop in, gently pulse, and blink in the last two seconds
        float pop = Mathf.Min(1f, age * 4f);
        float pulse = 1f + Mathf.Sin(age * 5f) * 0.06f;
        transform.localScale = baseScale * pop * pulse;
        if (token != null)
            token.enabled = lifetime - age > 2f || Mathf.Repeat(age * 6f, 1f) < 0.6f;
    }

    void OnTriggerEnter2D(Collider2D other)
    {
        Ball ball = other.GetComponent<Ball>();
        if (ball == null || ball.LastPaddle == null) return; // nobody to give it to yet

        Abilities abilities = GetComponentInParent<Abilities>();
        if (abilities != null) abilities.Collect(this, ball.LastPaddle);
        Destroy(gameObject);
    }
}
