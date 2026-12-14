using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 점수·남은 시간·피버를 보여 주는 World Space HUD 프리팹(PFB_HUD)을 만든다.
/// 좌상단 SCORE 패널, 상단 가운데 TIME 패널, 그 아래 FEVER x2 글자(처음엔 꺼짐).
/// 씬은 만들거나 건드리지 않는다. 씬 배치는 사용자가 직접 한다.
/// 메뉴: Tools > Whack > Build HUD Prefab
/// </summary>
public static class HUDPrefabBuilder
{
    private const string PREFAB_FOLDER = "Assets/Prefabs/UI";
    private const string HUD_PREFAB_PATH = PREFAB_FOLDER + "/PFB_HUD.prefab";
    private const string TMP_SETTINGS_RESOURCE = "TMP Settings";

    // 캔버스 1픽셀 = 1mm. 1000×400픽셀이면 가로 1m, 세로 0.4m
    private const float PIXEL_TO_METER = 0.001f;
    private static readonly Vector2 CANVAS_SIZE = new Vector2(1000f, 400f);
    private static readonly Vector2 PANEL_SIZE = new Vector2(280f, 150f);
    private const float PANEL_MARGIN = 20f;          // 캔버스 가장자리와 패널 사이(픽셀)
    private const float LABEL_FONT_SIZE = 40f;
    private const float VALUE_FONT_SIZE = 80f;
    private const float FEVER_FONT_SIZE = 90f;

    private static readonly Color PANEL_COLOR = new Color(0f, 0f, 0f, 0.6f);
    private static readonly Color FEVER_COLOR = new Color(1f, 0.8f, 0.1f);   // 기획서 6절 피버 연출이 금색이라 맞춤

    [MenuItem("Tools/Whack/Build HUD Prefab")]
    public static void Build()
    {
        // TMP 기본 폰트는 TMP Essential Resources를 가져와야 생김
        TMP_Settings settings = Resources.Load<TMP_Settings>(TMP_SETTINGS_RESOURCE);
        if (settings == null || TMP_Settings.defaultFontAsset == null)
        {
            Debug.LogError("HUDPrefabBuilder : TMP 기본 폰트 없음. Import TMP Essential Resources 먼저 실행");
            return;
        }

        EnsureFolder(PREFAB_FOLDER);

        // 임시 오브젝트는 열린 씬에 생기므로, 중간에 오류가 나도 반드시 지움
        GameObject root = new GameObject("PFB_HUD", typeof(RectTransform));
        try
        {
            Canvas canvas = root.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;
            // 눌러서 쓰는 UI가 아니라 GraphicRaycaster는 붙이지 않음

            RectTransform rootRect = root.GetComponent<RectTransform>();
            rootRect.sizeDelta = CANVAS_SIZE;
            rootRect.localScale = Vector3.one * PIXEL_TO_METER;

            // 좌상단
            RectTransform scorePanel = CreatePanel("ScorePanel", rootRect, new Vector2(0f, 1f),
                new Vector2(PANEL_MARGIN, -PANEL_MARGIN));
            CreateText("ScoreLabel", scorePanel, "SCORE", LABEL_FONT_SIZE, Color.white, 0.65f, 1f);
            TMP_Text scoreValue = CreateText("ScoreValue", scorePanel, "0", VALUE_FONT_SIZE, Color.white, 0f, 0.7f);

            // 상단 가운데
            RectTransform timePanel = CreatePanel("TimePanel", rootRect, new Vector2(0.5f, 1f),
                new Vector2(0f, -PANEL_MARGIN));
            CreateText("TimeLabel", timePanel, "TIME", LABEL_FONT_SIZE, Color.white, 0.65f, 1f);
            TMP_Text timeValue = CreateText("TimeValue", timePanel, "01:00", VALUE_FONT_SIZE, Color.white, 0f, 0.7f);

            // TIME 패널 바로 아래, 피버 때만 켜짐
            TMP_Text feverText = CreateText("FeverText", rootRect, "FEVER x2", FEVER_FONT_SIZE, FEVER_COLOR, 0f, 1f);
            RectTransform feverRect = feverText.rectTransform;
            feverRect.anchorMin = new Vector2(0.5f, 1f);
            feverRect.anchorMax = new Vector2(0.5f, 1f);
            feverRect.pivot = new Vector2(0.5f, 1f);
            feverRect.sizeDelta = new Vector2(CANVAS_SIZE.x * 0.6f, FEVER_FONT_SIZE * 1.3f);
            feverRect.anchoredPosition = new Vector2(0f, -(PANEL_MARGIN * 2f + PANEL_SIZE.y));
            feverText.gameObject.SetActive(false);

            GameHUD hud = root.AddComponent<GameHUD>();
            SerializedObject serializedHud = new SerializedObject(hud);
            serializedHud.FindProperty("_scoreText").objectReferenceValue = scoreValue;
            serializedHud.FindProperty("_timeText").objectReferenceValue = timeValue;
            serializedHud.FindProperty("_feverDisplay").objectReferenceValue = feverText.gameObject;
            serializedHud.ApplyModifiedPropertiesWithoutUndo();

            // 폭탄을 맞히면 눈앞이 빨갛게 깜빡임. 빨간 판은 플레이 중 카메라 앞에 코드로 만듦
            root.AddComponent<ScreenFlash>();

            PrefabUtility.SaveAsPrefabAsset(root, HUD_PREFAB_PATH);
        }
        finally
        {
            Object.DestroyImmediate(root);
        }

        Debug.Log("HUDPrefabBuilder : PFB_HUD를 만들었습니다. 씬에 둔 프리팹은 자동으로 갱신됩니다");
    }

    // 반투명 검은 사각형. anchor는 캔버스의 어느 모서리에 붙일지
    private static RectTransform CreatePanel(string name, RectTransform parent, Vector2 anchor, Vector2 position)
    {
        GameObject panel = new GameObject(name, typeof(RectTransform));
        RectTransform rect = panel.GetComponent<RectTransform>();
        rect.SetParent(parent, false);
        rect.anchorMin = anchor;
        rect.anchorMax = anchor;
        rect.pivot = anchor;
        rect.sizeDelta = PANEL_SIZE;
        rect.anchoredPosition = position;

        Image image = panel.AddComponent<Image>();
        image.color = PANEL_COLOR;
        image.raycastTarget = false;
        return rect;
    }

    // 부모의 세로 bottom~top 비율 구간을 꽉 채우는 가운데 정렬 글자
    private static TMP_Text CreateText(string name, RectTransform parent, string text, float fontSize, Color color,
        float bottom, float top)
    {
        GameObject textObject = new GameObject(name, typeof(RectTransform));
        RectTransform rect = textObject.GetComponent<RectTransform>();
        rect.SetParent(parent, false);
        rect.anchorMin = new Vector2(0f, bottom);
        rect.anchorMax = new Vector2(1f, top);
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;

        TextMeshProUGUI tmp = textObject.AddComponent<TextMeshProUGUI>();
        tmp.text = text;
        tmp.fontSize = fontSize;
        tmp.fontStyle = FontStyles.Bold;
        tmp.color = color;
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.raycastTarget = false;
        return tmp;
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
