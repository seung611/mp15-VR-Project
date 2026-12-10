using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEditor;
using UnityEditor.SceneManagement;

/// <summary>
/// 메뉴 한 번으로 12/11 "때리는 맛" 씬을 만든다. (Tools ▸ Whack ▸ Build InGame Scene)
/// 만드는 것: InGame 씬, 울타리 두른 두더지 판, 구멍(기본 3×3), PFB_Hole, PFB_Hammer(양손),
/// GameManager, MoleSpawner(Holes 자동 연결), Hammer 태그, Fixed Timestep 1/72.
/// 다시 실행하면 씬·프리팹·머티리얼을 덮어쓴다. 만든 뒤에는 사용자가 씬·인스펙터를 최종 확인한다.
/// </summary>
public static class WhackSceneBuilder
{
    // 판 모양 (레퍼런스처럼 6구멍이면 ROWS = 3, COLUMNS = 2)
    private const int ROWS = 3;
    private const int COLUMNS = 3;
    private const float HOLE_SPACING = 0.18f;    // 구멍 간격 (m)
    private const float BOARD_TOP = 0.9f;        // 판 윗면 높이 (m)
    private const float BOARD_DISTANCE = 0.6f;   // 플레이어 앞 거리 (m)
    private const float BOARD_MARGIN = 0.12f;    // 바깥 구멍 중심 ~ 판 가장자리
    private const float BOARD_THICKNESS = 0.3f;

    private const string SCENE_PATH = "Assets/Scenes/InGame.unity";
    private const string PREFAB_FOLDER = "Assets/Prefabs";
    private const string MATERIAL_FOLDER = "Assets/Materials";
    private const string URP_LIT_SHADER = "Universal Render Pipeline/Lit";
    private const string XR_SETUP_PREFAB = "XR Interaction Setup";
    private const string XR_ORIGIN_PREFAB = "XR Origin (XR Rig)";
    private const string LEFT_CONTROLLER = "Left Controller";
    private const string RIGHT_CONTROLLER = "Right Controller";

    [MenuItem("Tools/Whack/Build InGame Scene")]
    private static void Build()
    {
        if (File.Exists(SCENE_PATH)
            && !EditorUtility.DisplayDialog("씬 덮어쓰기", $"{SCENE_PATH} 이 이미 있어요. 새로 만들까요?", "새로 만들기", "취소"))
        {
            return;
        }
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
        {
            return;
        }

        EnsureFolder(PREFAB_FOLDER);
        EnsureFolder(MATERIAL_FOLDER);
        EnsureFolder("Assets/Scenes");
        EnsureTag(Mole.HAMMER_TAG);
        // Quest 3S 72Hz에 맞춰 물리 판정 간격을 줄임 (빠른 스윙 대비)
        Time.fixedDeltaTime = 1f / 72f;

        Material dirt = CreateMaterial("MAT_Dirt", new Color(0.85f, 0.70f, 0.45f));
        Material holeRim = CreateMaterial("MAT_HoleRim", new Color(0.45f, 0.30f, 0.18f));
        Material holeDark = CreateMaterial("MAT_HoleDark", new Color(0.08f, 0.05f, 0.03f));
        Material moleBody = CreateMaterial("MAT_MoleBody", new Color(0.85f, 0.50f, 0.30f));
        Material eye = CreateMaterial("MAT_Eye", new Color(0.05f, 0.05f, 0.05f));
        // 레퍼런스처럼 안전모 색으로 종류 구분: 일반 두더지 노랑, 폭탄 빨강
        Material moleHelmet = CreateMaterial("MAT_MoleHelmet", new Color(1.00f, 0.85f, 0.10f));
        Material bombHelmet = CreateMaterial("MAT_BombHelmet", new Color(0.90f, 0.15f, 0.10f));
        Material wood = CreateMaterial("MAT_Wood", new Color(0.55f, 0.35f, 0.18f));
        Material grass = CreateMaterial("MAT_Grass", new Color(0.45f, 0.75f, 0.30f));
        Material hammerHandle = CreateMaterial("MAT_HammerHandle", new Color(0.60f, 0.40f, 0.20f));
        Material hammerHead = CreateMaterial("MAT_HammerHead", new Color(0.85f, 0.20f, 0.20f));

        GameObject holePrefab = BuildHolePrefab(holeRim, holeDark, moleBody, eye, moleHelmet, bombHelmet);
        GameObject hammerPrefab = BuildHammerPrefab(hammerHandle, hammerHead);

        Scene scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
        // 기본 카메라는 XR 리그의 카메라가 대신하므로 삭제
        Camera defaultCamera = Object.FindFirstObjectByType<Camera>();
        if (defaultCamera != null)
        {
            Object.DestroyImmediate(defaultCamera.gameObject);
        }

        GameObject xrRig = InstantiateXrRig();

        GameObject ground = GameObject.CreatePrimitive(PrimitiveType.Plane);
        ground.name = "Ground";
        ground.transform.localScale = new Vector3(2f, 1f, 2f);
        ground.GetComponent<Renderer>().sharedMaterial = grass;

        GameObject board = BuildBoard(holePrefab, dirt, wood);

        GameObject gameManager = new GameObject("GameManager");
        gameManager.AddComponent<GameManager>();
        Hole[] holes = ConnectSpawner(board);

        int hammerCount = AttachHammers(xrRig, hammerPrefab);

        EditorSceneManager.SaveScene(scene, SCENE_PATH);
        AddToBuildSettings(SCENE_PATH);

        Debug.Log($"WhackSceneBuilder : {SCENE_PATH} 생성 - 구멍 {holes.Length}개, 망치 {hammerCount}개. "
            + "두더지는 1초마다 혼자 올라옴(Test Loop)");
    }

    // ───────────── 판 ─────────────

    private static GameObject BuildBoard(GameObject holePrefab, Material dirt, Material wood)
    {
        float width = (COLUMNS - 1) * HOLE_SPACING + BOARD_MARGIN * 2f;
        float depth = (ROWS - 1) * HOLE_SPACING + BOARD_MARGIN * 2f;

        GameObject board = new GameObject("MoleBoard");
        board.transform.position = new Vector3(0f, 0f, BOARD_DISTANCE);

        // 숨은 두더지가 이 상자 안에 들어가 안 보이게 함
        CreatePart(PrimitiveType.Cube, "BoardMesh", board.transform,
            new Vector3(0f, BOARD_TOP - BOARD_THICKNESS / 2f, 0f),
            new Vector3(width, BOARD_THICKNESS, depth), dirt, true);

        float standHeight = BOARD_TOP - BOARD_THICKNESS;
        CreatePart(PrimitiveType.Cube, "BoardStand", board.transform,
            new Vector3(0f, standHeight / 2f, 0f), new Vector3(width * 0.8f, standHeight, depth * 0.8f), wood, true);

        // 구멍은 MoleBoard의 자식으로 둠 (스케일된 BoardMesh 밑에 두면 두더지까지 찌그러짐)
        int index = 0;
        for (int row = 0; row < ROWS; row++)
        {
            for (int column = 0; column < COLUMNS; column++)
            {
                GameObject hole = (GameObject)PrefabUtility.InstantiatePrefab(holePrefab, board.transform);
                hole.name = $"Hole_{index}";
                index++;
                float x = (column - (COLUMNS - 1) / 2f) * HOLE_SPACING;
                float z = (row - (ROWS - 1) / 2f) * HOLE_SPACING;
                hole.transform.localPosition = new Vector3(x, BOARD_TOP, z);
            }
        }

        BuildFence(board.transform, width, depth, wood);
        return board;
    }

    // 판 둘레 나무 울타리. 플레이어 쪽(앞면)은 비워 둠. 망치에 걸리지 않게 콜라이더 없음
    private static void BuildFence(Transform board, float width, float depth, Material wood)
    {
        const float POST_HEIGHT = 0.14f;
        const float POST_SIZE = 0.025f;
        const float RAIL_SIZE = 0.015f;

        Transform fence = new GameObject("Fence").transform;
        fence.SetParent(board, false);

        float halfWidth = width / 2f;
        float halfDepth = depth / 2f;
        Vector3 postScale = new Vector3(POST_SIZE, POST_HEIGHT, POST_SIZE);
        float postY = BOARD_TOP + POST_HEIGHT / 2f;

        List<Vector3> postPositions = new List<Vector3>
        {
            new Vector3(-halfWidth, postY, halfDepth),
            new Vector3(0f, postY, halfDepth),
            new Vector3(halfWidth, postY, halfDepth),
            new Vector3(-halfWidth, postY, -halfDepth),
            new Vector3(halfWidth, postY, -halfDepth),
            new Vector3(-halfWidth, postY, 0f),
            new Vector3(halfWidth, postY, 0f),
        };
        for (int i = 0; i < postPositions.Count; i++)
        {
            CreatePart(PrimitiveType.Cube, $"Post_{i}", fence, postPositions[i], postScale, wood, false);
        }

        foreach (float railHeight in new[] { 0.05f, 0.11f })
        {
            float railY = BOARD_TOP + railHeight;
            CreatePart(PrimitiveType.Cube, "Rail_Back", fence,
                new Vector3(0f, railY, halfDepth), new Vector3(width, RAIL_SIZE, RAIL_SIZE), wood, false);
            CreatePart(PrimitiveType.Cube, "Rail_Left", fence,
                new Vector3(-halfWidth, railY, 0f), new Vector3(RAIL_SIZE, RAIL_SIZE, depth), wood, false);
            CreatePart(PrimitiveType.Cube, "Rail_Right", fence,
                new Vector3(halfWidth, railY, 0f), new Vector3(RAIL_SIZE, RAIL_SIZE, depth), wood, false);
        }
    }

    private static Hole[] ConnectSpawner(GameObject board)
    {
        MoleSpawner spawner = board.AddComponent<MoleSpawner>();
        Hole[] holes = board.GetComponentsInChildren<Hole>();

        SerializedObject serializedSpawner = new SerializedObject(spawner);
        SerializedProperty holesProperty = serializedSpawner.FindProperty("_holes");
        holesProperty.arraySize = holes.Length;
        for (int i = 0; i < holes.Length; i++)
        {
            holesProperty.GetArrayElementAtIndex(i).objectReferenceValue = holes[i];
        }
        serializedSpawner.ApplyModifiedPropertiesWithoutUndo();
        return holes;
    }

    // ───────────── 구멍 + 두더지 프리팹 ─────────────

    private static GameObject BuildHolePrefab(Material rim, Material dark, Material body, Material eye,
        Material moleHelmet, Material bombHelmet)
    {
        GameObject root = new GameObject("PFB_Hole");

        CreatePart(PrimitiveType.Cylinder, "HoleRim", root.transform,
            new Vector3(0f, 0.004f, 0f), new Vector3(0.15f, 0.004f, 0.15f), rim, false);
        CreatePart(PrimitiveType.Cylinder, "HoleVisual", root.transform,
            new Vector3(0f, 0.009f, 0f), new Vector3(0.115f, 0.002f, 0.115f), dark, false);

        // 두더지 몸통 (Capsule 높이 0.2, 지름 0.1). 시작 위치가 숨은 위치라 판 윗면보다 낮게 둠
        GameObject mole = CreatePart(PrimitiveType.Capsule, "Mole", root.transform,
            new Vector3(0f, -0.12f, 0f), new Vector3(0.1f, 0.1f, 0.1f), body, true);

        GameObject helmet = CreatePart(PrimitiveType.Sphere, "Helmet", mole.transform,
            new Vector3(0f, 0.75f, 0f), new Vector3(1.15f, 0.7f, 1.15f), moleHelmet, false);
        CreatePart(PrimitiveType.Cylinder, "HelmetBrim", mole.transform,
            new Vector3(0f, 0.62f, -0.15f), new Vector3(1.2f, 0.03f, 1.2f), moleHelmet, false);

        // 눈은 플레이어 쪽(-Z)을 보게
        CreatePart(PrimitiveType.Sphere, "EyeL", mole.transform,
            new Vector3(-0.2f, 0.35f, -0.42f), new Vector3(0.18f, 0.18f, 0.18f), eye, false);
        CreatePart(PrimitiveType.Sphere, "EyeR", mole.transform,
            new Vector3(0.2f, 0.35f, -0.42f), new Vector3(0.18f, 0.18f, 0.18f), eye, false);

        // Rigidbody는 Mole의 RequireComponent로 자동 추가됨
        Mole moleComponent = mole.AddComponent<Mole>();
        Rigidbody moleBody = mole.GetComponent<Rigidbody>();
        moleBody.isKinematic = true;
        moleBody.useGravity = false;

        // 안전모 색을 바꿔 두더지/폭탄을 구분하므로 안전모 렌더러를 연결
        SerializedObject serializedMole = new SerializedObject(moleComponent);
        serializedMole.FindProperty("_bodyRenderer").objectReferenceValue = helmet.GetComponent<Renderer>();
        serializedMole.FindProperty("_moleMaterial").objectReferenceValue = moleHelmet;
        serializedMole.FindProperty("_bombMaterial").objectReferenceValue = bombHelmet;
        // 12/11 단독 타격 테스트용. 스포너로 게임을 돌릴 때는 끔
        serializedMole.FindProperty("_isTestLoopEnabled").boolValue = true;
        serializedMole.FindProperty("_testInterval").floatValue = 1f;
        serializedMole.ApplyModifiedPropertiesWithoutUndo();

        root.AddComponent<Hole>();

        GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, $"{PREFAB_FOLDER}/PFB_Hole.prefab");
        Object.DestroyImmediate(root);
        return prefab;
    }

    // ───────────── 망치 프리팹 ─────────────

    private static GameObject BuildHammerPrefab(Material handleMaterial, Material headMaterial)
    {
        GameObject root = new GameObject("PFB_Hammer");
        Rigidbody body = root.AddComponent<Rigidbody>();
        body.isKinematic = true;
        body.useGravity = false;
        body.collisionDetectionMode = CollisionDetectionMode.ContinuousSpeculative;

        // 손잡이: 컨트롤러 앞쪽(+Z)으로 0.2m. 손잡이로는 판정하지 않음
        GameObject handle = CreatePart(PrimitiveType.Cylinder, "Handle", root.transform,
            new Vector3(0f, 0f, 0.1f), new Vector3(0.03f, 0.1f, 0.03f), handleMaterial, false);
        handle.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);

        // 머리: 축이 위아래(Y)라 내려찍을 때 평평한 면이 두더지에 닿음
        GameObject head = CreatePart(PrimitiveType.Cylinder, "Head", root.transform,
            new Vector3(0f, 0f, 0.22f), new Vector3(0.09f, 0.06f, 0.09f), headMaterial, true);
        head.tag = Mole.HAMMER_TAG;
        CapsuleCollider headCollider = head.GetComponent<CapsuleCollider>();
        if (headCollider != null)
        {
            // 빠른 스윙에도 놓치지 않게 보이는 크기보다 1.3배
            headCollider.radius *= 1.3f;
            headCollider.height *= 1.3f;
        }

        GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, $"{PREFAB_FOLDER}/PFB_Hammer.prefab");
        Object.DestroyImmediate(root);
        return prefab;
    }

    private static int AttachHammers(GameObject xrRig, GameObject hammerPrefab)
    {
        if (xrRig == null)
        {
            return 0;
        }

        int count = 0;
        foreach (string controllerName in new[] { LEFT_CONTROLLER, RIGHT_CONTROLLER })
        {
            Transform controller = FindChildRecursive(xrRig.transform, controllerName);
            if (controller == null)
            {
                Debug.LogWarning($"WhackSceneBuilder : '{controllerName}'를 못 찾음. 망치를 직접 넣어야 함");
                continue;
            }

            GameObject hammer = (GameObject)PrefabUtility.InstantiatePrefab(hammerPrefab, controller);
            hammer.transform.localPosition = Vector3.zero;
            hammer.transform.localRotation = Quaternion.identity;
            count++;
        }
        return count;
    }

    // ───────────── XR 리그 ─────────────

    private static GameObject InstantiateXrRig()
    {
        // Starter Assets의 XR Interaction Setup(리그 + Interaction Manager + EventSystem) 우선, 없으면 XR Origin
        string path = FindPrefabPath(XR_SETUP_PREFAB);
        if (path == null)
        {
            path = FindPrefabPath(XR_ORIGIN_PREFAB);
        }
        if (path == null)
        {
            Debug.LogError("WhackSceneBuilder : XR Origin 프리팹 없음. XR Interaction Toolkit Starter Assets 임포트 필요");
            return null;
        }

        GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
        GameObject xrRig = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
        xrRig.transform.position = Vector3.zero;
        return xrRig;
    }

    private static string FindPrefabPath(string prefabName)
    {
        foreach (string guid in AssetDatabase.FindAssets("t:Prefab XR"))
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            if (Path.GetFileNameWithoutExtension(path) == prefabName)
            {
                return path;
            }
        }
        return null;
    }

    // ───────────── 도우미 ─────────────

    private static GameObject CreatePart(PrimitiveType type, string partName, Transform parent, Vector3 position,
        Vector3 scale, Material material, bool hasCollider)
    {
        GameObject part = GameObject.CreatePrimitive(type);
        part.name = partName;
        if (!hasCollider)
        {
            Object.DestroyImmediate(part.GetComponent<Collider>());
        }
        part.transform.SetParent(parent, false);
        part.transform.localPosition = position;
        part.transform.localScale = scale;
        part.GetComponent<Renderer>().sharedMaterial = material;
        return part;
    }

    private static Material CreateMaterial(string materialName, Color color)
    {
        string path = $"{MATERIAL_FOLDER}/{materialName}.mat";
        Material material = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (material == null)
        {
            Shader shader = Shader.Find(URP_LIT_SHADER);
            material = new Material(shader);
            AssetDatabase.CreateAsset(material, path);
        }
        // URP Lit은 _BaseColor, color 프로퍼티도 같은 값을 가리킴
        material.color = color;
        EditorUtility.SetDirty(material);
        return material;
    }

    private static Transform FindChildRecursive(Transform parent, string childName)
    {
        if (parent.name == childName)
        {
            return parent;
        }
        foreach (Transform child in parent)
        {
            Transform found = FindChildRecursive(child, childName);
            if (found != null)
            {
                return found;
            }
        }
        return null;
    }

    private static void EnsureFolder(string folderPath)
    {
        if (AssetDatabase.IsValidFolder(folderPath))
        {
            return;
        }
        string parentFolder = Path.GetDirectoryName(folderPath).Replace('\\', '/');
        AssetDatabase.CreateFolder(parentFolder, Path.GetFileName(folderPath));
    }

    private static void EnsureTag(string tag)
    {
        SerializedObject tagManager = new SerializedObject(
            AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset")[0]);
        SerializedProperty tags = tagManager.FindProperty("tags");
        for (int i = 0; i < tags.arraySize; i++)
        {
            if (tags.GetArrayElementAtIndex(i).stringValue == tag)
            {
                return;
            }
        }
        tags.InsertArrayElementAtIndex(tags.arraySize);
        tags.GetArrayElementAtIndex(tags.arraySize - 1).stringValue = tag;
        tagManager.ApplyModifiedPropertiesWithoutUndo();
    }

    private static void AddToBuildSettings(string scenePath)
    {
        List<EditorBuildSettingsScene> scenes = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
        foreach (EditorBuildSettingsScene buildScene in scenes)
        {
            if (buildScene.path == scenePath)
            {
                return;
            }
        }
        scenes.Insert(0, new EditorBuildSettingsScene(scenePath, true));
        EditorBuildSettings.scenes = scenes.ToArray();
    }
}
