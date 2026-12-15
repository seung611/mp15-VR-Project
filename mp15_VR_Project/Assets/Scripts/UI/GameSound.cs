using UnityEngine;

/// <summary>
/// 카운트다운(3·2·1, 시작), 피버 시작, 게임 종료 때 알림음을 낸다. 소리 파일 없이 코드로 파형을 만든다.
/// PFB_Countdown 루트에 붙이고 GameManager의 이벤트를 받는다. 어디에 서 있어도 같은 크기로 들리는 2D 소리.
/// </summary>
public class GameSound : MonoBehaviour
{
    private const int SAMPLE_RATE = 44100;
    private const float FADE_LENGTH = 0.01f;    // 음의 앞뒤를 줄이는 시간(초). 없으면 "딱" 하는 잡음이 섞임

    [SerializeField, Range(0f, 1f)] private float _volume = 0.5f;

    private AudioSource _audioSource;
    private AudioClip _tickClip;        // 3, 2, 1
    private AudioClip _goClip;          // 시작
    private AudioClip _feverClip;       // 피버 시작. 올라가는 음
    private AudioClip _gameOverClip;    // 종료. 내려가는 음

    private void Awake()
    {
        _audioSource = gameObject.AddComponent<AudioSource>();
        _audioSource.playOnAwake = false;
        _audioSource.spatialBlend = 0f;

        _tickClip = CreateMelody("GameSound_Tick", 0.12f, 880f);
        _goClip = CreateMelody("GameSound_Go", 0.5f, 1320f);
        _feverClip = CreateMelody("GameSound_Fever", 0.1f, 784f, 988f, 1175f, 1568f);
        _gameOverClip = CreateMelody("GameSound_GameOver", 0.25f, 784f, 659f, 523f);
    }

    private void OnEnable()
    {
        GameManager gameManager = GameManager.Instance;
        if (gameManager == null)
        {
            Debug.LogWarning("GameSound : 씬에 GameManager가 없어 알림음을 낼 수 없음");
            return;
        }

        gameManager.OnCountdownTick += HandleCountdownTick;
        gameManager.OnFeverStarted += HandleFeverStarted;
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
        gameManager.OnFeverStarted -= HandleFeverStarted;
        gameManager.OnStateChanged -= HandleStateChanged;
    }

    private void HandleCountdownTick(int count)
    {
        // 0은 시작 신호
        _audioSource.PlayOneShot(count > 0 ? _tickClip : _goClip, _volume);
    }

    private void HandleFeverStarted()
    {
        _audioSource.PlayOneShot(_feverClip, _volume);
    }

    private void HandleStateChanged(EGameState state)
    {
        if (state == EGameState.GameOver)
        {
            _audioSource.PlayOneShot(_gameOverClip, _volume);
        }
    }

    // 주어진 높이의 음을 noteLength초씩 차례로 이어 붙임
    private static AudioClip CreateMelody(string clipName, float noteLength, params float[] frequencies)
    {
        int noteSampleCount = Mathf.CeilToInt(SAMPLE_RATE * noteLength);
        float[] samples = new float[noteSampleCount * frequencies.Length];
        for (int note = 0; note < frequencies.Length; note++)
        {
            for (int i = 0; i < noteSampleCount; i++)
            {
                float time = (float)i / SAMPLE_RATE;
                float fadeIn = Mathf.Clamp01(time / FADE_LENGTH);
                float fadeOut = Mathf.Clamp01((noteLength - time) / FADE_LENGTH);
                float phase = 2f * Mathf.PI * frequencies[note] * time;
                float wave = Mathf.Sin(phase) + 0.2f * Mathf.Sin(phase * 2f);
                samples[note * noteSampleCount + i] = wave * fadeIn * fadeOut * 0.6f;
            }
        }

        AudioClip clip = AudioClip.Create(clipName, samples.Length, 1, SAMPLE_RATE, false);
        clip.SetData(samples, 0);
        return clip;
    }
}
