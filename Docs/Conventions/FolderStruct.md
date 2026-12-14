# Folder Structure

파일을 새로 만들 때 **어디에 넣을지**와 **어떤 이름을 붙일지**에 대한 규칙.

---

## Unity Assets 폴더 구조

```
Assets
├── Scenes
│   ├── TestScenes
│   │   └── seung611_Test       // 개인 테스트 씬
│   └── InGame.unity            // 시작·플레이·결과를 한 씬에서 (HUD 패널 전환)
├── Scripts
│   ├── Core                    // GameManager, EGameState처럼 게임 전체를 관리하는 스크립트
│   ├── Mole                    // 두더지, 구멍, 스포너
│   ├── Hammer                  // 망치 거치대, 타격 피드백 (진동·소리)
│   ├── UI                      // HUD, 점수 팝업
│   └── Editor                  // 에디터 도구 (씬 생성 등)
├── Prefabs                     // PFB_Hole, PFB_Hammer처럼 게임 프리팹은 바로 아래에
│   ├── Effects                 // 타격 파티클, "+1" 글자
│   └── UI
├── Materials
├── Imports
│   ├── Audio
│   │   ├── BGM
│   │   └── SFX
│   ├── Fonts                   // 원본 폰트와 TextMesh Pro 폰트 에셋(한글 SDF)을 같은 폴더에
│   └── Packs                   // 망치·두더지 모델 등 여러 종류가 섞인 외부 에셋
├── Settings, XR, XRI           // Unity·패키지가 만든 설정. 손대지 않기 (이름 그대로)
├── TextMesh Pro                // TextMesh Pro가 자동으로 만든 폴더. 손대지 않기
└── Samples                     // XRI Starter Assets. 손대지 않기 (옮기면 패키지 업데이트가 깨짐)
```

- 이미지, 사운드, 폰트처럼 **Unity 밖에서 만들어 들여오는 리소스 파일**은 직접 만들었든 외부에서 받았든 전부 `Imports`에 둠
- `Imports` 밖에는 Unity 안에서 만들어 조립한 것(프리팹, 씬, 애니메이션, 머티리얼, 데이터)만 둠. 이펙트도 프리팹으로 만들어 `Prefabs/Effects`에 둠
- `Imports`는 GitHub에 올리지 않음(.gitignore). 다른 PC에서 쓰려면 `.meta`까지 폴더째 구글 드라이브에 백업했다가 그대로 붙여 넣기
- `Imports` 안에서 직접 만든 리소스는 종류 폴더 아래 용도별 폴더에 이름 규칙대로 둠
- 외부 리소스는 종류 폴더 아래에 에셋 이름으로 폴더를 하나 더 만들고 원래 이름 그대로 둠 (예: `Imports/Audio/SFX/CasualSFXPack/`, `Imports/Fonts/Pretendard/`)
- 한 외부 패키지에 이미지, 사운드, 프리팹이 섞여 있으면 나누지 않고 `Imports/Packs/<패키지 이름>/`에 통째로 둠
- 에디터 도구는 `Scripts/Editor`에 둠
- 폴더 이름도 영어 PascalCase. 공백, 괄호, 하이픈 쓰지 않기
- 위에 없는 폴더가 필요하면 만들고, 같은 PR에서 이 문서에도 추가
- Git은 빈 폴더를 올리지 않으므로, 아직 파일이 없는 폴더에는 `.gitkeep` 파일을 넣어 둠. 폴더에 파일이 생기면 `.gitkeep`은 지워도 됨
- 어디에 둘지 애매하면 AI가 정하지 않고 사용자에게 물어보기

## 파일 이름 규칙

- **영어**만 사용
- **PascalCase**를 기본으로 합니다. (`PlayerController`, `TileRotator`)
- 공백과 하이픈을 쓰지 않기. 구분이 필요하면 언더바 사용.
- 에셋 종류를 접두사로 구분합니다.
- 외부 리소스(`Imports` 안의 에셋 이름 폴더, `Trial`)는 원래 이름을 그대로 둡니다. (이 규칙 적용 안 함) 사운드와 폰트는 모두 외부에서 받으므로 접두사가 없습니다. TextMesh Pro 폰트 에셋도 원본 폰트 옆에 만들어질 때 붙는 이름 그대로 둡니다.

| 종류 | 접두사 | 예시 |
| --- | --- | --- |
| 스크립트 | 없음 | `MoleSpawner.cs` |
| 씬 | 없음 | `InGame.unity` |
| 프리팹 | `PFB_` | `PFB_Hammer.prefab` |
| 텍스처 | `TEX_` | `TEX_Dirt.png` |
| 머티리얼 | `MAT_` | `MAT_MoleHelmet.mat` |
| 애니메이션 클립 | `ANIM_` | `ANIM_MoleHit.anim` |

같은 에셋의 종류나 상태가 여러 개면 뒤에 언더바로 붙입니다.

```
PFB_Tile_Straight.prefab
PFB_Tile_Corner.prefab
SPR_Button_Normal.png
SPR_Button_Pressed.png
```

## Git 및 공유 드라이브 관리 규칙

- `Imports` 밖의 파일(스크립트, 프리팹, 씬, 머티리얼, 설정 등)은 Git으로 관리한다.
- `Assets/Imports` 안의 리소스는 GitHub에 올리지 않고(.gitignore), `.meta`까지 폴더째 구글 드라이브에 백업한다.
- 다른 PC에서 클론한 뒤에는 드라이브의 `Imports`를 `.meta`째 그대로 붙여 넣어 복원한다. 복원하지 않으면 그 리소스를 참조하는 씬·프리팹이 Missing으로 보인다.
- `Imports`에 리소스를 추가하거나 바꾸면 드라이브 백업도 같이 갱신하고, 그 리소스를 쓰는 PR 본문에 드라이브 복원이 필요하다고 적는다.
- 드라이브에서 복원한 뒤에는 씬, 프리팹, 머티리얼 등에서 참조가 정상적으로 유지되는지 확인한다.
- 외부 에셋을 추가하거나 관리 방법을 변경할 때는 팀원들과 공유하고 필요한 문서를 함께 갱신한다.