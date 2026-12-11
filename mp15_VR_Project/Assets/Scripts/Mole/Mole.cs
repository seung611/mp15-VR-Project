using System.Collections;
using UnityEngine;

/// <summary>
/// 구멍에서 올라왔다 내려가는 두더지. 망치(Hammer 태그)에 맞으면 GameManager에 점수를 한 번만 알린다.
/// 콜라이더, kinematic Rigidbody와 같은 오브젝트에 붙인다.
/// </summary>
[RequireComponent(typeof(Collider))]
public class Mole : MonoBehaviour
{
    public const string HAMMER_TAG = "Hammer";

    [Header("종류")]
    [SerializeField] private bool _isBomb = false;

    [Header("움직임")]
    [SerializeField] private float _riseHeight = 0.2f;      // 숨었을 때 얼마나 아래로 내려가 있는지(m)
    [SerializeField] private float _riseTime = 0.15f;
    [SerializeField] private float _upTime = 1.5f;          // 올라와서 버티는 시간
    [SerializeField] private float _sinkTime = 0.2f;
    [SerializeField] private float _hitSinkTime = 0.08f;    // 맞았을 때는 더 빨리 숨음
    [SerializeField] private float _hitSquash = 0.6f;       // 맞았을 때 세로로 눌리는 비율

    [Header("테스트")]
    [SerializeField] private bool _isTestLoopEnabled = false;
    [SerializeField] private float _testInterval = 1f;

    private EState _state = EState.Hidden;
    private Vector3 _shownPosition;
    private Vector3 _hiddenPosition;
    private Vector3 _baseScale;
    private Collider _collider;
    private Coroutine _moveRoutine;

    public bool IsBomb => _isBomb;
    public bool IsHidden => _state == EState.Hidden;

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

        // 프리팹에 놓인 위치를 "올라온 위치"로 보고, 거기서 _riseHeight만큼 아래를 숨은 위치로 씀
        _shownPosition = transform.localPosition;
        _hiddenPosition = _shownPosition - Vector3.up * _riseHeight;
        _baseScale = transform.localScale;
        Hide();
    }

    private void OnEnable()
    {
        if (_isTestLoopEnabled)
        {
            StartCoroutine(TestLoop());
        }
    }

    private void OnDisable()
    {
        // 꺼졌다 켜져도 숨은 상태에서 다시 시작
        Hide();
    }

    private void OnTriggerEnter(Collider other)
    {
        if (!other.CompareTag(HAMMER_TAG))
        {
            return;
        }

        // 올라오는 중이거나 올라와 있을 때만 맞음. 내려가는 중에는 한 번 더 맞지 않게 막음
        if (_state != EState.Rising && _state != EState.Up)
        {
            return;
        }

        Hit();
    }

    /// <summary>
    /// 구멍에서 올라온다. 이미 나와 있으면 무시한다.
    /// </summary>
    public void PopUp()
    {
        if (_state != EState.Hidden)
        {
            return;
        }

        StartMove(PopUpRoutine());
    }

    private void Hit()
    {
        int points = 0;
        if (GameManager.Instance != null)
        {
            points = GameManager.Instance.RegisterHit(_isBomb);
        }

        // TODO(seung611): 스포너 단계에서 타격 확인이 끝나면 로그 삭제
        Debug.Log($"Mole : {name} {(_isBomb ? "폭탄" : "두더지")} 맞음, 점수 변화 {points}");

        transform.localScale = new Vector3(_baseScale.x, _baseScale.y * _hitSquash, _baseScale.z);
        StartMove(SinkRoutine(_hitSinkTime));
    }

    private void Hide()
    {
        if (_moveRoutine != null)
        {
            StopCoroutine(_moveRoutine);
            _moveRoutine = null;
        }

        transform.localPosition = _hiddenPosition;
        transform.localScale = _baseScale;
        _collider.enabled = false;
        _state = EState.Hidden;
    }

    private void StartMove(IEnumerator routine)
    {
        if (_moveRoutine != null)
        {
            StopCoroutine(_moveRoutine);
        }
        _moveRoutine = StartCoroutine(routine);
    }

    private IEnumerator PopUpRoutine()
    {
        _state = EState.Rising;
        _collider.enabled = true;
        yield return MoveTo(_shownPosition, _riseTime);

        _state = EState.Up;
        yield return new WaitForSeconds(_upTime);

        yield return SinkRoutine(_sinkTime);
    }

    private IEnumerator SinkRoutine(float duration)
    {
        // 내려가는 동안에는 다시 맞지 않게 콜라이더를 끔
        _state = EState.Sinking;
        _collider.enabled = false;
        yield return MoveTo(_hiddenPosition, duration);

        transform.localScale = _baseScale;
        _state = EState.Hidden;
        _moveRoutine = null;
    }

    private IEnumerator MoveTo(Vector3 target, float duration)
    {
        Vector3 start = transform.localPosition;
        float elapsed = 0f;
        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            transform.localPosition = Vector3.Lerp(start, target, elapsed / duration);
            yield return null;
        }
        transform.localPosition = target;
    }

    // 스포너가 생기기 전까지 혼자 올라와서 타격을 시험해 볼 수 있게 함
    // TODO(seung611): 스포너 단계에서 게임 플레이 중에는 쉬도록 수정
    private IEnumerator TestLoop()
    {
        while (true)
        {
            yield return new WaitForSeconds(_testInterval);
            PopUp();
        }
    }
}
