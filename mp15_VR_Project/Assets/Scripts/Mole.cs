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
    [Header("종류")]
    [Tooltip("체크하면 폭탄. 보통은 Hole.Spawn()이 정해 준다.")]
    public bool isBomb = false;

    [Tooltip("색을 바꿀 몸통 렌더러 (비워 두면 자기 자신의 Renderer)")]
    [SerializeField] Renderer bodyRenderer;
    [SerializeField] Material moleMaterial;
    [SerializeField] Material bombMaterial;

    [Header("움직임 (단위: m, 초)")]
    [Tooltip("숨은 위치에서 얼마나 올라오는지")]
    [SerializeField] float riseHeight = 0.2f;
    [Tooltip("올라오는 데 걸리는 시간")]
    [SerializeField] float riseTime = 0.15f;
    [Tooltip("올라와서 버티는 시간 (Spawn에서 따로 주지 않을 때 사용)")]
    [SerializeField] float defaultUpTime = 1.5f;
    [Tooltip("안 맞고 그냥 내려가는 시간")]
    [SerializeField] float sinkTime = 0.2f;

    [Header("맞았을 때")]
    [Tooltip("이 태그가 붙은 콜라이더에 닿으면 맞은 것으로 판정")]
    [SerializeField] string hammerTag = "Hammer";
    [Tooltip("맞고 쑥 들어가는 시간 (짧을수록 빠르게 들어감)")]
    [SerializeField] float hitSinkTime = 0.07f;
    [Tooltip("맞는 순간 위아래로 납작해지는 비율 (1 = 안 납작해짐)")]
    [SerializeField, Range(0.3f, 1f)] float hitSquash = 0.6f;

    [Header("혼자 테스트하기 (12/11용, 스포너 생기면 끄기)")]
    [Tooltip("켜면 스포너 없이 혼자 계속 올라왔다 내려간다")]
    [SerializeField] bool testLoop = false;
    [SerializeField] float testInterval = 1f;

    enum State { Hidden, Rising, Up, Sinking }
    State state = State.Hidden;

    /// <summary>올라와 있거나 오르내리는 중이면 true</summary>
    public bool IsBusy => state != State.Hidden;
    /// <summary>이번에 올라온 뒤 이미 맞았는지 (중복 판정 방지)</summary>
    public bool IsHit { get; private set; }

    Vector3 hiddenPos;
    Vector3 shownPos;
    Vector3 baseScale;
    Collider col;
    Coroutine routine;

    void Awake()
    {
        col = GetComponent<Collider>();
        col.isTrigger = true;

        var rb = GetComponent<Rigidbody>();
        rb.isKinematic = true;   // 물리로 떨어지지 않고, 스크립트로만 움직임
        rb.useGravity = false;

        if (bodyRenderer == null) bodyRenderer = GetComponent<Renderer>();

        hiddenPos = transform.localPosition;
        shownPos = hiddenPos + Vector3.up * riseHeight;
        baseScale = transform.localScale;

        col.enabled = false;     // 숨어 있을 땐 맞지 않게
        ApplyLook();
    }

    void Start()
    {
        if (testLoop) StartCoroutine(TestLoop());
    }

    IEnumerator TestLoop()
    {
        while (true)
        {
            yield return new WaitForSeconds(testInterval);
            if (state == State.Hidden) PopUp(isBomb, defaultUpTime);
        }
    }

    // ───────────── 밖에서 부르는 함수 ─────────────

    /// <summary>두더지를 올린다. 이미 나와 있으면 false.</summary>
    public bool PopUp(bool bomb, float upTime)
    {
        if (state != State.Hidden) return false;

        isBomb = bomb;
        ApplyLook();
        IsHit = false;
        routine = StartCoroutine(PopRoutine(upTime > 0f ? upTime : defaultUpTime));
        return true;
    }

    /// <summary>게임 종료 등에서 즉시 숨긴다.</summary>
    public void ForceHide()
    {
        if (routine != null) StopCoroutine(routine);
        routine = null;
        col.enabled = false;
        transform.localPosition = hiddenPos;
        transform.localScale = baseScale;
        state = State.Hidden;
    }

    /// <summary>망치에 맞았을 때. 처음 한 번만 처리하고 true를 돌려준다.</summary>
    public bool Hit()
    {
        if (IsHit) return false;
        if (state != State.Rising && state != State.Up) return false;

        IsHit = true;

        // 점수 알리기 (GameManager가 씬에 없으면 건너뜀 → 12/11 단독 테스트 가능)
        int points = 0;
        if (GameManager.Instance != null && GameManager.Instance.IsPlaying)
            points = GameManager.Instance.RegisterHit(isBomb);

        Debug.Log($"[Mole] {name} 맞음! 폭탄={isBomb}, 점수={points}");
        // TODO(12/14): points로 "+1" 글자, 진동·소리·파티클(HitFeedback) 호출

        if (routine != null) StopCoroutine(routine);
        transform.localScale = new Vector3(baseScale.x, baseScale.y * hitSquash, baseScale.z);
        routine = StartCoroutine(SinkRoutine(hitSinkTime));
        return true;
    }

    // ───────────── 충돌 ─────────────

    void OnTriggerEnter(Collider other)
    {
        if (!IsHammer(other)) return;
        Hit();
    }

    bool IsHammer(Collider other)
    {
        // 망치 머리 콜라이더에 태그가 있거나, 그 콜라이더의 Rigidbody 오브젝트에 태그가 있으면 OK
        if (other.CompareTag(hammerTag)) return true;
        var rb = other.attachedRigidbody;
        return rb != null && rb.CompareTag(hammerTag);
    }

    // ───────────── 움직임 ─────────────

    IEnumerator PopRoutine(float upTime)
    {
        state = State.Rising;
        transform.localScale = baseScale;
        col.enabled = true;   // 올라오는 중에도 맞을 수 있음
        yield return Move(hiddenPos, shownPos, riseTime);

        state = State.Up;
        yield return new WaitForSeconds(upTime);

        yield return SinkRoutine(sinkTime);
    }

    IEnumerator SinkRoutine(float time)
    {
        state = State.Sinking;
        col.enabled = false;  // 내려가는 중엔 판정 없음
        yield return Move(transform.localPosition, hiddenPos, time);

        transform.localScale = baseScale;
        state = State.Hidden;
        routine = null;
    }

    IEnumerator Move(Vector3 from, Vector3 to, float time)
    {
        float t = 0f;
        while (t < time)
        {
            t += Time.deltaTime;
            float k = Mathf.Clamp01(t / time);
            k = 1f - (1f - k) * (1f - k);   // 처음엔 빠르고 끝에서 느려짐 (ease-out)
            transform.localPosition = Vector3.LerpUnclamped(from, to, k);
            yield return null;
        }
        transform.localPosition = to;
    }

    void ApplyLook()
    {
        if (bodyRenderer == null) return;
        var mat = isBomb ? bombMaterial : moleMaterial;
        if (mat != null) bodyRenderer.sharedMaterial = mat;
    }

    void OnDisable()
    {
        // 오브젝트가 꺼졌다 켜져도 숨은 상태에서 다시 시작
        if (col != null) ForceHide();
    }

    // 인스펙터 우클릭 메뉴로 헤드셋 없이 테스트
    [ContextMenu("테스트: 올라오기")]
    void TestPopUp() => PopUp(isBomb, defaultUpTime);

    [ContextMenu("테스트: 맞히기")]
    void TestHit() => Hit();
}
