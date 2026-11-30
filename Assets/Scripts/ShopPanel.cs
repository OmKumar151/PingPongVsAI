using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// The Skins & Themes window: two tabs of cards. Tap a card to use it,
// or to buy / see how to unlock it.
public class ShopPanel : MonoBehaviour
{
    public CosmeticCatalog catalog;
    [Tooltip("Repaints the menu background when something is equipped")]
    public CosmeticApplier applier;
    public ShopCard cardPrefab;
    public Transform grid;
    public ScrollRect scroll;

    [Header("UI")]
    public TMP_Text coinsLabel;
    public TMP_Text achievementsLabel;
    public TMP_Text messageLabel;
    public Image skinsTab;
    public Image themesTab;
    public GameObject confirmPanel;
    public TMP_Text confirmText;

    [Header("Audio")]
    public AudioSource sfx;
    public AudioClip clickSound;
    public AudioClip buySound;
    public AudioClip errorSound;

    readonly List<ShopCard> cards = new List<ShopCard>();
    Cosmetic pending;
    Coroutine message;

    public void Open()
    {
        gameObject.SetActive(true);
        BuildCards();
        confirmPanel.SetActive(false);
        messageLabel.text = "";
        ShowTab(Cosmetic.Kind.Skin);
        Play(clickSound);
    }

    public void Close()
    {
        Play(clickSound);
        gameObject.SetActive(false);
    }

    public void ShowSkins()
    {
        Play(clickSound);
        ShowTab(Cosmetic.Kind.Skin);
    }

    public void ShowThemes()
    {
        Play(clickSound);
        ShowTab(Cosmetic.Kind.Theme);
    }

    // ---------------------------------------------------------------- cards

    void BuildCards()
    {
        if (cards.Count > 0) return;
        foreach (Cosmetic c in catalog.skins) AddCard(c);
        foreach (Cosmetic c in catalog.themes) AddCard(c);
    }

    void AddCard(Cosmetic c)
    {
        ShopCard card = Instantiate(cardPrefab, grid);
        card.name = c.displayName;
        card.Setup(c, this);
        cards.Add(card);
    }

    void ShowTab(Cosmetic.Kind kind)
    {
        foreach (ShopCard card in cards) card.gameObject.SetActive(card.Item.kind == kind);
        skinsTab.color = TabColor(skinsTab.color, kind == Cosmetic.Kind.Skin);
        themesTab.color = TabColor(themesTab.color, kind == Cosmetic.Kind.Theme);
        scroll.verticalNormalizedPosition = 1f;
        RefreshAll();
    }

    static Color TabColor(Color c, bool active) => new Color(c.r, c.g, c.b, active ? 1f : 0.3f);

    void RefreshAll()
    {
        foreach (ShopCard card in cards) card.Refresh();
        coinsLabel.text = Progress.Coins.ToString();
        achievementsLabel.text = "ACHIEVEMENTS  " + Progress.AchievementCount() + " / " + Achievements.All.Length;
    }

    // ---------------------------------------------------------------- buying

    public void OnCardClicked(Cosmetic c)
    {
        if (Progress.Owns(c))
        {
            Progress.Equip(c);
            applier.Apply();
            Play(clickSound);
            RefreshAll();
            return;
        }

        switch (c.unlock)
        {
            case Cosmetic.UnlockType.Achievement:
                Error("UNLOCK IT:  " + Achievements.Get(c.achievementId).description.ToUpper());
                break;
            case Cosmetic.UnlockType.Coins:
                if (Progress.Coins < c.coinPrice) Error("NOT ENOUGH COINS - PLAY MATCHES TO EARN MORE");
                else Ask(c, "BUY " + c.displayName.ToUpper() + "\nFOR " + c.coinPrice + " COINS?");
                break;
            case Cosmetic.UnlockType.RealMoney:
                Ask(c, "BUY " + c.displayName.ToUpper() + "\nFOR " + c.realPrice + "?");
                break;
        }
    }

    void Ask(Cosmetic c, string question)
    {
        pending = c;
        confirmText.text = question;
        confirmPanel.SetActive(true);
        Play(clickSound);
    }

    public void ConfirmNo()
    {
        pending = null;
        confirmPanel.SetActive(false);
        Play(clickSound);
    }

    public void ConfirmYes()
    {
        confirmPanel.SetActive(false);
        Cosmetic c = pending;
        pending = null;
        if (c == null) return;

        if (c.unlock == Cosmetic.UnlockType.Coins)
        {
            if (Progress.SpendCoins(c.coinPrice)) Unlocked(c, "UNLOCKED " + c.displayName.ToUpper() + "!");
            else Error("NOT ENOUGH COINS");
        }
        else
        {
            RealMoneyStore.Buy(c, (ok, note) =>
            {
                if (ok) Unlocked(c, note);
                else Error(note);
            });
        }
    }

    void Unlocked(Cosmetic c, string text)
    {
        Progress.Give(c);
        Progress.Equip(c);
        applier.Apply();
        Play(buySound);
        ShowMessage(text);
        RefreshAll();
    }

    // ---------------------------------------------------------------- helpers

    void Error(string text)
    {
        Play(errorSound);
        ShowMessage(text);
    }

    void ShowMessage(string text)
    {
        if (message != null) StopCoroutine(message);
        message = StartCoroutine(MessageRoutine(text));
    }

    IEnumerator MessageRoutine(string text)
    {
        messageLabel.text = text;
        yield return new WaitForSecondsRealtime(2.5f);
        messageLabel.text = "";
        message = null;
    }

    void Play(AudioClip clip)
    {
        if (sfx != null && clip != null) sfx.PlayOneShot(clip);
    }
}
