using System;
using System.Collections;
using UnityEngine;

/// <summary>
/// 구멍에서 올라왔다 내려가는 두더지. 망치(Hammer 태그)에 맞으면 GameManager에 점수를 한 번만 알린다.
/// 언제 올라올지와 두더지·폭탄 여부는 MoleSpawner가 Show로 정한다.
/// 콜라이더, kinematic Rigidbody와 같은 오브젝트에 붙인다.
/// </summary>
[RequireComponent(typeof(Collider))]
public class Mole : MonoBehaviour
{
    public const string HAMMER_TAG = "Hammer";

    [Header("모델")]
    [SerializeField] private GameObject _moleModel;
    [SerializeField] private GameObject _bombModel;

    [Header("움직임")]
    [SerializeField] private float _riseHeight = 0.2f;      // 숨었을 때 얼마나 아래로 내려가 있는지(m)
    [SerializeField] private float _riseTime = 0.15f;
    [SerializeField] private float _sinkTime = 0.2f;
    [SerializeField] private float _hitSinkTime = 0.08f;    // 맞았을 때는 더 빨리 숨음
    [SerializeField] private float _hitSquash = 0.6f;       // 맞았을 때 세로로 눌리는 비율

    private EState _state = EState.Hidden;
    private bool _isBomb;
    private Vector3 _shownPosition;
    private Vector3 _hiddenPosition;
    private Vector3 _baseScale;
    private Collider _collider;
    private Coroutine _moveRoutine;

    public bool IsBomb => _isBomb;
    public bool IsHidden => _state == EState.Hidden;

    public event Action<bool, int> OnHit;   // (폭탄인지, 실제로 바뀐 점수). 구멍 위 연출이 받음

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

        Hit(other);
    }

    /// <summary>
    /// 두더지 또는 폭탄으로 올라와서 upTime초 버틴 뒤 내려간다. 이미 나와 있으면 무시한다.
    /// </summary>
    public void Show(bool isBomb, float upTime)
    {
        if (_state != EState.Hidden)
        {
            return;
        }

        _isBomb = isBomb;
        ApplyModel();
        StartMove(ShowRoutine(upTime));
    }

    /// <summary>
    /// 움직이던 중이어도 바로 숨은 상태로 되돌린다. 게임이 끝났을 때 스포너가 호출한다.
    /// </summary>
    public void Hide()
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

    private void Hit(Collider hammerHead)
    {
        int scoreDelta = 0;
        if (GameManager.Instance != null)
        {
            scoreDelta = GameManager.Instance.RegisterHit(_isBomb);
        }

        // 친 망치의 쥔 손 컨트롤러를 진동시킴. 망치 머리 콜라이더는 망치 루트의 자식이라 부모에서 찾음
        HitFeedback feedback = hammerHead.GetComponentInParent<HitFeedback>();
        if (feedback != null)
        {
            feedback.PlayHit(_isBomb);
        }

        // 글자·파티클 같은 구멍 위 연출은 이 이벤트를 받아서 함
        OnHit?.Invoke(_isBomb, scoreDelta);

        transform.localScale = new Vector3(_baseScale.x, _baseScale.y * _hitSquash, _baseScale.z);
        StartMove(SinkRoutine(_hitSinkTime));
    }

    // 두더지와 폭탄은 같은 Body에 붙은 모델만 바꿔 끼움. 움직임·판정은 같이 씀
    private void ApplyModel()
    {
        if (_moleModel == null || _bombModel == null)
        {
            Debug.LogWarning($"Mole : 두더지·폭탄 모델이 연결되지 않음 {name}");
            return;
        }

        _moleModel.SetActive(!_isBomb);
        _bombModel.SetActive(_isBomb);
    }

    private void StartMove(IEnumerator routine)
    {
        if (_moveRoutine != null)
        {
            StopCoroutine(_moveRoutine);
        }
        _moveRoutine = StartCoroutine(routine);
    }

    private IEnumerator ShowRoutine(float upTime)
    {
        _state = EState.Rising;
        _collider.enabled = true;
        yield return MoveTo(_shownPosition, _riseTime);

        _state = EState.Up;
        yield return new WaitForSeconds(upTime);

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
}
