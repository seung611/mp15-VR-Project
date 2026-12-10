using TMPro;
using UnityEngine;

/// <summary>
/// World Space Canvas에 붙인다. 점수·남은 시간·FEVER 표시,
/// 카운트다운 숫자, 시작/결과 패널 전환을 GameManager 상태에 맞춰 처리한다.
/// 비워 둔 칸은 그냥 건너뛴다.
/// </summary>
public class HUD : MonoBehaviour
{
    [Header("플레이 중 표시")]
    [SerializeField] GameObject playPanel;       // 점수·시간을 묶은 부모
    [SerializeField] TMP_Text scoreText;
    [SerializeField] TMP_Text timeText;
    [SerializeField] GameObject feverBadge;      // "FEVER x2" 오브젝트
    [SerializeField] Color normalTimeColor = Color.white;
    [SerializeField] Color feverTimeColor = new Color(1f, 0.8f, 0.1f); // 금색

    [Header("카운트다운")]
    [SerializeField] TMP_Text countdownText;     // 3, 2, 1, START!
    [SerializeField] string startWord = "START!";

    [Header("시작 화면")]
    [SerializeField] GameObject titlePanel;      // 제목 + 시작 버튼

    [Header("결과 화면")]
    [SerializeField] GameObject resultPanel;     // 결과 + 다시 하기 버튼
    [SerializeField] TMP_Text finalScoreText;
    [SerializeField] TMP_Text molesHitText;
    [SerializeField] TMP_Text bombsHitText;
    [SerializeField] TMP_Text bestScoreText;

    GameManager gm;
    int lastShownSecond = -1;

    void Start()
    {
        gm = GameManager.Instance;
        if (gm == null)
        {
            Debug.LogError("HUD: 씬에 GameManager가 없습니다.");
            enabled = false;
            return;
        }

        gm.StateChanged += OnStateChanged;
        gm.ScoreChanged += OnScoreChanged;
        gm.CountdownTick += OnCountdownTick;
        gm.FeverStarted += OnFeverStarted;

        OnStateChanged(gm.State);
        OnScoreChanged(gm.Score);
        UpdateTime(true);
    }

    void OnDestroy()
    {
        if (gm == null) return;
        gm.StateChanged -= OnStateChanged;
        gm.ScoreChanged -= OnScoreChanged;
        gm.CountdownTick -= OnCountdownTick;
        gm.FeverStarted -= OnFeverStarted;
    }

    void Update()
    {
        if (gm != null && gm.IsPlaying) UpdateTime(false);
    }

    void UpdateTime(bool force)
    {
        if (timeText == null) return;
        int sec = Mathf.CeilToInt(gm.TimeLeft);
        if (!force && sec == lastShownSecond) return; // 1초에 한 번만 글자 갱신
        lastShownSecond = sec;
        timeText.text = sec.ToString();
        timeText.color = gm.IsFever ? feverTimeColor : normalTimeColor;
    }

    void OnScoreChanged(int score)
    {
        if (scoreText != null) scoreText.text = score.ToString();
    }

    void OnCountdownTick(int n)
    {
        if (countdownText == null) return;
        countdownText.gameObject.SetActive(true);
        countdownText.text = n > 0 ? n.ToString() : startWord;
    }

    void OnFeverStarted()
    {
        if (feverBadge != null) feverBadge.SetActive(true);
        UpdateTime(true);
    }

    void OnStateChanged(GameState state)
    {
        SetActive(titlePanel, state == GameState.Title);
        SetActive(playPanel, state == GameState.Countdown || state == GameState.Playing);
        SetActive(resultPanel, state == GameState.GameOver);
        SetActive(feverBadge, state == GameState.Playing && gm.IsFever);

        if (countdownText != null)
        {
            if (state == GameState.Playing) Invoke(nameof(HideCountdown), 0.7f); // START! 잠깐 보여주고 끔
            else if (state != GameState.Countdown) HideCountdown();
        }

        if (state == GameState.Countdown) UpdateTime(true);
        if (state == GameState.GameOver) ShowResult();
    }

    void HideCountdown()
    {
        if (countdownText != null) countdownText.gameObject.SetActive(false);
    }

    void ShowResult()
    {
        if (finalScoreText != null) finalScoreText.text = $"점수 {gm.Score}";
        if (molesHitText != null) molesHitText.text = $"잡은 두더지 {gm.MolesHit}";
        if (bombsHitText != null) bombsHitText.text = $"때린 폭탄 {gm.BombsHit}";
        if (bestScoreText != null) bestScoreText.text = $"최고 점수 {gm.BestScore}";
    }

    static void SetActive(GameObject go, bool on)
    {
        if (go != null && go.activeSelf != on) go.SetActive(on);
    }
}
