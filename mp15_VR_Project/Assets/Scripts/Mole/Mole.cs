using System.Collections;
using UnityEngine;

/// <summary>
/// 두더지(또는 폭탄) 한 마리.
/// 올라오기 → 대기 → 내려가기를 반복하고, Tag가 "Hammer"인 콜라이더에 닿으면
/// 딱 한 번만 판정한 뒤 쑥 들어간다.
///
/// 붙이는 곳: Hole의 자식 오브젝트 (Capsule + 눈 2개).
/// 필요한 컴포넌트: Collider(Is Trigger, 자동으로 켜짐), Rigidbody(Is Kinematic, 자동으로 켜짐).
/// 시작 위치 = 숨어 있는 위치. 판 윗면보다 아래에 놓아 두세요.
/// </summary>
[RequireComponent(typeof(Collider))]
[RequireComponent(typeof(Rigidbody))]
public class Mole : MonoBehaviour
{
    public const string HAMMER_TAG = "Hammer";

    [Header("종류")]
    [Tooltip("체크하면 폭탄. 보통은 Hole.Spawn()이 정해 준다.")]
    [SerializeField] private bool _isBomb = false;

    [Tooltip("색을 바꿀 렌더러 (비워 두면 자기 자신의 Renderer)")]
    [SerializeField] private Renderer _bodyRenderer;
    [SerializeField] private Material _moleMaterial;
    [SerializeField] private Material _bombMaterial;

    [Header("움직임 (단위: m, 초)")]
    [Tooltip("숨은 위치에서 얼마나 올라오는지")]
    [SerializeField] private float _riseHeight = 0.2f;
    [Tooltip("올라오는 데 걸리는 시간")]
    [SerializeField] private float _riseTime = 0.15f;
    [Tooltip("올라와서 버티는 시간 (Spawn에서 따로 주지 않을 때 사용)")]
    [SerializeField] private float _defaultUpTime = 1.5f;
    [Tooltip("안 맞고 그냥 내려가는 시간")]
    [SerializeField] private float _sinkTime = 0.2f;

    [Header("맞았을 때")]
    [Tooltip("맞고 쑥 들어가는 시간 (짧을수록 빠르게 들어감)")]
    [SerializeField] private float _hitSinkTime = 0.07f;
    [Tooltip("맞는 순간 위아래로 납작해지는 비율 (1 = 안 납작해짐)")]
    [SerializeField, Range(0.3f, 1f)] private float _hitSquash = 0.6f;

    [Header("혼자 테스트하기 (스포너 생기면 끄기)")]
    [Tooltip("켜면 스포너 없이 혼자 계속 올라왔다 내려간다")]
    [SerializeField] private bool _isTestLoopEnabled = false;
    [SerializeField] private float _testInterval = 1f;

    private EState _state = EState.Hidden;
    private Vector3 _hiddenPosition;
    private Vector3 _shownPosition;
    private Vector3 _baseScale;
    private Collider _collider;
    private Coroutine _routine;

    public bool IsBomb => _isBomb;

    /// <summary>
    /// 올라와 있거나 오르내리는 중이면 true
    /// </summary>
    public bool IsBusy => _state != EState.Hidden;

    /// <summary>
    /// 이번에 올라온 뒤 이미 맞았는지 (중복 판정 방지)
    /// </summary>
    public bool IsHit { get; private set; }

    private enum EState
    {
        Hidden,
        Rising,
        Up,
        Sinking
    }

    private void Awake()
    {
        _collider = GetComponent<Collider>();
        _collider.isTrigger = true;

        Rigidbody body = GetComponent<Rigidbody>();
        // 물리로 떨어지지 않고 스크립트로만 움직이게
        body.isKinematic = true;
        body.useGravity = false;

        if (_bodyRenderer == null)
        {
            _bodyRenderer = GetComponent<Renderer>();
        }

        _hiddenPosition = transform.localPosition;
        _shownPosition = _hiddenPosition + Vector3.up * _riseHeight;
        _baseScale = transform.localScale;

        // 숨어 있을 땐 맞지 않게
        _collider.enabled = false;
        ApplyLook();
    }

    private void Start()
    {
        if (_isTestLoopEnabled)
        {
            StartCoroutine(TestLoop());
        }
    }

    private void OnDisable()
    {
        // 오브젝트가 꺼졌다 켜져도 숨은 상태에서 다시 시작
        if (_collider != null)
        {
            ForceHide();
        }
    }

    private void OnTriggerEnter(Collider other)
    {
        if (!IsHammer(other))
        {
            return;
        }
        Hit();
    }

    /// <summary>
    /// 두더지를 올린다. 이미 나와 있으면 false
    /// </summary>
    public bool PopUp(bool isBomb, float upTime)
    {
        if (_state != EState.Hidden)
        {
            return false;
        }

        _isBomb = isBomb;
        ApplyLook();
        IsHit = false;
        _routine = StartCoroutine(PopRoutine(upTime > 0f ? upTime : _defaultUpTime));
        return true;
    }

    /// <summary>
    /// 게임 종료 등에서 즉시 숨긴다
    /// </summary>
    public void ForceHide()
    {
        if (_routine != null)
        {
            StopCoroutine(_routine);
        }
        _routine = null;
        _collider.enabled = false;
        transform.localPosition = _hiddenPosition;
        transform.localScale = _baseScale;
        _state = EState.Hidden;
    }

    /// <summary>
    /// 망치에 맞았을 때. 처음 한 번만 처리하고 true를 돌려준다
    /// </summary>
    public bool Hit()
    {
        if (IsHit)
        {
            return false;
        }
        if (_state != EState.Rising && _state != EState.Up)
        {
            return false;
        }

        IsHit = true;

        // GameManager가 씬에 없으면 점수 처리를 건너뜀 → 두더지만 놓고 단독 테스트 가능
        int points = 0;
        if (GameManager.Instance != null && GameManager.Instance.IsPlaying)
        {
            points = GameManager.Instance.RegisterHit(_isBomb);
        }

        // TODO(seung611): 12/11 타격 테스트 끝나면 삭제
        Debug.Log($"Mole : {name} 맞음 - 폭탄 {_isBomb}, 점수 {points}");
        // TODO(seung611): 12/14 points로 "+1" 글자, 진동·소리·파티클 호출

        if (_routine != null)
        {
            StopCoroutine(_routine);
        }
        transform.localScale = new Vector3(_baseScale.x, _baseScale.y * _hitSquash, _baseScale.z);
        _routine = StartCoroutine(SinkRoutine(_hitSinkTime));
        return true;
    }

    private IEnumerator TestLoop()
    {
        while (true)
        {
            yield return new WaitForSeconds(_testInterval);

            // 게임 플레이 중에는 스포너만 두더지를 올림
            bool isGamePlaying = GameManager.Instance != null && GameManager.Instance.IsPlaying;
            if (_state == EState.Hidden && !isGamePlaying)
            {
                PopUp(_isBomb, _defaultUpTime);
            }
        }
    }

    private bool IsHammer(Collider other)
    {
        // 망치 머리 콜라이더에 태그가 있거나, 그 콜라이더의 Rigidbody 오브젝트에 태그가 있으면 망치로 봄
        if (other.CompareTag(HAMMER_TAG))
        {
            return true;
        }
        Rigidbody otherBody = other.attachedRigidbody;
        return otherBody != null && otherBody.CompareTag(HAMMER_TAG);
    }

    private IEnumerator PopRoutine(float upTime)
    {
        _state = EState.Rising;
        transform.localScale = _baseScale;
        // 올라오는 중에도 맞을 수 있게 미리 켬
        _collider.enabled = true;
        yield return Move(_hiddenPosition, _shownPosition, _riseTime);

        _state = EState.Up;
        yield return new WaitForSeconds(upTime);

        yield return SinkRoutine(_sinkTime);
    }

    private IEnumerator SinkRoutine(float duration)
    {
        _state = EState.Sinking;
        // 내려가는 중엔 판정 없음
        _collider.enabled = false;
        yield return Move(transform.localPosition, _hiddenPosition, duration);

        transform.localScale = _baseScale;
        _state = EState.Hidden;
        _routine = null;
    }

    private IEnumerator Move(Vector3 from, Vector3 to, float duration)
    {
        float elapsed = 0f;
        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float progress = Mathf.Clamp01(elapsed / duration);
            // 처음엔 빠르고 끝에서 느려지게 (ease-out)
            progress = 1f - (1f - progress) * (1f - progress);
            transform.localPosition = Vector3.LerpUnclamped(from, to, progress);
            yield return null;
        }
        transform.localPosition = to;
    }

    private void ApplyLook()
    {
        if (_bodyRenderer == null)
        {
            return;
        }

        Material material = _isBomb ? _bombMaterial : _moleMaterial;
        if (material != null)
        {
            _bodyRenderer.sharedMaterial = material;
        }
    }

    // 인스펙터 우클릭 메뉴로 헤드셋 없이 테스트
    [ContextMenu("테스트: 올라오기")]
    private void TestPopUp()
    {
        PopUp(_isBomb, _defaultUpTime);
    }

    [ContextMenu("테스트: 맞히기")]
    private void TestHit()
    {
        Hit();
    }
}
