using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// 타이틀 씬의 메뉴. PLAY를 누르면 게임 씬으로 넘어가고, HOW TO PLAY를 누르면 플레이 방법 팝업을 띄운다.
/// 시점을 따라오는 건 같은 오브젝트의 LazyFollow가 맡는다.
/// </summary>
public class TitleMenu : MonoBehaviour
{
    // 게임 씬 이름. Build Profiles의 Scene List에 들어 있어야 불러올 수 있음
    private const string GAME_SCENE_NAME = "InGameScene";

    [SerializeField] private Canvas _titleCanvas;       // 제목·PLAY·HOW TO PLAY
    [SerializeField] private Canvas _popupCanvas;       // 플레이 방법 팝업
    [SerializeField] private Button _playButton;
    [SerializeField] private Button _howToPlayButton;
    [SerializeField] private Button _closeButton;       // 팝업 닫기

    private bool _isLoading;

    private void OnEnable()
    {
        _playButton.onClick.AddListener(HandlePlayClicked);
        _howToPlayButton.onClick.AddListener(HandleHowToPlayClicked);
        _closeButton.onClick.AddListener(HandleCloseClicked);

        SetPopupVisible(false);
    }

    private void OnDisable()
    {
        _playButton.onClick.RemoveListener(HandlePlayClicked);
        _howToPlayButton.onClick.RemoveListener(HandleHowToPlayClicked);
        _closeButton.onClick.RemoveListener(HandleCloseClicked);
    }

    private void HandlePlayClicked()
    {
        // 씬을 불러오는 사이 한 번 더 눌려도 두 번 불러오지 않게 막음
        if (_isLoading)
        {
            return;
        }

        _isLoading = true;
        Debug.Log($"TitleMenu : 게임 씬 불러옴 - {GAME_SCENE_NAME}");
        SceneManager.LoadScene(GAME_SCENE_NAME);
    }

    private void HandleHowToPlayClicked()
    {
        SetPopupVisible(true);
    }

    private void HandleCloseClicked()
    {
        SetPopupVisible(false);
    }

    // 팝업과 타이틀을 번갈아 보여 줌. 둘 다 켜 두면 팝업 뒤의 PLAY 버튼까지 레이에 맞을 수 있음
    private void SetPopupVisible(bool isVisible)
    {
        _popupCanvas.enabled = isVisible;
        _titleCanvas.enabled = !isVisible;
    }
}
