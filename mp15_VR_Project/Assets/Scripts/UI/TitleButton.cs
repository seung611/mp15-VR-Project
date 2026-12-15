using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// 맵 한쪽에 세워 두는 "타이틀로" 버튼. 컨트롤러 레이로 누르면 타이틀 씬으로 돌아간다.
/// 게임이 끝났을 때(GameOver)만 보인다.
/// </summary>
public class TitleButton : MonoBehaviour
{
    // 타이틀 씬 이름. Build Profiles의 Scene List에 들어 있어야 불러올 수 있음
    private const string TITLE_SCENE_NAME = "TitleScene";

    [SerializeField] private Canvas _canvas;    // 끄면 글자·버튼이 안 보이고 레이도 안 맞음
    [SerializeField] private Button _button;    // 레이 + 트리거로 누르는 버튼

    private bool _isLoading;

    private void OnEnable()
    {
        _button.onClick.AddListener(HandleButtonClicked);

        GameManager gameManager = GameManager.Instance;
        if (gameManager == null)
        {
            Debug.LogWarning("TitleButton : 씬에 GameManager가 없어 타이틀 버튼을 쓸 수 없음");
            _canvas.enabled = false;
            return;
        }

        gameManager.OnStateChanged += HandleStateChanged;

        // 꺼져 있는 동안 지나간 상태 변화는 못 받으므로, 켜질 때 현재 상태로 맞춤
        HandleStateChanged(gameManager.State);
    }

    private void OnDisable()
    {
        _button.onClick.RemoveListener(HandleButtonClicked);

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
        // 오브젝트를 통째로 끄면 OnDisable에서 구독이 풀려 다시 켤 수 없으므로, Canvas만 끔
        _canvas.enabled = state == EGameState.GameOver;
    }

    private void HandleButtonClicked()
    {
        // 씬을 불러오는 사이 한 번 더 눌려도 두 번 불러오지 않게 막음
        if (_isLoading)
        {
            return;
        }

        _isLoading = true;
        SceneManager.LoadScene(TITLE_SCENE_NAME);
    }
}
