using TMPro;
using UnityEditor;
using UnityEngine;

/// <summary>
/// 3, 2, 1, GO!를 보여 주는 카운트다운 프리팹(PFB_Countdown)을 만든다.
/// 루트: CountdownDisplay / 자식 Canvas: World Space, 가운데 큰 글자 하나.
/// 씬은 만들거나 건드리지 않는다. 씬 배치는 사용자가 직접 한다.
/// 메뉴: Tools > Whack > Build Countdown Prefab
/// </summary>
public static class CountdownPrefabBuilder
{
    private const string PREFAB_FOLDER = "Assets/Prefabs/UI";
    private const string PREFAB_PATH = PREFAB_FOLDER + "/PFB_Countdown.prefab";
    private const string TMP_SETTINGS_RESOURCE = "TMP Settings";

    // 캔버스 1픽셀 = 1mm. HUD·시작 버튼과 같은 비율
    private const float PIXEL_TO_METER = 0.001f;
    private static readonly Vector2 CANVAS_SIZE = new Vector2(600f, 350f);     // 시작 버튼과 같은 크기라 같은 자리에 겹쳐 둠
    private const float COUNT_FONT_SIZE = 250f;                                 // 글자 높이 약 25cm
    private const string PREVIEW_TEXT = "3";                                    // 프리팹을 열었을 때 보이는 글자

    [MenuItem("Tools/Whack/Build Countdown Prefab")]
    public static void Build()
    {
        // TMP 기본 폰트는 TMP Essential Resources를 가져와야 생김
        TMP_Settings settings = Resources.Load<TMP_Settings>(TMP_SETTINGS_RESOURCE);
        if (settings == null || TMP_Settings.defaultFontAsset == null)
        {
            Debug.LogError("CountdownPrefabBuilder : TMP 기본 폰트 없음. TMP Essential Resources 먼저 가져오기");
            return;
        }

        EnsureFolder(PREFAB_FOLDER);

        // 임시 오브젝트는 열린 씬에 생기므로, 중간에 오류가 나도 반드시 지움
        GameObject root = new GameObject("PFB_Countdown");
        try
        {
            GameObject canvasObject = new GameObject("Canvas", typeof(RectTransform));
            RectTransform canvasRect = canvasObject.GetComponent<RectTransform>();
            canvasRect.SetParent(root.transform, false);
            canvasRect.sizeDelta = CANVAS_SIZE;
            canvasRect.localScale = Vector3.one * PIXEL_TO_METER;

            // 누를 게 없어서 레이캐스터는 붙이지 않음
            Canvas canvas = canvasObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;

            TMP_Text countText = CreateCountText(canvasRect);

            CountdownDisplay countdownDisplay = root.AddComponent<CountdownDisplay>();
            SerializedObject serializedDisplay = new SerializedObject(countdownDisplay);
            serializedDisplay.FindProperty("_canvas").objectReferenceValue = canvas;
            serializedDisplay.FindProperty("_countText").objectReferenceValue = countText;
            serializedDisplay.ApplyModifiedPropertiesWithoutUndo();

            PrefabUtility.SaveAsPrefabAsset(root, PREFAB_PATH);
        }
        finally
        {
            Object.DestroyImmediate(root);
        }

        Debug.Log("CountdownPrefabBuilder : PFB_Countdown 생성. 씬에 둔 프리팹은 자동 갱신됨");
    }

    // 캔버스를 꽉 채우는 가운데 정렬 글자. 커졌다 줄어드는 연출이 가운데 기준으로 되게 pivot도 가운데
    private static TMP_Text CreateCountText(RectTransform parent)
    {
        GameObject textObject = new GameObject("CountText", typeof(RectTransform));
        RectTransform rect = textObject.GetComponent<RectTransform>();
        rect.SetParent(parent, false);
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;

        TextMeshProUGUI tmp = textObject.AddComponent<TextMeshProUGUI>();
        tmp.text = PREVIEW_TEXT;
        tmp.fontSize = COUNT_FONT_SIZE;
        tmp.fontStyle = FontStyles.Bold;
        tmp.alignment = TextAlignmentOptions.Center;
        // 커졌을 때 캔버스 밖으로 나가도 줄바꿈·잘림 없이 그대로 보이게 함
        tmp.textWrappingMode = TextWrappingModes.NoWrap;
        tmp.overflowMode = TextOverflowModes.Overflow;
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
