using UnityEngine;

// The list of every paddle skin, ball and theme in the shop (Assets/Cosmetics/Catalog).
// The first entry of each list is the default.
[CreateAssetMenu(menuName = "Paddle Clash/Cosmetic Catalog")]
public class CosmeticCatalog : ScriptableObject
{
    [Tooltip("Set by the builder; an older catalog is rebuilt")]
    public int version;
    public Cosmetic[] skins;
    public Cosmetic[] balls;
    public Cosmetic[] themes;

    public Cosmetic[] All(Cosmetic.Kind kind)
    {
        switch (kind)
        {
            case Cosmetic.Kind.Skin: return skins;
            case Cosmetic.Kind.Ball: return balls;
            default: return themes;
        }
    }

    public Cosmetic Equipped(Cosmetic.Kind kind)
    {
        Cosmetic[] list = All(kind);
        string id = Progress.GetEquipped(kind);
        foreach (Cosmetic c in list)
            if (c.id == id && Progress.Owns(c) && (c.unlock != Cosmetic.UnlockType.RealMoney || RealMoneyStore.Enabled)) return c;
        return list[0];
    }
}
