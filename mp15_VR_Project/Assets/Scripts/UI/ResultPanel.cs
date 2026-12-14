using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 게임이 끝나면 보이는 결과 화면. 점수, 잡은 두더지, 때린 폭탄, 최고 점수를 보여 주고
/// RETRY 버튼(컨트롤러 레이 + 트리거)으로 다시 시작한다. GameOver일 때만 보인다.
/// </summary>
public class ResultPanel : MonoBehaviour
{
    [SerializeField] private Canvas _canvas;            // 끄면 글자·버튼이 안 보이고 레이도 안 맞음
    [SerializeField] private TMP_Text _scoreText;
    [SerializeField] private TMP_Text _molesText;
    [SerializeField] private TMP_Text _bombsText;
    [SerializeField] private TMP_Text _bestScoreText;
    [SerializeField] private Button _retryButton;

    private void OnEnable()
    {
        _retryButton.onClick.AddListener(HandleRetryClicked);

        GameManager gameManager = GameManager.Instance;
        if (gameManager == null)
        {
            Debug.LogWarning("ResultPanel : 씬에 GameManager가 없어 결과 화면을 쓸 수 없음");
            _canvas.enabled = false;
            return;
        }

        gameManager.OnStateChanged += HandleStateChanged;

        // 꺼져 있는 동안 지나간 상태 변화는 못 받으므로, 켜질 때 현재 상태로 맞춤
        HandleStateChanged(gameManager.State);
    }

    private void OnDisable()
    {
        _retryButton.onClick.RemoveListener(HandleRetryClicked);

        // 씬을 닫을 때 GameManager가 먼저 지워졌을 수 있음
        GameManager gameManager = GameManager.Instance;
        if (gameManager == null)
        {
            return;
        }

        gameManager.OnStateChanged -= HandleStateChanged;
    }

    private void HandleStateChanged(EGameState state)
    {
        bool isGameOver = state == EGameState.GameOver;

        // 오브젝트를 통째로 끄면 OnDisable에서 구독이 풀려 다시 켤 수 없으므로, Canvas만 끔
        _canvas.enabled = isGameOver;

        if (isGameOver)
        {
            RefreshTexts();
        }
    }

    private void HandleRetryClicked()
    {
        GameManager gameManager = GameManager.Instance;
        if (gameManager == null)
        {
            return;
        }

        // StartGame이 상태를 Countdown으로 바꾸면 HandleStateChanged가 결과 화면을 숨김
        Debug.Log("ResultPanel : 다시 하기 눌림");
        gameManager.StartGame();
    }

    // 결과 값은 OnStateChanged 인자에 없어서 GameManager에서 직접 읽음
    private void RefreshTexts()
    {
        GameManager gameManager = GameManager.Instance;

        _scoreText.text = $"SCORE {gameManager.Score}";
        _molesText.text = $"MOLES {gameManager.MolesHit}";
        _bombsText.text = $"BOMBS {gameManager.BombsHit}";
        _bestScoreText.text = $"BEST {gameManager.BestScore}";
    }
}
