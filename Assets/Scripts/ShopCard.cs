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

    static readonly Color Equipped = new Color(0.45f, 1f, 0.35f);
    static readonly Color Gold = new Color(1f, 0.8f, 0.2f);
    static readonly Color Paid = new Color(1f, 0.25f, 0.75f);
    static readonly Color Locked = new Color(0.6f, 0.6f, 0.7f);

    public Cosmetic Item { get; private set; }
    ShopPanel shop;

    public void Setup(Cosmetic item, ShopPanel owner)
    {
        Item = item;
        shop = owner;
        nameLabel.text = item.displayName.ToUpper();

        if (item.kind == Cosmetic.Kind.Skin)
        {
            preview.color = new Color(0.05f, 0.03f, 0.1f);
            bar.color = item.paddleColor;
            dot.color = item.ballColor;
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

        if (equipped) Show("EQUIPPED", Equipped);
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

        frame.color = equipped ? Equipped : owned ? Color.white : new Color(1f, 1f, 1f, 0.45f);
    }

    void Show(string text, Color color)
    {
        statusLabel.text = text;
        statusLabel.color = color;
    }
}
