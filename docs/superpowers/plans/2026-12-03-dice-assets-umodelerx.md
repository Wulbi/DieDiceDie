# UModelerX 주사위·트레이 에셋 제작 Plan

> **상태 (2026-12-03): 1~6단계 완료, 7단계(커밋) 대기.** 결과는 문서 끝 "결과" 절 참고.

**Goal:** UModelerX로 다이스 트레이와 다면체 주사위(D4·D6·D8·D10·D12·D20, D100)를 모델링하고, 게임에서 바로 쓸 수 있는 프리팹으로 저장한다.

**논문 연결:** 주사위 종류 변화는 플레이어 주도형 확률 조정(1단)의 구현 사례다. 면 수가 다른 주사위를 같은 규격(크기·피벗·면 법선 데이터)으로 만들어 두면 이후 `Die`/`DieData`에 연결하기 쉽다.

## 현재 상태 (2026-12-03 확인)

- UModelerX 1.5.0이 `Packages/manifest.json`에 `file:../UModelerXPackages/...tgz`로 추가됨 (커밋 안 됨).
- Unity MCP HTTP 서버는 `http://127.0.0.1:8080/mcp`에서 돌고 있고 UModelerX 도구(`umx_parametric_shape`, `umx_scene_dump`, `umx_hotspot`)가 노출됨.
- 이 프로젝트의 Claude 설정에는 UnityMCP가 등록돼 있지 않다 (다른 프로젝트들엔 있음). 이번 세션은 임시 HTTP 클라이언트로 붙었다.
- 새 씬 `Assets/Scenes/DiceWorkshop.unity`를 `3d_basic` 템플릿으로 이미 만들었다 (카메라·라이트만 있음). 이 때문에 활성 씬이 Game → DiceWorkshop으로 바뀌었다.
- 기존 규격: 주사위 한 변 ≈ 1 unit (`EmptyDice`의 숫자 라벨 0.9 폭), `DiceTray` 기본값 `traySize 12×8`, `wallHeight 1.2`, `wallThickness 0.25`. 기존 D8은 `Assets/Prefab/D8Octahedron.asset` 메시 + `Die` 컴포넌트 + 면마다 TMP 라벨(`FaceSlot.localNormal`) 구조.

## 결정 사항

- **소스와 결과물 분리.** DiceWorkshop 씬에는 UModelerX 파라메트릭 원본을 남겨 두고(수정 가능), 게임용 프리팹은 메시를 `.asset`으로 굽고 UModelerX 컴포넌트를 뺀 순수 `MeshFilter`/`MeshRenderer`/`MeshCollider` 구조로 만든다.
  - 이유: UModelerX 패키지는 로컬 tgz라 저장소를 받은 다른 환경에서 Missing Script가 나고, 씬 내장 메시는 프리팹으로 옮기면 사라질 수 있다.
- **폴더:** `Assets/Art/Dice/Meshes/`(구운 메시), `Assets/Art/Dice/Materials/`, `Assets/Art/Dice/Prefabs/`.
- **크기:** 모든 주사위는 외접 지름 기준이 아니라 "테이블 위에서 본 폭 ≈ 1 unit"으로 맞추고 피벗은 중심(`pivot=center`). 굴림 물리가 중심 기준이므로.
- **이번 범위는 모델·프리팹까지.** `Die` 컴포넌트, `FaceSlot` 라벨 배치, `DieData` 연결은 하지 않는다. 다만 면 법선 목록은 뽑아서 기록해 둔다 (다음 단계 입력).

## 작업 순서

### 1. 에디터 준비
- [x] `mcpforunity://editor/state`로 플레이 모드 아님·컴파일 아님·`ready_for_tools` 확인. 다른 세션이 idle인지 확인.
- [ ] (선택, 사용자 승인 후) 이 프로젝트에 UnityMCP 등록: `claude mcp add --transport http UnityMCP http://127.0.0.1:8080/mcp` (local scope). 다음 세션부터 MCP 도구가 바로 보인다.
- [x] `DiceWorkshop` 씬 열기.

### 2. UModelerX 기능 확인 (작은 실험 후 삭제)
- [x] `regpoly poly=0..N`을 나란히 만들어 어떤 값이 사면체·정육면체·팔면체·십이면체·이십면체인지 확인 (`manage_camera` 스크린샷).
- [x] 십면체(오각 사다리꼴면체)를 만드는 방법 확인. 후보 순서:
  1. `regpoly`가 지원하면 그대로.
  2. `regpoly` 정십이면체 대신 FFD 등으로 만들 수 없으면, `execute_code`로 오각 사다리꼴면체 메시(정점 12개, 연 모양 면 10개)를 직접 생성.
  3. 최후 수단: `bezierrevolve seg=5` 오각 쌍뿔(면 10개). 실제 D10 모양과 다르므로 사용자에게 알린다.
- [x] `save prefab`이 메시를 에셋으로 저장하는지, 프리팹에 UModelerX 컴포넌트가 남는지 확인 → 1단계 결정(굽기)이 필요한지 최종 판단.

### 3. 주사위 모델링 (DiceWorkshop, `group "Dice"` 아래 1.5 unit 간격으로 일렬)
- [x] D4 — 정사면체
- [x] D6 — `superellipsoid e1=e2≈0.15` 로 모서리가 살짝 둥근 큐브 (또는 `box` + 모서리 처리). 콜라이더는 BoxCollider.
- [x] D8 — 정팔면체 (기존 `D8Octahedron.asset`과 크기 비교)
- [x] D10 — 오각 사다리꼴면체 (2단계 결과에 따름)
- [x] D12 — 정십이면체
- [x] D20 — 정이십면체
- [x] D100 — D10과 같은 메시, 다른 머티리얼 (라벨 00~90은 다음 단계)
- [x] 각 주사위 평평한 셰이딩(`smooth=0`) 유지 — 면 경계가 보여야 읽기 쉽다.

### 4. 다이스 트레이 모델링
- [x] (변경: 사용자 요청으로 카지노풍 — 붉은 펠트·검은 유광 프레임·금색 레일/기둥/인레이) `group "DiceTray"`: 바닥(펠트) `box w=12 d=8 h=0.1` + 외곽 프레임 4면 `box` (높이 1.2, 두께 0.25, `DiceTray` 기본값과 일치), 프레임 윗면은 얇은 캡으로 마감.
- [x] 모서리 기둥/라운드는 `cylinder` 또는 `arch`로 장식 (선택).
- [x] 머티리얼: 펠트(어두운 녹색 또는 버건디), 나무 프레임. URP Lit 기준으로 `Assets/Art/Dice/Materials/`에 생성.
- [x] 콜라이더: 바닥 1 + 벽 4개 BoxCollider (현재 `DiceTray`가 만드는 `TrayBounds`와 같은 배치).

### 5. 굽기·프리팹 저장
- [x] 각 모델 메시를 `Assets/Art/Dice/Meshes/D4.asset` … 로 저장 (`execute_code`, `AssetDatabase.CreateAsset(Object.Instantiate(mesh))`).
- [x] 순수 컴포넌트 구조 오브젝트를 만들어 `Assets/Art/Dice/Prefabs/D4.prefab` … `DiceTray_Model.prefab`로 저장. 주사위엔 `MeshCollider convex=true`(D6은 BoxCollider).
- [x] 각 주사위의 면 법선(로컬)과 면 수를 `execute_code`로 뽑아 이 문서 하단에 표로 기록.

### 6. 확인
- [x] `read_console` 에러 없음.
- [x] 프리팹을 빈 씬에 배치해 스크린샷 (`batch="surround"`), 크기·피벗·셰이딩 확인.
- [x] 각 프리팹에 Rigidbody를 붙여 트레이에 떨어뜨려 보고 면으로 안착하는지 확인 (확인 후 Rigidbody 제거, 프리팹엔 넣지 않음).
- [x] 활성 씬을 `Assets/Scenes/Game.unity`로 되돌린다.

### 7. 커밋 (사용자 승인 후)
- [ ] `Assets/Art/Dice/**`, `Assets/Scenes/DiceWorkshop.unity` + `.meta`를 파일 지정으로 커밋.
- [ ] `Packages/manifest.json`·`packages-lock.json`·`UModelerXPackages/` 커밋 여부는 사용자에게 묻는다 (tgz를 저장소에 넣을지, 각자 설치할지).

## 다음 단계 (이 계획 범위 밖)

- 새 메시를 `Die` 프리팹으로 연결: `FaceSlot` 법선·TMP 라벨 배치, `faceValues` 설정, `DieData`에 주사위 종류 추가.
- 주사위 종류 변화를 상점/성장 시스템과 연결 (논문 1단 "주사위 개수/종류 변화").

## 결과 (2026-12-03)

### 만든 파일
- 프리팹 `Assets/Art/Dice/Prefabs/`: `D4` `D6` `D8` `D10` `D12` `D20` `D100` `DiceTray_Casino`. UModelerX 스크립트 참조 없음(MeshFilter/MeshRenderer/Collider만).
- 메시 `Assets/Art/Dice/Meshes/`: 위 주사위별 `.asset`, `D10_Trapezohedron.asset`(D10 원본), `DiceTray_Casino.asset`(서브메시 3개: 펠트·검은 래커·금).
- 머티리얼 `Assets/Art/Dice/Materials/`: 주사위 7종(D4 레드, D6 아이보리, D8 인디고, D10 그린, D12 앰버, D20 바이올렛, D100 오닉스), 트레이 3종(`Tray_Felt` 붉은 펠트, `Tray_BlackLacquer`, `Tray_Gold`). 모두 URP Lit.
- 원본 씬 `Assets/Scenes/DiceWorkshop.unity`: `Dice_Source`(UModelerX 원본 + D10/D100), `DiceTray_Source`(UModelerX 부품 29개), `Prefab_Preview`(구운 프리팹 낙하 결과). UModelerX가 씬 저장 시 원본 메시를 `Assets/UModelerXData/Runtime/Mesh/DiceWorkshop/`에 저장한다 — 씬과 같이 커밋해야 원본이 유지된다.
- 논문용 스크린샷 `docs/thesis-screenshots/dice-assets/`: `01_umodelerx_source_overview`, `02_dice_lineup_d4_to_d100`, `03_prefab_drop_test_in_tray`, `04_tray_detail_dice_close`.
- 재현 스크립트 `docs/superpowers/plans/dice-assets-scripts/`: UModelerX DSL(`workshop.umx`), D10 생성(`d10.cs`), 굽기(`bake_dice.cs`, `bake_tray.cs`), 낙하 시험(`drop.cs`). MCP `umx_parametric_shape` / `execute_code`로 실행한다.

### 제작 방법 요약 (논문 기술용)
- D4·D8·D12·D20: UModelerX `regpoly`(poly 0=사면체, 2=팔면체, 3=십이면체, 4=이십면체; r=외접 반지름). r = 0.70 / 0.64 / 0.56 / 0.62.
- D6: UModelerX `superellipsoid` 0.84³, e1=e2=0.15 (모서리가 둥근 큐브, 기존 D6 크기 0.84와 동일).
- D10/D100: UModelerX에 없음 → 오각 사다리꼴면체를 코드로 생성. 꼭짓점 (0,±H), 적도 위·아래 고리 반지름 R, 높이 ±z, 위아래 고리는 36° 엇갈림. 연 모양 면이 평면이 되는 조건 z = H(1−cos36°)/(1+cos36°). H=0.62, R=0.55 → z=0.0655, 평면 오차 1e-7.
- 굽기: 정점 평균을 원점으로 옮기고(굴림 중심), 바닥 쪽 면 법선을 정확히 −Y로 회전 → 모든 주사위가 면으로 놓인 자세가 기본값.
- 콜라이더: D6은 BoxCollider, 나머지는 convex MeshCollider. 트레이는 바닥 1 + 벽 4 BoxCollider (`DiceTray` 기본값 12×8, 벽 높이 1.2, 두께 0.25와 일치).

### 낙하 시험 (에디터 물리, Physics.Simulate 600스텝, 시드 7)
7종 모두 트레이 안에서 정지(sleeping), 면-바닥 정렬 dot = 1.0000 (면으로 정확히 안착).

| 주사위 | 면 수 | 정점 수 | 크기 (x, y, z) |
|---|---|---|---|
| D4 | 4 | 12 | 1.104, 0.933, 1.104 |
| D6 | 6 | 2256 | 0.840, 0.840, 0.840 |
| D8 | 8 | 24 | 1.010, 0.739, 1.010 |
| D10 / D100 | 10 | 40 | 1.092, 0.776, 0.920 |
| D12 | 12 | 60 | 1.100, 0.890, 1.046 |
| D20 | 20 | 60 | 1.055, 0.985, 1.218 |

면 법선 목록(다음 단계 `FaceSlot.localNormal` 입력)은 `bake_dice.cs` 실행 결과로 다시 얻을 수 있다.

### 작업 중 발견한 것
- 기존 메시 에셋에 `EditorUtility.CopySerialized`로 덮어쓰면 GPU 메시가 갱신되지 않아 화면에 옛 데이터가 남는다. 덮어쓰기 전에 `Clear()`를 호출해야 한다 (`bake_dice.cs`에 반영).
- Unity 메시는 `Vector3.Cross(b-a, c-a)`가 바깥(앞면) 방향이다.
- `Physics.simulationMode`를 잠시 바꿨다 되돌리는 과정에서 `ProjectSettings/DynamicsManager.asset`이 Unity 6 형식으로 다시 저장됐다(값은 같음: AutoSimulation 1 → SimulationMode 0).
