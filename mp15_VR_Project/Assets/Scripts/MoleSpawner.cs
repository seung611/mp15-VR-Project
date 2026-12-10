using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 플레이 중에 빈 구멍을 랜덤으로 골라 두더지 또는 폭탄을 올린다.
/// 구간(경과 시간)별로 나와 있는 시간, 동시에 나오는 수, 폭탄 확률이 달라진다.
/// 값은 전부 인스펙터에서 조정한다.
/// </summary>
public class MoleSpawner : MonoBehaviour
{
    [Serializable]
    public class DifficultyPhase
    {
        public string label = "구간";
        [Tooltip("게임 시작 후 이 시간(초)부터 적용")]
        public float startTime;
        [Tooltip("두더지가 올라와 있는 시간(초)")]
        public float upTime = 1.5f;
        [Tooltip("동시에 나와 있는 최소/최대 수")]
        public int minActive = 1;
        public int maxActive = 1;
        [Range(0f, 1f)] public float bombChance = 0.1f;
        [Tooltip("한 마리 나온 뒤 다음이 나오기까지 대기 시간(초) 범위")]
        public float spawnDelayMin = 0.3f;
        public float spawnDelayMax = 0.7f;
    }

    [SerializeField] Hole[] holes;

    [Header("일반 구간 (startTime 오름차순)")]
    [SerializeField] List<DifficultyPhase> normalPhases = new List<DifficultyPhase>
    {
        new DifficultyPhase { label = "0~20초",  startTime = 0f,  upTime = 1.5f, minActive = 1, maxActive = 1, bombChance = 0.10f, spawnDelayMin = 0.4f, spawnDelayMax = 0.8f },
        new DifficultyPhase { label = "20~50초", startTime = 20f, upTime = 1.0f, minActive = 1, maxActive = 2, bombChance = 0.20f, spawnDelayMin = 0.3f, spawnDelayMax = 0.6f },
    };

    [Header("피버 구간 (GameManager가 피버일 때 사용)")]
    [SerializeField] DifficultyPhase feverPhase = new DifficultyPhase
    {
        label = "피버", upTime = 0.8f, minActive = 3, maxActive = 4, bombChance = 0.15f, spawnDelayMin = 0.1f, spawnDelayMax = 0.25f
    };

    float nextSpawnTime;
    int targetActive = 1;
    DifficultyPhase lastPhase;
    readonly List<Hole> emptyBuffer = new List<Hole>();

    void OnEnable()
    {
        if (GameManager.Instance != null)
            GameManager.Instance.StateChanged += HandleStateChanged;
    }

    void Start()
    {
        // GameManager의 Awake가 늦게 돈 경우를 대비해 한 번 더 연결
        if (GameManager.Instance != null)
        {
            GameManager.Instance.StateChanged -= HandleStateChanged;
            GameManager.Instance.StateChanged += HandleStateChanged;
        }
    }

    void OnDisable()
    {
        if (GameManager.Instance != null)
            GameManager.Instance.StateChanged -= HandleStateChanged;
    }

    void HandleStateChanged(GameState state)
    {
        if (state == GameState.Playing)
        {
            lastPhase = null;
            nextSpawnTime = Time.time; // 시작하자마자 첫 두더지
        }
        else
        {
            HideAll();
        }
    }

    void Update()
    {
        var gm = GameManager.Instance;
        if (gm == null || !gm.IsPlaying) return;

        DifficultyPhase phase = gm.IsFever ? feverPhase : GetNormalPhase(gm.Elapsed);

        // 구간이 바뀌면 목표 동시 수를 새로 뽑고, 피버 진입 시 바로 채우기 시작
        if (phase != lastPhase)
        {
            lastPhase = phase;
            RollTargetActive(phase);
            nextSpawnTime = Mathf.Min(nextSpawnTime, Time.time);
        }

        if (Time.time < nextSpawnTime) return;
        if (CountOccupied() >= targetActive) return;

        if (SpawnOne(phase))
        {
            RollTargetActive(phase);
            nextSpawnTime = Time.time + UnityEngine.Random.Range(phase.spawnDelayMin, phase.spawnDelayMax);
        }
    }

    DifficultyPhase GetNormalPhase(float elapsed)
    {
        DifficultyPhase current = normalPhases.Count > 0 ? normalPhases[0] : feverPhase;
        foreach (var p in normalPhases)
        {
            if (elapsed >= p.startTime) current = p;
        }
        return current;
    }

    void RollTargetActive(DifficultyPhase phase)
    {
        int min = Mathf.Max(1, phase.minActive);
        int max = Mathf.Max(min, phase.maxActive);
        targetActive = UnityEngine.Random.Range(min, max + 1); // int 버전은 max 미포함이라 +1
    }

    int CountOccupied()
    {
        int count = 0;
        foreach (var h in holes)
            if (h != null && h.IsOccupied) count++;
        return count;
    }

    bool SpawnOne(DifficultyPhase phase)
    {
        emptyBuffer.Clear();
        foreach (var h in holes)
            if (h != null && !h.IsOccupied) emptyBuffer.Add(h);

        if (emptyBuffer.Count == 0) return false;

        Hole hole = emptyBuffer[UnityEngine.Random.Range(0, emptyBuffer.Count)];
        bool isBomb = UnityEngine.Random.value < phase.bombChance;
        hole.Spawn(isBomb, phase.upTime);
        return true;
    }

    void HideAll()
    {
        if (holes == null) return;
        foreach (var h in holes)
            if (h != null) h.ForceHide();
    }

    // 인스펙터에서 우클릭 메뉴로 자식 Hole 자동 등록
    [ContextMenu("자식에서 Hole 자동 찾기")]
    void FindHolesInChildren()
    {
        holes = GetComponentsInChildren<Hole>();
    }
}
