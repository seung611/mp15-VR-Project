using System;
using System.Collections;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;

/// <summary>
/// 플레이어 뒤에 놓인 망치 거치대. XR Socket Interactor에 망치를 꽂아 둔다.
/// 손에서 놓친 망치는 몇 초 뒤 거치대로 돌아오고, 망치가 꽂혀 있는지 시작 버튼에 알려 준다.
/// 씬에서 망치를 소켓 위치에 겹쳐 두면 시작할 때 소켓이 알아서 꽂는다.
/// </summary>
public class HammerStand : MonoBehaviour
{
    [SerializeField] private XRSocketInteractor _socket;
    [SerializeField] private float _returnDelay = 3f;   // 손에서 놓친 뒤 거치대로 돌아오기까지(초)

    private XRGrabInteractable _hammer;     // 한 번이라도 거치대에 꽂혔던 망치. 그 전엔 null
    private Coroutine _returnRoutine;

    public bool HasHammer => _socket.hasSelection;

    public event Action<bool> OnHammerDockChanged;  // true = 꽂힘, false = 꺼냄

    private void OnEnable()
    {
        _socket.selectEntered.AddListener(HandleSocketSelectEntered);
        _socket.selectExited.AddListener(HandleSocketSelectExited);
    }

    private void OnDisable()
    {
        _socket.selectEntered.RemoveListener(HandleSocketSelectEntered);
        _socket.selectExited.RemoveListener(HandleSocketSelectExited);
        StopReturn();
        WatchHammer(null);
    }

    private void HandleSocketSelectEntered(SelectEnterEventArgs args)
    {
        StopReturn();
        WatchHammer(args.interactableObject as XRGrabInteractable);
        Debug.Log("HammerStand : 망치가 거치대에 꽂힘");
        OnHammerDockChanged?.Invoke(true);
    }

    private void HandleSocketSelectExited(SelectExitEventArgs args)
    {
        Debug.Log("HammerStand : 망치를 거치대에서 꺼냄");
        OnHammerDockChanged?.Invoke(false);
    }

    // 망치가 무엇에서든 놓이면 호출됨 (손, 소켓 모두)
    private void HandleHammerSelectExited(SelectExitEventArgs args)
    {
        // 손에서 소켓으로 바로 옮겨 가는 중이거나, 다른 손이 아직 쥐고 있으면 그대로 둠
        if (args.isCanceled || _hammer.isSelected)
        {
            return;
        }

        StopReturn();
        _returnRoutine = StartCoroutine(ReturnAfterDelay());
    }

    // 망치가 손이나 소켓에 잡히면 돌아오기를 취소
    private void HandleHammerSelectEntered(SelectEnterEventArgs args)
    {
        StopReturn();
    }

    private IEnumerator ReturnAfterDelay()
    {
        yield return new WaitForSeconds(_returnDelay);
        _returnRoutine = null;

        // 기다리는 사이 다시 잡혔으면 그대로 둠
        if (_hammer.isSelected)
        {
            yield break;
        }

        ReturnHammer();
    }

    private void ReturnHammer()
    {
        // 떨어지던 속도를 지우고 소켓 위치로 옮긴 뒤 바로 꽂음
        // 물리로 떨어지는 사이 소켓 범위를 벗어나지 않게 인터랙션 매니저로 직접 선택함
        Rigidbody hammerBody = _hammer.GetComponent<Rigidbody>();
        hammerBody.linearVelocity = Vector3.zero;
        hammerBody.angularVelocity = Vector3.zero;

        Transform socketAttach = _socket.GetAttachTransform(_hammer);
        _hammer.transform.SetPositionAndRotation(socketAttach.position, socketAttach.rotation);

        Debug.Log("HammerStand : 놓친 망치를 거치대로 되돌림");
        _socket.interactionManager.SelectEnter((IXRSelectInteractor)_socket, (IXRSelectInteractable)_hammer);
    }

    private void StopReturn()
    {
        if (_returnRoutine == null)
        {
            return;
        }

        StopCoroutine(_returnRoutine);
        _returnRoutine = null;
    }

    // 지켜보는 망치를 바꿈. 같은 망치면 구독을 두 번 하지 않음
    private void WatchHammer(XRGrabInteractable hammer)
    {
        if (_hammer == hammer)
        {
            return;
        }

        if (_hammer != null)
        {
            _hammer.selectEntered.RemoveListener(HandleHammerSelectEntered);
            _hammer.selectExited.RemoveListener(HandleHammerSelectExited);
        }

        _hammer = hammer;

        if (_hammer != null)
        {
            _hammer.selectEntered.AddListener(HandleHammerSelectEntered);
            _hammer.selectExited.AddListener(HandleHammerSelectExited);
        }
    }
}
