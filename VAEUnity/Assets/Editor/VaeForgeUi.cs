using System;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;

// Lays out the window of the stations, Bundle/UI/VAE_ForgeWindow, the first time. After that the prefab is edited by hand
// and never touched here, unless "VAE/Rebuild Forge Window" throws the edits away.
//
// The window's components are in the mod's dll (Assets/Assemblies, copied there by the mod's build) and find their
// widgets through serialized fields. This project's scripts do not reference that dll, so they are added by name.
public static class VaeForgeUi {
    private const string Folder = "Assets/VAE/Bundle/UI", Path = Folder + "/VAE_ForgeWindow.prefab";
    // Larger than a 1280x720 screen at the game's largest GUI scale, where the window shrinks to fit.
    private const float Width = 1360f, Height = 770f;
    private const float Right = 458f, RightWidth = 878f, Rows = 52f, RowStep = 78f;

    // The colours of the game's inventory screen.
    private static readonly Color Title = new Color(1f, 0.718f, 0.36f), Caption = new Color(1f, 0.631f, 0.235f);
    private static readonly Color Faint = new Color(0.72f, 0.72f, 0.72f), Well = new Color(0f, 0f, 0f, 0.565f);
    private static readonly Color Chosen = new Color(1f, 0.64f, 0f, 0.9f), Picked = new Color(1f, 0.64f, 0f, 0.35f);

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
        TMP_Text title = Text(p, "Title", "$vae_weaponforge", 34, Title, TextAlignmentOptions.Center, (Width - 600f) / 2f, 6f, 600f, 40f);
        Button close = Press(p, "Close", "$vae_forge_close", Width - 114f, 8f, 90f, 32f, out _);

        // The types of weapon under the name of the one open, with tabs for the shapes of shields.
        TMP_Text typeTitle = Text(p, "TypeTitle", "", 20, Caption, TextAlignmentOptions.Left, 24f, 46f, 180f, 30f, bold: true);
        Shrink(typeTitle);
        Transform types = ScrollList(p, "Types", 24f, 80f, 72f, 666f, 50f, bar: false);
        Stack(types, 4);
        Component typeTemplate = TypeSlot(types, "Type");
        GameObject shapes = Box(p, "Shapes", 180f, 48f, 258f, 26f);
        HorizontalLayoutGroup tabs = shapes.AddComponent<HorizontalLayoutGroup>();
        tabs.spacing = 3f;
        tabs.childAlignment = TextAnchor.UpperRight;
        tabs.childForceExpandWidth = tabs.childForceExpandHeight = false;
        Component shapeTemplate = ShapeSlot(shapes.transform, "Shape");

        // The weapon as chosen, and below it the player's weapons of its type.
        Image well = Picture(p, "PreviewWell", "item_background", Well);
        Put(well.gameObject, 108f, 80f, 330f, 420f);
        RawImage preview = Box(p, "Preview", 111f, 83f, 324f, 414f).AddComponent<RawImage>();
        preview.raycastTarget = false;
        TMP_Text weaponName = Text(p, "WeaponName", "", 22, Title, TextAlignmentOptions.Center, 108f, 504f, 330f, 30f, bold: true);
        Shrink(weaponName);
        TMP_Text weaponInfo = Text(p, "WeaponInfo", "", 16, Color.white, TextAlignmentOptions.Center, 108f, 532f, 330f, 22f);
        Transform list = ScrollList(p, "Weapons", 108f, 560f, 330f, 186f, 50f, bar: true);
        Stack(list, 6);
        Component newWeapon = WeaponSlot(list, "NewWeapon");
        Component weaponTemplate = WeaponSlot(list, "Weapon");

        // Its parts, whose labels follow the type. Shields have no gem: their paint takes its place.
        Component[] rows = Enumerable.Range(0, 4).Select(i => Row(p, "Part" + i, Rows + i * RowStep)).ToArray();
        Component gem = Row(p, "Gem", Rows + 4 * RowStep);
        Component paint = Row(p, "Paint", Rows + 4 * RowStep);

        // In place of the rows below the one being chosen for: its shapes and what it can be made of.
        GameObject picker = Box(p, "Picker", Right, Rows + RowStep + 2f, RightWidth, 302f);
        Transform materials = ScrollList(picker.transform, "Materials", 0f, 0f, RightWidth, 262f, 88f, bar: true);
        TMP_Text kindTemplate = Text(materials, "Kind", "", 16, Caption, TextAlignmentOptions.Left, 0f, 0f, 76f, 84f, bold: true);
        Shrink(kindTemplate);
        Component materialTemplate = MaterialSlot(materials, "Material");
        Button back = Press(picker.transform, "Back", "$vae_forge_back", RightWidth - 120f, 268f, 120f, 34f, out _);

        // What it does and takes.
        Image line = Picture(p, "Line", "panel_separator", Color.white);
        Put(line.gameObject, Right, 444f, RightWidth, 6f);
        TMP_Text statNames = Text(p, "StatNames", "", 14, Color.white, TextAlignmentOptions.TopLeft, Right, 456f, 200f, 300f);
        Shrink(statNames);
        TMP_Text statValues = Text(p, "StatValues", "", 14, Color.white, TextAlignmentOptions.TopLeft, Right + 204f, 456f, 150f, 300f);
        TMP_Text statChanges = Text(p, "StatChanges", "", 14, Color.white, TextAlignmentOptions.TopLeft, Right + 358f, 456f, 84f, 300f);
        // A name on two lines would push everything below it out of line with the other columns.
        foreach (TMP_Text column in new[] { statNames, statValues, statChanges }) { column.textWrappingMode = TextWrappingModes.NoWrap; }
        const float cost = Right + 458f, costWidth = RightWidth - 458f;
        TMP_Text priceTitle = Text(p, "PriceTitle", "$vae_forge_price", 18, Caption, TextAlignmentOptions.Left, cost, 454f, costWidth, 24f, bold: true);
        GameObject price = Box(p, "Price", cost, 482f, costWidth, 141f);
        GridLayoutGroup grid = price.AddComponent<GridLayoutGroup>();
        grid.cellSize = new Vector2(64f, 68f);
        grid.spacing = new Vector2(5f, 5f);
        Component priceTemplate = PriceSlot(price.transform, "Material");
        TMP_Text problem = Text(p, "Problem", "", 15, new Color(1f, 0.55f, 0.4f), TextAlignmentOptions.Center, cost, 628f, costWidth, 52f);
        Button repair = Press(p, "Repair", "$vae_forge_repair", cost, 690f, 140f, 52f, out _);
        Button work = Press(p, "Work", "$vae_weaponforge_make", cost + 148f, 690f, costWidth - 148f, 52f, out TMP_Text workText);

        Wire(window, ("panel", panel.transform), ("backdrop", backdrop.GetComponent<Button>()), ("close", close), ("title", title), ("typeTitle", typeTitle), ("typeTemplate", typeTemplate),
            ("shapeTemplate", shapeTemplate), ("newWeapon", newWeapon), ("weaponTemplate", weaponTemplate), ("preview", preview), ("weaponName", weaponName),
            ("weaponInfo", weaponInfo), ("parts", rows), ("gem", gem), ("paint", paint), ("picker", picker), ("materials", materials.GetComponentInParent<ScrollRect>()),
            ("kindTemplate", kindTemplate), ("materialTemplate", materialTemplate), ("back", back), ("statNames", statNames), ("statValues", statValues),
            ("statChanges", statChanges), ("priceTitle", priceTitle), ("priceTemplate", priceTemplate), ("work", work), ("workText", workText),
            ("problem", problem), ("repair", repair));

        PrefabUtility.SaveAsPrefabAsset(root, Path);
        Object.DestroyImmediate(root);
        Debug.Log($"[VAE] Laid out {Path}");
    }

    // A picture of the part that opens its shapes and materials, its name and shape, and beside them what its shape does and
    // what its material gives. The gem's and paint's picture is an item's icon.
    private static Component Row(Transform parent, string name, float y) {
        GameObject row = Box(parent, name, Right, y, RightWidth, 72f);
        Transform r = row.transform;
        GameObject frame = Box(r, "Open", 0f, 0f, 72f, 72f);
        Image back = frame.AddComponent<Image>();
        back.sprite = Sprite("item_background");
        back.type = Image.Type.Sliced;
        back.color = Well;
        Button open = frame.AddComponent<Button>();
        open.targetGraphic = back;
        RawImage render = Box(frame.transform, "Render", 0f, 0f, 0f, 0f).AddComponent<RawImage>();
        render.raycastTarget = false;
        Fill(render.gameObject, 3f);
        Image icon = Picture(frame.transform, "Icon", null, Color.white);
        icon.preserveAspect = true;
        Fill(icon.gameObject, 10f);

        TMP_Text label = Text(r, "Label", "", 17, Caption, TextAlignmentOptions.Left, 84f, 4f, 214f, 26f, bold: true);
        TMP_Text title = Text(r, "Style", "", 17, Color.white, TextAlignmentOptions.Left, 84f, 36f, 214f, 30f, bold: true);
        Shrink(title);
        TMP_Text effect = Text(r, "Effect", "", 14, Faint, TextAlignmentOptions.Left, 310f, 2f, RightWidth - 310f, 36f);
        Shrink(effect);
        TMP_Text stats = Text(r, "Stats", "", 14, Color.white, TextAlignmentOptions.TopLeft, 310f, 40f, RightWidth - 310f, 32f);
        stats.overflowMode = TextOverflowModes.Ellipsis;
        Shrink(stats);

        Component component = Add(row, "PartRow");
        Wire(component, ("open", open), ("render", render), ("icon", icon), ("label", label), ("title", title), ("effect", effect), ("stats", stats));
        return component;
    }

    // Grows smaller letters instead of running out of its box.
    private static void Shrink(TMP_Text text) {
        text.enableAutoSizing = true;
        text.fontSizeMin = 10f;
        text.fontSizeMax = text.fontSize;
    }

    // A picture, and in its corner how many of them the player carries. Low enough that all eleven weapon types, the shields,
    // the bows and the crossbows fit the column.
    private static Component TypeSlot(Transform list, string name) {
        GameObject slot = ListSlot(list, name, 64f, 43f, Chosen, out Button button, out GameObject mark, out Image icon);
        Fill(icon.gameObject, 4f);
        TMP_Text text = Text(slot.transform, "Text", "", 13, Color.white, TextAlignmentOptions.BottomRight, 4f, 21f, 56f, 20f, bold: true);
        return ItemSlot(slot, ("button", button), ("icon", icon), ("text", text), ("mark", mark));
    }

    // A tab with the name of a shield's shape, a bow's size or a crossbow's kind.
    private static Component ShapeSlot(Transform row, string name) {
        GameObject slot = ListSlot(row, name, 60f, 26f, Chosen, out Button button, out GameObject mark, out Image icon);
        LayoutElement size = slot.GetComponent<LayoutElement>();
        size.preferredWidth = size.minWidth = 60f;
        TMP_Text text = Text(slot.transform, "Text", "", 13, Color.white, TextAlignmentOptions.Center, 0f, 0f, 60f, 26f, bold: true);
        Shrink(text);
        return ItemSlot(slot, ("button", button), ("icon", icon), ("text", text), ("mark", mark));
    }

    private static Component WeaponSlot(Transform list, string name) {
        GameObject slot = ListSlot(list, name, 302f, 46f, Picked, out Button button, out GameObject mark, out Image icon);
        Put(icon.gameObject, 4f, 4f, 38f, 38f);
        TMP_Text text = Text(slot.transform, "Text", "", 15, Color.white, TextAlignmentOptions.Left, 48f, 2f, 250f, 42f, bold: true);
        return ItemSlot(slot, ("button", button), ("icon", icon), ("text", text), ("mark", mark));
    }

    // A shape, material, gem or paint in the list a part's picture opens. A shape's picture is drawn. The window places them.
    private static Component MaterialSlot(Transform list, string name) {
        GameObject slot = ListSlot(list, name, 92f, 84f, Picked, out Button button, out GameObject mark, out Image icon);
        icon.preserveAspect = true;
        Put(icon.gameObject, 22f, 4f, 48f, 48f);
        RawImage render = Box(slot.transform, "Render", 20f, 2f, 52f, 52f).AddComponent<RawImage>();
        render.raycastTarget = false;
        TMP_Text unknown = Text(slot.transform, "Unknown", "?", 36, Faint, TextAlignmentOptions.Center, 22f, 4f, 48f, 48f, bold: true);
        unknown.gameObject.SetActive(false);
        TMP_Text text = Text(slot.transform, "Text", "", 13, Color.white, TextAlignmentOptions.Center, 2f, 54f, 88f, 28f, bold: true);
        Shrink(text);
        return ItemSlot(slot, ("button", button), ("icon", icon), ("text", text), ("mark", mark), ("render", render), ("unknown", unknown.gameObject));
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
        GameObject slot = Box(parent, name, 0f, 0f, 64f, 68f);
        Image back = slot.AddComponent<Image>();
        back.color = new Color(0f, 0f, 0f, 0.3f);
        Image icon = Picture(slot.transform, "Icon", null, Color.white);
        Put(icon.gameObject, 12f, 4f, 40f, 40f);
        TMP_Text text = Text(slot.transform, "Text", "", 14, Color.white, TextAlignmentOptions.Center, 0f, 45f, 64f, 20f, bold: true);
        return ItemSlot(slot, ("icon", icon), ("text", text));
    }

    // A list in a well that moves a row, step high, for each notch of the mouse wheel, and its content, whose top stays at the
    // top of the well.
    private static Transform ScrollList(Transform parent, string name, float x, float y, float width, float height, float step, bool bar) {
        GameObject holder = Box(parent, name, x, y, width, height);
        Image back = holder.AddComponent<Image>();
        back.sprite = Sprite("item_background");
        back.type = Image.Type.Sliced;
        back.color = Well;
        GameObject viewport = Box(holder.transform, "Viewport", 0f, 0f, 0f, 0f);
        Fill(viewport);
        ((RectTransform)viewport.transform).offsetMax = new Vector2(bar ? -16f : 0f, 0f);
        viewport.AddComponent<RectMask2D>();
        GameObject content = Box(viewport.transform, "Content", 0f, 0f, 0f, 0f);
        RectTransform rect = (RectTransform)content.transform;
        rect.anchorMin = new Vector2(0f, 1f);
        rect.anchorMax = new Vector2(1f, 1f);
        rect.pivot = new Vector2(0.5f, 1f);
        rect.sizeDelta = Vector2.zero;
        ScrollRect scroll = (ScrollRect)Add(holder, "StepScroll");
        scroll.content = rect;
        scroll.viewport = (RectTransform)viewport.transform;
        scroll.horizontal = false;
        scroll.movementType = ScrollRect.MovementType.Clamped;
        Wire(scroll, ("step", step));
        if (bar) {
            // Styled like the game's by Jotunn when the window opens.
            GameObject side = Box(holder.transform, "Scrollbar", 0f, 0f, 0f, 0f);
            RectTransform sideRect = (RectTransform)side.transform;
            sideRect.anchorMin = new Vector2(1f, 0f);
            sideRect.anchorMax = Vector2.one;
            sideRect.pivot = new Vector2(1f, 0.5f);
            sideRect.anchoredPosition = new Vector2(-4f, 0f);
            sideRect.sizeDelta = new Vector2(10f, -12f);
            side.AddComponent<Image>().color = Color.black;
            Scrollbar scrollbar = side.AddComponent<Scrollbar>();
            scrollbar.direction = Scrollbar.Direction.BottomToTop;
            GameObject area = Box(side.transform, "Sliding Area", 0f, 0f, 0f, 0f);
            Fill(area);
            Image handle = Picture(area.transform, "Handle", null, Color.white);
            Fill(handle.gameObject);
            handle.type = Image.Type.Sliced;
            handle.raycastTarget = true;
            scrollbar.handleRect = handle.rectTransform;
            scrollbar.targetGraphic = handle;
            scroll.verticalScrollbar = scrollbar;
            scroll.verticalScrollbarVisibility = ScrollRect.ScrollbarVisibility.Permanent;
        }
        return content.transform;
    }

    private static void Stack(Transform content, int inset) {
        VerticalLayoutGroup layout = content.gameObject.AddComponent<VerticalLayoutGroup>();
        layout.padding = new RectOffset(inset, inset, inset, inset);
        layout.spacing = 4f;
        layout.childForceExpandHeight = false;
        content.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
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
            if (value is float number) {
                property.floatValue = number;
            } else if (value is Array array) {
                property.arraySize = array.Length;
                for (int i = 0; i < array.Length; i++) { property.GetArrayElementAtIndex(i).objectReferenceValue = (Object)array.GetValue(i); }
            } else {
                property.objectReferenceValue = (Object)value;
            }
        }
        target.ApplyModifiedPropertiesWithoutUndo();
    }
}
