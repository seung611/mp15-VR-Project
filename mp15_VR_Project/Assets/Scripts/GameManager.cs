using System;
using System.Collections;
using UnityEngine;
using UnityEngine.Events;

public enum GameState { Title, Countdown, Playing, GameOver }

/// <summary>
/// 게임 상태(시작 화면 → 카운트다운 → 플레이 → 종료), 60초 타이머,
/// 점수(+1 / -3, 피버 때 두더지 점수 2배), 잡은 수·폭탄 수·최고 점수를 관리한다.
/// 씬에 하나만 둔다.
/// </summary>
public class GameManager : MonoBehaviour
{
    public static GameManager Instance { get; private set; }

    [Header("규칙")]
    [SerializeField] float gameDuration = 60f;      // 한 판 길이(초)
    [SerializeField] float feverDuration = 10f;     // 마지막 몇 초가 피버인지
    [SerializeField] int countdownSeconds = 3;
    [SerializeField] int molePoints = 1;            // 두더지 점수
    [SerializeField] int bombPenalty = 3;           // 폭탄 감점(양수로 입력)
    [SerializeField] int feverMultiplier = 2;       // 피버 때 두더지 점수 배수
    [SerializeField] bool feverAffectsBomb = false; // 피버 때 폭탄 감점도 배수 적용할지
    [SerializeField] bool clampScoreAtZero = true;  // 점수가 0 아래로 내려가지 않게

    [Header("연출 연결용 (조명·음악 등을 인스펙터에서 연결)")]
    public UnityEvent onCountdownStart;
    public UnityEvent onGameStart;
    public UnityEvent onFeverStart;
    public UnityEvent onGameOver;

    // 다른 스크립트(HUD 등)가 구독하는 이벤트
    public event Action<GameState> StateChanged;
    public event Action<int> ScoreChanged;
    public event Action<int> CountdownTick;   // 3, 2, 1, 0(=시작)
    public event Action FeverStarted;

    public GameState State { get; private set; } = GameState.Title;
    public int Score { get; private set; }
    public int MolesHit { get; private set; }
    public int BombsHit { get; private set; }
    public int BestScore { get; private set; }
    public float TimeLeft { get; private set; }
    public float Elapsed => gameDuration - TimeLeft;
    public float GameDuration => gameDuration;
    public bool IsFever { get; private set; }
    public bool IsPlaying => State == GameState.Playing;

    const string BestScoreKey = "BestScore";
    Coroutine countdownRoutine;

    void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
        BestScore = PlayerPrefs.GetInt(BestScoreKey, 0);
        TimeLeft = gameDuration;
    }

    void Start()
    {
        SetState(GameState.Title);
    }

    void Update()
    {
        if (State != GameState.Playing) return;

        TimeLeft -= Time.deltaTime;

        if (!IsFever && TimeLeft <= feverDuration)
        {
            IsFever = true;
            FeverStarted?.Invoke();
            onFeverStart?.Invoke();
        }

        if (TimeLeft <= 0f)
        {
            TimeLeft = 0f;
            EndGame();
        }
    }

    /// <summary>시작 버튼·다시 하기 버튼에서 호출 (Button.onClick에 연결).</summary>
    public void StartGame()
    {
        if (State == GameState.Countdown || State == GameState.Playing) return;

        Score = 0;
        MolesHit = 0;
        BombsHit = 0;
        IsFever = false;
        TimeLeft = gameDuration;
        ScoreChanged?.Invoke(Score);

        if (countdownRoutine != null) StopCoroutine(countdownRoutine);
        countdownRoutine = StartCoroutine(CountdownRoutine());
    }

    IEnumerator CountdownRoutine()
    {
        SetState(GameState.Countdown);
        onCountdownStart?.Invoke();

        for (int i = countdownSeconds; i > 0; i--)
        {
            CountdownTick?.Invoke(i);
            yield return new WaitForSeconds(1f);
        }
        CountdownTick?.Invoke(0);

        SetState(GameState.Playing);
        onGameStart?.Invoke();
        countdownRoutine = null;
    }

    /// <summary>
    /// Mole이 맞았을 때 한 번 호출한다. 실제로 반영된 점수 변화량을 돌려준다
    /// (예: +1, 피버 때 +2, 폭탄 -3). 플레이 중이 아니면 0.
    /// </summary>
    public int RegisterHit(bool isBomb)
    {
        if (!IsPlaying) return 0;

        int delta;
        if (isBomb)
        {
            BombsHit++;
            delta = -bombPenalty * (IsFever && feverAffectsBomb ? feverMultiplier : 1);
        }
        else
        {
            MolesHit++;
            delta = molePoints * (IsFever ? feverMultiplier : 1);
        }

        int before = Score;
        Score += delta;
        if (clampScoreAtZero && Score < 0) Score = 0;

        ScoreChanged?.Invoke(Score);
        return Score - before;
    }

    void EndGame()
    {
        IsFever = false;
        if (Score > BestScore)
        {
            BestScore = Score;
            PlayerPrefs.SetInt(BestScoreKey, BestScore);
            PlayerPrefs.Save();
        }
        SetState(GameState.GameOver);
        onGameOver?.Invoke();
    }

    void SetState(GameState next)
    {
        State = next;
        StateChanged?.Invoke(next);
    }

    void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }
}
