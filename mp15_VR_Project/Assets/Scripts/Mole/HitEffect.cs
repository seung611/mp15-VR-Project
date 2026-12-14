using TMPro;
using UnityEngine;

/// <summary>
/// 두더지·폭탄이 맞았을 때 구멍 위에 나오는 연출. 두더지는 노란 별 조각과 "+1" 글자, 폭탄은 주황 폭발 조각과 "-3" 글자.
/// PFB_Mole 루트(움직이지 않는 곳)에 붙이고 Mole의 OnHit 이벤트를 받는다.
/// 파티클과 글자는 에셋 없이 시작할 때 코드로 만든다.
/// </summary>
public class HitEffect : MonoBehaviour
{
    private const string PARTICLE_SHADER = "Sprites/Default";
    private const int DOT_TEXTURE_SIZE = 32;

    [SerializeField] private Mole _mole;
    [SerializeField] private float _effectHeight = 0.25f;   // 두더지 몸 기준 연출이 나오는 높이(m)

    [Header("글자")]
    [SerializeField] private float _popupFontSize = 2.5f;   // TextMeshPro 3D 글자 크기. 10이 약 1m
    [SerializeField] private float _popupRise = 0.3f;       // 떠오르는 높이(m)
    [SerializeField] private float _popupTime = 0.7f;       // 떠올라 사라지기까지(초)
    [SerializeField] private Color _moleTextColor = new Color(1f, 0.85f, 0.1f);
    [SerializeField] private Color _bombTextColor = new Color(1f, 0.25f, 0.2f);

    [Header("파티클")]
    [SerializeField] private int _starCount = 14;
    [SerializeField] private Color _starColor = new Color(1f, 0.9f, 0.3f);
    [SerializeField] private int _blastCount = 40;
    [SerializeField] private Color _blastColor = new Color(1f, 0.45f, 0.1f);

    private static Material _particleMaterial;  // 구멍 9개가 같이 씀

    private ParticleSystem _stars;
    private ParticleSystem _blast;
    private TextMeshPro _popup;
    private Vector3 _popupStart;
    private Color _popupColor;
    private float _popupElapsed = -1f;          // 음수면 글자가 떠 있지 않음

    private void Awake()
    {
        _stars = CreateBurst("Stars", _starColor, 0.4f, 1f, 2f, 0.03f, 0.06f, 0.6f);
        _blast = CreateBurst("Blast", _blastColor, 0.5f, 1.5f, 3f, 0.06f, 0.14f, -0.2f);
        _popup = CreatePopup();
    }

    private void OnEnable()
    {
        if (_mole == null)
        {
            Debug.LogWarning($"HitEffect : Mole이 연결되지 않음 {name}");
            return;
        }

        _mole.OnHit += HandleMoleHit;
    }

    private void Update()
    {
        if (_popupElapsed < 0f)
        {
            return;
        }

        _popupElapsed += Time.deltaTime;
        float progress = _popupElapsed / _popupTime;
        if (progress >= 1f)
        {
            _popupElapsed = -1f;
            _popup.gameObject.SetActive(false);
            return;
        }

        // 처음엔 빠르게 오르다 천천히 멈추고, 뒤쪽 절반 동안 흐려짐
        float rise = 1f - (1f - progress) * (1f - progress);
        _popup.transform.position = _popupStart + Vector3.up * (_popupRise * rise);
        Color color = _popupColor;
        color.a = Mathf.Clamp01((1f - progress) * 2f);
        _popup.color = color;
        FaceCamera(_popup.transform);
    }

    private void OnDisable()
    {
        if (_mole != null)
        {
            _mole.OnHit -= HandleMoleHit;
        }

        _popupElapsed = -1f;
        _popup.gameObject.SetActive(false);
    }

    private void HandleMoleHit(bool isBomb, int scoreDelta)
    {
        Vector3 position = _mole.transform.position + Vector3.up * _effectHeight;

        ParticleSystem burst = isBomb ? _blast : _stars;
        burst.transform.position = position;
        burst.Emit(isBomb ? _blastCount : _starCount);

        // 점수가 안 바뀌었으면(0점에서 폭탄 등) 글자는 띄우지 않음
        if (scoreDelta == 0)
        {
            return;
        }

        _popup.text = scoreDelta > 0 ? $"+{scoreDelta}" : $"{scoreDelta}";
        _popupColor = isBomb ? _bombTextColor : _moleTextColor;
        _popup.color = _popupColor;
        _popupStart = position;
        _popup.transform.position = position;
        FaceCamera(_popup.transform);
        _popup.gameObject.SetActive(true);
        _popupElapsed = 0f;
    }

    // 글자가 항상 플레이어 쪽을 보게 함. 글자 앞면이 -Z라 카메라에서 글자 쪽 방향을 앞으로 둠
    private static void FaceCamera(Transform target)
    {
        Camera camera = Camera.main;
        if (camera == null)
        {
            return;
        }

        Vector3 direction = target.position - camera.transform.position;
        if (direction.sqrMagnitude > 0.0001f)
        {
            target.rotation = Quaternion.LookRotation(direction);
        }
    }

    private TextMeshPro CreatePopup()
    {
        GameObject popupObject = new GameObject("ScorePopup");
        popupObject.transform.SetParent(transform, false);

        TextMeshPro popup = popupObject.AddComponent<TextMeshPro>();
        popup.fontSize = _popupFontSize;
        popup.fontStyle = FontStyles.Bold;
        popup.alignment = TextAlignmentOptions.Center;
        popup.textWrappingMode = TextWrappingModes.NoWrap;
        popup.rectTransform.sizeDelta = new Vector2(1f, 0.5f);

        popupObject.SetActive(false);
        return popup;
    }

    // 한 번에 터지는 파티클. 계속 재생 상태로 두되 스스로는 뿜지 않고, 맞았을 때 Emit으로만 내보냄
    private ParticleSystem CreateBurst(string objectName, Color color, float lifetime,
        float minSpeed, float maxSpeed, float minSize, float maxSize, float gravity)
    {
        GameObject burstObject = new GameObject(objectName);
        burstObject.transform.SetParent(transform, false);

        ParticleSystem burst = burstObject.AddComponent<ParticleSystem>();

        ParticleSystem.MainModule main = burst.main;
        main.loop = true;
        main.startLifetime = new ParticleSystem.MinMaxCurve(lifetime * 0.6f, lifetime);
        main.startSpeed = new ParticleSystem.MinMaxCurve(minSpeed, maxSpeed);
        main.startSize = new ParticleSystem.MinMaxCurve(minSize, maxSize);
        main.startColor = color;
        main.gravityModifier = gravity;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.maxParticles = 100;

        ParticleSystem.EmissionModule emission = burst.emission;
        emission.enabled = false;

        // 위쪽 반구로 퍼지게 함
        ParticleSystem.ShapeModule shape = burst.shape;
        shape.shapeType = ParticleSystemShapeType.Hemisphere;
        shape.radius = 0.05f;
        shape.rotation = new Vector3(-90f, 0f, 0f);

        // 끝으로 갈수록 작아지며 사라짐
        ParticleSystem.SizeOverLifetimeModule sizeOverLifetime = burst.sizeOverLifetime;
        sizeOverLifetime.enabled = true;
        sizeOverLifetime.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 1f, 1f, 0f));

        ParticleSystemRenderer particleRenderer = burstObject.GetComponent<ParticleSystemRenderer>();
        particleRenderer.material = GetParticleMaterial();

        burst.Play();
        return burst;
    }

    // 동그란 점 텍스처를 코드로 그려 쓰는 머티리얼. 파티클 에셋 없이 둥근 조각이 보이게 함
    private static Material GetParticleMaterial()
    {
        if (_particleMaterial != null)
        {
            return _particleMaterial;
        }

        Shader shader = Shader.Find(PARTICLE_SHADER);
        if (shader == null)
        {
            Debug.LogWarning($"HitEffect : {PARTICLE_SHADER} 셰이더를 찾지 못함");
            return null;
        }

        Texture2D dot = new Texture2D(DOT_TEXTURE_SIZE, DOT_TEXTURE_SIZE, TextureFormat.RGBA32, false);
        float center = (DOT_TEXTURE_SIZE - 1) * 0.5f;
        for (int y = 0; y < DOT_TEXTURE_SIZE; y++)
        {
            for (int x = 0; x < DOT_TEXTURE_SIZE; x++)
            {
                float distance = Vector2.Distance(new Vector2(x, y), new Vector2(center, center)) / center;
                float alpha = Mathf.Clamp01((1f - distance) * 3f);
                dot.SetPixel(x, y, new Color(1f, 1f, 1f, alpha));
            }
        }
        dot.Apply();

        _particleMaterial = new Material(shader);
        _particleMaterial.mainTexture = dot;
        return _particleMaterial;
    }
}
