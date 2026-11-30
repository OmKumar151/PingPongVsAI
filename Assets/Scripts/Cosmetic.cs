using UnityEngine;

// One skin or theme. Each is an asset in Assets/Cosmetics, edit it in the Inspector.
//   Skin  = the ball, its trail and your paddle (1 Player)
//   Theme = the arena: background, walls and lines
[CreateAssetMenu(menuName = "Neon Pong/Cosmetic")]
public class Cosmetic : ScriptableObject
{
    public enum Kind { Skin, Theme }
    public enum UnlockType { Free, Achievement, Coins, RealMoney }

    public string id;
    public string displayName;
    public Kind kind;

    [Header("How to unlock")]
    public UnlockType unlock;
    [Tooltip("Achievement id, see Achievements.cs")]
    public string achievementId;
    public int coinPrice;
    [Tooltip("Price shown in the shop, e.g. $0.99")]
    public string realPrice;
    [Tooltip("In-app purchase product id (must match the store)")]
    public string productId;

    [Header("Skin")]
    public Color ballColor = Color.white;
    public Color trailColor = Color.white;
    public Color paddleColor = new Color(0f, 0.9f, 1f);

    [Header("Theme")]
    public Color backgroundTint = Color.white;
    public Color cameraColor = new Color(0.02f, 0.01f, 0.05f);
    public Color wallColor = new Color(0.6f, 0.4f, 1f);
    public Color decorColor = new Color(0.6f, 0.4f, 1f);
    [Tooltip("Glow around paddles, ball and goals. 0 = flat, 1 = full neon")]
    [Range(0f, 1f)] public float glow = 1f;
    [Tooltip("Screen bloom (the neon haze). 0 = off")]
    [Range(0f, 3f)] public float bloom = 1.4f;
}
