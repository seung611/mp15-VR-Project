using UnityEditor;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Attachment;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

/// <summary>
/// Smack'em Mole·Amusement Mallet·Bomb Ball 모델로 두더지·망치 프리팹과, 두더지 9마리를 놓은 마당 프리팹을 만든다.
/// 마당은 바닥에 놓는 3m 잔디 위에 흙 바닥을 깔고 양옆·뒤로 X자 나무 울타리를 두른다(레퍼런스).
/// 앞쪽 가장자리에 선 플레이어가 손을 뻗어 다 닿게 구멍을 둔다.
/// 두더지 프리팹에는 폭탄 모델도 같이 넣고, Mole이 Show에서 둘 중 하나만 켠다. 망치는 그립으로 집는다.
/// 씬은 만들거나 건드리지 않는다. 씬 배치는 사용자가 직접 한다.
/// 메뉴: Tools > Whack > Build Mole Hit Prefabs
/// </summary>
public static class MolePrefabBuilder
{
    private const string MODEL_FOLDER = "Assets/Imports/Packs/SmackemMole";
    private const string MOLE_MODEL_PATH = MODEL_FOLDER + "/SmackemMole_Mole.fbx";
    private const string MOUND_MODEL_PATH = MODEL_FOLDER + "/SmackemMole_Mound.fbx";
    private const string GROUND_MODEL_PATH = MODEL_FOLDER + "/SmackemMole_Ground.fbx";
    private const string HAMMER_MODEL_PATH = "Assets/Imports/Packs/Amusement_Mallet/FBX/Amusement_Mallet.fbx";
    private const string BOMB_MODEL_PATH = "Assets/Imports/Packs/Ball Pack/Models/Bomb Ball/BombBall.fbx";
    private const string PREFAB_FOLDER = "Assets/Prefabs";
    private const string MOLE_PREFAB_PATH = PREFAB_FOLDER + "/PFB_Mole.prefab";
    private const string HAMMER_PREFAB_PATH = PREFAB_FOLDER + "/PFB_Hammer.prefab";
    private const string BOARD_PREFAB_PATH = PREFAB_FOLDER + "/PFB_MoleBoard.prefab";
    private const string MATERIAL_FOLDER = "Assets/Materials";
    private const string DIRT_MATERIAL_PATH = MATERIAL_FOLDER + "/MAT_Dirt.mat";
    private const string WOOD_MATERIAL_PATH = MATERIAL_FOLDER + "/MAT_Wood.mat";
    private const string URP_LIT_SHADER = "Universal Render Pipeline/Lit";

    private const float MOLE_HEIGHT = 0.4f;         // 두더지 키(m). 레퍼런스처럼 구멍을 거의 채우게
    private const float BOMB_DIAMETER = 0.3f;       // 폭탄 공 지름(m). 두더지 콜라이더 안에 들어가게 조금 작게
    private const float HAMMER_LENGTH = 0.9f;       // 망치 길이(m). 선 채로 손을 뻗어 맨 뒷줄 구멍까지 닿는 길이
    public const float HAMMER_GRIP_ANGLE = 90f;     // 쥘 때 망치를 세우는 각도(도). 손잡이가 주먹 위로 서고 머리 치는 면이 앞을 봄. 거치대 빌더도 씀
    private const float HAMMER_GRIP_OFFSET = 0.06f; // 손잡이 끝에서 이만큼 위를 쥠
    private const float HEAD_RATIO = 0.34f;         // 망치 전체 길이 중 머리가 차지하는 비율 (모델에서 잰 값)
    private const float HEAD_COLLIDER_SCALE = 1.2f; // 빠른 스윙도 잡히게 머리보다 조금 크게
    private const float MOLE_MODEL_YAW = 180f;      // 모델 정면이 플레이어(-Z) 쪽을 보게 돌림
    private const int BOARD_GRID_SIZE = 3;          // 구멍 3×3 (기획서 3절)
    private const float HOLE_SPACING = 0.45f;       // 구멍 사이 간격(m)
    private const float YARD_SIZE = 3f;             // 바깥 잔디 가로·세로(m)
    private const float DIRT_MARGIN = 0.35f;        // 바깥 구멍 중심과 흙 바닥 가장자리 사이(m)
    private const float DIRT_THICKNESS = 0.02f;     // 흙 바닥 두께(m). 잔디 위로 살짝 올라옴
    private const float FENCE_HEIGHT = 0.5f;        // 울타리 높이(m)
    private const float FENCE_GAP = 0.1f;           // 흙 바닥 가장자리와 울타리 사이(m)
    private const float FENCE_POST_SPACING = 0.65f; // X자 기둥 사이 간격(m)
    private const float FENCE_BEAM_THICKNESS = 0.06f;   // 울타리 나무 굵기(m)
    private const float FENCE_CROSS_ANGLE = 25f;    // X자 나무가 세로에서 기운 각도(도)
    private const float GROUND_COLLIDER_THICKNESS = 0.1f;   // 놓친 망치가 떨어지지 않게 받치는 바닥 두께(m)
    private const float PLAYER_STAND_Z = -1.2f;     // 플레이어가 서는 곳(마당 중심 기준 앞쪽). 텔레포트 앵커 위치
    private const float FRONT_ROW_GAP = 0.3f;       // 서는 곳과 앞줄 구멍 사이 거리(m)
    private const float FEVER_LIGHT_HEIGHT = 0.8f;   // 피버 조명 높이(m). 흙 바닥과 두더지를 위에서 비춤

    [MenuItem("Tools/Whack/Build Mole Hit Prefabs")]
    public static void Build()
    {
        GameObject moleModel = AssetDatabase.LoadAssetAtPath<GameObject>(MOLE_MODEL_PATH);
        GameObject moundModel = AssetDatabase.LoadAssetAtPath<GameObject>(MOUND_MODEL_PATH);
        GameObject hammerModel = AssetDatabase.LoadAssetAtPath<GameObject>(HAMMER_MODEL_PATH);
        GameObject bombModel = AssetDatabase.LoadAssetAtPath<GameObject>(BOMB_MODEL_PATH);
        GameObject groundModel = AssetDatabase.LoadAssetAtPath<GameObject>(GROUND_MODEL_PATH);
        if (moleModel == null || moundModel == null || hammerModel == null || bombModel == null
            || groundModel == null)
        {
            Debug.LogError("MolePrefabBuilder : 두더지·망치·폭탄·바닥 FBX가 없습니다. Imports/Packs를 확인해 주세요");
            return;
        }

        EnsureTag(Mole.HAMMER_TAG);
        EnsureFolder(PREFAB_FOLDER);

        BuildMolePrefab(moleModel, moundModel, bombModel);
        BuildHammerPrefab(hammerModel);
        // 마당은 방금 저장한 PFB_Mole을 구멍마다 넣으므로 두더지 프리팹 다음에 만듦
        BuildBoardPrefab(groundModel);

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

            // 맞았을 때 구멍 위 연출. 움직이지 않는 루트에 붙여 두더지가 내려가도 제자리에서 터짐
            HitEffect hitEffect = root.AddComponent<HitEffect>();
            SerializedObject serializedEffect = new SerializedObject(hitEffect);
            serializedEffect.FindProperty("_mole").objectReferenceValue = mole;
            serializedEffect.ApplyModifiedPropertiesWithoutUndo();

            // 맞았을 때 소리. 소리 파일 없이 코드로 만든 파형을 씀
            HitSound hitSound = root.AddComponent<HitSound>();
            SerializedObject serializedSound = new SerializedObject(hitSound);
            serializedSound.FindProperty("_mole").objectReferenceValue = mole;
            serializedSound.ApplyModifiedPropertiesWithoutUndo();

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

            // 잡았을 때 손이 루트 원점(손잡이 아래쪽)을 쥐고, 망치가 진짜 망치처럼 주먹 위로 서게 함
            // 손은 GripPoint에 맞춰지므로 GripPoint를 앞으로 눕힌 만큼 망치는 손 기준으로 위로 섬
            GameObject grip = new GameObject("GripPoint");
            grip.transform.SetParent(root.transform, false);
            grip.transform.localRotation = Quaternion.Euler(HAMMER_GRIP_ANGLE, 0f, 0f);

            Rigidbody rigidbody = root.AddComponent<Rigidbody>();
            rigidbody.mass = 0.5f;
            rigidbody.collisionDetectionMode = CollisionDetectionMode.ContinuousSpeculative;

            // Kinematic: 잡은 동안 손을 그대로 따라가면서도 물리 단계에서 움직여 타격 트리거가 잘 잡힘
            XRGrabInteractable grab = root.AddComponent<XRGrabInteractable>();
            grab.movementType = XRBaseInteractable.MovementType.Kinematic;
            grab.attachTransform = grip.transform;
            grab.throwOnDetach = true;
            // 레이로 멀리서 잡아도 망치가 손으로 날아와 붙게 함 (기본값은 잡은 거리에 떠 있음)
            grab.farAttachMode = InteractableFarAttachMode.Near;

            // 손이 닿을 때·트리거·타격 때 진동과 색 반짝 (Hover·Activate 이벤트)
            HitFeedback feedback = root.AddComponent<HitFeedback>();
            SerializedObject serializedFeedback = new SerializedObject(feedback);
            serializedFeedback.FindProperty("_model").objectReferenceValue = model.transform;
            serializedFeedback.ApplyModifiedPropertiesWithoutUndo();

            PrefabUtility.SaveAsPrefabAsset(root, HAMMER_PREFAB_PATH);
        }
        finally
        {
            Object.DestroyImmediate(root);
        }
    }

    private static void BuildBoardPrefab(GameObject groundModel)
    {
        GameObject molePrefab = AssetDatabase.LoadAssetAtPath<GameObject>(MOLE_PREFAB_PATH);

        // 임시 오브젝트는 열린 씬에 생기므로, 중간에 오류가 나도 반드시 지움
        GameObject root = new GameObject("PFB_MoleBoard");
        try
        {
            float center = (BOARD_GRID_SIZE - 1) * 0.5f;
            // 격자 가운데 줄 위치. 앞줄이 서는 곳에서 FRONT_ROW_GAP만큼 앞에 오게 격자를 앞쪽으로 당김
            float gridCenterZ = PLAYER_STAND_Z + FRONT_ROW_GAP + center * HOLE_SPACING;
            // 흙 바닥 한 변 길이. 구멍 격자에 바깥 여유를 더함
            float dirtSize = (BOARD_GRID_SIZE - 1) * HOLE_SPACING + DIRT_MARGIN * 2f;

            // 루트 원점 = 마당 잔디 가운데(y = 0). 숨은 두더지는 바닥 아래에 있어 위에서 보이지 않음
            BuildGround(groundModel, root.transform);
            BuildDirt(root.transform, gridCenterZ, dirtSize);
            BuildFence(root.transform, gridCenterZ, dirtSize);

            // 구멍마다 PFB_Mole을 프리팹 연결 그대로 넣음. PFB_Mole을 고치면 마당에도 반영됨
            Mole[] moles = new Mole[BOARD_GRID_SIZE * BOARD_GRID_SIZE];
            for (int row = 0; row < BOARD_GRID_SIZE; row++)
            {
                for (int column = 0; column < BOARD_GRID_SIZE; column++)
                {
                    int index = row * BOARD_GRID_SIZE + column;
                    GameObject hole = (GameObject)PrefabUtility.InstantiatePrefab(molePrefab, root.transform);
                    hole.name = $"Hole_{index + 1}";
                    // 1번이 플레이어 기준 가장 먼 줄 왼쪽. 플레이어는 -Z 쪽에 섬
                    hole.transform.localPosition = new Vector3(
                        (column - center) * HOLE_SPACING, 0f, gridCenterZ + (center - row) * HOLE_SPACING);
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

            // 피버 때 켜지는 금색 조명. 구멍 격자 가운데를 둘러싸게 둠
            FeverLight feverLight = root.AddComponent<FeverLight>();
            SerializedObject serializedFever = new SerializedObject(feverLight);
            serializedFever.FindProperty("_center").vector3Value = new Vector3(0f, FEVER_LIGHT_HEIGHT, gridCenterZ);
            serializedFever.ApplyModifiedPropertiesWithoutUndo();

            // 씬에서 텔레포트 앵커를 놓을 자리 표시(빈 오브젝트). 앵커 자체는 씬에서 사용자가 둠
            GameObject standPoint = new GameObject("PlayerStandPoint");
            standPoint.transform.SetParent(root.transform, false);
            standPoint.transform.localPosition = new Vector3(0f, 0f, PLAYER_STAND_Z);

            PrefabUtility.SaveAsPrefabAsset(root, BOARD_PREFAB_PATH);
        }
        finally
        {
            Object.DestroyImmediate(root);
        }
    }

    // 흙바닥 모델을 마당 크기로 늘려 윗면이 y = 0에 오게 깔고, 놓친 망치를 받칠 콜라이더를 둠
    private static void BuildGround(GameObject groundModel, Transform parent)
    {
        // FBX 루트의 회전·크기를 건드리지 않게, 빈 부모를 만들어 그 부모의 크기로 맞춤
        GameObject ground = new GameObject("Ground");
        ground.transform.SetParent(parent, false);
        GameObject model = (GameObject)PrefabUtility.InstantiatePrefab(groundModel, ground.transform);
        model.name = "Model";

        Bounds bounds = GetBounds(model);
        ground.transform.localScale = new Vector3(YARD_SIZE / bounds.size.x, 1f, YARD_SIZE / bounds.size.z);
        bounds = GetBounds(model);
        model.transform.position += new Vector3(-bounds.center.x, -bounds.max.y, -bounds.center.z);

        // 바닥 모델이 늘어나 있어 콜라이더는 크기 1짜리 별도 자식에 둠
        GameObject floorObject = new GameObject("GroundCollider");
        floorObject.transform.SetParent(parent, false);
        BoxCollider floor = floorObject.AddComponent<BoxCollider>();
        floor.center = new Vector3(0f, -GROUND_COLLIDER_THICKNESS * 0.5f, 0f);
        floor.size = new Vector3(YARD_SIZE, GROUND_COLLIDER_THICKNESS, YARD_SIZE);
    }

    // 구멍들 아래에 흙 색 판을 깖. 윗면이 잔디보다 살짝 위(y = DIRT_THICKNESS)
    private static void BuildDirt(Transform parent, float centerZ, float size)
    {
        Material dirtMaterial = GetOrCreateMaterial(DIRT_MATERIAL_PATH, new Color(0.82f, 0.62f, 0.38f));
        GameObject dirt = CreateBox("Dirt", parent, dirtMaterial);
        dirt.transform.localPosition = new Vector3(0f, DIRT_THICKNESS * 0.5f, centerZ);
        dirt.transform.localScale = new Vector3(size, DIRT_THICKNESS, size);
    }

    // 흙 바닥 양옆과 뒤에 X자 나무 울타리를 세움. 앞쪽은 플레이어가 서는 곳이라 비움
    private static void BuildFence(Transform parent, float centerZ, float dirtSize)
    {
        Material wood = GetOrCreateMaterial(WOOD_MATERIAL_PATH, new Color(0.45f, 0.26f, 0.13f));
        GameObject fence = new GameObject("Fence");
        fence.transform.SetParent(parent, false);

        float half = dirtSize * 0.5f + FENCE_GAP;
        // 옆 울타리는 Z 방향, 뒤 울타리는 X 방향으로 이어짐
        BuildFenceSide("Left", fence.transform, wood, new Vector3(-half, 0f, centerZ), Vector3.forward, half * 2f);
        BuildFenceSide("Right", fence.transform, wood, new Vector3(half, 0f, centerZ), Vector3.forward, half * 2f);
        BuildFenceSide("Back", fence.transform, wood, new Vector3(0f, 0f, centerZ + half), Vector3.right, half * 2f);
    }

    // 한 변: 위쪽 가로대 하나와, 일정 간격의 X자 기둥
    private static void BuildFenceSide(string name, Transform parent, Material wood, Vector3 middle,
        Vector3 direction, float length)
    {
        GameObject side = new GameObject(name);
        side.transform.SetParent(parent, false);
        side.transform.localPosition = middle;
        // 로컬 +Z가 울타리가 이어지는 방향이 되게 돌림
        side.transform.localRotation = Quaternion.LookRotation(direction, Vector3.up);

        GameObject rail = CreateBox("Rail", side.transform, wood);
        rail.transform.localPosition = new Vector3(0f, FENCE_HEIGHT, 0f);
        rail.transform.localScale = new Vector3(FENCE_BEAM_THICKNESS, FENCE_BEAM_THICKNESS, length);

        int postCount = Mathf.Max(2, Mathf.RoundToInt(length / FENCE_POST_SPACING) + 1);
        // X자 나무 하나의 길이. 기운 상태로 바닥에서 가로대까지 닿게
        float beamLength = FENCE_HEIGHT / Mathf.Cos(FENCE_CROSS_ANGLE * Mathf.Deg2Rad);
        for (int i = 0; i < postCount; i++)
        {
            float z = Mathf.Lerp(-length * 0.5f, length * 0.5f, i / (float)(postCount - 1));
            for (int lean = -1; lean <= 1; lean += 2)
            {
                GameObject beam = CreateBox($"Cross_{i + 1}", side.transform, wood);
                beam.transform.localPosition = new Vector3(0f, FENCE_HEIGHT * 0.5f, z);
                beam.transform.localRotation = Quaternion.Euler(FENCE_CROSS_ANGLE * lean, 0f, 0f);
                beam.transform.localScale = new Vector3(FENCE_BEAM_THICKNESS, beamLength, FENCE_BEAM_THICKNESS);
            }
        }
    }

    // 콜라이더 없는 상자. 망치가 울타리·흙 바닥에 걸리지 않게 함(바닥 받침은 GroundCollider가 맡음)
    private static GameObject CreateBox(string name, Transform parent, Material material)
    {
        GameObject box = GameObject.CreatePrimitive(PrimitiveType.Cube);
        box.name = name;
        box.transform.SetParent(parent, false);
        Object.DestroyImmediate(box.GetComponent<BoxCollider>());
        box.GetComponent<MeshRenderer>().sharedMaterial = material;
        return box;
    }

    // URP Lit 단색 머티리얼을 만들거나, 이미 있으면 색만 맞춰서 씀
    private static Material GetOrCreateMaterial(string path, Color color)
    {
        Material material = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (material == null)
        {
            EnsureFolder(MATERIAL_FOLDER);
            material = new Material(Shader.Find(URP_LIT_SHADER));
            AssetDatabase.CreateAsset(material, path);
        }
        material.SetColor("_BaseColor", color);
        EditorUtility.SetDirty(material);
        return material;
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
