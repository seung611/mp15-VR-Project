using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 판 위에 떠 있는 START 버튼. 망치로 치거나 컨트롤러 레이로 누르면 게임을 시작한다.
/// 게임 대기(Ready) 중이고 망치를 거치대에서 꺼냈을 때만 보이고, 누르면 카운트다운이 시작되면서 숨는다.
/// </summary>
public class StartButton : MonoBehaviour
{
    [SerializeField] private Canvas _canvas;            // 끄면 글자·버튼이 안 보이고 레이도 안 맞음
    [SerializeField] private Button _button;            // 레이 + 트리거로 누르는 버튼
    [SerializeField] private Collider _hammerTrigger;   // 망치 머리가 닿는 Trigger. 버튼 크기
    [SerializeField] private HammerStand _hammerStand;  // 망치가 여기 꽂혀 있으면 버튼을 숨김

    private void OnEnable()
    {
        _button.onClick.AddListener(HandleButtonClicked);

        GameManager gameManager = GameManager.Instance;
        if (gameManager == null)
        {
            Debug.LogWarning("StartButton : 씬에 GameManager가 없어 시작 버튼을 쓸 수 없음");
            SetVisible(false);
            return;
        }

        gameManager.OnStateChanged += HandleStateChanged;
        _hammerStand.OnHammerDockChanged += HandleHammerDockChanged;

        // 꺼져 있는 동안 지나간 상태 변화는 못 받으므로, 켜질 때 현재 상태로 맞춤
        RefreshVisible();
    }

    private void OnDisable()
    {
        _button.onClick.RemoveListener(HandleButtonClicked);
        _hammerStand.OnHammerDockChanged -= HandleHammerDockChanged;

        // 씬을 닫을 때 GameManager가 먼저 지워졌을 수 있음
        GameManager gameManager = GameManager.Instance;
        if (gameManager == null)
        {
            return;
        }

        gameManager.OnStateChanged -= HandleStateChanged;
    }

    private void OnTriggerEnter(Collider other)
    {
        // 숨어 있을 땐 Trigger도 꺼져 있어서 여기 안 들어옴
        if (!other.CompareTag(Mole.HAMMER_TAG))
        {
            return;
        }

        PressStart();
    }

    private void HandleButtonClicked()
    {
        PressStart();
    }

    private void HandleStateChanged(EGameState state)
    {
        RefreshVisible();
    }

    private void HandleHammerDockChanged(bool isDocked)
    {
        RefreshVisible();
    }

    private void PressStart()
    {
        GameManager gameManager = GameManager.Instance;
        if (gameManager == null)
        {
            return;
        }

        // 카운트다운·플레이 중 중복 호출은 StartGame 안에서 막힘
        // 상태가 바뀌면 HandleStateChanged가 버튼을 숨김
        Debug.Log("StartButton : 시작 버튼 눌림");
        gameManager.StartGame();
    }

    // 대기 중이고 망치를 손에 들었을 때만 보임 (망치를 들어야 시작 가능)
    private void RefreshVisible()
    {
        GameManager gameManager = GameManager.Instance;
        if (gameManager == null)
        {
            return;
        }

        bool isReady = gameManager.State == EGameState.Ready;
        SetVisible(isReady && !_hammerStand.HasHammer);
    }

    // 오브젝트를 통째로 끄면 OnDisable에서 구독이 풀려 다시 켤 수 없으므로, 컴포넌트만 끔
    private void SetVisible(bool isVisible)
    {
        _canvas.enabled = isVisible;
        _hammerTrigger.enabled = isVisible;
    }
}
