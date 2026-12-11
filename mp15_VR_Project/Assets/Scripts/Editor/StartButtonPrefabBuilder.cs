using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.XR.Interaction.Toolkit.UI;

/// <summary>
/// 제목과 START 버튼이 있는 시작 버튼 프리팹(PFB_StartButton)을 만든다.
/// 루트: StartButton + 망치용 Trigger BoxCollider / 자식 Canvas: World Space, 레이로 누르는 Button.
/// 씬은 만들거나 건드리지 않는다. 씬 배치는 사용자가 직접 한다.
/// 메뉴: Tools > Whack > Build Start Button Prefab
/// </summary>
public static class StartButtonPrefabBuilder
{
    private const string PREFAB_FOLDER = "Assets/Prefabs/UI";
    private const string PREFAB_PATH = PREFAB_FOLDER + "/PFB_StartButton.prefab";
    private const string TMP_SETTINGS_RESOURCE = "TMP Settings";

    // 캔버스 1픽셀 = 1mm. HUD와 같은 비율
    private const float PIXEL_TO_METER = 0.001f;
    private static readonly Vector2 CANVAS_SIZE = new Vector2(600f, 350f);
    private static readonly Vector2 TITLE_SIZE = new Vector2(600f, 120f);
    private static readonly Vector2 BUTTON_SIZE = new Vector2(400f, 150f);    // 망치로 치기 쉽게 40cm × 15cm
    private static readonly Vector2 TITLE_POSITION = new Vector2(0f, 110f);
    private static readonly Vector2 BUTTON_POSITION = new Vector2(0f, -70f);
    private const float HAMMER_TRIGGER_DEPTH = 0.1f;   // 버튼 앞뒤로 망치를 받아 줄 두께(m)
    private const float TITLE_FONT_SIZE = 80f;
    private const float BUTTON_FONT_SIZE = 90f;

    private static readonly Color TITLE_COLOR = new Color(1f, 0.8f, 0.1f);
    private static readonly Color BUTTON_COLOR = new Color(0.2f, 0.7f, 0.25f);

    [MenuItem("Tools/Whack/Build Start Button Prefab")]
    public static void Build()
    {
        // TMP 기본 폰트는 TMP Essential Resources를 가져와야 생김
        TMP_Settings settings = Resources.Load<TMP_Settings>(TMP_SETTINGS_RESOURCE);
        if (settings == null || TMP_Settings.defaultFontAsset == null)
        {
            Debug.LogError("StartButtonPrefabBuilder : TMP 기본 폰트 없음. TMP Essential Resources 먼저 가져오기");
            return;
        }

        EnsureFolder(PREFAB_FOLDER);

        // 임시 오브젝트는 열린 씬에 생기므로, 중간에 오류가 나도 반드시 지움
        GameObject root = new GameObject("PFB_StartButton");
        try
        {
            // 캔버스는 0.001배로 줄어 있어서, 콜라이더는 크기 1인 루트에 미터 단위로 붙임
            BoxCollider hammerTrigger = root.AddComponent<BoxCollider>();
            hammerTrigger.isTrigger = true;
            hammerTrigger.center = new Vector3(BUTTON_POSITION.x, BUTTON_POSITION.y, 0f) * PIXEL_TO_METER;
            hammerTrigger.size = new Vector3(BUTTON_SIZE.x * PIXEL_TO_METER, BUTTON_SIZE.y * PIXEL_TO_METER,
                HAMMER_TRIGGER_DEPTH);

            GameObject canvasObject = new GameObject("Canvas", typeof(RectTransform));
            RectTransform canvasRect = canvasObject.GetComponent<RectTransform>();
            canvasRect.SetParent(root.transform, false);
            canvasRect.sizeDelta = CANVAS_SIZE;
            canvasRect.localScale = Vector3.one * PIXEL_TO_METER;

            Canvas canvas = canvasObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;
            // 컨트롤러 레이가 UI를 맞히려면 일반 GraphicRaycaster 대신 이게 필요함
            canvasObject.AddComponent<TrackedDeviceGraphicRaycaster>();

            TMP_Text title = CreateText("TitleText", canvasRect, "WHACK-A-MOLE", TITLE_FONT_SIZE, TITLE_COLOR);
            SetRect(title.rectTransform, TITLE_SIZE, TITLE_POSITION);

            Button button = CreateButton(canvasRect);

            StartButton startButton = root.AddComponent<StartButton>();
            SerializedObject serializedButton = new SerializedObject(startButton);
            serializedButton.FindProperty("_canvas").objectReferenceValue = canvas;
            serializedButton.FindProperty("_button").objectReferenceValue = button;
            serializedButton.FindProperty("_hammerTrigger").objectReferenceValue = hammerTrigger;
            serializedButton.ApplyModifiedPropertiesWithoutUndo();

            PrefabUtility.SaveAsPrefabAsset(root, PREFAB_PATH);
        }
        finally
        {
            Object.DestroyImmediate(root);
        }

        Debug.Log("StartButtonPrefabBuilder : PFB_StartButton 생성. 씬에 둔 프리팹은 자동 갱신됨");
    }

    // 초록 사각형 + "START" 글자. 레이가 가리키면 Button 기본 색 변화로 밝아짐
    private static Button CreateButton(RectTransform parent)
    {
        GameObject buttonObject = new GameObject("StartButton", typeof(RectTransform));
        RectTransform rect = buttonObject.GetComponent<RectTransform>();
        rect.SetParent(parent, false);
        SetRect(rect, BUTTON_SIZE, BUTTON_POSITION);

        Image image = buttonObject.AddComponent<Image>();
        image.color = BUTTON_COLOR;

        Button button = buttonObject.AddComponent<Button>();
        button.targetGraphic = image;

        TMP_Text label = CreateText("Label", rect, "START", BUTTON_FONT_SIZE, Color.white);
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
