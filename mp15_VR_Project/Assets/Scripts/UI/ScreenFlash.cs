using UnityEngine;

/// <summary>
/// 폭탄을 맞히면 눈앞이 잠깐 빨갛게 깜빡이는 연출(기획서 6절). PFB_HUD 루트에 붙인다.
/// 씬을 건드리지 않으려고, 처음 깜빡일 때 플레이어 카메라(Camera.main) 바로 앞에 빨간 판을 코드로 만들어 붙인다.
/// </summary>
public class ScreenFlash : MonoBehaviour
{
    private const string FLASH_SHADER = "Sprites/Default";
    private const int OVERLAY_RENDER_QUEUE = 4000;  // 다른 투명 물체보다 나중에 그려 화면 맨 앞에 보이게 함

    [SerializeField] private Color _flashColor = new Color(1f, 0f, 0f, 0.35f);
    [SerializeField] private float _flashTime = 0.35f;  // 빨갛게 됐다가 사라지기까지(초)
    [SerializeField] private float _distance = 0.15f;   // 카메라에서 빨간 판까지(m). 망치·손보다 가까워야 화면 전체가 물듦
    [SerializeField] private float _size = 1f;          // 빨간 판 한 변(m). 이 거리에서 시야를 다 덮을 만큼

    private Renderer _overlay;
    private Material _material;
    private float _remaining;

    private void OnEnable()
    {
        GameManager gameManager = GameManager.Instance;
        if (gameManager == null)
        {
            Debug.LogWarning("ScreenFlash : 씬에 GameManager가 없어 폭탄 깜빡임을 쓸 수 없음");
            return;
        }

        gameManager.OnHitRegistered += HandleHitRegistered;
    }

    private void Update()
    {
        if (_remaining <= 0f)
        {
            return;
        }

        _remaining -= Time.deltaTime;
        if (_remaining <= 0f)
        {
            _overlay.enabled = false;
            return;
        }

        Color color = _flashColor;
        color.a = _flashColor.a * (_remaining / _flashTime);
        _material.color = color;
    }

    private void OnDisable()
    {
        GameManager gameManager = GameManager.Instance;
        if (gameManager != null)
        {
            gameManager.OnHitRegistered -= HandleHitRegistered;
        }

        _remaining = 0f;
        if (_overlay != null)
        {
            _overlay.enabled = false;
        }
    }

    private void OnDestroy()
    {
        // 빨간 판은 카메라 밑에 붙어 있어서 HUD가 사라져도 남으므로 같이 지움
        if (_overlay != null)
        {
            Destroy(_overlay.gameObject);
        }
        if (_material != null)
        {
            Destroy(_material);
        }
    }

    private void HandleHitRegistered(bool isBomb, int scoreDelta)
    {
        if (!isBomb || !EnsureOverlay())
        {
            return;
        }

        _remaining = _flashTime;
        _material.color = _flashColor;
        _overlay.enabled = true;
    }

    // 빨간 판을 처음 쓸 때 한 번만 만듦. XR Origin 카메라는 시작 뒤에 정해질 수 있어서 Awake가 아닌 여기서 찾음
    private bool EnsureOverlay()
    {
        if (_overlay != null)
        {
            return true;
        }

        Camera camera = Camera.main;
        Shader shader = Shader.Find(FLASH_SHADER);
        if (camera == null || shader == null)
        {
            Debug.LogWarning("ScreenFlash : 메인 카메라나 셰이더를 찾지 못해 깜빡임을 건너뜀");
            return false;
        }

        GameObject overlayObject = GameObject.CreatePrimitive(PrimitiveType.Quad);
        overlayObject.name = "BombFlash";
        // 레이·망치 판정에 걸리지 않게 콜라이더는 지움
        Destroy(overlayObject.GetComponent<Collider>());
        overlayObject.transform.SetParent(camera.transform, false);
        overlayObject.transform.localPosition = new Vector3(0f, 0f, _distance);
        overlayObject.transform.localScale = Vector3.one * _size;

        _material = new Material(shader);
        _material.renderQueue = OVERLAY_RENDER_QUEUE;

        _overlay = overlayObject.GetComponent<Renderer>();
        _overlay.material = _material;
        _overlay.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        _overlay.receiveShadows = false;
        _overlay.enabled = false;
        return true;
    }
}
