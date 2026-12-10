using System;
using System.Collections;
using UnityEngine;
using UnityEngine.Events;

/// <summary>
/// 게임 상태(시작 화면 → 카운트다운 → 플레이 → 종료), 60초 타이머,
/// 점수(+1 / -3, 피버 때 두더지 점수 2배), 잡은 수·폭탄 수·최고 점수를 관리한다.
/// 씬에 하나만 둔다.
/// </summary>
public class GameManager : MonoBehaviour
{
    private const string BEST_SCORE_KEY = "BestScore";

    [Header("규칙")]
    [SerializeField] private float _gameDuration = 60f;          // 한 판 길이(초)
    [SerializeField] private float _feverDuration = 10f;         // 마지막 몇 초가 피버인지
    [SerializeField] private int _countdownSeconds = 3;
    [SerializeField] private int _molePoints = 1;                // 두더지 점수
    [SerializeField] private int _bombPenalty = 3;               // 폭탄 감점(양수로 입력)
    [SerializeField] private int _feverMultiplier = 2;           // 피버 때 두더지 점수 배수
    [SerializeField] private bool _isFeverAppliedToBomb = false; // 피버 때 폭탄 감점도 배수 적용할지
    [SerializeField] private bool _isScoreClampedAtZero = true;  // 점수가 0 아래로 내려가지 않게

    [Header("연출 연결용 (조명·음악 등을 인스펙터에서 연결)")]
    [SerializeField] private UnityEvent _onCountdownStart;
    [SerializeField] private UnityEvent _onGameStart;
    [SerializeField] private UnityEvent _onFeverStart;
    [SerializeField] private UnityEvent _onGameOver;

    private Coroutine _countdownRoutine;

    public static GameManager Instance { get; private set; }

    public EGameState State { get; private set; } = EGameState.Title;
    public int Score { get; private set; }
    public int MolesHit { get; private set; }
    public int BombsHit { get; private set; }
    public int BestScore { get; private set; }
    public float TimeLeft { get; private set; }
    public float Elapsed => _gameDuration - TimeLeft;
    public float GameDuration => _gameDuration;
    public bool IsFever { get; private set; }
    public bool IsPlaying => State == EGameState.Playing;

    // 다른 스크립트(HUD, MoleSpawner)가 구독하는 이벤트
    public event Action<EGameState> OnStateChanged;
    public event Action<int> OnScoreChanged;
    public event Action<int> OnCountdownTick;   // 3, 2, 1, 0(=시작)
    public event Action OnFeverStarted;

    private void Awake()
    {
        // 씬에 둘 이상 있으면 먼저 만들어진 것만 남김
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
        BestScore = PlayerPrefs.GetInt(BEST_SCORE_KEY, 0);
        TimeLeft = _gameDuration;
    }

    private void Start()
    {
        SetState(EGameState.Title);
    }

    private void Update()
    {
        if (State != EGameState.Playing)
        {
            return;
        }

        TimeLeft -= Time.deltaTime;

        if (!IsFever && TimeLeft <= _feverDuration)
        {
            IsFever = true;
            OnFeverStarted?.Invoke();
            _onFeverStart?.Invoke();
        }

        if (TimeLeft <= 0f)
        {
            TimeLeft = 0f;
            EndGame();
        }
    }

    private void OnDestroy()
    {
        if (Instance == this)
        {
            Instance = null;
        }
    }

    /// <summary>
    /// 시작 버튼·다시 하기 버튼에서 호출 (Button.onClick에 연결)
    /// </summary>
    public void StartGame()
    {
        if (State == EGameState.Countdown || State == EGameState.Playing)
        {
            return;
        }

        Score = 0;
        MolesHit = 0;
        BombsHit = 0;
        IsFever = false;
        TimeLeft = _gameDuration;
        OnScoreChanged?.Invoke(Score);

        if (_countdownRoutine != null)
        {
            StopCoroutine(_countdownRoutine);
        }
        _countdownRoutine = StartCoroutine(CountdownRoutine());
    }

    /// <summary>
    /// Mole이 맞았을 때 한 번 호출한다. 실제로 반영된 점수 변화량을 돌려준다
    /// (예: +1, 피버 때 +2, 폭탄 -3). 플레이 중이 아니면 0.
    /// </summary>
    public int RegisterHit(bool isBomb)
    {
        if (!IsPlaying)
        {
            return 0;
        }

        int delta;
        if (isBomb)
        {
            BombsHit++;
            delta = -_bombPenalty * (IsFever && _isFeverAppliedToBomb ? _feverMultiplier : 1);
        }
        else
        {
            MolesHit++;
            delta = _molePoints * (IsFever ? _feverMultiplier : 1);
        }

        int scoreBefore = Score;
        Score += delta;
        if (_isScoreClampedAtZero && Score < 0)
        {
            Score = 0;
        }

        OnScoreChanged?.Invoke(Score);
        // 0점 아래로 안 내려가게 막은 경우를 반영하려고 실제 차이를 돌려줌
        return Score - scoreBefore;
    }

    private IEnumerator CountdownRoutine()
    {
        SetState(EGameState.Countdown);
        _onCountdownStart?.Invoke();

        for (int second = _countdownSeconds; second > 0; second--)
        {
            OnCountdownTick?.Invoke(second);
            yield return new WaitForSeconds(1f);
        }
        OnCountdownTick?.Invoke(0);

        SetState(EGameState.Playing);
        _onGameStart?.Invoke();
        _countdownRoutine = null;
    }

    private void EndGame()
    {
        IsFever = false;
        if (Score > BestScore)
        {
            BestScore = Score;
            PlayerPrefs.SetInt(BEST_SCORE_KEY, BestScore);
            PlayerPrefs.Save();
        }
        SetState(EGameState.GameOver);
        _onGameOver?.Invoke();
    }

    private void SetState(EGameState nextState)
    {
        State = nextState;
        OnStateChanged?.Invoke(nextState);
    }
}
