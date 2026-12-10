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
    [SerializeField] private Hole[] _holes;

    [Header("일반 구간 (startTime 오름차순)")]
    [SerializeField] private List<DifficultyPhase> _normalPhases = new List<DifficultyPhase>
    {
        new DifficultyPhase("0~20초", 0f, 1.5f, 1, 1, 0.10f, 0.4f, 0.8f),
        new DifficultyPhase("20~50초", 20f, 1.0f, 1, 2, 0.20f, 0.3f, 0.6f),
    };

    [Header("피버 구간 (GameManager가 피버일 때 사용)")]
    [SerializeField] private DifficultyPhase _feverPhase =
        new DifficultyPhase("피버", 0f, 0.8f, 3, 4, 0.15f, 0.1f, 0.25f);

    private readonly List<Hole> _emptyHoles = new List<Hole>();
    private float _nextSpawnTime;
    private int _targetActiveCount = 1;
    private DifficultyPhase _lastPhase;

    [Serializable]
    public class DifficultyPhase
    {
        [SerializeField] private string _label = "구간";
        [Tooltip("게임 시작 후 이 시간(초)부터 적용")]
        [SerializeField] private float _startTime;
        [Tooltip("두더지가 올라와 있는 시간(초)")]
        [SerializeField] private float _upTime = 1.5f;
        [Tooltip("동시에 나와 있는 최소/최대 수")]
        [SerializeField] private int _minActive = 1;
        [SerializeField] private int _maxActive = 1;
        [SerializeField, Range(0f, 1f)] private float _bombChance = 0.1f;
        [Tooltip("한 마리 나온 뒤 다음이 나오기까지 대기 시간(초) 범위")]
        [SerializeField] private float _spawnDelayMin = 0.3f;
        [SerializeField] private float _spawnDelayMax = 0.7f;

        public DifficultyPhase()
        {
        }

        public DifficultyPhase(string label, float startTime, float upTime, int minActive, int maxActive,
            float bombChance, float spawnDelayMin, float spawnDelayMax)
        {
            _label = label;
            _startTime = startTime;
            _upTime = upTime;
            _minActive = minActive;
            _maxActive = maxActive;
            _bombChance = bombChance;
            _spawnDelayMin = spawnDelayMin;
            _spawnDelayMax = spawnDelayMax;
        }

        public string Label => _label;
        public float StartTime => _startTime;
        public float UpTime => _upTime;
        public int MinActive => _minActive;
        public int MaxActive => _maxActive;
        public float BombChance => _bombChance;
        public float SpawnDelayMin => _spawnDelayMin;
        public float SpawnDelayMax => _spawnDelayMax;
    }

    private void OnEnable()
    {
        if (GameManager.Instance != null)
        {
            GameManager.Instance.OnStateChanged += HandleStateChanged;
        }
    }

    private void Start()
    {
        // GameManager의 Awake가 늦게 돈 경우를 대비해 한 번 더 연결 (중복 방지로 먼저 해제)
        if (GameManager.Instance != null)
        {
            GameManager.Instance.OnStateChanged -= HandleStateChanged;
            GameManager.Instance.OnStateChanged += HandleStateChanged;
        }
    }

    private void Update()
    {
        GameManager gameManager = GameManager.Instance;
        if (gameManager == null || !gameManager.IsPlaying)
        {
            return;
        }

        DifficultyPhase phase = gameManager.IsFever ? _feverPhase : GetNormalPhase(gameManager.Elapsed);

        // 구간이 바뀌면 목표 동시 수를 새로 뽑고, 피버 진입 시 바로 채우기 시작
        if (phase != _lastPhase)
        {
            _lastPhase = phase;
            RollTargetActiveCount(phase);
            _nextSpawnTime = Mathf.Min(_nextSpawnTime, Time.time);
        }

        if (Time.time < _nextSpawnTime)
        {
            return;
        }
        if (CountOccupied() >= _targetActiveCount)
        {
            return;
        }

        if (SpawnOne(phase))
        {
            RollTargetActiveCount(phase);
            _nextSpawnTime = Time.time + UnityEngine.Random.Range(phase.SpawnDelayMin, phase.SpawnDelayMax);
        }
    }

    private void OnDisable()
    {
        if (GameManager.Instance != null)
        {
            GameManager.Instance.OnStateChanged -= HandleStateChanged;
        }
    }

    private void HandleStateChanged(EGameState state)
    {
        if (state == EGameState.Playing)
        {
            _lastPhase = null;
            // 시작하자마자 첫 두더지
            _nextSpawnTime = Time.time;
        }
        else
        {
            HideAll();
        }
    }

    private DifficultyPhase GetNormalPhase(float elapsed)
    {
        DifficultyPhase current = _normalPhases.Count > 0 ? _normalPhases[0] : _feverPhase;
        foreach (DifficultyPhase phase in _normalPhases)
        {
            if (elapsed >= phase.StartTime)
            {
                current = phase;
            }
        }
        return current;
    }

    private void RollTargetActiveCount(DifficultyPhase phase)
    {
        int min = Mathf.Max(1, phase.MinActive);
        int max = Mathf.Max(min, phase.MaxActive);
        // int 버전 Random.Range는 max를 포함하지 않아서 +1
        _targetActiveCount = UnityEngine.Random.Range(min, max + 1);
    }

    private int CountOccupied()
    {
        int count = 0;
        foreach (Hole hole in _holes)
        {
            if (hole != null && hole.IsOccupied)
            {
                count++;
            }
        }
        return count;
    }

    private bool SpawnOne(DifficultyPhase phase)
    {
        _emptyHoles.Clear();
        foreach (Hole hole in _holes)
        {
            if (hole != null && !hole.IsOccupied)
            {
                _emptyHoles.Add(hole);
            }
        }

        if (_emptyHoles.Count == 0)
        {
            return false;
        }

        Hole picked = _emptyHoles[UnityEngine.Random.Range(0, _emptyHoles.Count)];
        bool isBomb = UnityEngine.Random.value < phase.BombChance;
        picked.Spawn(isBomb, phase.UpTime);
        return true;
    }

    private void HideAll()
    {
        if (_holes == null)
        {
            return;
        }

        foreach (Hole hole in _holes)
        {
            if (hole != null)
            {
                hole.ForceHide();
            }
        }
    }

    // 인스펙터에서 우클릭 메뉴로 자식 Hole 자동 등록
    [ContextMenu("자식에서 Hole 자동 찾기")]
    private void FindHolesInChildren()
    {
        _holes = GetComponentsInChildren<Hole>();
    }
}
