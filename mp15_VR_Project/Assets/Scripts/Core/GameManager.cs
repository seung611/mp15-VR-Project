using System;
using System.Collections;
using UnityEngine;

/// <summary>
/// 게임 상태, 60초 타이머, 점수, 피버, 최고 점수를 관리한다. 씬에 하나만 둔다.
/// </summary>
public class GameManager : MonoBehaviour
{
    private const string BEST_SCORE_KEY = "BestScore";

    [Header("시간")]
    [SerializeField] private float _gameDuration = 60f;     // 한 판 길이(초)
    [SerializeField] private float _feverDuration = 10f;    // 마지막 몇 초가 피버인지
    [SerializeField] private int _countdownSeconds = 3;

    [Header("점수")]
    [SerializeField] private int _molePoints = 1;           // 두더지 점수
    [SerializeField] private int _bombPenalty = 3;          // 폭탄 감점 (양수로 입력)
    [SerializeField] private int _feverMultiplier = 2;      // 피버 때 두더지 점수 배수 (폭탄 감점엔 적용 안 함)

    private EGameState _state = EGameState.Ready;

    public static GameManager Instance { get; private set; }

    public EGameState State => _state;
    public bool IsPlaying => _state == EGameState.Playing;
    public bool IsFever { get; private set; }
    public int Score { get; private set; }
    public int BestScore { get; private set; }
    public int MolesHit { get; private set; }
    public int BombsHit { get; private set; }
    public float TimeLeft { get; private set; }
    public float GameDuration => _gameDuration;

    // HUD, 스포너 등이 구독하는 이벤트
    public event Action<EGameState> OnStateChanged;
    public event Action<int> OnScoreChanged;
    public event Action<int> OnCountdownTick;   // 3, 2, 1, 0(=시작)
    public event Action OnFeverStarted;

    private void Awake()
    {
        // 씬에 둘 이상 있으면 먼저 만들어진 것만 남김
        if (Instance != null && Instance != this)
        {
            Debug.LogWarning("GameManager : 씬에 GameManager가 둘 이상이라 하나를 지웁니다");
            Destroy(gameObject);
            return;
        }

        Instance = this;
        BestScore = PlayerPrefs.GetInt(BEST_SCORE_KEY, 0);
        TimeLeft = _gameDuration;
    }

    private void Start()
    {
        SetState(EGameState.Ready);
    }

    private void Update()
    {
        if (_state != EGameState.Playing)
        {
            return;
        }

        TimeLeft -= Time.deltaTime;

        if (!IsFever && TimeLeft <= _feverDuration)
        {
            IsFever = true;
            Debug.Log("GameManager : 피버 시작");
            OnFeverStarted?.Invoke();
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
    /// 게임을 처음부터 시작한다. 시작·다시 하기 버튼에서 호출한다.
    /// </summary>
    [ContextMenu("게임 시작")]
    public void StartGame()
    {
        if (_state == EGameState.Countdown || _state == EGameState.Playing)
        {
            return;
        }

        Score = 0;
        MolesHit = 0;
        BombsHit = 0;
        IsFever = false;
        TimeLeft = _gameDuration;
        OnScoreChanged?.Invoke(Score);

        StartCoroutine(CountdownRoutine());
    }

    /// <summary>
    /// 두더지나 폭탄이 맞았을 때 한 번 호출한다.
    /// 실제로 바뀐 점수(예: +1, 피버 때 +2, 폭탄 -3, 0점에서 막히면 0)를 돌려준다.
    /// 플레이 중이 아니면 아무것도 하지 않고 0을 돌려준다.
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
            delta = -_bombPenalty;
        }
        else
        {
            MolesHit++;
            delta = IsFever ? _molePoints * _feverMultiplier : _molePoints;
        }

        int scoreBefore = Score;
        Score = Mathf.Max(0, Score + delta);   // 0점 아래로 내려가지 않음

        Debug.Log($"GameManager : {(isBomb ? "폭탄" : "두더지")} 맞음, 점수 {scoreBefore} → {Score}");
        OnScoreChanged?.Invoke(Score);
        return Score - scoreBefore;
    }

    private IEnumerator CountdownRoutine()
    {
        SetState(EGameState.Countdown);

        for (int second = _countdownSeconds; second > 0; second--)
        {
            OnCountdownTick?.Invoke(second);
            yield return new WaitForSeconds(1f);
        }
        OnCountdownTick?.Invoke(0);

        SetState(EGameState.Playing);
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

        Debug.Log($"GameManager : 게임 종료, 점수 {Score}, 최고 점수 {BestScore}");
        SetState(EGameState.GameOver);
    }

    private void SetState(EGameState nextState)
    {
        _state = nextState;
        Debug.Log($"GameManager : 상태 {nextState}");
        OnStateChanged?.Invoke(nextState);
    }

    // TODO(seung611): 두더지가 생기면 아래 테스트 메뉴 삭제
    [ContextMenu("테스트/두더지 맞춤")]
    private void TestHitMole()
    {
        RegisterHit(false);
    }

    [ContextMenu("테스트/폭탄 맞춤")]
    private void TestHitBomb()
    {
        RegisterHit(true);
    }
}
