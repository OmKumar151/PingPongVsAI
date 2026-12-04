using UnityEngine;

// One shop item. Each is an asset in Assets/Cosmetics, edit it in the Inspector.
//   Skin  = your paddle's colour (1 Player)
//   Ball  = the ball's colour, shape and trail (every mode)
//   Theme = the arena: background, walls and lines
[CreateAssetMenu(menuName = "Paddle Clash/Cosmetic")]
public class Cosmetic : ScriptableObject
{
    public enum Kind { Skin, Theme, Ball }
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

    [Header("Paddle skin")]
    public Color paddleColor = new Color(0.2f, 0.55f, 0.95f);

    [Header("Ball skin")]
    public Color ballColor = Color.white;
    public Color trailColor = Color.white;
    [Tooltip("Ball shape. Empty = the normal round ball")]
    public Sprite ballSprite;

    [Header("Theme")]
    [Tooltip("Tint of the old grid picture. Clear = hidden (a plain table)")]
    public Color backgroundTint = Color.clear;
    public Color cameraColor = new Color(0.09f, 0.22f, 0.4f);
    public Color wallColor = new Color(0.93f, 0.94f, 0.96f);
    public Color decorColor = Color.white;
    [Tooltip("Glow around paddles, ball and goals. 0 = flat")]
    [Range(0f, 1f)] public float glow = 0f;
    [Tooltip("Screen bloom (a soft haze on bright colours). 0 = off")]
    [Range(0f, 3f)] public float bloom = 0f;
}
