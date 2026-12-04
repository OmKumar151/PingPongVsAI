using TMPro;
using UnityEngine;

// Shows the player's coins: a coin icon and the amount on a capsule plate.
// When the amount changes it counts up (or down) to the new value, the coin
// spins while it counts, and the counter pops when coins are earned.
public class CoinCounter : MonoBehaviour
{
    public TMP_Text amount;
    public RectTransform coin;
    [Tooltip("Optional: briefly shows how many coins were just earned or spent")]
    public TMP_Text change;
    [Tooltip("Seconds to count to a new amount")]
    public float countTime = 0.9f;

    [Header("Fit the plate to the number")]
    [Tooltip("Space on the left for the coin")]
    public float coinSpace = 92f;
    [Tooltip("Space on the right of the number")]
    public float rightPadding = 30f;
    public float minWidth = 150f;

    [Header("Audio (optional)")]
    public AudioSource sfx;
    public AudioClip tickSound;

    float shown = -1f;
    float speed;
    float pop;
    float changeTimer;
    float nextTick;
    string lastText;
    bool needsFit = true;

    void OnEnable()
    {
        if (shown < 0f) shown = Progress.Coins;
        needsFit = true;
        Show();
    }

    // Count up to the current amount from an older one, e.g. on the game-over screen
    public void CountFrom(int before)
    {
        shown = before;
        int diff = Progress.Coins - before;
        if (change != null && diff != 0)
        {
            change.text = (diff > 0 ? "+" : "") + diff.ToString("N0");
            changeTimer = countTime + 1.2f;
        }
    }

    void Update()
    {
        float dt = Time.unscaledDeltaTime; // keeps working while the game is paused
        int target = Progress.Coins;

        if (!Mathf.Approximately(shown, target))
        {
            // Start a new count when the target changes
            if (speed <= 0f) speed = Mathf.Max(20f, Mathf.Abs(target - shown) / countTime);
            if (target > shown) pop = 1f;
            shown = Mathf.MoveTowards(shown, target, speed * dt);
            PlayTick();
        }
        else speed = 0f;

        // Coin spins (squashes on its X axis) while counting
        float spin = speed > 0f ? Mathf.Abs(Mathf.Cos(Time.unscaledTime * 12f)) : 1f;
        pop = Mathf.MoveTowards(pop, 0f, dt * 3f);
        float scale = 1f + pop * 0.12f;
        if (coin != null) coin.localScale = new Vector3(spin * scale, scale, 1f);
        if (amount != null) amount.transform.localScale = Vector3.one * scale;

        if (change != null)
        {
            changeTimer -= dt;
            change.alpha = Mathf.Clamp01(changeTimer);
        }

        Show();
    }

    void Show()
    {
        if (amount == null) return;
        string text = Mathf.RoundToInt(shown).ToString("N0");
        if (text == lastText) return;
        lastText = text;
        amount.text = text;
        needsFit = true; // measured in LateUpdate, once the text is set up
    }

    // Resizing happens here, not in OnEnable: when the plate turns on, its
    // child text may not be ready yet and would report the wrong width.
    void LateUpdate()
    {
        if (needsFit) FitPlate();
    }

    // Size the number's box to the digits, then the plate around it
    void FitPlate()
    {
        if (amount == null) return;
        amount.ForceMeshUpdate();
        float width = amount.GetPreferredValues(amount.text).x;
        if (width <= 0f || float.IsNaN(width) || float.IsInfinity(width)) return; // not ready, try next frame

        RectTransform box = amount.rectTransform;
        box.sizeDelta = new Vector2(width, box.sizeDelta.y);
        RectTransform plate = (RectTransform)transform;
        plate.sizeDelta = new Vector2(Mathf.Max(minWidth, coinSpace + width + rightPadding), plate.sizeDelta.y);
        needsFit = false;
    }

    void PlayTick()
    {
        if (sfx == null || tickSound == null || Time.unscaledTime < nextTick) return;
        nextTick = Time.unscaledTime + 0.07f;
        sfx.PlayOneShot(tickSound, 0.25f);
    }
}
