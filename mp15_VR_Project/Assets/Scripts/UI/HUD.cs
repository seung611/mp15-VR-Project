using UnityEngine;
using TMPro;

/// <summary>
/// World Space Canvas에 붙인다. 점수·남은 시간·FEVER 표시,
/// 카운트다운 숫자, 시작/결과 패널 전환을 GameManager 상태에 맞춰 처리한다.
/// 비워 둔 칸은 그냥 건너뛴다.
/// </summary>
public class HUD : MonoBehaviour
{
    private const float START_WORD_SHOW_TIME = 0.7f;

    [Header("플레이 중 표시")]
    [SerializeField] private GameObject _playPanel;       // 점수·시간을 묶은 부모
    [SerializeField] private TMP_Text _scoreText;
    [SerializeField] private TMP_Text _timeText;
    [SerializeField] private GameObject _feverBadge;      // "FEVER x2" 오브젝트
    [SerializeField] private Color _normalTimeColor = Color.white;
    [SerializeField] private Color _feverTimeColor = new Color(1f, 0.8f, 0.1f); // 금색

    [Header("카운트다운")]
    [SerializeField] private TMP_Text _countdownText;     // 3, 2, 1, START!
    [SerializeField] private string _startWord = "START!";

    [Header("시작 화면")]
    [SerializeField] private GameObject _titlePanel;      // 제목 + 시작 버튼

    [Header("결과 화면")]
    [SerializeField] private GameObject _resultPanel;     // 결과 + 다시 하기 버튼
    [SerializeField] private TMP_Text _finalScoreText;
    [SerializeField] private TMP_Text _molesHitText;
    [SerializeField] private TMP_Text _bombsHitText;
    [SerializeField] private TMP_Text _bestScoreText;

    private GameManager _gameManager;
    private int _lastShownSecond = -1;

    private void OnEnable()
    {
        Subscribe();
    }

    private void Start()
    {
        _gameManager = GameManager.Instance;
        if (_gameManager == null)
        {
            Debug.LogError("HUD : 씬에 GameManager가 없음");
            enabled = false;
            return;
        }

        // GameManager의 Awake가 이 오브젝트의 OnEnable보다 늦게 돈 경우를 대비해 한 번 더 연결
        Subscribe();

        HandleStateChanged(_gameManager.State);
        HandleScoreChanged(_gameManager.Score);
        UpdateTime(true);
    }

    private void Update()
    {
        if (_gameManager != null && _gameManager.IsPlaying)
        {
            UpdateTime(false);
        }
    }

    private void OnDisable()
    {
        Unsubscribe();
    }

    private void Subscribe()
    {
        GameManager gameManager = GameManager.Instance;
        if (gameManager == null)
        {
            return;
        }

        // 중복 구독을 막으려고 먼저 해제
        Unsubscribe();
        gameManager.OnStateChanged += HandleStateChanged;
        gameManager.OnScoreChanged += HandleScoreChanged;
        gameManager.OnCountdownTick += HandleCountdownTick;
        gameManager.OnFeverStarted += HandleFeverStarted;
    }

    private void Unsubscribe()
    {
        GameManager gameManager = GameManager.Instance;
        if (gameManager == null)
        {
            return;
        }

        gameManager.OnStateChanged -= HandleStateChanged;
        gameManager.OnScoreChanged -= HandleScoreChanged;
        gameManager.OnCountdownTick -= HandleCountdownTick;
        gameManager.OnFeverStarted -= HandleFeverStarted;
    }

    private void UpdateTime(bool isForced)
    {
        if (_timeText == null)
        {
            return;
        }

        int seconds = Mathf.CeilToInt(_gameManager.TimeLeft);
        // 글자 갱신은 1초에 한 번만 (매 프레임 문자열을 만들지 않으려고)
        if (!isForced && seconds == _lastShownSecond)
        {
            return;
        }

        _lastShownSecond = seconds;
        _timeText.text = seconds.ToString();
        _timeText.color = _gameManager.IsFever ? _feverTimeColor : _normalTimeColor;
    }

    private void HandleScoreChanged(int score)
    {
        if (_scoreText != null)
        {
            _scoreText.text = score.ToString();
        }
    }

    private void HandleCountdownTick(int second)
    {
        if (_countdownText == null)
        {
            return;
        }

        _countdownText.gameObject.SetActive(true);
        _countdownText.text = second > 0 ? second.ToString() : _startWord;
    }

    private void HandleFeverStarted()
    {
        if (_feverBadge != null)
        {
            _feverBadge.SetActive(true);
        }
        UpdateTime(true);
    }

    private void HandleStateChanged(EGameState state)
    {
        SetActiveIfChanged(_titlePanel, state == EGameState.Title);
        SetActiveIfChanged(_playPanel, state == EGameState.Countdown || state == EGameState.Playing);
        SetActiveIfChanged(_resultPanel, state == EGameState.GameOver);
        SetActiveIfChanged(_feverBadge, state == EGameState.Playing && _gameManager.IsFever);

        if (_countdownText != null)
        {
            if (state == EGameState.Playing)
            {
                // START! 글자를 잠깐 보여준 뒤 끔
                Invoke(nameof(HideCountdown), START_WORD_SHOW_TIME);
            }
            else if (state != EGameState.Countdown)
            {
                HideCountdown();
            }
        }

        if (state == EGameState.Countdown)
        {
            UpdateTime(true);
        }
        if (state == EGameState.GameOver)
        {
            ShowResult();
        }
    }

    private void HideCountdown()
    {
        if (_countdownText != null)
        {
            _countdownText.gameObject.SetActive(false);
        }
    }

    private void ShowResult()
    {
        if (_finalScoreText != null)
        {
            _finalScoreText.text = $"점수 {_gameManager.Score}";
        }
        if (_molesHitText != null)
        {
            _molesHitText.text = $"잡은 두더지 {_gameManager.MolesHit}";
        }
        if (_bombsHitText != null)
        {
            _bombsHitText.text = $"때린 폭탄 {_gameManager.BombsHit}";
        }
        if (_bestScoreText != null)
        {
            _bestScoreText.text = $"최고 점수 {_gameManager.BestScore}";
        }
    }

    private static void SetActiveIfChanged(GameObject target, bool isActive)
    {
        if (target != null && target.activeSelf != isActive)
        {
            target.SetActive(isActive);
        }
    }
}
