using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 플레이 중에 숨어 있는 두더지를 랜덤으로 골라 올린다. 시간 구간별 난이도(기획서 5절)를 적용한다.
/// 플레이가 아닐 때(준비, 카운트다운, 종료)는 올리지 않고 나와 있는 두더지를 모두 숨긴다.
/// </summary>
public class MoleSpawner : MonoBehaviour
{
    [Header("연결")]
    [SerializeField] private Mole[] _moles;

    [Header("구간")]
    [SerializeField] private float _secondPhaseStartTime = 20f;   // 시작 후 몇 초부터 2구간인지. 피버는 GameManager가 정함

    [Header("난이도 (나와 있는 시간, 동시에 나오는 수, 폭탄 확률)")]
    [SerializeField] private Difficulty _firstPhase = new Difficulty(1.5f, 1, 1, 0.1f);
    [SerializeField] private Difficulty _secondPhase = new Difficulty(1.0f, 1, 2, 0.2f);
    [SerializeField] private Difficulty _feverPhase = new Difficulty(0.8f, 3, 4, 0.15f);

    [Header("등장 간격")]
    [SerializeField] private float _minSpawnGap = 0.3f;
    [SerializeField] private float _maxSpawnGap = 0.6f;

    private readonly List<Mole> _hiddenMoles = new List<Mole>();
    private float _nextSpawnTime;
    private GameManager _gameManager;

    [Serializable]
    private class Difficulty
    {
        [SerializeField] private float _upTime;
        [SerializeField] private int _minCount;
        [SerializeField] private int _maxCount;
        [SerializeField, Range(0f, 1f)] private float _bombChance;

        public float UpTime => _upTime;
        public int MinCount => _minCount;
        public int MaxCount => _maxCount;
        public float BombChance => _bombChance;

        public Difficulty(float upTime, int minCount, int maxCount, float bombChance)
        {
            _upTime = upTime;
            _minCount = minCount;
            _maxCount = maxCount;
            _bombChance = bombChance;
        }
    }

    private void OnEnable()
    {
        // Singleton의 Instance는 비어 있으면 씬에서 찾아 오므로, GameManager의 Awake보다 먼저 불려도 됨
        // 매 프레임 찾지 않게 한 번 받아 둠
        _gameManager = GameManager.Instance;
        if (_gameManager == null)
        {
            Debug.LogWarning("MoleSpawner : 씬에 GameManager가 없습니다");
            return;
        }
        _gameManager.OnStateChanged += HandleStateChanged;
    }

    private void Update()
    {
        if (_gameManager == null || !_gameManager.IsPlaying)
        {
            return;
        }

        if (Time.time < _nextSpawnTime)
        {
            return;
        }

        SpawnWave();
        _nextSpawnTime = Time.time + UnityEngine.Random.Range(_minSpawnGap, _maxSpawnGap);
    }

    private void OnDisable()
    {
        if (_gameManager != null)
        {
            _gameManager.OnStateChanged -= HandleStateChanged;
        }
    }

    private void HandleStateChanged(EGameState state)
    {
        if (state == EGameState.Playing)
        {
            // 시작하자마자 바로 첫 두더지가 나오게 함
            _nextSpawnTime = Time.time;
            return;
        }

        HideAll();
    }

    // 이번 목표 수(예: 1~2 중 랜덤)보다 나와 있는 두더지가 적으면, 모자란 만큼 한꺼번에 올림
    // 하나씩 올리면 피버의 3~4마리 동시 등장이 나와 있는 시간(0.8초) 안에 채워지지 않음
    private void SpawnWave()
    {
        Difficulty difficulty = GetCurrentDifficulty();
        int targetCount = UnityEngine.Random.Range(difficulty.MinCount, difficulty.MaxCount + 1);

        int shownCount = CollectHiddenMoles();
        int spawnCount = Mathf.Min(targetCount - shownCount, _hiddenMoles.Count);

        for (int i = 0; i < spawnCount; i++)
        {
            int index = UnityEngine.Random.Range(0, _hiddenMoles.Count);
            Mole mole = _hiddenMoles[index];
            _hiddenMoles.RemoveAt(index);

            bool isBomb = UnityEngine.Random.value < difficulty.BombChance;
            mole.Show(isBomb, difficulty.UpTime);
        }
    }

    private Difficulty GetCurrentDifficulty()
    {
        if (_gameManager.IsFever)
        {
            return _feverPhase;
        }

        float elapsedTime = _gameManager.GameDuration - _gameManager.TimeLeft;
        return elapsedTime < _secondPhaseStartTime ? _firstPhase : _secondPhase;
    }

    // 겹쳐 나오지 않게 완전히 숨은 두더지만 후보로 모으고, 나와 있는 수를 돌려줌 (내려가는 중인 두더지도 구멍을 차지한 것으로 봄. 빈 칸은 세지 않음)
    private int CollectHiddenMoles()
    {
        _hiddenMoles.Clear();
        int shownCount = 0;
        foreach (Mole mole in _moles)
        {
            if (mole == null)
            {
                continue;
            }

            if (mole.IsHidden)
            {
                _hiddenMoles.Add(mole);
            }
            else
            {
                shownCount++;
            }
        }
        return shownCount;
    }

    private void HideAll()
    {
        foreach (Mole mole in _moles)
        {
            if (mole != null)
            {
                mole.Hide();
            }
        }
    }
}
