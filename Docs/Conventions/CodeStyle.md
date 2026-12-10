# Code Style

### 이름 규칙

| 대상 | 표기 | 예시 |
| --- | --- | --- |
| 클래스 | PascalCase | `TileRotator` |
| 메서드 | PascalCase | `PlaceTile()` |
| 프로퍼티 | PascalCase | `public int RemainingRotations => _remainingRotations;` |
| private 필드 | _camelCase | `private float _moveSpeed` |
| 지역 변수·매개변수 | camelCase | `int rotationCount` |
| 상수 | UPPER_SNAKE_CASE | `private const int MAX_UNDO_COUNT = 2` |
| 열거형 | E + PascalCase | `enum ETileType` |
| 열거형 값 | PascalCase | `ETileType.Straight` |
| 인터페이스 | I + PascalCase | `IPlaceable` |
| 이벤트 | On + PascalCase | `public event Action OnTilePlaced` |
| 논리형 | is, has, can 으로 시작 | `_isCleared`, `IsCleared`, `canPlace` |

- 영어로 작성
- 논리형은 is, has, can 으로 시작하고, 앞부분 표기는 위 규칙을 그대로 따름
  - private 필드: `_isDead` / 프로퍼티: `IsDead` / 지역 변수: `isDead`
- 줄임말 쓰지 않기 (`cnt` → `count`, `pos` → `position`). `UI`, `Id`처럼 누구나 아는 말은 허용
- 이벤트를 받아 처리하는 메서드는 `Handle` + 이벤트 이름 (`OnTilePlaced` → `HandleTilePlaced`)

### 클래스 안의 순서

1. 상수
2. `[SerializeField]` 필드
3. private 필드
4. 프로퍼티
5. 이벤트
6. 유니티 라이프사이클 메서드 (`Awake` → `OnEnable` → `Start` → `FixedUpdate` → `Update` → `LateUpdate` → `OnDisable` → `OnDestroy`)
7. public 메서드
8. private 메서드

```csharp
public class TileDock : MonoBehaviour
{
    private const int PREVIEW_COUNT = 1;

    [SerializeField] private TileView _currentTileView;
    [SerializeField] private TileView _nextTileView;

    private int _sequenceIndex;

    public int SequenceIndex => _sequenceIndex;

    public event Action OnSequenceFinished;

    private void Awake()
    {
        CacheComponents();
    }

    public void ShowNextTile()
    {
        ...
    }

    private void CacheComponents()
    {
        // 필요한 컴포넌트를 가져와 해당 필드에 저장
        _currentTileView = GetComponent<TileView>();
    }
}
```

### 필드와 접근 제한자

- 인스펙터에 노출할 값은 `public` 필드 대신 `[SerializeField] private` 사용
- 다른 클래스가 값을 읽기만 하면 프로퍼티로 열어 줌 (`public int SequenceIndex => _sequenceIndex;`)
- 접근 제한자는 생략하지 않고 항상 적기 (`void Start()` 대신 `private void Start()`)

### 클래스 파일명 일치

모든 클래스는 클래스 이름과 파일명을 정확히 일치시킴 (`PlayerController.cs` 내의 `class PlayerController`). `MonoBehaviour`, `ScriptableObject`는 이름이 다르면 컴포넌트나 에셋으로 만들 수 없음

- 파일 하나에 클래스 하나
- 그 클래스 안에서만 쓰는 작은 타입(enum, struct)은 클래스 안에 넣어도 됨
- 네임스페이스는 쓰지 않음

### 코드 모양

- 들여쓰기는 스페이스 4칸
- 중괄호는 새 줄에서 시작
- 한 줄은 120자 이내
- `using` 순서는 `System` → `UnityEngine` → 그 외. 쓰지 않는 `using`은 지우기
- `var`는 사용하지 않음.

```csharp
// var는 사용하지 않음
// 좋은 사례. 어떤 타입인지 코드에서 바로 확인이 가능
// var tiles = new List<TileData>();
TileData current = GetCurrentTile();

// 나쁨 (무슨 타입인지 함수를 열어 봐야 앎)
var current = GetCurrentTile();
```

### 유니티에서 지킬 것

- `GetComponent`는 `Awake`에서 한 번만 찾아 필드에 저장. `Update`처럼 매 프레임 도는 곳에서 부르지 않기
- 이벤트 구독(`+=`)은 `OnEnable`, 해제(`-=`)는 `OnDisable`에서 짝을 맞춰 작성
- 입력은 Input System으로 받음. 이 프로젝트는 구 입력 방식이 꺼져 있어서 `Input.GetKey`, `Input.GetMouseButton` 등을 쓰면 에러가 남
- 유니티 오브젝트의 null 확인은 `== null`로. `?.`, `??`, `is null`은 파괴된 오브젝트를 걸러내지 못함
- `GameObject.Find`로 찾지 말고 인스펙터에서 연결
- 태그, 씬 이름 같은 문자열은 상수로 만들어 사용
- 문자열을 이어 붙일 때는 `+` 대신 `$""` 사용

```csharp
private const string SCENE_IN_GAME = "InGame";

SceneManager.LoadScene(SCENE_IN_GAME);
Debug.Log($"StageLoader : 스테이지 {stageId} 불러옴");
```

### 로그

디버그 로그 앞에는 로그를 남긴 `클래스이름 : 내용`으로 작성

```csharp
Debug.Log($"TileDock : 다음 타일 표시 - {nextTile}");
Debug.LogWarning($"StageLoader : 회전 횟수 값이 비어 있음 {stageId}");
```

- 문제가 생긴 상황은 `Debug.LogWarning`, `Debug.LogError`로 구분
- 확인용으로 잠깐 넣은 로그는 커밋 전에 삭제

### 주석

- 한국어로 작성
- 코드가 **무엇을** 하는지보다 **왜** 그렇게 했는지를 적기
- 다른 사람이 호출하는 public 메서드에는 `/// <summary>`로 한 줄 설명
- 나중에 해야 할 일은 `TODO(작업자)` 형식으로 남김
- 주석 처리한 옛 코드는 남기지 않기 (지난 코드는 Git에 남아 있음)

```csharp
/// <summary>
/// 두 칸 사이에 길이 이어져 있는지 확인
/// </summary>
public bool IsConnected(Cell from, Cell to)
{
    // 한쪽만 열려 있으면 막다른 길이므로, 마주보는 두 변이 모두 열려 있어야 연결로 봄
    ...
}

// TODO(jade): 회전 연출 시간 기획 확정되면 수정
```