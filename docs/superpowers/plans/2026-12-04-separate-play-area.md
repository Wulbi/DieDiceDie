# 별도 플레이 장소(PlayArea) Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** 게임용 트레이를 카지노에서 멀리 떨어진 전용 테이블(PlayArea)로 옮기고 전용 조명을 달아, 대결 화면의 조명 쏠림을 없앤다. 카지노 쪽에는 배경용 트레이를 남긴다.

**Architecture:** Game.unity 안에 `PlayArea` 루트(월드 x +1000)를 만들고, 카지노 YachtTable 렌더러 복사본 위 정중앙에 기존 `DiceTray` 루트(게임 기능 전부)를 옮긴다. 카메라도 같은 오프셋으로 따라간다. 씬 편집은 MCP `execute_code`로 하고, 그 스크립트를 docs에 남긴다. 코드 변경은 없을 것으로 예상한다(월드 좌표 하드코딩 없음, 2026-12-04 grep 확인).

**Tech Stack:** Unity 6000.3.10f1 URP 17.3, MCP for Unity(`http://127.0.0.1:8080/mcp`)

**Spec:** `docs/superpowers/specs/2026-12-04-separate-play-area-design.md`

## Global Constraints

- PlayArea는 카지노 조명 범위 밖에 둔다. 카지노 조명 중 가장 긴 범위는 Chandelier 196(위치 x -79.5~99.7, z 128.8~224)과 Table_Spot 72.8(x 10.1)이다. PlayArea 월드 위치는 (1000, 0, 0)으로 한다.
- 소품(DiceCup, ScorePad, ChipStacks, PendantLamp, Stanchions)은 복사하지 않는다. 카지노 원본은 수정하지 않는다.
- Main Camera는 트레이 기준 오프셋을 유지한다: 트레이 로컬 (0, 14, 1.2), 회전 (90, 0, 0), FOV 60.
- 커밋에 포함하면 안 되는 경로: `Packages/*`, `ProjectSettings/*`, `.claude/`, `Assets/_Recovery*`, `UModelerXPackages/`, `docs/concept-art/`, `.superpowers/`. 커밋 메시지는 영어로 쓰고 끝에 `Co-Authored-By: Claude Opus 5.5 <noreply@anthropic.com>`를 붙인다.
- 플레이 모드 전에 활성 씬(Game.unity)과 isDirty를 확인한다. 끝나면 플레이 모드를 끈다.

## Review Focus

1. **카지노 조명 누출:** PlayArea에 놓인 오브젝트가 카지노 Point/Spot 조명의 영향을 받으면 안 된다. Task 1 Step 4에서 카지노 조명마다 PlayArea 트레이 중심까지의 거리가 range보다 큰지 출력해 확인한다.
2. **배경 트레이의 게임 기능:** 배경 트레이에서 주사위가 생기거나, 클릭(`DiceFixController` 레이캐스트)이 배경 트레이 콜라이더에 맞으면 안 된다. Task 1 Step 4에서 배경 트레이에 DiceTray, DiceFixSlot, Collider 컴포넌트가 0개인지 확인한다.
3. **테이블 윗면과 트레이 높이:** 복사한 테이블 윗면이 트레이 바닥과 같은 상대 높이에 있어야 한다. 트레이가 떠 있거나 테이블에 파묻히면 안 된다. Task 1 Step 4에서 원본 테이블과 트레이 바닥 사이의 높이 차를 출력하고, 복사본에서도 같은 값인지 비교한다.
4. **물리:** 주사위가 새 위치에서 굴려도 트레이 밖으로 나가지 않아야 하고, 고정한 주사위는 슬롯에 정확히 들어가야 한다. Task 2 Step 3에서 확인한다.
5. **UI 클릭:** 점수표 클릭과 주사위 고정 클릭(Camera.main 레이캐스트)이 새 위치에서도 동작해야 한다. Task 2 Step 3에서 확인한다.

---

### Task 1: PlayArea 만들기와 트레이·카메라 이동

**Files:**
- Modify: `Assets/Scenes/Game.unity`
- Create: `docs/superpowers/plans/play-area-scripts/build_play_area.cs` (Step 2에서 쓰는 `execute_code` 본문)

**Interfaces:**
- Produces: Game.unity에 `PlayArea`(1000,0,0) 루트가 생긴다. 자식은 `PlayTable`(테이블 렌더러 복사본)과 `DiceTray`(기존 오브젝트를 옮긴 것, 트레이 중심 = PlayArea 원점)이다. 카지노 쪽 (-1.1,0,0)에는 `DiceTray_Background` 루트가 생기며, `DiceTray_Casino` 메시 렌더러만 있고 콜라이더는 없다.

- [ ] **Step 1: 원본 배치 측정**

`execute_code`로 다음을 출력한다.
- `Casino_Environment/Casino/YachtArea/YachtTable`의 월드 TRS, 렌더러 bounds, 자식 구성(렌더러가 붙은 자식 목록)
- DiceTray 루트의 월드 위치
- 트레이 바닥(Floor 콜라이더 윗면)과 테이블 윗면(bounds.max.y)의 높이 차

- [ ] **Step 2: PlayArea 생성 스크립트 작성·실행**

`build_play_area.cs`가 하는 일:
1. `PlayArea` 루트를 (1000,0,0)에 만든다.
2. YachtTable을 `Object.Instantiate`로 복사해 `PlayTable`로 이름 짓고 PlayArea 아래에 둔다. 렌더러가 없는 자식, 소품, 라이트는 지운다(DestroyImmediate).
3. 복사본의 위치를 정한다. 원본 테이블 중심에서 원본 트레이 중심까지의 수평 오프셋(약 x -11.2)을 상쇄해 트레이가 테이블 중앙에 오게 한다. 높이 차는 Step 1에서 잰 값을 유지한다.
4. 기존 `DiceTray` 루트를 PlayArea 원점(월드 1000,0,0)으로 옮긴다. `SetParent(PlayArea, worldPositionStays:false)`, 로컬 위치는 (0,0,0)이다.
5. 카지노 원래 위치 (-1.1,0,0)에 `DiceTray_Background` 루트를 만든다. 그 아래에 `DiceTray_Casino` 프리팹을 `PrefabUtility.InstantiatePrefab`으로 넣고, 콜라이더 자식(`Colliders`)은 제거한다(인스턴스 오버라이드로 지움).
6. Main Camera를 (1000, 14, 1.2), 회전 (90,0,0)으로 옮긴다.

씬을 저장한다. 같은 스크립트를 다시 실행했을 때 두 번째 PlayArea가 생기지 않게 한다. 시작할 때 `PlayArea`가 이미 있으면 "already built"를 반환하고 끝낸다.

- [ ] **Step 3: 하드코딩 재확인**

Run: `grep -rn "Casino_Environment\|DiceTray_Casino\|-1\.1f" Assets/Scripts --include=*.cs`
Expected: 결과 없음. 결과가 있으면 그 사용처가 새 위치에서도 동작하는지 판단해 보고한다.

- [ ] **Step 4: 배치 검증 (Review Focus 1–3)**

`execute_code`로 다음을 출력한다.
- (a) 씬의 모든 Point/Spot 라이트 가운데 PlayArea 바깥에 있는 것: 이름, (1000,0,0)까지의 거리, range. 기대값은 모든 라이트에서 거리 > range이다.
- (b) `DiceTray_Background` 아래의 DiceTray, DiceFixSlot, Collider 개수. 기대값은 모두 0이다.
- (c) PlayTable 윗면과 트레이 바닥의 높이 차. 기대값은 Step 1의 값 ±0.01이다.
- (d) PlayTable bounds의 수평 중심과 트레이 중심의 차이. 기대값은 |dx|, |dz| ≤ 0.5이다.

- [ ] **Step 5: Commit**

```bash
git add Assets/Scenes/Game.unity docs/superpowers/plans/play-area-scripts/build_play_area.cs
git commit -m "feat: move the playable dice tray to a separate play area"
```

### Task 2: PlayArea 조명과 전체 검증

**Files:**
- Modify: `Assets/Scenes/Game.unity`
- Create: `docs/superpowers/plans/play-area-scripts/play_area_lights.cs`
- Create: `docs/thesis-screenshots/ui/06_play_area_lighting.png`, `docs/thesis-screenshots/ui/07_play_area_scorecards_open.png`

**Interfaces:**
- Consumes: Task 1의 `PlayArea`, `DiceTray` 위치 (1000,0,0), Main Camera.
- Produces: `PlayArea/Lighting` 아래에 `Key_Spot`과 `Fill`이 생긴다.

- [ ] **Step 1: 조명 배치**

`play_area_lights.cs`가 `PlayArea/Lighting`을 만든다. 시작값은 아래와 같다. 카지노 Table_Spot(2000, range 72.8, 높이 25)의 비율을 참고했다.
- `Key_Spot`: 위치는 트레이 로컬 (0, 25, 1.2). 아래를 향하는 Spot, spotAngle 60, innerSpotAngle 35, 색 (1, 0.86, 0.66), 그림자 Soft, range 40, intensity 2000.
- `Fill`: 위치는 트레이 로컬 (0, 18, -8). Point, 색 (1, 0.8, 0.6), range 30, intensity 150, 그림자 없음.

이 값은 시작점이다. Step 2에서 맞춘다.

- [ ] **Step 2: 화면을 보며 조정**

플레이 모드에서 주사위를 한 번 굴리고 1920×1080으로 스크린샷을 찍는다. 다음 기준을 만족할 때까지 intensity, 각도, 위치를 조정한다.
- 펠트 좌우 밝기가 대칭이다. 펠트 왼쪽 1/4 지점과 오른쪽 1/4 지점 픽셀의 평균 밝기 차가 10% 이내여야 한다(스크린샷 PNG를 Python으로 측정).
- 보관 홈 줄과 주사위 눈이 읽힌다.
- 펠트가 하얗게 날아가지 않는다. 펠트 영역 평균 RGB 최댓값이 250 미만이어야 한다.
- 테이블 바깥쪽 화면 가장자리는 어둡다.

최종 값을 `play_area_lights.cs`에 반영하고 씬을 저장한다. 최종 화면을 `06_play_area_lighting.png`로 저장한다.

- [ ] **Step 3: 플레이 검증 (Review Focus 4–5)**

플레이 모드에서 다음을 확인한다.
- 굴림 20회(리롤 포함). 매번 주사위가 멈춘 뒤 모든 활성 주사위가 트레이 로컬 |x| < 5, |z| < 5 안에 있다.
- 주사위 5개를 모두 고정하면 각 주사위가 슬롯 중심에서 ±0.3 안에 있다.
- 실제 화면 좌표로 클릭을 흉내 내 주사위 하나를 고정할 수 있다. `DiceFixController`가 Camera.main 레이캐스트로 주사위를 집는 경로를 쓴다.
- 점수표를 열어 카테고리 하나를 기록하면 합계가 바뀐다.
- `DiceTray_Background` 아래에 주사위가 0개다.
- 콘솔 오류가 0개다.

점수표를 연 상태의 화면을 `07_play_area_scorecards_open.png`로 저장한다. 끝나면 플레이 모드를 끄고, `Assets/Screenshots`와 그 `.meta`를 지운다.

- [ ] **Step 4: 테스트**

MCP `run_tests` EditMode를 실행한다. 기대값은 75/75 통과다.

- [ ] **Step 5: Commit**

```bash
git add Assets/Scenes/Game.unity docs/superpowers/plans/play-area-scripts/play_area_lights.cs docs/thesis-screenshots/ui/06_play_area_lighting.png docs/thesis-screenshots/ui/07_play_area_scorecards_open.png
git commit -m "feat: light the play area and capture screenshots"
```
