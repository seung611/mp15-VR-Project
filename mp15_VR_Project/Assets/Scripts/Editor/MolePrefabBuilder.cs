using UnityEditor;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

/// <summary>
/// Smack'em Mole·Amusement Mallet·Bomb Ball 모델로 두더지·망치 프리팹과, 두더지 9마리를 놓은 판 프리팹을 만든다.
/// 두더지 프리팹에는 폭탄 모델도 같이 넣고, Mole이 Show에서 둘 중 하나만 켠다. 망치는 그립으로 집는다.
/// 씬은 만들거나 건드리지 않는다. 씬 배치는 사용자가 직접 한다.
/// 메뉴: Tools > Whack > Build Mole Hit Prefabs
/// </summary>
public static class MolePrefabBuilder
{
    private const string MODEL_FOLDER = "Assets/Imports/Packs/SmackemMole";
    private const string MOLE_MODEL_PATH = MODEL_FOLDER + "/SmackemMole_Mole.fbx";
    private const string MOUND_MODEL_PATH = MODEL_FOLDER + "/SmackemMole_Mound.fbx";
    private const string HAMMER_MODEL_PATH = "Assets/Imports/Packs/Amusement_Mallet/FBX/Amusement_Mallet.fbx";
    private const string BOMB_MODEL_PATH = "Assets/Imports/Packs/Ball Pack/Models/Bomb Ball/BombBall.fbx";
    private const string PREFAB_FOLDER = "Assets/Prefabs";
    private const string MOLE_PREFAB_PATH = PREFAB_FOLDER + "/PFB_Mole.prefab";
    private const string HAMMER_PREFAB_PATH = PREFAB_FOLDER + "/PFB_Hammer.prefab";
    private const string BOARD_PREFAB_PATH = PREFAB_FOLDER + "/PFB_MoleBoard.prefab";

    private const float MOLE_HEIGHT = 0.18f;        // 두더지 키(m)
    private const float BOMB_DIAMETER = 0.14f;      // 폭탄 공 지름(m). 두더지 콜라이더 안에 들어가게 조금 작게
    private const float HAMMER_LENGTH = 0.45f;      // 망치 길이(m)
    private const float HAMMER_GRIP_OFFSET = 0.06f; // 손잡이 끝에서 이만큼 위를 쥠
    private const float HEAD_RATIO = 0.34f;         // 망치 전체 길이 중 머리가 차지하는 비율 (모델에서 잰 값)
    private const float HEAD_COLLIDER_SCALE = 1.2f; // 빠른 스윙도 잡히게 머리보다 조금 크게
    private const float MOLE_MODEL_YAW = 180f;      // 모델 정면이 플레이어(-Z) 쪽을 보게 돌림
    private const int BOARD_GRID_SIZE = 3;          // 구멍 3×3 (기획서 3절)
    private const float HOLE_SPACING = 0.3f;        // 구멍 사이 간격(m)
    private const float BOARD_MARGIN = 0.05f;       // 바깥 구멍과 판 가장자리 사이 여유(m)
    private const float BOARD_THICKNESS = 0.25f;    // 숨은 두더지(약 0.19m 아래)가 판 안에 완전히 가려지는 두께(m)

    [MenuItem("Tools/Whack/Build Mole Hit Prefabs")]
    public static void Build()
    {
        GameObject moleModel = AssetDatabase.LoadAssetAtPath<GameObject>(MOLE_MODEL_PATH);
        GameObject moundModel = AssetDatabase.LoadAssetAtPath<GameObject>(MOUND_MODEL_PATH);
        GameObject hammerModel = AssetDatabase.LoadAssetAtPath<GameObject>(HAMMER_MODEL_PATH);
        GameObject bombModel = AssetDatabase.LoadAssetAtPath<GameObject>(BOMB_MODEL_PATH);
        if (moleModel == null || moundModel == null || hammerModel == null || bombModel == null)
        {
            Debug.LogError("MolePrefabBuilder : 두더지·망치·폭탄 FBX가 없습니다. Imports/Packs를 확인해 주세요");
            return;
        }

        EnsureTag(Mole.HAMMER_TAG);
        EnsureFolder(PREFAB_FOLDER);

        BuildMolePrefab(moleModel, moundModel, bombModel);
        BuildHammerPrefab(hammerModel);
        // 판은 방금 저장한 PFB_Mole을 구멍마다 넣으므로 두더지 프리팹 다음에 만듦
        BuildBoardPrefab();

        Debug.Log("MolePrefabBuilder : 프리팹 3개를 만들었습니다. 씬에 둔 프리팹은 자동으로 갱신됩니다");
    }

    private static void BuildMolePrefab(GameObject moleModel, GameObject moundModel, GameObject bombModel)
    {
        // 임시 오브젝트는 열린 씬에 생기므로, 중간에 오류가 나도 반드시 지움
        GameObject root = new GameObject("PFB_Mole");
        try
        {
            GameObject mound = (GameObject)PrefabUtility.InstantiatePrefab(moundModel, root.transform);
            mound.name = "Mound";

            // Body가 위아래로 움직이고, 모델은 그 자식이라 같이 움직임
            GameObject body = new GameObject("Body");
            body.transform.SetParent(root.transform, false);

            GameObject model = (GameObject)PrefabUtility.InstantiatePrefab(moleModel, body.transform);
            model.name = "Model";
            model.transform.localRotation = Quaternion.Euler(0f, MOLE_MODEL_YAW, 0f);

            // 원본 크기가 커서(키 약 3m) 정해 둔 키에 맞게 줄임. 흙더미도 같은 비율
            float scale = MOLE_HEIGHT / GetBounds(model).size.y;
            // FBX 루트에 원래 붙어 있는 크기(예: 100배)를 지우지 않게 곱해서 줄임
            model.transform.localScale *= scale;
            mound.transform.localScale *= scale;

            Bounds moleBounds = GetBounds(model);
            CapsuleCollider capsule = body.AddComponent<CapsuleCollider>();
            capsule.center = body.transform.InverseTransformPoint(moleBounds.center);
            capsule.height = moleBounds.size.y;
            capsule.radius = Mathf.Max(moleBounds.size.x, moleBounds.size.z) * 0.5f;

            Rigidbody rigidbody = body.AddComponent<Rigidbody>();
            rigidbody.isKinematic = true;
            rigidbody.useGravity = false;

            GameObject bomb = BuildBombModel(bombModel, body.transform, moleBounds);
            Bounds bombBounds = GetBounds(bomb);

            Mole mole = body.AddComponent<Mole>();
            SerializedObject serializedMole = new SerializedObject(mole);
            // 두더지와 폭탄(심지 포함) 중 더 높은 꼭대기가 흙더미 아래로 완전히 숨을 만큼 내려감
            float topHeight = Mathf.Max(moleBounds.max.y, bombBounds.max.y);
            serializedMole.FindProperty("_riseHeight").floatValue = topHeight + 0.01f;
            serializedMole.FindProperty("_moleModel").objectReferenceValue = model;
            serializedMole.FindProperty("_bombModel").objectReferenceValue = bomb;
            serializedMole.ApplyModifiedPropertiesWithoutUndo();

            // 처음엔 두더지 모습. 폭탄 모델은 Show(isBomb: true)일 때만 켜짐
            bomb.SetActive(false);

            PrefabUtility.SaveAsPrefabAsset(root, MOLE_PREFAB_PATH);
        }
        finally
        {
            Object.DestroyImmediate(root);
        }
    }

    // 폭탄 모델을 두더지와 같은 Body 아래에 두고, 바닥과 가운데를 두더지에 맞춤
    // 재질은 FBX에 연결된 Ball Pack 원본 머티리얼을 그대로 씀(URP 변환은 Imports 안에서 함)
    private static GameObject BuildBombModel(GameObject bombModel, Transform body, Bounds moleBounds)
    {
        GameObject bomb = (GameObject)PrefabUtility.InstantiatePrefab(bombModel, body);
        bomb.name = "BombModel";

        // 심지 때문에 세로가 더 길어서, 가로 폭을 공 지름으로 보고 줄임
        // FBX 루트에 원래 붙어 있는 크기를 지우지 않게 곱해서 줄임
        Bounds originalBounds = GetBounds(bomb);
        float width = Mathf.Max(originalBounds.size.x, originalBounds.size.z);
        bomb.transform.localScale *= BOMB_DIAMETER / width;

        Bounds scaledBounds = GetBounds(bomb);
        Vector3 offset = new Vector3(
            moleBounds.center.x - scaledBounds.center.x,
            moleBounds.min.y - scaledBounds.min.y,
            moleBounds.center.z - scaledBounds.center.z);
        bomb.transform.position += offset;

        return bomb;
    }

    private static void BuildHammerPrefab(GameObject hammerModel)
    {
        // 임시 오브젝트는 열린 씬에 생기므로, 중간에 오류가 나도 반드시 지움
        GameObject root = new GameObject("PFB_Hammer");
        try
        {
            GameObject model = (GameObject)PrefabUtility.InstantiatePrefab(hammerModel, root.transform);
            model.name = "Model";

            // 모델 원점이 손잡이 끝이라 가장 긴 축의 반대쪽 끝이 머리. 그 방향이 루트 앞(+Z)을 보게 돌림
            // FBX 루트에 원래 붙어 있는 회전(예: -90도)을 지우지 않게 곱해서 돌림
            Bounds modelBounds = GetBounds(model);
            Vector3 headDirection = GetLongestAxis(modelBounds);
            float scale = HAMMER_LENGTH / GetLongestSide(modelBounds);
            Quaternion headToForward = Quaternion.FromToRotation(headDirection, Vector3.forward);
            model.transform.localRotation = headToForward * model.transform.localRotation;

            // 머리 통이 위아래(Y)로 서야 내려칠 때 통의 둥근 면으로 맞음. 옆(X)으로 누워 있으면 Z축으로 90도 돌림
            Bounds rotatedBounds = GetBounds(model);
            if (rotatedBounds.size.x > rotatedBounds.size.y)
            {
                model.transform.localRotation = Quaternion.Euler(0f, 0f, 90f) * model.transform.localRotation;
            }

            // 루트 원점 = 쥐는 위치. 손잡이 끝은 그보다 HAMMER_GRIP_OFFSET만큼 뒤
            // FBX 루트에 원래 붙어 있는 크기(예: 100배)를 지우지 않게 곱해서 줄임
            model.transform.localScale *= scale;
            model.transform.localPosition = new Vector3(0f, 0f, -HAMMER_GRIP_OFFSET);

            Bounds hammerBounds = GetBounds(model);
            float headLength = hammerBounds.size.z * HEAD_RATIO;
            Vector3 headCenter = new Vector3(hammerBounds.center.x, hammerBounds.center.y,
                hammerBounds.max.z - headLength * 0.5f);
            Vector3 headSize = new Vector3(hammerBounds.size.x, hammerBounds.size.y, headLength);

            // 타격 판정: 망치 머리에만 트리거를 둠. 손잡이로 친 건 점수 X
            GameObject head = new GameObject("Head");
            head.transform.SetParent(root.transform, false);
            head.tag = Mole.HAMMER_TAG;
            BoxCollider headTrigger = head.AddComponent<BoxCollider>();
            headTrigger.isTrigger = true;
            headTrigger.center = headCenter;
            headTrigger.size = headSize * HEAD_COLLIDER_SCALE;

            // 받침대 위에 놓이고 손으로 집을 수 있게 하는 실제 몸체 콜라이더 (머리, 손잡이)
            BoxCollider headSolid = root.AddComponent<BoxCollider>();
            headSolid.center = headCenter;
            headSolid.size = headSize;

            CapsuleCollider handle = root.AddComponent<CapsuleCollider>();
            handle.direction = 2;   // Z축 방향
            handle.radius = HAMMER_LENGTH * 0.04f;
            handle.height = hammerBounds.size.z - headLength;
            handle.center = new Vector3(0f, 0f, hammerBounds.min.z + handle.height * 0.5f);

            // 잡았을 때 손이 루트 원점(손잡이 아래쪽)을 쥐고 망치 머리가 앞을 보게 함
            GameObject grip = new GameObject("GripPoint");
            grip.transform.SetParent(root.transform, false);

            Rigidbody rigidbody = root.AddComponent<Rigidbody>();
            rigidbody.mass = 0.5f;
            rigidbody.collisionDetectionMode = CollisionDetectionMode.ContinuousSpeculative;

            // Kinematic: 잡은 동안 손을 그대로 따라가면서도 물리 단계에서 움직여 타격 트리거가 잘 잡힘
            XRGrabInteractable grab = root.AddComponent<XRGrabInteractable>();
            grab.movementType = XRBaseInteractable.MovementType.Kinematic;
            grab.attachTransform = grip.transform;
            grab.throwOnDetach = true;

            PrefabUtility.SaveAsPrefabAsset(root, HAMMER_PREFAB_PATH);
        }
        finally
        {
            Object.DestroyImmediate(root);
        }
    }

    private static void BuildBoardPrefab()
    {
        GameObject molePrefab = AssetDatabase.LoadAssetAtPath<GameObject>(MOLE_PREFAB_PATH);

        // 임시 오브젝트는 열린 씬에 생기므로, 중간에 오류가 나도 반드시 지움
        GameObject root = new GameObject("PFB_MoleBoard");
        try
        {
            // 판 윗면이 루트 원점(y = 0)에 오게 둠. 숨은 두더지는 판 안에 들어가 보이지 않음
            float boardSize = HOLE_SPACING * BOARD_GRID_SIZE + BOARD_MARGIN * 2f;
            GameObject board = GameObject.CreatePrimitive(PrimitiveType.Cube);
            board.name = "Board";
            board.transform.SetParent(root.transform, false);
            board.transform.localPosition = new Vector3(0f, -BOARD_THICKNESS * 0.5f, 0f);
            board.transform.localScale = new Vector3(boardSize, BOARD_THICKNESS, boardSize);

            // 구멍마다 PFB_Mole을 프리팹 연결 그대로 넣음. PFB_Mole을 고치면 판에도 반영됨
            Mole[] moles = new Mole[BOARD_GRID_SIZE * BOARD_GRID_SIZE];
            float center = (BOARD_GRID_SIZE - 1) * 0.5f;
            for (int row = 0; row < BOARD_GRID_SIZE; row++)
            {
                for (int column = 0; column < BOARD_GRID_SIZE; column++)
                {
                    int index = row * BOARD_GRID_SIZE + column;
                    GameObject hole = (GameObject)PrefabUtility.InstantiatePrefab(molePrefab, root.transform);
                    hole.name = $"Hole_{index + 1}";
                    // 1번이 플레이어 기준 가장 먼 줄 왼쪽. 플레이어는 -Z 쪽에 섬
                    hole.transform.localPosition = new Vector3(
                        (column - center) * HOLE_SPACING, 0f, (center - row) * HOLE_SPACING);
                    moles[index] = hole.GetComponentInChildren<Mole>();
                }
            }

            MoleSpawner spawner = root.AddComponent<MoleSpawner>();
            SerializedObject serializedSpawner = new SerializedObject(spawner);
            SerializedProperty moleArray = serializedSpawner.FindProperty("_moles");
            moleArray.arraySize = moles.Length;
            for (int i = 0; i < moles.Length; i++)
            {
                moleArray.GetArrayElementAtIndex(i).objectReferenceValue = moles[i];
            }
            serializedSpawner.ApplyModifiedPropertiesWithoutUndo();

            PrefabUtility.SaveAsPrefabAsset(root, BOARD_PREFAB_PATH);
        }
        finally
        {
            Object.DestroyImmediate(root);
        }
    }

    // 메시와 스킨 메시의 원래 크기를 월드 좌표 상자로 모음 (Renderer.bounds는 에디터에서 늦게 갱신될 수 있음)
    private static Bounds GetBounds(GameObject root)
    {
        bool hasBounds = false;
        Bounds result = new Bounds(root.transform.position, Vector3.zero);

        foreach (MeshFilter meshFilter in root.GetComponentsInChildren<MeshFilter>())
        {
            if (meshFilter.sharedMesh == null)
            {
                continue;
            }
            Encapsulate(ref result, ref hasBounds, meshFilter.transform, meshFilter.sharedMesh.bounds);
        }
        foreach (SkinnedMeshRenderer skinned in root.GetComponentsInChildren<SkinnedMeshRenderer>())
        {
            if (skinned.sharedMesh == null)
            {
                continue;
            }
            Encapsulate(ref result, ref hasBounds, skinned.transform, skinned.sharedMesh.bounds);
        }
        return result;
    }

    private static void Encapsulate(ref Bounds result, ref bool hasBounds, Transform owner, Bounds localBounds)
    {
        for (int i = 0; i < 8; i++)
        {
            Vector3 corner = new Vector3(
                (i & 1) == 0 ? localBounds.min.x : localBounds.max.x,
                (i & 2) == 0 ? localBounds.min.y : localBounds.max.y,
                (i & 4) == 0 ? localBounds.min.z : localBounds.max.z);
            Vector3 worldCorner = owner.TransformPoint(corner);
            if (!hasBounds)
            {
                result = new Bounds(worldCorner, Vector3.zero);
                hasBounds = true;
            }
            else
            {
                result.Encapsulate(worldCorner);
            }
        }
    }

    private static float GetLongestSide(Bounds bounds)
    {
        return Mathf.Max(bounds.size.x, Mathf.Max(bounds.size.y, bounds.size.z));
    }

    // 원점에서 상자 중심 쪽으로, 가장 긴 축 방향
    private static Vector3 GetLongestAxis(Bounds bounds)
    {
        Vector3 size = bounds.size;
        if (size.x >= size.y && size.x >= size.z)
        {
            return bounds.center.x >= 0f ? Vector3.right : Vector3.left;
        }
        if (size.y >= size.z)
        {
            return bounds.center.y >= 0f ? Vector3.up : Vector3.down;
        }
        return bounds.center.z >= 0f ? Vector3.forward : Vector3.back;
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

    private static void EnsureTag(string tag)
    {
        Object tagManagerAsset = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset")[0];
        SerializedObject tagManager = new SerializedObject(tagManagerAsset);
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
}
