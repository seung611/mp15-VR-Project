using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.XR.Interaction.Toolkit.UI;

/// <summary>
/// 게임 종료 결과 화면 프리팹(PFB_ResultPanel)을 만든다.
/// 루트: ResultPanel / 자식 Canvas: World Space, 제목·점수 4줄·레이로 누르는 RETRY 버튼.
/// 씬은 만들거나 건드리지 않는다. 씬 배치는 사용자가 직접 한다.
/// 메뉴: Tools > Whack > Build Result Panel Prefab
/// </summary>
public static class ResultPanelPrefabBuilder
{
    private const string PREFAB_FOLDER = "Assets/Prefabs/UI";
    private const string PREFAB_PATH = PREFAB_FOLDER + "/PFB_ResultPanel.prefab";
    private const string TMP_SETTINGS_RESOURCE = "TMP Settings";

    // 캔버스 1픽셀 = 1mm. HUD·시작 버튼과 같은 비율
    private const float PIXEL_TO_METER = 0.001f;
    // 캔버스 세로 -310 ~ 310 안에 제목(180~280), 결과 4줄(-105~175), 버튼(-275~-125)이 겹치지 않게 놓음
    private static readonly Vector2 CANVAS_SIZE = new Vector2(600f, 620f);
    private static readonly Vector2 TITLE_SIZE = new Vector2(560f, 100f);
    private static readonly Vector2 LINE_SIZE = new Vector2(560f, 70f);
    private static readonly Vector2 BUTTON_SIZE = new Vector2(400f, 150f);
    private const float TITLE_Y = 230f;
    private const float FIRST_LINE_Y = 140f;
    private const float LINE_SPACING = 70f;
    private const float BUTTON_Y = -200f;
    private const float TITLE_FONT_SIZE = 80f;
    private const float LINE_FONT_SIZE = 60f;
    private const float BUTTON_FONT_SIZE = 80f;

    private static readonly Color BACKGROUND_COLOR = new Color(0f, 0f, 0f, 0.75f);
    private static readonly Color TITLE_COLOR = new Color(1f, 0.8f, 0.1f);
    private static readonly Color BUTTON_COLOR = new Color(0.2f, 0.7f, 0.25f);

    [MenuItem("Tools/Whack/Build Result Panel Prefab")]
    public static void Build()
    {
        // TMP 기본 폰트는 TMP Essential Resources를 가져와야 생김
        TMP_Settings settings = Resources.Load<TMP_Settings>(TMP_SETTINGS_RESOURCE);
        if (settings == null || TMP_Settings.defaultFontAsset == null)
        {
            Debug.LogError("ResultPanelPrefabBuilder : TMP 기본 폰트 없음. TMP Essential Resources 먼저 가져오기");
            return;
        }

        EnsureFolder(PREFAB_FOLDER);

        // 임시 오브젝트는 열린 씬에 생기므로, 중간에 오류가 나도 반드시 지움
        GameObject root = new GameObject("PFB_ResultPanel");
        try
        {
            GameObject canvasObject = new GameObject("Canvas", typeof(RectTransform));
            RectTransform canvasRect = canvasObject.GetComponent<RectTransform>();
            canvasRect.SetParent(root.transform, false);
            canvasRect.sizeDelta = CANVAS_SIZE;
            canvasRect.localScale = Vector3.one * PIXEL_TO_METER;

            Canvas canvas = canvasObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;
            // 컨트롤러 레이가 UI를 맞히려면 일반 GraphicRaycaster 대신 이게 필요함
            canvasObject.AddComponent<TrackedDeviceGraphicRaycaster>();

            // 첫 자식이라 맨 뒤에 그려짐
            CreateBackground(canvasRect);

            TMP_Text title = CreateText("TitleText", canvasRect, "RESULT", TITLE_FONT_SIZE, TITLE_COLOR);
            SetRect(title.rectTransform, TITLE_SIZE, new Vector2(0f, TITLE_Y));

            TMP_Text scoreText = CreateLine("ScoreText", canvasRect, "SCORE 0", 0);
            TMP_Text molesText = CreateLine("MolesText", canvasRect, "MOLES 0", 1);
            TMP_Text bombsText = CreateLine("BombsText", canvasRect, "BOMBS 0", 2);
            TMP_Text bestScoreText = CreateLine("BestScoreText", canvasRect, "BEST 0", 3);

            Button retryButton = CreateButton(canvasRect);

            ResultPanel resultPanel = root.AddComponent<ResultPanel>();
            SerializedObject serializedPanel = new SerializedObject(resultPanel);
            serializedPanel.FindProperty("_canvas").objectReferenceValue = canvas;
            serializedPanel.FindProperty("_scoreText").objectReferenceValue = scoreText;
            serializedPanel.FindProperty("_molesText").objectReferenceValue = molesText;
            serializedPanel.FindProperty("_bombsText").objectReferenceValue = bombsText;
            serializedPanel.FindProperty("_bestScoreText").objectReferenceValue = bestScoreText;
            serializedPanel.FindProperty("_retryButton").objectReferenceValue = retryButton;
            serializedPanel.ApplyModifiedPropertiesWithoutUndo();

            PrefabUtility.SaveAsPrefabAsset(root, PREFAB_PATH);
        }
        finally
        {
            Object.DestroyImmediate(root);
        }

        Debug.Log("ResultPanelPrefabBuilder : PFB_ResultPanel 생성. 씬에 둔 프리팹은 자동 갱신됨");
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

    // 결과 한 줄. index 0이 맨 위
    private static TMP_Text CreateLine(string name, RectTransform parent, string text, int index)
    {
        TMP_Text line = CreateText(name, parent, text, LINE_FONT_SIZE, Color.white);
        SetRect(line.rectTransform, LINE_SIZE, new Vector2(0f, FIRST_LINE_Y - LINE_SPACING * index));
        return line;
    }

    // 초록 사각형 + "RETRY" 글자. 레이가 가리키면 Button 기본 색 변화로 밝아짐
    private static Button CreateButton(RectTransform parent)
    {
        GameObject buttonObject = new GameObject("RetryButton", typeof(RectTransform));
        RectTransform rect = buttonObject.GetComponent<RectTransform>();
        rect.SetParent(parent, false);
        SetRect(rect, BUTTON_SIZE, new Vector2(0f, BUTTON_Y));

        Image image = buttonObject.AddComponent<Image>();
        image.color = BUTTON_COLOR;

        Button button = buttonObject.AddComponent<Button>();
        button.targetGraphic = image;

        TMP_Text label = CreateText("Label", rect, "RETRY", BUTTON_FONT_SIZE, Color.white);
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
