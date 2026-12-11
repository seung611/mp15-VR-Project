using TMPro;
using UnityEngine;

/// <summary>
/// 판 뒤쪽 위에 떠 있는 HUD. 점수, 남은 시간, 피버 표시를 GameManager 값에 맞춰 바꾼다.
/// </summary>
public class GameHUD : MonoBehaviour
{
    private const int SECONDS_PER_MINUTE = 60;

    [SerializeField] private TMP_Text _scoreText;
    [SerializeField] private TMP_Text _timeText;
    [SerializeField] private GameObject _feverDisplay;  // "FEVER x2" 글자. 피버 때만 켬

    private int _shownSeconds = -1;     // 지금 화면에 보이는 초. 바뀔 때만 글자를 새로 만들려고 기억함

    private void OnEnable()
    {
        GameManager gameManager = GameManager.Instance;
        if (gameManager == null)
        {
            Debug.LogWarning("GameHUD : 씬에 GameManager가 없어 HUD를 갱신할 수 없음");
            return;
        }

        gameManager.OnScoreChanged += HandleScoreChanged;
        gameManager.OnFeverStarted += HandleFeverStarted;
        gameManager.OnStateChanged += HandleStateChanged;

        // 꺼져 있는 동안 지나간 이벤트는 못 받으므로, 켜질 때마다 현재 값을 직접 읽어 맞춤
        HandleScoreChanged(gameManager.Score);
        RefreshTime(gameManager.TimeLeft);
        _feverDisplay.SetActive(gameManager.IsFever);
    }

    private void Update()
    {
        // 남은 시간은 GameManager가 매 프레임 줄이고 이벤트가 없어서, 여기서 매 프레임 읽음
        GameManager gameManager = GameManager.Instance;
        if (gameManager == null)
        {
            return;
        }

        RefreshTime(gameManager.TimeLeft);
    }

    private void OnDisable()
    {
        // 씬을 닫을 때 GameManager가 먼저 지워졌을 수 있음
        GameManager gameManager = GameManager.Instance;
        if (gameManager == null)
        {
            return;
        }

        gameManager.OnScoreChanged -= HandleScoreChanged;
        gameManager.OnFeverStarted -= HandleFeverStarted;
        gameManager.OnStateChanged -= HandleStateChanged;
    }

    private void HandleScoreChanged(int score)
    {
        _scoreText.text = $"{score}";
    }

    private void HandleFeverStarted()
    {
        _feverDisplay.SetActive(true);
    }

    private void HandleStateChanged(EGameState state)
    {
        // 피버는 플레이 중에만 보임. 게임이 끝나거나 다시 시작하면 끔
        if (state != EGameState.Playing)
        {
            _feverDisplay.SetActive(false);
        }
    }

    // 0.2초 남았을 때 00:00으로 보이면 끝난 것처럼 느껴져서 올림으로 표시
    private void RefreshTime(float timeLeft)
    {
        int seconds = Mathf.CeilToInt(timeLeft);
        if (seconds == _shownSeconds)
        {
            return;
        }

        _shownSeconds = seconds;
        int minutes = seconds / SECONDS_PER_MINUTE;
        int remainSeconds = seconds % SECONDS_PER_MINUTE;
        _timeText.text = $"{minutes:00}:{remainSeconds:00}";
    }
}
