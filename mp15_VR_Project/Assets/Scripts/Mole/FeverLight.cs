using UnityEngine;

/// <summary>
/// 피버 타임 동안 판 둘레에 금색 조명을 켜고 은은하게 밝아졌다 어두워지게 한다(기획서 6절 피버 연출).
/// PFB_MoleBoard 루트에 붙인다. 조명은 에셋 없이 시작할 때 코드로 만든다.
/// </summary>
public class FeverLight : MonoBehaviour
{
    [SerializeField] private Color _color = new Color(1f, 0.78f, 0.2f);
    [SerializeField] private int _lightCount = 4;
    [SerializeField] private Vector3 _center = new Vector3(0f, 0.8f, -0.45f);  // 구멍 격자 가운데 위(루트 기준, m)
    [SerializeField] private float _radius = 1f;            // 가운데에서 조명까지(m)
    [SerializeField] private float _range = 2.5f;           // 조명이 닿는 거리(m)
    [SerializeField] private float _minIntensity = 1.5f;
    [SerializeField] private float _maxIntensity = 3f;
    [SerializeField] private float _pulseSpeed = 4f;        // 밝기가 오르내리는 빠르기(라디안/초)

    private Light[] _lights;
    private bool _isOn;

    private void Awake()
    {
        CreateLights();
    }

    private void OnEnable()
    {
        GameManager gameManager = GameManager.Instance;
        if (gameManager == null)
        {
            Debug.LogWarning("FeverLight : 씬에 GameManager가 없어 피버 조명을 쓸 수 없음");
            return;
        }

        gameManager.OnFeverStarted += HandleFeverStarted;
        gameManager.OnStateChanged += HandleStateChanged;

        // 꺼져 있는 동안 피버가 시작됐을 수 있어서 켜질 때 현재 값으로 맞춤
        SetLights(gameManager.IsFever);
    }

    private void Update()
    {
        if (!_isOn)
        {
            return;
        }

        float pulse = (Mathf.Sin(Time.time * _pulseSpeed) + 1f) * 0.5f;
        float intensity = Mathf.Lerp(_minIntensity, _maxIntensity, pulse);
        for (int i = 0; i < _lights.Length; i++)
        {
            _lights[i].intensity = intensity;
        }
    }

    private void OnDisable()
    {
        GameManager gameManager = GameManager.Instance;
        if (gameManager != null)
        {
            gameManager.OnFeverStarted -= HandleFeverStarted;
            gameManager.OnStateChanged -= HandleStateChanged;
        }

        SetLights(false);
    }

    private void HandleFeverStarted()
    {
        SetLights(true);
    }

    private void HandleStateChanged(EGameState state)
    {
        // 피버는 플레이 중에만. 끝나거나 다시 시작하면 끔
        if (state != EGameState.Playing)
        {
            SetLights(false);
        }
    }

    private void SetLights(bool isOn)
    {
        _isOn = isOn;
        for (int i = 0; i < _lights.Length; i++)
        {
            _lights[i].enabled = isOn;
        }
    }

    // 가운데를 둘러싸게 같은 간격으로 포인트 조명을 둠
    private void CreateLights()
    {
        _lights = new Light[_lightCount];
        for (int i = 0; i < _lightCount; i++)
        {
            float angle = (360f / _lightCount) * i + 45f;
            Vector3 offset = Quaternion.Euler(0f, angle, 0f) * Vector3.forward * _radius;

            GameObject lightObject = new GameObject($"FeverLight_{i + 1}");
            lightObject.transform.SetParent(transform, false);
            lightObject.transform.localPosition = _center + offset;

            Light pointLight = lightObject.AddComponent<Light>();
            pointLight.type = LightType.Point;
            pointLight.color = _color;
            pointLight.range = _range;
            pointLight.intensity = _minIntensity;
            pointLight.shadows = LightShadows.None;
            pointLight.enabled = false;
            _lights[i] = pointLight;
        }
    }
}
