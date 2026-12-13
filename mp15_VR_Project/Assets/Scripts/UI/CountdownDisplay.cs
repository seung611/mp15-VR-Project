using System.Collections;
using TMPro;
using UnityEngine;

/// <summary>
/// 시작 버튼 자리에 뜨는 카운트다운. 3, 2, 1 숫자를 보여 주고 0이 되면 "GO!"를 잠깐 띄운 뒤 숨는다.
/// 숫자가 바뀔 때마다 크게 나타났다가 원래 크기로 줄어든다.
/// </summary>
public class CountdownDisplay : MonoBehaviour
{
    private const string GO_TEXT = "GO!";

    [SerializeField] private Canvas _canvas;            // 끄면 글자가 안 보임
    [SerializeField] private TMP_Text _countText;

    [Header("색")]
    [SerializeField] private Color _numberColor = new Color(1f, 0.8f, 0.1f);   // 3, 2, 1 (시작 화면 제목과 같은 노랑)
    [SerializeField] private Color _goColor = new Color(0.2f, 0.9f, 0.3f);     // GO! (시작 버튼과 비슷한 초록)

    [Header("연출")]
    [SerializeField] private float _goShowSeconds = 0.5f;   // GO!가 떠 있는 시간
    [SerializeField] private float _popScale = 1.5f;        // 숫자가 처음 나타날 때 크기 배수
    [SerializeField] private float _popDuration = 0.3f;     // 원래 크기로 줄어드는 데 걸리는 시간

    private Coroutine _showRoutine;

    private void OnEnable()
    {
        // 처음엔 숨겨 두고, 카운트다운 이벤트가 오면 보임
        SetVisible(false);

        GameManager gameManager = GameManager.Instance;
        if (gameManager == null)
        {
            Debug.LogWarning("CountdownDisplay : 씬에 GameManager가 없어 카운트다운을 표시할 수 없음");
            return;
        }

        gameManager.OnCountdownTick += HandleCountdownTick;
        gameManager.OnStateChanged += HandleStateChanged;
    }

    private void OnDisable()
    {
        // 씬을 닫을 때 GameManager가 먼저 지워졌을 수 있음
        GameManager gameManager = GameManager.Instance;
        if (gameManager == null)
        {
            return;
        }

        gameManager.OnCountdownTick -= HandleCountdownTick;
        gameManager.OnStateChanged -= HandleStateChanged;
    }

    private void HandleCountdownTick(int count)
    {
        bool isGo = count <= 0;
        _countText.text = isGo ? GO_TEXT : $"{count}";
        _countText.color = isGo ? _goColor : _numberColor;
        SetVisible(true);

        // 앞 숫자의 연출이 남아 있으면 끊고 새 숫자로 다시 시작
        StopShowRoutine();
        _showRoutine = StartCoroutine(ShowRoutine(isGo));
    }

    private void HandleStateChanged(EGameState state)
    {
        // GO!는 Playing이 된 뒤에도 잠깐 보여야 해서, 대기·종료로 바뀔 때만 바로 숨김
        if (state == EGameState.Ready || state == EGameState.GameOver)
        {
            StopShowRoutine();
            SetVisible(false);
        }
    }

    private IEnumerator ShowRoutine(bool isGo)
    {
        RectTransform textRect = _countText.rectTransform;
        float elapsed = 0f;
        while (elapsed < _popDuration)
        {
            float scale = Mathf.Lerp(_popScale, 1f, elapsed / _popDuration);
            textRect.localScale = Vector3.one * scale;
            elapsed += Time.deltaTime;
            yield return null;
        }
        textRect.localScale = Vector3.one;

        // 숫자는 다음 숫자가 올 때까지 그대로 두고, GO!만 시간이 지나면 숨김
        if (isGo)
        {
            yield return new WaitForSeconds(Mathf.Max(0f, _goShowSeconds - _popDuration));
            SetVisible(false);
        }

        _showRoutine = null;
    }

    private void StopShowRoutine()
    {
        if (_showRoutine == null)
        {
            return;
        }

        StopCoroutine(_showRoutine);
        _showRoutine = null;
    }

    private void SetVisible(bool isVisible)
    {
        _canvas.enabled = isVisible;
    }
}
