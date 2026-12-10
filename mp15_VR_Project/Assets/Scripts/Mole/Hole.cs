using UnityEngine;

/// <summary>
/// 구멍 하나. 자식 Mole 하나를 갖고, 지금 두더지가 나와 있는지 기억한다.
/// MoleSpawner는 IsOccupied가 false인 구멍에만 Spawn()을 부른다.
///
/// 붙이는 곳: 판 위 구멍 자리의 빈 오브젝트 (자식: 구멍 모양 Cylinder, Mole).
/// </summary>
public class Hole : MonoBehaviour
{
    [Tooltip("비워 두면 자식에서 자동으로 찾음")]
    [SerializeField] private Mole _mole;

    public Mole Mole => _mole;

    /// <summary>
    /// 두더지/폭탄이 올라와 있거나 오르내리는 중이면 true
    /// </summary>
    public bool IsOccupied => _mole != null && _mole.IsBusy;

    private void Awake()
    {
        if (_mole == null)
        {
            _mole = GetComponentInChildren<Mole>(true);
        }
        if (_mole == null)
        {
            Debug.LogWarning($"Hole : {name} 자식에 Mole이 없음", this);
        }
    }

    /// <summary>
    /// 이 구멍의 두더지를 올린다. upTime초 동안 나와 있음
    /// </summary>
    public void Spawn(bool isBomb, float upTime)
    {
        if (_mole == null || IsOccupied)
        {
            return;
        }
        _mole.PopUp(isBomb, upTime);
    }

    /// <summary>
    /// 게임 종료 시 즉시 내린다
    /// </summary>
    public void ForceHide()
    {
        if (_mole != null)
        {
            _mole.ForceHide();
        }
    }
}
