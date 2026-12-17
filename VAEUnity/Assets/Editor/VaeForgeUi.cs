using System;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;

// Lays out the weapon forge's window, Bundle/UI/VAE_ForgeWindow, the first time. After that the prefab is edited by hand
// and never touched here, unless "VAE/Rebuild Forge Window" throws the edits away.
//
// The window's components are in the mod's dll (Assets/Assemblies, copied there by the mod's build) and find their
// widgets through serialized fields. This project's scripts do not reference that dll, so they are added by name.
public static class VaeForgeUi {
    private const string Folder = "Assets/VAE/Bundle/UI", Path = Folder + "/VAE_ForgeWindow.prefab", Paints = "Assets/VAE/Bundle/Paints";
    private const float Width = 1218f, Height = 680f; // fits a 1280x720 screen
    private const int Metals = 8, Gems = 13;

    // The colours of the game's inventory screen.
    private static readonly Color Title = new Color(1f, 0.718f, 0.36f), Caption = new Color(1f, 0.631f, 0.235f);
    private static readonly Color Faint = new Color(0.72f, 0.72f, 0.72f), Well = new Color(0f, 0f, 0f, 0.565f), Chosen = new Color(1f, 0.64f, 0f, 0.9f);

    [MenuItem("VAE/Rebuild Forge Window")]
    public static void Rebuild() {
        AssetDatabase.DeleteAsset(Path);
        CreateMissing();
    }

    public static void RebuildFromCommandLine() {
        Rebuild();
        VaeBundleBuilder.BuildFromCommandLine();
    }

    public static void CreateMissing() {
        if (AssetDatabase.LoadAssetAtPath<GameObject>(Path) != null) { return; }
        if (AssetDatabase.IsValidFolder(Folder) == false) { AssetDatabase.CreateFolder("Assets/VAE/Bundle", "UI"); }

        GameObject root = Box(null, "VAE_ForgeWindow", 0f, 0f, 0f, 0f);
        Fill(root);
        Component window = Add(root, "ForgeWindow");

        GameObject backdrop = Box(root.transform, "Backdrop", 0f, 0f, 0f, 0f);
        Fill(backdrop);
        backdrop.AddComponent<Image>().color = new Color(0f, 0f, 0f, 0.314f);
        backdrop.AddComponent<Button>().transition = Selectable.Transition.None;

        GameObject panel = new GameObject("Panel", typeof(RectTransform));
        panel.transform.SetParent(root.transform, false);
        ((RectTransform)panel.transform).sizeDelta = new Vector2(Width, Height);
        panel.AddComponent<Image>().color = Color.clear;
        Image shadow = Picture(panel.transform, "Shadow", "darken_blob", Color.white);
        Fill(shadow.gameObject, -50f);
        Image wood = Picture(panel.transform, "Wood", "woodpanel_trophys", Color.white);
        Fill(wood.gameObject, -10f);

        Transform p = panel.transform;
        Text(p, "Title", "$vae_weaponforge", 34, Title, TextAlignmentOptions.Center, 309f, 6f, 600f, 40f);

        // The types of weapon, and the player's weapons of the one being worked on.
        Component typeTemplate = TypeSlot(ScrollList(p, "Types", 24f, 76f, 64f, 584f, 4), "Type");
        TMP_Text listTitle = Text(p, "ListTitle", "", 18, Caption, TextAlignmentOptions.Left, 96f, 48f, 220f, 24f, bold: true);
        GameObject shapes = Box(p, "Shapes", 96f, 46f, 222f, 26f);
        HorizontalLayoutGroup row = shapes.AddComponent<HorizontalLayoutGroup>();
        row.spacing = 3f;
        row.childForceExpandWidth = row.childForceExpandHeight = false;
        Component shapeTemplate = ShapeSlot(shapes.transform, "Shape");
        Transform list = ScrollList(p, "Weapons", 96f, 76f, 222f, 584f, 8);
        Component newWeapon = WeaponSlot(list, "NewWeapon");
        Component weaponTemplate = WeaponSlot(list, "Weapon");

        // The weapon as chosen.
        Image well = Picture(p, "PreviewWell", "item_background", Well);
        Put(well.gameObject, 332f, 76f, 270f, 440f);
        RawImage preview = Box(p, "Preview", 335f, 79f, 264f, 434f).AddComponent<RawImage>();
        preview.raycastTarget = false;
        TMP_Text weaponName = Text(p, "WeaponName", "", 22, Title, TextAlignmentOptions.Center, 332f, 522f, 270f, 32f, bold: true);
        Shrink(weaponName);
        TMP_Text weaponInfo = Text(p, "WeaponInfo", "", 16, Color.white, TextAlignmentOptions.Center, 332f, 552f, 270f, 24f);
        Button repair = Press(p, "Repair", "$vae_forge_repair", 382f, 618f, 170f, 40f, out _);

        // Its parts, whose labels follow the type.
        Component[] rows = Enumerable.Range(0, 4).Select(i => Row(p, "Part" + i, 48f + i * 68f, Metals, arrows: true)).ToArray();
        Component gem = Row(p, "Gem", 48f + 4 * 68f, Gems, arrows: false);
        // Shields have no gem: their paint takes its place, a button for each of ArtSource/shield_paints.py's swatches and one for none.
        int paints = System.IO.Directory.Exists(Paints) ? System.IO.Directory.GetFiles(Paints, "Paint_*.png").Length : 0;
        Component paint = Row(p, "Paint", 48f + 4 * 68f, paints + 1, arrows: false, lines: 2);

        // What it does and takes.
        Image line = Picture(p, "Line", "panel_separator", Color.white);
        Put(line.gameObject, 618f, 388f, 570f, 6f);
        TMP_Text statNames = Text(p, "StatNames", "", 14, Color.white, TextAlignmentOptions.TopLeft, 618f, 400f, 190f, 264f);
        Shrink(statNames);
        TMP_Text statValues = Text(p, "StatValues", "", 14, Color.white, TextAlignmentOptions.TopLeft, 813f, 400f, 115f, 264f);
        TMP_Text priceTitle = Text(p, "PriceTitle", "$vae_forge_price", 18, Caption, TextAlignmentOptions.Left, 943f, 398f, 245f, 24f, bold: true);
        GameObject price = Box(p, "Price", 943f, 426f, 245f, 144f);
        GridLayoutGroup grid = price.AddComponent<GridLayoutGroup>();
        grid.cellSize = new Vector2(57f, 68f);
        grid.spacing = new Vector2(5f, 5f);
        Component priceTemplate = PriceSlot(price.transform, "Material");
        TMP_Text problem = Text(p, "Problem", "", 15, new Color(1f, 0.55f, 0.4f), TextAlignmentOptions.Center, 943f, 572f, 245f, 40f);
        Button work = Press(p, "Work", "$vae_forge_make", 943f, 614f, 245f, 48f, out TMP_Text workText);
        Button close = Press(p, "Close", "$vae_forge_close", 1098f, 8f, 90f, 32f, out _);

        Wire(window, ("backdrop", backdrop.GetComponent<Button>()), ("close", close), ("typeTemplate", typeTemplate), ("listTitle", listTitle), ("shapeTemplate", shapeTemplate),
            ("newWeapon", newWeapon), ("weaponTemplate", weaponTemplate), ("preview", preview), ("weaponName", weaponName), ("weaponInfo", weaponInfo), ("parts", rows), ("gem", gem), ("paint", paint), ("statNames", statNames),
            ("statValues", statValues), ("priceTitle", priceTitle), ("priceTemplate", priceTemplate), ("work", work), ("workText", workText),
            ("problem", problem), ("repair", repair));

        PrefabUtility.SaveAsPrefabAsset(root, Path);
        Object.DestroyImmediate(root);
        Debug.Log($"[VAE] Laid out {Path}");
    }

    private static Component Row(Transform parent, string name, float y, int options, bool arrows, int lines = 1) {
        GameObject row = Box(parent, name, 618f, y, 570f, 70f);
        Transform r = row.transform;
        TMP_Text label = Text(r, "Label", "", 17, Caption, TextAlignmentOptions.Left, 0f, 4f, 70f, 34f, bold: true);
        Button previous = null, next = null;
        if (arrows) {
            previous = Press(r, "Previous", "<", 72f, 5f, 30f, 32f, out _);
            next = Press(r, "Next", ">", 248f, 5f, 30f, 32f, out _);
        }
        TMP_Text title = Text(r, "Style", "", 17, Color.white, TextAlignmentOptions.Center, arrows ? 104f : 400f, 4f, 142f, 34f, bold: true);
        TMP_Text effect = Text(r, "Effect", "", 14, Faint, TextAlignmentOptions.Left, 72f, 41f, 498f, 22f);
        Shrink(title);
        Shrink(effect);

        int perLine = (options + lines - 1) / lines;
        float size = arrows ? 33f : lines > 1 ? Mathf.Min(30f, 256f / perLine - 2f) : 25f, gap = arrows || lines > 1 ? 2f : 1f, left = arrows ? 286f : 72f;
        if (arrows == false) {
            float beside = lines > 1 ? left + perLine * (size + gap) + 10f : 416f;
            Put(title.gameObject, beside, 4f, 570f - beside, 34f);
            if (lines > 1) { Put(effect.gameObject, beside, 41f, 570f - beside, 22f); }
        }
        List<Object> buttons = new List<Object>(), icons = new List<Object>(), marks = new List<Object>();
        for (int i = 0; i < options; i++) {
            GameObject option = Box(r, "Option" + i, left + i % perLine * (size + gap), arrows ? 2f : lines > 1 ? 2f + i / perLine * (size + gap + 1f) : 8f, size, size);
            Image back = option.AddComponent<Image>();
            back.sprite = Sprite("item_background");
            back.type = Image.Type.Sliced;
            back.color = Well;
            GameObject mark = Mark(option.transform, Chosen);
            Image icon = Picture(option.transform, "Icon", null, Color.white);
            icon.preserveAspect = true;
            Fill(icon.gameObject, 2f);
            Button button = option.AddComponent<Button>();
            button.targetGraphic = icon;
            buttons.Add(button);
            icons.Add(icon);
            marks.Add(mark);
        }
        // A gem or paint row starts with none, which has no picture.
        if (arrows == false) {
            Image none = (Image)icons[0];
            none.sprite = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/Knob.psd");
            Fill(none.gameObject, 8f);
        }
        Component component = Add(row, "PartRow");
        Wire(component, ("label", label), ("previous", previous), ("next", next), ("title", title), ("effect", effect),
            ("options", buttons.ToArray()), ("icons", icons.ToArray()), ("marks", marks.ToArray()));
        return component;
    }

    // Grows smaller letters instead of running out of its box.
    private static void Shrink(TMP_Text text) {
        text.enableAutoSizing = true;
        text.fontSizeMin = 10f;
        text.fontSizeMax = text.fontSize;
    }

    // A picture, and in its corner how many of them the player carries. Low enough that all ten weapon types, the shields,
    // the bows and the crossbows fit the column.
    private static Component TypeSlot(Transform list, string name) {
        GameObject slot = ListSlot(list, name, 56f, 40f, Chosen, out Button button, out GameObject mark, out Image icon);
        Fill(icon.gameObject, 4f);
        TMP_Text text = Text(slot.transform, "Text", "", 13, Color.white, TextAlignmentOptions.BottomRight, 4f, 18f, 48f, 20f, bold: true);
        return ItemSlot(slot, ("button", button), ("icon", icon), ("text", text), ("mark", mark));
    }

    // A tab with the name of a shield's shape, a bow's size or a crossbow's kind.
    private static Component ShapeSlot(Transform row, string name) {
        GameObject slot = ListSlot(row, name, 53f, 26f, Chosen, out Button button, out GameObject mark, out Image icon);
        LayoutElement size = slot.GetComponent<LayoutElement>();
        size.preferredWidth = size.minWidth = 53f;
        TMP_Text text = Text(slot.transform, "Text", "", 13, Color.white, TextAlignmentOptions.Center, 0f, 0f, 53f, 26f, bold: true);
        Shrink(text);
        return ItemSlot(slot, ("button", button), ("icon", icon), ("text", text), ("mark", mark));
    }

    private static Component WeaponSlot(Transform list, string name) {
        GameObject slot = ListSlot(list, name, 206f, 46f, new Color(1f, 0.64f, 0f, 0.35f), out Button button, out GameObject mark, out Image icon);
        Put(icon.gameObject, 4f, 4f, 38f, 38f);
        TMP_Text text = Text(slot.transform, "Text", "", 15, Color.white, TextAlignmentOptions.Left, 48f, 2f, 154f, 42f, bold: true);
        return ItemSlot(slot, ("button", button), ("icon", icon), ("text", text), ("mark", mark));
    }

    private static GameObject ListSlot(Transform list, string name, float width, float height, Color chosen, out Button button, out GameObject mark, out Image icon) {
        GameObject slot = Box(list, name, 0f, 0f, width, height);
        LayoutElement size = slot.AddComponent<LayoutElement>();
        size.preferredHeight = size.minHeight = height;
        Image back = slot.AddComponent<Image>();
        back.color = new Color(0f, 0f, 0f, 0.3f);
        button = slot.AddComponent<Button>();
        button.targetGraphic = back;
        mark = Mark(slot.transform, chosen);
        icon = Picture(slot.transform, "Icon", null, Color.white);
        return slot;
    }

    // What shows that something is chosen.
    private static GameObject Mark(Transform parent, Color color) {
        Image mark = Picture(parent, "Mark", null, color);
        Fill(mark.gameObject);
        return mark.gameObject;
    }

    private static Component ItemSlot(GameObject slot, params (string field, object value)[] fields) {
        Component component = Add(slot, "ItemSlot");
        Wire(component, fields);
        return component;
    }

    private static Component PriceSlot(Transform parent, string name) {
        GameObject slot = Box(parent, name, 0f, 0f, 57f, 68f);
        Image back = slot.AddComponent<Image>();
        back.color = new Color(0f, 0f, 0f, 0.3f);
        Image icon = Picture(slot.transform, "Icon", null, Color.white);
        Put(icon.gameObject, 9f, 4f, 39f, 39f);
        TMP_Text text = Text(slot.transform, "Text", "", 14, Color.white, TextAlignmentOptions.Center, 0f, 45f, 57f, 20f, bold: true);
        return ItemSlot(slot, ("icon", icon), ("text", text));
    }

    private static Transform ScrollList(Transform parent, string name, float x, float y, float width, float height, int inset) {
        GameObject holder = Box(parent, name, x, y, width, height);
        Image back = holder.AddComponent<Image>();
        back.sprite = Sprite("item_background");
        back.type = Image.Type.Sliced;
        back.color = Well;
        holder.AddComponent<RectMask2D>();
        GameObject content = Box(holder.transform, "Content", 0f, 0f, 0f, 0f);
        RectTransform rect = (RectTransform)content.transform;
        rect.anchorMin = new Vector2(0f, 1f);
        rect.anchorMax = new Vector2(1f, 1f);
        rect.pivot = new Vector2(0.5f, 1f);
        rect.sizeDelta = Vector2.zero;
        VerticalLayoutGroup layout = content.AddComponent<VerticalLayoutGroup>();
        layout.padding = new RectOffset(inset, inset, inset, inset);
        layout.spacing = 4f;
        layout.childForceExpandHeight = false;
        content.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
        ScrollRect scroll = holder.AddComponent<ScrollRect>();
        scroll.content = rect;
        scroll.horizontal = false;
        scroll.movementType = ScrollRect.MovementType.Clamped;
        scroll.scrollSensitivity = 800f;
        return content.transform;
    }

    private static Button Press(Transform parent, string name, string caption, float x, float y, float width, float height, out TMP_Text text) {
        GameObject box = Box(parent, name, x, y, width, height);
        Image image = box.AddComponent<Image>();
        image.sprite = Sprite("button");
        image.type = Image.Type.Sliced;
        Button button = box.AddComponent<Button>();
        button.targetGraphic = image;
        text = Text(box.transform, "Text", caption, 18, Caption, TextAlignmentOptions.Center, 0f, 0f, 0f, 0f, bold: true);
        Fill(text.gameObject, 2f);
        return button;
    }

    private static TMP_Text Text(Transform parent, string name, string text, int size, Color color, TextAlignmentOptions alignment,
        float x, float y, float width, float height, bool bold = false) {
        TextMeshProUGUI label = Box(parent, name, x, y, width, height).AddComponent<TextMeshProUGUI>();
        label.text = text;
        label.fontSize = size;
        label.color = color;
        label.alignment = alignment;
        label.fontStyle = bold ? FontStyles.Bold : FontStyles.Normal;
        label.overflowMode = TextOverflowModes.Truncate;
        label.raycastTarget = false;
        return label;
    }

    private static Image Picture(Transform parent, string name, string sprite, Color color) {
        Image image = Box(parent, name, 0f, 0f, 0f, 0f).AddComponent<Image>();
        if (sprite != null) {
            image.sprite = Sprite(sprite);
            image.type = Image.Type.Sliced;
        }
        image.color = color;
        image.raycastTarget = false;
        return image;
    }

    // A rectangle measured from its parent's top left corner.
    private static GameObject Box(Transform parent, string name, float x, float y, float width, float height) {
        GameObject box = new GameObject(name, typeof(RectTransform));
        box.transform.SetParent(parent, false);
        Put(box, x, y, width, height);
        return box;
    }

    private static void Put(GameObject box, float x, float y, float width, float height) {
        RectTransform rect = (RectTransform)box.transform;
        rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0f, 1f);
        rect.anchoredPosition = new Vector2(x, -y);
        rect.sizeDelta = new Vector2(width, height);
    }

    private static void Fill(GameObject box, float inset = 0f) {
        RectTransform rect = (RectTransform)box.transform;
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.offsetMin = new Vector2(inset, inset);
        rect.offsetMax = new Vector2(-inset, -inset);
    }

    private static Sprite Sprite(string name) => AssetDatabase.LoadAssetAtPath<Sprite>($"Assets/VAE/Bundle/Sprites/{name}.png");

    private static Component Add(GameObject owner, string component) {
        Type type = Type.GetType($"ValheimArmoryEvolution.modules.Forging.{component}, ValheimArmoryEvolution");
        if (type == null) { throw new InvalidOperationException($"{component} is not in Assets/Assemblies/ValheimArmoryEvolution.dll. Build the mod first."); }
        return owner.AddComponent(type);
    }

    private static void Wire(Component component, params (string field, object value)[] fields) {
        SerializedObject target = new SerializedObject(component);
        foreach ((string field, object value) in fields) {
            SerializedProperty property = target.FindProperty(field) ?? throw new InvalidOperationException($"{component.GetType().Name} has no field '{field}'.");
            if (value is Array array) {
                property.arraySize = array.Length;
                for (int i = 0; i < array.Length; i++) { property.GetArrayElementAtIndex(i).objectReferenceValue = (Object)array.GetValue(i); }
            } else {
                property.objectReferenceValue = (Object)value;
            }
        }
        target.ApplyModifiedPropertiesWithoutUndo();
    }
}
