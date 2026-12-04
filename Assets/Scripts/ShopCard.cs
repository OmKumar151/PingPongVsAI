using TMPro;
using UnityEngine;
using UnityEngine.UI;

// One tile in the Skins & Themes shop (prefab: Assets/Prefabs/ShopCard).
public class ShopCard : MonoBehaviour
{
    public Image frame;
    public Image preview;
    public Image bar;
    public Image dot;
    public TMP_Text nameLabel;
    public TMP_Text statusLabel;
    public Button button;

    // Solid card colours (no see-through)
    static readonly Color Equipped = new Color(0.27f, 0.72f, 0.4f);
    static readonly Color Gold = new Color(0.98f, 0.76f, 0.2f);
    static readonly Color Paid = new Color(0.93f, 0.3f, 0.5f);
    static readonly Color Locked = new Color(0.62f, 0.66f, 0.74f);
    static readonly Color Card = new Color(0.2f, 0.24f, 0.31f);
    static readonly Color LockedCard = new Color(0.14f, 0.16f, 0.21f);
    static readonly Color PreviewBack = new Color(0.08f, 0.1f, 0.14f);

    public Cosmetic Item { get; private set; }
    ShopPanel shop;

    public void Setup(Cosmetic item, ShopPanel owner)
    {
        Item = item;
        shop = owner;
        nameLabel.text = item.displayName.ToUpper();

        if (item.kind == Cosmetic.Kind.Skin)
        {
            // Just the paddle, in the middle
            preview.color = PreviewBack;
            bar.color = item.paddleColor;
            bar.rectTransform.anchoredPosition = Vector2.zero;
            dot.gameObject.SetActive(false);
        }
        else if (item.kind == Cosmetic.Kind.Ball)
        {
            // Just the ball, bigger, in its own shape
            preview.color = PreviewBack;
            dot.color = item.ballColor;
            if (item.ballSprite != null) dot.sprite = item.ballSprite;
            dot.rectTransform.anchoredPosition = Vector2.zero;
            dot.rectTransform.sizeDelta = new Vector2(90f, 90f);
            bar.gameObject.SetActive(false);
        }
        else
        {
            Color c = Color.Lerp(item.cameraColor, item.backgroundTint, 0.2f * item.backgroundTint.a);
            c.a = 1f;
            preview.color = c;
            bar.color = item.wallColor;
            dot.color = item.decorColor;
        }

        button.onClick.AddListener(() => shop.OnCardClicked(item));
        Refresh();
    }

    public void Refresh()
    {
        bool owned = Progress.Owns(Item);
        bool equipped = owned && shop.catalog.Equipped(Item.kind) == Item;

        if (equipped) Show("EQUIPPED", Color.white); // white on the green card
        else if (owned) Show("TAP TO USE", Color.white);
        else switch (Item.unlock)
        {
            case Cosmetic.UnlockType.Achievement:
                Show("LOCKED\n<size=75%>" + Achievements.Get(Item.achievementId).description, Locked);
                break;
            case Cosmetic.UnlockType.Coins:
                Show(Item.coinPrice + " COINS", Gold);
                break;
            default:
                Show(Item.realPrice, Paid);
                break;
        }

        frame.color = equipped ? Equipped : owned ? Card : LockedCard;
    }

    void Show(string text, Color color)
    {
        statusLabel.text = text;
        statusLabel.color = color;
    }
}
