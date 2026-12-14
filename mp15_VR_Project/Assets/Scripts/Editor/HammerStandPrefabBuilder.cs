using UnityEditor;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Interactors;

/// <summary>
/// 플레이어 뒤에 두는 망치 거치대 프리팹을 만든다. 작은 나무 탁자 위에 망치를 눕혀 꽂는 XR Socket Interactor.
/// 플레이어가 뒤돌아 탁자를 보면 망치가 탁자 길이 방향으로 놓여 있고, 손잡이가 오른쪽·머리가 왼쪽에 온다.
/// PFB_Hammer의 콜라이더 크기를 읽어 망치 위치·탁자 높이를 맞추므로 Build Mole Hit Prefabs 다음에 실행한다.
/// 씬은 만들거나 건드리지 않는다. 씬 배치는 사용자가 직접 한다.
/// 메뉴: Tools > Whack > Build Hammer Stand Prefab
/// </summary>
public static class HammerStandPrefabBuilder
{
    private const string HAMMER_PREFAB_PATH = "Assets/Prefabs/PFB_Hammer.prefab";
    private const string STAND_PREFAB_PATH = "Assets/Prefabs/PFB_HammerStand.prefab";
    private const string WOOD_MATERIAL_PATH = "Assets/Materials/MAT_Wood.mat";

    private const float GRIP_HEIGHT = 0.9f;         // 놓인 망치 쥐는 곳 높이(m). 허리 높이 (기획서 6절)
    private const float TABLE_LENGTH = 1.3f;        // 탁자 길이(m). 망치 길이에 여유
    private const float TABLE_DEPTH = 0.45f;        // 탁자 폭(m)
    private const float TABLE_TOP_THICKNESS = 0.04f;    // 상판 두께(m)
    private const float TABLE_LEG_SIZE = 0.06f;     // 다리 굵기(m)
    private const float TABLE_LEG_INSET = 0.05f;    // 상판 모서리에서 다리까지 들어간 거리(m)
    private const float TABLE_GAP = 0.005f;         // 망치 머리와 상판 사이(m). 겹쳐 보이지 않게
    private const float SOCKET_RANGE_WIDTH = 0.25f; // 망치를 손으로 다시 놓을 때 소켓이 알아채는 범위 가로·세로(m)
    private const float SOCKET_RANGE_LENGTH = 0.6f; // 같은 범위의 손잡이 방향 길이(m)
    private const float SOCKET_RANGE_BACK = 0.1f;   // 같은 범위가 쥐는 곳보다 손잡이 끝 쪽으로 나온 길이(m)

    [MenuItem("Tools/Whack/Build Hammer Stand Prefab")]
    public static void Build()
    {
        GameObject hammerPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(HAMMER_PREFAB_PATH);
        if (hammerPrefab == null)
        {
            Debug.LogError("HammerStandPrefabBuilder : PFB_Hammer가 없습니다. Build Mole Hit Prefabs를 먼저 실행해 주세요");
            return;
        }

        // 망치 루트의 막힌 BoxCollider = 머리, CapsuleCollider = 손잡이 (MolePrefabBuilder가 만든 것). 루트 원점 = 쥐는 곳
        BoxCollider headSolid = hammerPrefab.GetComponent<BoxCollider>();
        CapsuleCollider handle = hammerPrefab.GetComponent<CapsuleCollider>();
        if (headSolid == null || handle == null)
        {
            Debug.LogError("HammerStandPrefabBuilder : PFB_Hammer에 머리 BoxCollider나 손잡이 CapsuleCollider가 없습니다");
            return;
        }

        Material wood = AssetDatabase.LoadAssetAtPath<Material>(WOOD_MATERIAL_PATH);
        if (wood == null)
        {
            Debug.LogWarning("HammerStandPrefabBuilder : MAT_Wood가 없어 기본 머티리얼로 만듭니다");
        }

        // 망치 앞뒤(Z) 끝: 손잡이 끝 ~ 머리 끝. 이 가운데가 탁자 가운데에 오게 놓음
        float hammerBack = handle.center.z - handle.height * 0.5f;
        float hammerFront = headSolid.center.z + headSolid.size.z * 0.5f;
        float hammerMiddle = (hammerBack + hammerFront) * 0.5f;
        float headBottom = headSolid.center.y - headSolid.size.y * 0.5f;

        BuildStandPrefab(hammerMiddle, headBottom, wood);
        Debug.Log("HammerStandPrefabBuilder : PFB_HammerStand를 만들었습니다. 씬에 둔 프리팹은 자동으로 갱신됩니다");
    }

    // hammerMiddle, headBottom은 망치 루트(쥐는 곳) 기준 값
    private static void BuildStandPrefab(float hammerMiddle, float headBottom, Material wood)
    {
        // 임시 오브젝트는 열린 씬에 생기므로, 중간에 오류가 나도 반드시 지움
        GameObject root = new GameObject("PFB_HammerStand");
        try
        {
            // 루트 원점 = 바닥, 탁자 가운데. 플레이어는 +Z 쪽에서 -Z를 보고 섬
            // 그 방향에서 오른쪽은 -X이므로, 쥐는 곳을 -X 쪽에 두고 머리가 +X를 보게 90도 돌려 놓음
            GameObject socketObject = new GameObject("Socket");
            socketObject.transform.SetParent(root.transform, false);
            socketObject.transform.localPosition = new Vector3(-hammerMiddle, GRIP_HEIGHT, 0f);

            GameObject attach = new GameObject("AttachPoint");
            attach.transform.SetParent(socketObject.transform, false);
            // 망치 GripPoint를 돌린 만큼 같이 돌려서, 거치대에서는 망치가 세워지지 않고 수평으로 눕게 함
            attach.transform.localRotation = Quaternion.Euler(MolePrefabBuilder.HAMMER_GRIP_ANGLE, 90f, 0f);

            // 손잡이 쪽을 덮는 Trigger. 손으로 손잡이를 여기 가져와 놓으면 꽂힘
            // 손잡이는 쥐는 곳에서 머리 쪽(+X)으로 뻗으므로, 쥐는 곳 조금 뒤(-X)부터 +X로 덮음
            BoxCollider socketRange = socketObject.AddComponent<BoxCollider>();
            socketRange.isTrigger = true;
            socketRange.center = new Vector3(SOCKET_RANGE_LENGTH * 0.5f - SOCKET_RANGE_BACK, 0f, 0f);
            socketRange.size = new Vector3(SOCKET_RANGE_LENGTH, SOCKET_RANGE_WIDTH, SOCKET_RANGE_WIDTH);

            XRSocketInteractor socket = socketObject.AddComponent<XRSocketInteractor>();
            socket.attachTransform = attach.transform;

            // 상판 윗면이 망치 머리 바로 아래에 오게 함
            float tableTop = GRIP_HEIGHT + headBottom - TABLE_GAP;
            BuildTable(root.transform, tableTop, wood);

            HammerStand stand = root.AddComponent<HammerStand>();
            SerializedObject serializedStand = new SerializedObject(stand);
            serializedStand.FindProperty("_socket").objectReferenceValue = socket;
            serializedStand.ApplyModifiedPropertiesWithoutUndo();

            PrefabUtility.SaveAsPrefabAsset(root, STAND_PREFAB_PATH);
        }
        finally
        {
            Object.DestroyImmediate(root);
        }
    }

    // 상판 + 다리 4개. 콜라이더는 남겨서 놓친 망치가 탁자 위에 걸쳐질 수 있게 함
    private static void BuildTable(Transform parent, float topHeight, Material wood)
    {
        GameObject table = new GameObject("Table");
        table.transform.SetParent(parent, false);

        GameObject top = CreateWoodBox("Top", table.transform, wood);
        top.transform.localPosition = new Vector3(0f, topHeight - TABLE_TOP_THICKNESS * 0.5f, 0f);
        top.transform.localScale = new Vector3(TABLE_LENGTH, TABLE_TOP_THICKNESS, TABLE_DEPTH);

        float legHeight = topHeight - TABLE_TOP_THICKNESS;
        float legX = TABLE_LENGTH * 0.5f - TABLE_LEG_INSET;
        float legZ = TABLE_DEPTH * 0.5f - TABLE_LEG_INSET;
        float[] xSigns = { -1f, 1f, -1f, 1f };
        float[] zSigns = { -1f, -1f, 1f, 1f };
        for (int i = 0; i < xSigns.Length; i++)
        {
            GameObject leg = CreateWoodBox($"Leg_{i + 1}", table.transform, wood);
            leg.transform.localPosition = new Vector3(legX * xSigns[i], legHeight * 0.5f, legZ * zSigns[i]);
            leg.transform.localScale = new Vector3(TABLE_LEG_SIZE, legHeight, TABLE_LEG_SIZE);
        }
    }

    private static GameObject CreateWoodBox(string name, Transform parent, Material wood)
    {
        GameObject box = GameObject.CreatePrimitive(PrimitiveType.Cube);
        box.name = name;
        box.transform.SetParent(parent, false);
        if (wood != null)
        {
            box.GetComponent<MeshRenderer>().sharedMaterial = wood;
        }
        return box;
    }
}
