using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

// Paints the scene with the equipped theme and skin.
// Drag in whatever the scene has; empty slots are skipped.
public class CosmeticApplier : MonoBehaviour
{
    public CosmeticCatalog catalog;

    [Header("Theme targets")]
    public Camera cam;
    public SpriteRenderer background;
    public SpriteRenderer[] walls;
    [Tooltip("Centre lines, rings... (their transparency is kept)")]
    public SpriteRenderer[] decor;
    [Tooltip("Glow sprites: faded by the theme's Glow value")]
    public SpriteRenderer[] glows;
    [Tooltip("Post FX volume: its bloom follows the theme's Bloom value")]
    public Volume postFx;

    [Header("Skin targets")]
    public Ball ball;
    [Tooltip("For a ball that is only a picture (main menu)")]
    public SpriteRenderer ballSprite;
    public SpriteRenderer ballGlow;
    [Tooltip("For a paddle that is only a picture (main menu)")]
    public SpriteRenderer paddleBody;
    public SpriteRenderer paddleGlow;

    public Cosmetic CurrentSkin => catalog.Equipped(Cosmetic.Kind.Skin);
    public Cosmetic CurrentTheme => catalog.Equipped(Cosmetic.Kind.Theme);
    public Cosmetic CurrentBall => catalog.Equipped(Cosmetic.Kind.Ball);

    float[] glowAlpha; // each glow's full-strength transparency
    Sprite defaultBall;

    void Awake()
    {
        // The cloud save lists every shop item's "owned" flag from here
        if (catalog != null) Progress.Catalog = catalog;

        // Remember the round ball, for ball skins without a shape of their own
        if (ball != null && ball.body != null) defaultBall = ball.body.sprite;
        else if (ballSprite != null) defaultBall = ballSprite.sprite;
        Apply();
    }

    public void Apply()
    {
        Cosmetic theme = CurrentTheme;
        if (cam != null) cam.backgroundColor = theme.cameraColor;
        if (background != null) background.color = theme.backgroundTint;
        foreach (SpriteRenderer w in walls) Tint(w, theme.wallColor);
        foreach (SpriteRenderer d in decor) Tint(d, theme.decorColor);
        SetGlow(theme.glow);
        SetBloom(theme.bloom);

        Cosmetic b = CurrentBall;
        if (ball != null) ball.SetSkin(b.ballColor, b.trailColor, b.ballSprite != null ? b.ballSprite : defaultBall);
        Tint(ballSprite, b.ballColor);
        if (ballSprite != null) ballSprite.sprite = b.ballSprite != null ? b.ballSprite : defaultBall;
        Tint(ballGlow, b.ballColor);

        Cosmetic skin = CurrentSkin;
        Tint(paddleBody, skin.paddleColor);
        Tint(paddleGlow, skin.paddleColor);
    }

    void SetGlow(float strength)
    {
        Paddle.GlowStrength = strength;
        if (glows == null) return;

        if (glowAlpha == null)
        {
            glowAlpha = new float[glows.Length];
            for (int i = 0; i < glows.Length; i++)
                glowAlpha[i] = glows[i] != null ? glows[i].color.a : 0f;
        }
        for (int i = 0; i < glows.Length; i++)
        {
            if (glows[i] == null) continue;
            Color c = glows[i].color;
            c.a = glowAlpha[i] * strength;
            glows[i].color = c;
        }
    }

    void SetBloom(float intensity)
    {
        // .profile gives this scene its own copy, so the shared asset isn't changed
        if (postFx == null || !postFx.profile.TryGet(out Bloom bloom)) return;
        bloom.active = intensity > 0f;
        bloom.intensity.Override(intensity);
    }

    // Change the colour but keep the transparency
    static void Tint(SpriteRenderer sr, Color c)
    {
        if (sr != null) sr.color = new Color(c.r, c.g, c.b, sr.color.a);
    }
}
