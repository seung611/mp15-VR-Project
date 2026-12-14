using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.XR.Interaction.Toolkit.UI;

/// <summary>
/// 타이틀 메뉴 프리팹(PFB_TitleMenu)을 만든다.
/// 루트: TitleMenu + LazyFollow(머리를 천천히 따라옴) / 자식 TitleCanvas: 제목·PLAY·HOW TO PLAY,
/// 자식 PopupCanvas: 플레이 방법 설명·CLOSE.
/// 씬은 만들거나 건드리지 않는다. 씬 배치는 사용자가 직접 한다.
/// 메뉴: Tools > Whack > Build Title Menu Prefab
/// </summary>
public static class TitleMenuPrefabBuilder
{
    private const string PREFAB_FOLDER = "Assets/Prefabs/UI";
    private const string PREFAB_PATH = PREFAB_FOLDER + "/PFB_TitleMenu.prefab";
    private const string TMP_SETTINGS_RESOURCE = "TMP Settings";

    // 다른 UI 프리팹을 손으로 맞춘 값과 같은 비율 (캔버스 1픽셀 = 3mm)
    private const float PIXEL_TO_METER = 0.003f;
    // 눈앞 2.5m. 캔버스가 1.8m 넓이라 이 거리에서 시야 가운데에 다 들어옴
    private static readonly Vector3 FOLLOW_OFFSET = new Vector3(0f, 0f, 2.5f);
    // 팝업을 타이틀보다 살짝 앞에 둬서 겹쳐 그려질 때 깜빡이지 않게 함
    private const float POPUP_FORWARD_OFFSET = -0.05f;

    private static readonly Vector2 TITLE_CANVAS_SIZE = new Vector2(600f, 450f);
    private static readonly Vector2 POPUP_CANVAS_SIZE = new Vector2(700f, 600f);
    private static readonly Vector2 BUTTON_SIZE = new Vector2(400f, 100f);

    private const float TITLE_FONT_SIZE = 90f;
    private const float BUTTON_FONT_SIZE = 60f;
    private const float POPUP_HEADER_FONT_SIZE = 60f;
    private const float POPUP_BODY_FONT_SIZE = 34f;

    private const string HOW_TO_PLAY_TEXT =
        "1. Grab the hammer from the stand behind you (Grip)\n" +
        "2. Hit START with the hammer\n" +
        "3. Whack moles: +1\n" +
        "4. Last 10 seconds is FEVER: x2\n" +
        "5. Avoid bombs: -3\n\n" +
        "60 seconds. Beat your best score!";

    private static readonly Color BACKGROUND_COLOR = new Color(0f, 0f, 0f, 0.75f);
    private static readonly Color TITLE_COLOR = new Color(1f, 0.8f, 0.1f);
    private static readonly Color PLAY_COLOR = new Color(0.2f, 0.7f, 0.25f);
    private static readonly Color SUB_BUTTON_COLOR = new Color(0.25f, 0.45f, 0.8f);

    [MenuItem("Tools/Whack/Build Title Menu Prefab")]
    public static void Build()
    {
        // TMP 기본 폰트는 TMP Essential Resources를 가져와야 생김
        TMP_Settings settings = Resources.Load<TMP_Settings>(TMP_SETTINGS_RESOURCE);
        if (settings == null || TMP_Settings.defaultFontAsset == null)
        {
            Debug.LogError("TitleMenuPrefabBuilder : TMP 기본 폰트 없음. TMP Essential Resources 먼저 가져오기");
            return;
        }

        EnsureFolder(PREFAB_FOLDER);

        // 임시 오브젝트는 열린 씬에 생기므로, 중간에 오류가 나도 반드시 지움
        GameObject root = new GameObject("PFB_TitleMenu");
        try
        {
            // 대상(target)을 비워 두면 켜질 때 메인 카메라(머리)를 따라감
            LazyFollow lazyFollow = root.AddComponent<LazyFollow>();
            lazyFollow.targetOffset = FOLLOW_OFFSET;
            // 고개를 숙여도 화면이 바닥으로 눕지 않게 세로는 똑바로 세움
            lazyFollow.rotationFollowMode = LazyFollow.RotationFollowMode.LookAtWithWorldUp;

            Canvas titleCanvas = CreateCanvas("TitleCanvas", root.transform, TITLE_CANVAS_SIZE, 0f);
            RectTransform titleRect = (RectTransform)titleCanvas.transform;
            CreateBackground(titleRect);
            TMP_Text title = CreateText("TitleText", titleRect, "Whack a Mole", TITLE_FONT_SIZE, TITLE_COLOR);
            SetRect(title.rectTransform, new Vector2(580f, 130f), new Vector2(0f, 130f));
            Button playButton = CreateButton("PlayButton", titleRect, "PLAY", PLAY_COLOR, new Vector2(0f, -20f));
            Button howToPlayButton = CreateButton("HowToPlayButton", titleRect, "HOW TO PLAY", SUB_BUTTON_COLOR,
                new Vector2(0f, -150f));

            Canvas popupCanvas = CreateCanvas("PopupCanvas", root.transform, POPUP_CANVAS_SIZE, POPUP_FORWARD_OFFSET);
            RectTransform popupRect = (RectTransform)popupCanvas.transform;
            CreateBackground(popupRect);
            TMP_Text header = CreateText("HeaderText", popupRect, "HOW TO PLAY", POPUP_HEADER_FONT_SIZE, TITLE_COLOR);
            SetRect(header.rectTransform, new Vector2(660f, 90f), new Vector2(0f, 235f));
            TMP_Text body = CreateText("BodyText", popupRect, HOW_TO_PLAY_TEXT, POPUP_BODY_FONT_SIZE, Color.white);
            body.alignment = TextAlignmentOptions.Left;
            body.fontStyle = FontStyles.Normal;
            SetRect(body.rectTransform, new Vector2(620f, 340f), new Vector2(0f, 20f));
            Button closeButton = CreateButton("CloseButton", popupRect, "CLOSE", SUB_BUTTON_COLOR,
                new Vector2(0f, -220f));

            TitleMenu titleMenu = root.AddComponent<TitleMenu>();
            SerializedObject serializedMenu = new SerializedObject(titleMenu);
            serializedMenu.FindProperty("_titleCanvas").objectReferenceValue = titleCanvas;
            serializedMenu.FindProperty("_popupCanvas").objectReferenceValue = popupCanvas;
            serializedMenu.FindProperty("_playButton").objectReferenceValue = playButton;
            serializedMenu.FindProperty("_howToPlayButton").objectReferenceValue = howToPlayButton;
            serializedMenu.FindProperty("_closeButton").objectReferenceValue = closeButton;
            serializedMenu.ApplyModifiedPropertiesWithoutUndo();

            PrefabUtility.SaveAsPrefabAsset(root, PREFAB_PATH);
        }
        finally
        {
            Object.DestroyImmediate(root);
        }

        Debug.Log("TitleMenuPrefabBuilder : PFB_TitleMenu 생성. 씬에 둔 프리팹은 자동 갱신됨");
    }

    private static Canvas CreateCanvas(string name, Transform parent, Vector2 size, float forwardOffset)
    {
        GameObject canvasObject = new GameObject(name, typeof(RectTransform));
        RectTransform canvasRect = canvasObject.GetComponent<RectTransform>();
        canvasRect.SetParent(parent, false);
        canvasRect.sizeDelta = size;
        canvasRect.localPosition = new Vector3(0f, 0f, forwardOffset);
        canvasRect.localScale = Vector3.one * PIXEL_TO_METER;

        Canvas canvas = canvasObject.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.WorldSpace;
        // 컨트롤러 레이가 UI를 맞히려면 일반 GraphicRaycaster 대신 이게 필요함
        canvasObject.AddComponent<TrackedDeviceGraphicRaycaster>();
        return canvas;
    }

    // 캔버스 전체를 덮는 반투명 검은 배경. 레이를 가로채면 버튼이 안 눌릴 수 있어 raycastTarget 끔
    private static void CreateBackground(RectTransform parent)
    {
        GameObject backgroundObject = new GameObject("Background", typeof(RectTransform));
        RectTransform rect = backgroundObject.GetComponent<RectTransform>();
        rect.SetParent(parent, false);
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;

        Image image = backgroundObject.AddComponent<Image>();
        image.color = BACKGROUND_COLOR;
        image.raycastTarget = false;
    }

    // 색 사각형 + 글자. 레이가 가리키면 Button 기본 색 변화로 밝아짐
    private static Button CreateButton(string name, RectTransform parent, string text, Color color,
        Vector2 position)
    {
        GameObject buttonObject = new GameObject(name, typeof(RectTransform));
        RectTransform rect = buttonObject.GetComponent<RectTransform>();
        rect.SetParent(parent, false);
        SetRect(rect, BUTTON_SIZE, position);

        Image image = buttonObject.AddComponent<Image>();
        image.color = color;

        Button button = buttonObject.AddComponent<Button>();
        button.targetGraphic = image;

        TMP_Text label = CreateText("Label", rect, text, BUTTON_FONT_SIZE, Color.white);
        RectTransform labelRect = label.rectTransform;
        labelRect.anchorMin = Vector2.zero;
        labelRect.anchorMax = Vector2.one;
        labelRect.offsetMin = Vector2.zero;
        labelRect.offsetMax = Vector2.zero;
        return button;
    }

    private static TMP_Text CreateText(string name, RectTransform parent, string text, float fontSize, Color color)
    {
        GameObject textObject = new GameObject(name, typeof(RectTransform));
        textObject.GetComponent<RectTransform>().SetParent(parent, false);

        TextMeshProUGUI tmp = textObject.AddComponent<TextMeshProUGUI>();
        tmp.text = text;
        tmp.fontSize = fontSize;
        tmp.fontStyle = FontStyles.Bold;
        tmp.color = color;
        tmp.alignment = TextAlignmentOptions.Center;
        // 글자가 레이를 가로채면 버튼이 안 눌리므로 끔
        tmp.raycastTarget = false;
        return tmp;
    }

    // 캔버스 가운데 기준으로 크기와 위치를 정함
    private static void SetRect(RectTransform rect, Vector2 size, Vector2 position)
    {
        rect.anchorMin = new Vector2(0.5f, 0.5f);
        rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.sizeDelta = size;
        rect.anchoredPosition = position;
    }

    private static void EnsureFolder(string path)
    {
        if (AssetDatabase.IsValidFolder(path))
        {
            return;
        }
        string parent = System.IO.Path.GetDirectoryName(path).Replace('\\', '/');
        EnsureFolder(parent);
        AssetDatabase.CreateFolder(parent, System.IO.Path.GetFileName(path));
    }
}
