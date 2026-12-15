# Whack a Mole VR

Meta Quest 3S로 즐기는 VR 두더지 잡기 게임입니다.
나무 거치대에서 망치를 꺼내 들고, 60초 동안 구멍에서 튀어나오는 두더지를 내려쳐 점수를 모읍니다.
두더지 대신 폭탄이 올라오기도 하니 조심하세요.

## 실행 환경

| 항목 | 내용 |
|---|---|
| 엔진 | Unity 6 LTS (URP) |
| XR | XR Interaction Toolkit 3.3.2, OpenXR 1.16.1 |
| 기기 | Meta Quest 3S + Quest Link (PC, Windows) |
| 시작 씬 | `Assets/Scenes/TitleScene` (Build Settings 0번), 게임 씬 `InGameScene` (1번) |

Unity 프로젝트는 `mp15_VR_Project/` 폴더에 있습니다. 안드로이드 단독 빌드는 하지 않고 Quest Link로 에디터에서 플레이합니다.

## 게임 흐름

1. **타이틀**: **시작** 버튼으로 게임 씬에 들어가고, **게임 방법** 버튼으로 플레이 방법과 조작법을 함께 봅니다. 메뉴는 시선을 따라옵니다.
2. **준비**: 거치대에서 망치를 꺼내면 **시작** 버튼이 나타납니다.
3. **시작**: 시작 버튼을 망치로 치거나 레이로 누르면 3·2·1 카운트다운 뒤 게임이 시작됩니다.
4. **플레이 (60초)**: 플레이어 쪽으로 45도 기울인 판의 3×3 구멍에서 두더지와 폭탄이 올라옵니다. 시간이 지날수록 빨라지고 한 번에 여러 마리가 나옵니다.
5. **결과**: 점수, 잡은 두더지 수, 때린 폭탄 수, 최고 점수를 보여 주고 **재시작** 버튼으로 다시 할 수 있습니다. 맵 뒤쪽 망치 거치대 근처에 나타나는 **타이틀로** 버튼을 레이로 누르면 타이틀로 돌아갑니다.

## 규칙

| 대상 | 점수 |
|---|---|
| 두더지 | +1 |
| 폭탄 | -3 (화면이 빨갛게 깜빡임) |
| 피버 타임 (마지막 10초) | 두더지 점수 2배, 금색 조명 |

점수는 0 아래로 내려가지 않습니다.

## 조작

| 동작 | 조작 |
|---|---|
| 망치 잡기 | 그립 (한 번 누르면 계속 쥐고 있음, 다시 누르면 놓음) |
| 망치 반짝임 + 진동 | 망치를 쥔 채 트리거 |
| 버튼 누르기 | 컨트롤러 레이를 맞추고 트리거, 또는 망치로 치기 |
| 걷기 | 왼손 스틱 |
| 회전 / 텔레포트 | 오른손 스틱 (좌우 스냅 회전, 앞으로 밀어 텔레포트) |

카운트다운과 플레이 중에는 걷기와 텔레포트가 잠기고 회전만 됩니다.
망치를 놓치면 3초 뒤 거치대로 돌아옵니다.

## 사용한 XR 기능

| 채점 항목 | 구현 |
|---|---|
| 잡기 | 망치 (XR Grab Interactable) |
| 레이 | 시작·재시작·타이틀 버튼 (World Space UI) |
| 누르기 | 망치로 시작 버튼 치기 |
| 소켓 | 망치 거치대 (XR Socket Interactor, 꺼내야 시작 가능) |
| 이벤트 | Hover: 망치 밝아짐·약한 진동 / Select: 잡기·거치대 꽂기 / Activate: 반짝임·진동 (`HitFeedback.cs`, `HammerStand.cs`) |
| 이동 | 스틱 이동, 스냅 회전, 텔레포트 앵커 |
| World Space UI | HUD(점수·시간·FEVER), 카운트다운, 결과 화면, 타이틀 메뉴 |

## 폴더 구조

```
mp15_VR_Project/Assets/
├─ Scenes/        TitleScene, InGameScene
├─ Prefabs/       망치, 거치대, 두더지, 두더지 판, 맵
│  └─ UI/         HUD, 카운트다운, 시작 버튼, 결과 화면, 타이틀 메뉴
└─ Scripts/
   ├─ Core/       GameManager(상태·타이머·점수·피버), Singleton, LocomotionLock
   ├─ Mole/       Mole, MoleSpawner, HitEffect, HitSound, FeverLight
   ├─ Hammer/     HitFeedback, HammerStand
   ├─ UI/         GameHUD, CountdownDisplay, StartButton, ResultPanel, TitleMenu, ScreenFlash
   └─ Editor/     프리팹 생성 도구
```

## 외부 에셋

외부 에셋은 `Assets/Imports/`에 두고 저장소에는 올리지 않았습니다. 저장소만 받으면 모델이 Missing으로 보일 수 있습니다.

| 에셋 | 용도 | 출처 |
|---|---|---|
| Smack'em Mole | 두더지·맵 모델 | OpenGameArt (퍼블릭 도메인) |
| Amusement Mallet | 망치 모델 | rubugames (무료) |
| Ball Pack | 폭탄 모델 | Unity Asset Store (무료) |
| Fantasy Skybox FREE | 하늘 배경 | Unity Asset Store (무료) |
| Pretendard | UI 한글 폰트 | SIL Open Font License |

효과음, 파티클, 점수 글자는 에셋 없이 코드로 만들었습니다.
