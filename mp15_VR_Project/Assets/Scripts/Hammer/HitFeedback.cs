using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;

/// <summary>
/// 망치의 손맛 담당. 손이 닿으면(Hover) 살짝 밝아지고 약한 진동, 쥐고 트리거(Activate)를 당기면 반짝 + 짧은 진동,
/// 두더지·폭탄을 맞히면(Mole이 PlayHit 호출) 쥔 손 컨트롤러를 진동시키고 보이는 망치 모델만 살짝 튕겨 반동을 낸다.
/// PFB_Hammer 루트(XR Grab Interactable과 같은 오브젝트)에 붙인다.
/// </summary>
[RequireComponent(typeof(XRGrabInteractable))]
public class HitFeedback : MonoBehaviour
{
    private const string URP_BASE_COLOR = "_BaseColor";
    private const string LEGACY_COLOR = "_Color";

    [Header("진동 (세기 0~1, 길이 초)")]
    [SerializeField] private float _hoverAmplitude = 0.15f;
    [SerializeField] private float _hoverDuration = 0.03f;
    [SerializeField] private float _activateAmplitude = 0.3f;
    [SerializeField] private float _activateDuration = 0.05f;
    [SerializeField] private float _moleHitAmplitude = 0.5f;
    [SerializeField] private float _moleHitDuration = 0.08f;
    [SerializeField] private float _bombHitAmplitude = 1f;
    [SerializeField] private float _bombHitDuration = 0.25f;

    [Header("반동")]
    [SerializeField] private Transform _model;              // 튕길 망치 모양(PFB_Hammer의 Model 자식). 판정 콜라이더는 따로라 영향 없음
    [SerializeField] private float _recoilAngle = 15f;      // 맞힌 순간 머리가 뒤로 튕기는 각도(도)
    [SerializeField] private float _recoilTime = 0.12f;     // 튕겼다 제자리로 돌아오기까지(초)

    [Header("색")]
    [SerializeField] private Color _highlightColor = new Color(1f, 0.95f, 0.6f);
    [SerializeField] private float _hoverBlend = 0.35f;     // Hover 때 원래 색에서 강조색으로 섞는 비율
    [SerializeField] private float _flashTime = 0.15f;      // 트리거 반짝이 원래 색으로 돌아오기까지(초)

    private XRGrabInteractable _grab;
    private Renderer[] _renderers;
    private Color[][] _baseColors;          // 렌더러별, 머티리얼 칸별 원래 색
    private string[][] _colorProperties;    // 같은 칸의 색 속성 이름. 색이 없는 머티리얼은 null
    private MaterialPropertyBlock _block;
    private XRBaseInputInteractor _holder;  // 지금 망치를 쥔 손. 안 쥐었으면 null
    private bool _isHovered;
    private float _flashRemaining;
    private Vector3 _modelBasePosition;
    private Quaternion _modelBaseRotation;
    private float _recoilElapsed = -1f;     // 반동 진행 시간. 음수면 반동 중 아님

    private void Awake()
    {
        _grab = GetComponent<XRGrabInteractable>();
        _block = new MaterialPropertyBlock();
        CacheBaseColors();

        if (_model != null)
        {
            _modelBasePosition = _model.localPosition;
            _modelBaseRotation = _model.localRotation;
        }
    }

    private void OnEnable()
    {
        _grab.hoverEntered.AddListener(HandleHoverEntered);
        _grab.hoverExited.AddListener(HandleHoverExited);
        _grab.selectEntered.AddListener(HandleSelectEntered);
        _grab.selectExited.AddListener(HandleSelectExited);
        _grab.activated.AddListener(HandleActivated);
    }

    private void Update()
    {
        if (_flashRemaining > 0f)
        {
            _flashRemaining -= Time.deltaTime;
            ApplyColor();
        }

        if (_recoilElapsed >= 0f)
        {
            UpdateRecoil();
        }
    }

    private void OnDisable()
    {
        _grab.hoverEntered.RemoveListener(HandleHoverEntered);
        _grab.hoverExited.RemoveListener(HandleHoverExited);
        _grab.selectEntered.RemoveListener(HandleSelectEntered);
        _grab.selectExited.RemoveListener(HandleSelectExited);
        _grab.activated.RemoveListener(HandleActivated);

        _holder = null;
        _isHovered = false;
        _flashRemaining = 0f;
        ApplyColor();
        StopRecoil();
    }

    /// <summary>
    /// 두더지·폭탄을 맞혔을 때 Mole이 호출. 망치를 튕기고 쥔 손 컨트롤러를 진동시킨다. 폭탄 진동은 더 세고 길게.
    /// </summary>
    public void PlayHit(bool isBomb)
    {
        // 연달아 맞혀도 처음부터 다시 튕김
        _recoilElapsed = 0f;

        if (isBomb)
        {
            SendHaptic(_holder, _bombHitAmplitude, _bombHitDuration);
        }
        else
        {
            SendHaptic(_holder, _moleHitAmplitude, _moleHitDuration);
        }
    }

    private void HandleHoverEntered(HoverEnterEventArgs args)
    {
        // 쥐고 있는 손도 계속 Hover로 잡히므로, 이미 쥔 상태면 강조·진동을 하지 않음
        if (_grab.isSelected)
        {
            return;
        }

        _isHovered = true;
        ApplyColor();
        SendHaptic(args.interactorObject as XRBaseInputInteractor, _hoverAmplitude, _hoverDuration);
    }

    private void HandleHoverExited(HoverExitEventArgs args)
    {
        // 다른 손이 아직 가리키고 있으면 강조를 유지
        _isHovered = _grab.isHovered && !_grab.isSelected;
        ApplyColor();
    }

    private void HandleSelectEntered(SelectEnterEventArgs args)
    {
        // 소켓(거치대)에 꽂힐 때도 불리므로, 손(입력 인터랙터)일 때만 쥔 손으로 기억
        XRBaseInputInteractor hand = args.interactorObject as XRBaseInputInteractor;
        if (hand != null)
        {
            _holder = hand;
        }

        _isHovered = false;
        ApplyColor();
    }

    private void HandleSelectExited(SelectExitEventArgs args)
    {
        if (args.interactorObject as XRBaseInputInteractor == _holder)
        {
            _holder = null;
        }
    }

    private void HandleActivated(ActivateEventArgs args)
    {
        _flashRemaining = _flashTime;
        ApplyColor();
        SendHaptic(args.interactorObject as XRBaseInputInteractor, _activateAmplitude, _activateDuration);
    }

    private void SendHaptic(XRBaseInputInteractor hand, float amplitude, float duration)
    {
        // 망치를 손이 아닌 것(소켓 등)이 들고 있거나 아무도 안 쥐었으면 진동할 컨트롤러가 없음
        if (hand == null)
        {
            return;
        }

        hand.SendHapticImpulse(amplitude, duration);
    }

    // 쥔 곳(루트 원점)을 축으로 머리를 치는 반대쪽(루트 +Y)으로 젖혔다가 돌아옴. 사인 곡선이라 끝에서 부드럽게 멈춤
    private void UpdateRecoil()
    {
        if (_model == null)
        {
            _recoilElapsed = -1f;
            return;
        }

        _recoilElapsed += Time.deltaTime;
        if (_recoilElapsed >= _recoilTime)
        {
            StopRecoil();
            return;
        }

        float amount = Mathf.Sin(Mathf.PI * _recoilElapsed / _recoilTime);
        // 망치는 루트 +Z(손잡이→머리)로 서 있고 치는 면이 루트 -Y. X축 음의 회전이 머리를 +Y 쪽으로 젖힘
        Quaternion recoil = Quaternion.AngleAxis(-_recoilAngle * amount, Vector3.right);
        _model.localPosition = recoil * _modelBasePosition;
        _model.localRotation = recoil * _modelBaseRotation;
    }

    private void StopRecoil()
    {
        _recoilElapsed = -1f;
        if (_model == null)
        {
            return;
        }

        _model.localPosition = _modelBasePosition;
        _model.localRotation = _modelBaseRotation;
    }

    private void CacheBaseColors()
    {
        _renderers = GetComponentsInChildren<Renderer>();
        _baseColors = new Color[_renderers.Length][];
        _colorProperties = new string[_renderers.Length][];

        for (int i = 0; i < _renderers.Length; i++)
        {
            Material[] materials = _renderers[i].sharedMaterials;
            _baseColors[i] = new Color[materials.Length];
            _colorProperties[i] = new string[materials.Length];

            for (int slot = 0; slot < materials.Length; slot++)
            {
                Material material = materials[slot];
                if (material == null)
                {
                    continue;
                }

                // URP Lit은 _BaseColor, 옛 셰이더는 _Color. 둘 다 없으면 이 칸은 색을 바꾸지 않음
                if (material.HasProperty(URP_BASE_COLOR))
                {
                    _colorProperties[i][slot] = URP_BASE_COLOR;
                }
                else if (material.HasProperty(LEGACY_COLOR))
                {
                    _colorProperties[i][slot] = LEGACY_COLOR;
                }
                else
                {
                    continue;
                }

                _baseColors[i][slot] = material.GetColor(_colorProperties[i][slot]);
            }
        }
    }

    // 머티리얼 에셋은 그대로 두고 MaterialPropertyBlock으로 이 망치에만 색을 덮어씀
    private void ApplyColor()
    {
        float blend = 0f;
        if (_isHovered)
        {
            blend = _hoverBlend;
        }
        if (_flashRemaining > 0f)
        {
            blend = Mathf.Max(blend, _flashRemaining / _flashTime);
        }

        for (int i = 0; i < _renderers.Length; i++)
        {
            for (int slot = 0; slot < _baseColors[i].Length; slot++)
            {
                string property = _colorProperties[i][slot];
                if (property == null)
                {
                    continue;
                }

                if (blend <= 0f)
                {
                    // 원래대로: 빈 블록으로 덮어 머티리얼 색을 그대로 씀
                    _block.Clear();
                    _renderers[i].SetPropertyBlock(_block, slot);
                    continue;
                }

                _block.Clear();
                _block.SetColor(property, Color.Lerp(_baseColors[i][slot], _highlightColor, blend));
                _renderers[i].SetPropertyBlock(_block, slot);
            }
        }
    }
}
