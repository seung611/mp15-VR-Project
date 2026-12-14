using UnityEngine;

/// <summary>
/// 카운트다운·플레이 중에는 걷기·텔레포트를 막고, 대기·결과 화면에서만 움직이게 한다.
/// 회전은 막지 않는다(판 앞에 선 채로 몸 방향만 바꾸는 건 게임에 방해가 안 됨).
/// </summary>
public class LocomotionLock : MonoBehaviour
{
    // XR Origin > Locomotion 아래 Move, Teleportation 오브젝트를 연결
    [SerializeField] private GameObject[] _lockedObjects;

    private void OnEnable()
    {
        GameManager gameManager = GameManager.Instance;
        if (gameManager == null)
        {
            Debug.LogWarning("LocomotionLock : 씬에 GameManager가 없어 이동 잠금을 쓸 수 없음");
            return;
        }

        gameManager.OnStateChanged += HandleStateChanged;

        // 꺼져 있는 동안 지나간 상태 변화는 못 받으므로, 켜질 때 현재 상태로 맞춤
        HandleStateChanged(gameManager.State);
    }

    private void OnDisable()
    {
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
        // 카운트다운부터 막아야 시작 버튼을 누른 자리(판 앞)에서 게임이 시작됨
        bool canMove = state == EGameState.Ready || state == EGameState.GameOver;

        foreach (GameObject lockedObject in _lockedObjects)
        {
            if (lockedObject == null)
            {
                continue;
            }

            lockedObject.SetActive(canMove);
        }

        Debug.Log($"LocomotionLock : 이동 {(canMove ? "켬" : "끔")} ({state})");
    }
}
