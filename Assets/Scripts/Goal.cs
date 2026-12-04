using TMPro;
using UnityEngine;

// One side of the arena: the goal trigger behind it, plus everything that
// belongs to that side (its paddles, score label, the wall that closes
// the goal when the side is knocked out in 4-player mode, and the shield
// from the Shield power-up).
[RequireComponent(typeof(Collider2D))]
public class Goal : MonoBehaviour
{
    public string sideName = "BLUE";
    public Color color = Color.cyan;
    public Paddle[] paddles;
    public TMP_Text label;
    [Tooltip("Closes this goal once the side is out (4-player mode). Optional.")]
    public GameObject barrier;
    [Tooltip("Wall raised in front of the goal by the Shield power-up. Optional.")]
    public GameObject shield;

    [HideInInspector] public int conceded;

    float shieldTimer;

    public void RaiseShield(float seconds)
    {
        if (shield == null) return;
        shieldTimer = seconds;
        shield.SetActive(true);
    }

    public void LowerShield()
    {
        shieldTimer = 0f;
        if (shield != null) shield.SetActive(false);
    }

    void Update()
    {
        if (shieldTimer <= 0f) return;
        shieldTimer -= Time.deltaTime;
        if (shieldTimer <= 0f) LowerShield();
    }

    void OnTriggerEnter2D(Collider2D other)
    {
        if (other.GetComponent<Ball>() != null)
            GameManager.Instance.OnGoal(this);
    }
}
