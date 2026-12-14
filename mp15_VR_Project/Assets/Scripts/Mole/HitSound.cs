using UnityEngine;

/// <summary>
/// 두더지를 맞히면 "뽁", 폭탄을 맞히면 "펑" 소리를 낸다. 소리 파일 없이 처음 쓸 때 코드로 파형을 만든다(사용자 12/14 선택).
/// PFB_Mole 루트에 붙이고 Mole의 OnHit 이벤트를 받는다. 소리는 구멍 위치에서 들리는 3D 소리.
/// </summary>
public class HitSound : MonoBehaviour
{
    private const int SAMPLE_RATE = 44100;
    private const float POP_LENGTH = 0.15f;     // "뽁" 길이(초)
    private const float BOOM_LENGTH = 0.6f;     // "펑" 길이(초)

    [SerializeField] private Mole _mole;
    [SerializeField] private float _popVolume = 0.8f;
    [SerializeField] private float _boomVolume = 1f;
    [SerializeField] private float _pitchRange = 0.1f;  // 두더지 소리가 매번 같게 들리지 않게 음높이를 이만큼 흔듦

    private static AudioClip _popClip;      // 구멍 9개가 같이 씀
    private static AudioClip _boomClip;

    private AudioSource _audioSource;

    private void Awake()
    {
        _audioSource = gameObject.AddComponent<AudioSource>();
        _audioSource.playOnAwake = false;
        _audioSource.spatialBlend = 1f;
        _audioSource.minDistance = 1f;
        _audioSource.maxDistance = 10f;

        if (_popClip == null)
        {
            _popClip = CreatePop();
            _boomClip = CreateBoom();
        }
    }

    private void OnEnable()
    {
        if (_mole == null)
        {
            Debug.LogWarning($"HitSound : Mole이 연결되지 않음 {name}");
            return;
        }

        _mole.OnHit += HandleMoleHit;
    }

    private void OnDisable()
    {
        if (_mole != null)
        {
            _mole.OnHit -= HandleMoleHit;
        }
    }

    private void HandleMoleHit(bool isBomb, int scoreDelta)
    {
        if (isBomb)
        {
            _audioSource.pitch = 1f;
            _audioSource.PlayOneShot(_boomClip, _boomVolume);
            return;
        }

        _audioSource.pitch = 1f + Random.Range(-_pitchRange, _pitchRange);
        _audioSource.PlayOneShot(_popClip, _popVolume);
    }

    // 높은 음에서 낮은 음으로 빠르게 떨어지며 사라지는 소리. 뿅망치로 맞는 느낌
    private static AudioClip CreatePop()
    {
        int sampleCount = Mathf.CeilToInt(SAMPLE_RATE * POP_LENGTH);
        float[] samples = new float[sampleCount];
        float phase = 0f;
        for (int i = 0; i < sampleCount; i++)
        {
            float time = (float)i / SAMPLE_RATE;
            float frequency = Mathf.Lerp(900f, 250f, time / POP_LENGTH);
            phase += 2f * Mathf.PI * frequency / SAMPLE_RATE;
            float envelope = Mathf.Exp(-time * 25f);
            samples[i] = (Mathf.Sin(phase) + 0.3f * Mathf.Sin(phase * 2f)) * envelope * 0.6f;
        }

        AudioClip clip = AudioClip.Create("HitSound_Pop", sampleCount, 1, SAMPLE_RATE, false);
        clip.SetData(samples, 0);
        return clip;
    }

    // 잡음을 뭉개서 만든 폭발음에 낮은 "쿵"을 섞음
    private static AudioClip CreateBoom()
    {
        int sampleCount = Mathf.CeilToInt(SAMPLE_RATE * BOOM_LENGTH);
        float[] samples = new float[sampleCount];
        float filtered = 0f;
        for (int i = 0; i < sampleCount; i++)
        {
            float time = (float)i / SAMPLE_RATE;
            // 한 번 거른 잡음이라 지직거리지 않고 묵직하게 들림
            filtered += (Random.Range(-1f, 1f) - filtered) * 0.15f;
            float noise = filtered * Mathf.Exp(-time * 6f) * 2.5f;
            float thump = Mathf.Sin(2f * Mathf.PI * 60f * time) * Mathf.Exp(-time * 10f);
            samples[i] = Mathf.Clamp((noise + thump) * 0.7f, -1f, 1f);
        }

        AudioClip clip = AudioClip.Create("HitSound_Boom", sampleCount, 1, SAMPLE_RATE, false);
        clip.SetData(samples, 0);
        return clip;
    }
}
