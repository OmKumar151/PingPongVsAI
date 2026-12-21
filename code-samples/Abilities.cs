using System.Collections;
using TMPro;
using UnityEngine;

// Abilities mode: drops power-up tokens on the table during a match and
// applies them. Turn it on with the ABILITIES switch on the mode screen.
// Add, remove or tune power-ups by editing the prefabs in the list.
public class Abilities : MonoBehaviour
{
    [Tooltip("Power-up prefabs to pick from at random")]
    public PowerUp[] powerUps;
    public float firstSpawnDelay = 4f;
    [Tooltip("Seconds between new tokens")]
    public float spawnEvery = 6f;
    public int maxOnTable = 2;

    [Header("Where tokens can appear (centred on the table)")]
    public Vector2 versusArea = new Vector2(9f, 6.5f);
    public Vector2 fourPlayerArea = new Vector2(5f, 5f);
    [Tooltip("Keep tokens away from the serve spot in the middle")]
    public float clearCentre = 1.2f;

    [Header("Feedback")]
    public TMP_Text messageLabel;
    [Tooltip("Dark pill behind the message; shown only while a message is up")]
    public GameObject messageBack;
    public AudioSource sfx;
    public AudioClip goodSound;
    public AudioClip badSound;

    Goal[] goals = new Goal[0];
    Vector2 area;
    bool running;
    float timer;
    Coroutine message;

    public void Begin(Goal[] sides, bool fourPlayer)
    {
        Stop();
        goals = sides;
        area = fourPlayer ? fourPlayerArea : versusArea;
        timer = firstSpawnDelay;
        running = true;
    }

    // Clears the table and every effect
    public void Stop()
    {
        running = false;
        foreach (PowerUp p in GetComponentsInChildren<PowerUp>()) Destroy(p.gameObject);
        foreach (Goal g in goals)
        {
            g.LowerShield();
            foreach (Paddle p in g.paddles) p.ClearEffects();
        }
        if (messageLabel != null) messageLabel.text = "";
        if (messageBack != null) messageBack.SetActive(false);
    }

    void Update()
    {
        if (!running || powerUps.Length == 0) return;
        timer -= Time.deltaTime;
        if (timer > 0f) return;
        timer = spawnEvery;

        if (GetComponentsInChildren<PowerUp>().Length >= maxOnTable) return;
        PowerUp prefab = powerUps[Random.Range(0, powerUps.Length)];
        Instantiate(prefab, RandomSpot(), Quaternion.identity, transform);
    }

    Vector2 RandomSpot()
    {
        Vector2 spot = Vector2.zero;
        for (int tries = 0; tries < 20; tries++)
        {
            spot = new Vector2(Random.Range(-0.5f, 0.5f) * area.x, Random.Range(-0.5f, 0.5f) * area.y);
            if (spot.magnitude >= clearCentre) break;
        }
        return spot;
    }

    // Called by a token when the ball touches it
    public void Collect(PowerUp p, Paddle by)
    {
        Goal mine = SideOf(by);
        if (!by.isCpu) Progress.RecordPowerUp();

        switch (p.effect)
        {
            case PowerUp.Effect.BigPaddle: by.SetSize(1.6f, p.duration); break;
            case PowerUp.Effect.TinyPaddle: by.SetSize(0.6f, p.duration); break;
            case PowerUp.Effect.HeavyPaddle: by.MakeHeavy(p.duration); break;
            case PowerUp.Effect.Reversed: by.Reverse(p.duration); break;
            case PowerUp.Effect.Shield:
                if (mine != null) mine.RaiseShield(p.duration);
                break;
            case PowerUp.Effect.FreezeRivals:
                foreach (Goal g in goals)
                    if (g != mine)
                        foreach (Paddle other in g.paddles)
                            if (other.gameObject.activeInHierarchy) other.Freeze(p.duration);
                break;
        }

        string who = mine != null ? mine.sideName : "";
        ShowMessage(who + ": " + p.title + (p.IsGood ? "!" : " :("), mine != null ? mine.color : Color.white);
        if (sfx != null)
        {
            AudioClip clip = p.IsGood ? goodSound : badSound;
            if (clip != null) sfx.PlayOneShot(clip);
        }
    }

    Goal SideOf(Paddle paddle)
    {
        foreach (Goal g in goals)
            foreach (Paddle p in g.paddles)
                if (p == paddle) return g;
        return null;
    }

    void ShowMessage(string text, Color color)
    {
        if (messageLabel == null) return;
        if (message != null) StopCoroutine(message);
        message = StartCoroutine(MessageRoutine(text, color));
    }

    IEnumerator MessageRoutine(string text, Color color)
    {
        messageLabel.text = text;
        messageLabel.color = color;
        if (messageBack != null) messageBack.SetActive(true);
        yield return new WaitForSeconds(1.8f);
        messageLabel.text = "";
        if (messageBack != null) messageBack.SetActive(false);
        message = null;
    }
}
