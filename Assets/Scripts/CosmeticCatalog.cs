using UnityEngine;

// The list of every skin and theme in the shop (Assets/Cosmetics/Catalog).
// The first entry of each list is the default.
[CreateAssetMenu(menuName = "Neon Pong/Cosmetic Catalog")]
public class CosmeticCatalog : ScriptableObject
{
    [Tooltip("Set by the builder; an older catalog is rebuilt")]
    public int version;
    public Cosmetic[] skins;
    public Cosmetic[] themes;

    public Cosmetic[] All(Cosmetic.Kind kind) => kind == Cosmetic.Kind.Skin ? skins : themes;

    public Cosmetic Equipped(Cosmetic.Kind kind)
    {
        Cosmetic[] list = All(kind);
        string id = Progress.GetEquipped(kind);
        foreach (Cosmetic c in list)
            if (c.id == id && Progress.Owns(c)) return c;
        return list[0];
    }
}
