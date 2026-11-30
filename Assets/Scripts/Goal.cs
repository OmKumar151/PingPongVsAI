using TMPro;
using UnityEngine;

// One side of the arena: the goal trigger behind it, plus everything that
// belongs to that side (its paddles, score label and the wall that closes
// the goal when the side is knocked out in 4-player mode).
[RequireComponent(typeof(Collider2D))]
public class Goal : MonoBehaviour
{
    public string sideName = "BLUE";
    public Color color = Color.cyan;
    public Paddle[] paddles;
    public TMP_Text label;
    [Tooltip("Closes this goal once the side is out (4-player mode). Optional.")]
    public GameObject barrier;

    [HideInInspector] public int conceded;

    void OnTriggerEnter2D(Collider2D other)
    {
        if (other.GetComponent<Ball>() != null)
            GameManager.Instance.OnGoal(this);
    }
}
