using UnityEngine;
using UnityEngine.UI;

// FrogsUISkins (added Dec 2026): the frogs in the shop, with a picture of each one, so you can see
// what you're getting. The pictures are drawn from the real models (tools/storybook/skins.py).
public partial class FrogsUI
{
    private static Sprite SkinPicture(Shop.Item item) { return StoryArt.Get("Skins/" + item.id.Substring("skin.".Length)); }

    private void BuildSkinsSection(RectTransform rt)
    {
        Text title = Label(rt, "", 20, Accent, FontStyle.Bold, TextAnchor.MiddleLeft);
        title.gameObject.name = "Skins Title";
        refreshers.Add(() =>
        {
            int have = 0, all = 0;
            foreach (Shop.Item i in Shop.Items) { if (i.group != "skin" || i.IsReward) continue; all++; if (Shop.Owns(i.id)) have++; }
            title.text = "FROGS  " + have + " / " + all + "   <size=15><color=#DCC08E>who do you want to be today?</color></size>";
        });

        var gridGo = new GameObject("Skins", typeof(RectTransform));
        gridGo.transform.SetParent(rt, false);
        var grid = gridGo.AddComponent<GridLayoutGroup>();
        grid.cellSize = new Vector2(144f, 176f);
        grid.spacing = new Vector2(7f, 7f);
        grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
        grid.constraintCount = 5;
        grid.childAlignment = TextAnchor.UpperCenter;
        int count = 0;
        foreach (Shop.Item item in Shop.Items)
        {
            if (item.group != "skin" || item.IsReward) continue;
            count++;
            BuildSkinCard(gridGo.transform, item);
        }
        gridGo.AddComponent<LayoutElement>().preferredHeight = Mathf.CeilToInt(count / 5f) * 183f - 7f;
    }

    private void BuildSkinCard(Transform parent, Shop.Item item)
    {
        var card = new GameObject("Skin " + item.name, typeof(RectTransform));
        card.transform.SetParent(parent, false);
        Image tray = card.AddComponent<Image>();
        tray.color = Recess;
        StoryArt.Rounded(tray);
        var v = card.AddComponent<VerticalLayoutGroup>();
        v.padding = new RectOffset(8, 8, 6, 8);
        v.spacing = 3f;
        v.childAlignment = TextAnchor.UpperCenter;
        v.childControlWidth = true;
        v.childControlHeight = true;
        v.childForceExpandWidth = true;
        v.childForceExpandHeight = false;

        var photo = new GameObject("Picture", typeof(RectTransform)).AddComponent<Image>();
        photo.transform.SetParent(card.transform, false);
        photo.sprite = SkinPicture(item);
        photo.preserveAspect = true;
        photo.raycastTarget = false;
        photo.enabled = photo.sprite != null;
        photo.gameObject.AddComponent<LayoutElement>().preferredHeight = 90f;

        Text label = Label(card.transform, item.name.Replace(" frog", "").Replace("Classic green", "Classic"), 17, Soft, FontStyle.Bold, TextAnchor.MiddleCenter);
        label.GetComponent<LayoutElement>().preferredHeight = 24f;
        Button buy = MakeButton(card.transform, "", 17, () =>
        {
            if (Shop.Owns(item.id)) Shop.Equip(item.id);
            else if (!Shop.TryBuy(item.id)) Toast("Not enough flies yet - keep eating!");
        }, 0f, 38f);
        buy.gameObject.name = "Skin Button " + item.id;
        Text buyText = buy.GetComponentInChildren<Text>();
        Image buyImage = buy.GetComponent<Image>();
        refreshers.Add(() =>
        {
            bool owned = Shop.Owns(item.id);
            buyText.text = owned ? (Shop.IsEquipped(item.id) ? "Wearing" : "Wear") : "Buy " + Shop.NextCost(item);
            SetSelected(buyImage, Shop.IsEquipped(item.id));
            buyText.color = owned || Shop.Wallet >= Shop.NextCost(item) ? Soft : Muted * 0.8f;
        });
    }

    // A little picture for anything else: hats, buddies, upgrades and abilities have their own
    // (Resources/Storybook/Shop, drawn by tools/storybook/shoppics.py).
    private static Sprite ShopPicture(Shop.Item item)
    {
        if (item.group == "skin") return SkinPicture(item);
        if (item.id == "hat.none") return StoryArt.Get("Skins/classic");
        return StoryArt.Get("Shop/" + item.id.Replace('.', '-'));
    }

    // At the front of a row in the shop or the list of rewards.
    private void ItemThumb(Transform row, Shop.Item item)
    {
        Sprite s = ShopPicture(item);
        if (s == null) return;
        var photo = new GameObject("Picture", typeof(RectTransform)).AddComponent<Image>();
        photo.transform.SetParent(row, false);
        photo.sprite = s;
        photo.preserveAspect = true;
        photo.raycastTarget = false;
        var size = photo.gameObject.AddComponent<LayoutElement>();
        size.preferredWidth = size.minWidth = 42f;
        if (item.IsReward) refreshers.Add(() => photo.color = Shop.Owns(item.id) ? Color.white : new Color(0.12f, 0.07f, 0.04f, 0.75f)); // (a mystery until you've earned it)
    }
}
