# 정사각 트레이와 양쪽 점수표 화면 배치 Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** 펠트 10×10 트레이를 화면 가운데에 두고, LShift로 양쪽에 세로 점수표(플레이어 왼쪽·Null 오른쪽)를 띄우며, 하단 바를 없애고 리롤을 주사위 아이콘으로 보여 준다.

**Architecture:** 트레이는 DiceWorkshop 씬의 UModelerX 원본을 새 치수로 다시 만들고 `tray_round.cs`로 기존 메시 에셋(같은 GUID)에 다시 굽는다. 프리팹 콜라이더와 Game 씬 값(`traySize`, 고정 슬롯, 카메라)은 MCP `execute_code`로 맞춘다. UI는 기존 패널(`GamePanel`, `YachtPaperPanel`, `GameMasterScorePanel`)과 그 프리팹을 고친다.

**Tech Stack:** Unity 6000.3.10f1, URP 17.3, uGUI + TextMeshPro, UModelerX, MCP for Unity(`http://127.0.0.1:8080/mcp`, Python으로 JSON-RPC 직접 호출)

**Spec:** `docs/superpowers/specs/2026-12-04-square-tray-and-scorecard-layout-design.md`

## Global Constraints

- 펠트 10 × 10, 트레이 월드 위치 x -1.1은 그대로, 카메라를 트레이 중심으로 옮긴다.
- 화면에 보이는 상대 이름은 "Null"(한/영 모두). 클래스·파일·리소스·에셋 메뉴 이름은 바꾸지 않는다.
- `GameManager.TotalGamePoint`, `CurrentTurn`, `TotalGamePointChanged`는 데이터로 남긴다(화면 표시만 제거).
- 다른 세션의 미커밋 파일을 건드리거나 커밋하지 않는다: `Packages/*`, `ProjectSettings/*`, `.claude/`, `Assets/_Recovery*`, `UModelerXPackages/`, `docs/concept-art/`.
- 커밋 메시지는 영어, 끝에 `Co-Authored-By: Claude Opus 5.5 <noreply@anthropic.com>`.
- MCP로 플레이 모드를 켜기 전 활성 씬과 `isDirty`를 확인하고, 끝나면 반드시 끈다. 에디터가 열려 있으면 테스트는 batchmode가 아니라 MCP `run_tests`(EditMode)로 돌린다.
- 스크린샷은 `docs/thesis-screenshots/ui/NN_<내용>.png`(01은 이미 있음). MCP가 만든 `Assets/Screenshots/`와 그 `.meta`는 옮긴 뒤 지운다.

## Review Focus

1. **고정 주사위가 1.8 홈에 안 들어감** — 홈 안쪽 1.8에서 주사위가 칸막이에 닿거나 튀어나오면 안 된다. Task 1 Step 1에서 주사위 실제 크기를 재서 판단한다(1.6 초과면 칸막이를 0.15로).
2. **주사위가 새 벽 밖으로 튀어나감** — 런타임 벽(`BuildTrayColliders`)과 프리팹 벽이 둘 다 ±5.125에 있어야 한다. Task 2 Step 4에서 강한 리롤 20회 뒤 모든 주사위 위치가 |x|,|z| < 5 인지 확인한다.
3. **점수표가 트레이를 가림** — 1920×1080과 2560×1080(초광폭)에서 띠 안쪽 가장자리가 트레이 외곽 바깥에 있어야 한다. Task 5 Step 4에서 두 해상도로 확인한다.
4. **리롤 아이콘 수가 실제와 어긋남** — 리롤 토큰을 써서 남은 수가 최대치를 넘을 때(예: 0 → 1, 상점 업그레이드로 최대 4)도 아이콘 수 = `RerollsRemaining`. Task 4 Step 2 테스트가 고정한다.
5. **"Game Master"가 남아 화면에 보임** — 대사 JSON 본문, 튜토리얼 한/영, 중단 메시지. Task 3 Step 3의 grep이 고정한다.

---

### Task 1: 트레이 원본을 10×10으로 다시 만들고 굽기

**Files:**
- Modify: `docs/superpowers/plans/dice-assets-scripts/workshop.umx` (13–39행 `DiceTray_Source`)
- Modify: `docs/superpowers/plans/casino-backdrop-scripts/gen_slots.py`
- Modify: `docs/superpowers/plans/dice-assets-scripts/bake_tray.cs` (32–38행 콜라이더 표)
- Create: `docs/superpowers/plans/dice-assets-scripts/tray_colliders.cs` (프리팹 콜라이더만 고치는 `execute_code` 스크립트)
- Asset: `Assets/Art/Dice/Meshes/DiceTray_Casino.asset`, `Assets/Art/Dice/Prefabs/DiceTray_Casino.prefab`, `Assets/Scenes/DiceWorkshop.unity`

**Interfaces:**
- Produces: 트레이 로컬 치수 — 펠트 ±5, 벽 안쪽 ±5.0 / 벽 중심 ±5.125, 홈 중심 x {-4.0,-2.0,0,2.0,4.0}, z 6.55, 홈 바닥 y 0.2. 메시 bounds 약 10.9 × (13.3) (x × z).

- [ ] **Step 1: 주사위 크기 확인**

MCP `execute_code`로 Game 씬 DiceTray가 쓰는 주사위 프리팹 하나의 `Renderer.bounds.size`를 읽는다. 가장 큰 변이 1.6 이하면 홈 1.8·칸막이 0.2로 진행, 넘으면 칸막이 0.15·홈 1.85로 바꾸고 이후 값을 그에 맞춘다(홈 간격은 2.0 유지).

- [ ] **Step 2: DSL 수정**

`workshop.umx`의 스펙 §3 표 값으로 Base 10.9×10.9, Felt 10×10, Wall N/S `w=10.5 @0,-0.02,±5.125`, Wall E/W `d=10 @±5.125,-0.02,0`, Rail N/S `w=10.7`·E/W `d=9.85`(벽 위치), Trim 네 변 ±5.47(길이 10.94), Post/Finial (±5.125, ±5.125), Inlay ±4.65(길이 9.35).
`gen_slots.py`: `ZC=6.55`, `Z0,Z1=5.25,7.85`, `P=1.8`, `XS=[-4.0,-2.0,0,2.0,4.0]`, 칸막이 x `[-3.0,-1.0,1.0,3.0]` w 0.2, 끝 막이 x ±5.175 w 0.55, 띠 폭 10.9, TrimBack w 10.94, TrimSide x ±5.47 (d와 z 중심은 `Z1`과 5.47로 계산), 뒤 Post/Finial x ±5.25. 고리(`ring`) 반경 `A`는 `P/2 + 0.05`(=0.95)로 홈 크기에 묶는다.

- [ ] **Step 3: DiceWorkshop 씬에 다시 생성**

DiceWorkshop 씬을 열고 `DiceTray_Source`를 지운 뒤 `workshop.umx`의 해당 블록과 `python gen_slots.py`로 만든 `slots.umx`를 MCP `umx_parametric_shape`로 실행한다(2026-12-03 dice-assets 계획과 같은 방법). `umx_scene_dump`로 `DiceTray_Source` 자식 수와 HoldSlots 그룹이 있는지 확인하고 씬을 저장한다.

- [ ] **Step 4: 굽기**

`tray_round.cs`를 `execute_code`로 실행한다(기존 메시 에셋에 `CopySerialized`, GUID 유지). Expected: 출력 `bounds=` 의 x ≈ 10.9 ± 0.1, z ≈ 13.3 ± 0.1, `rounded>0`.

- [ ] **Step 5: 프리팹 콜라이더 수정**

`bake_tray.cs`의 표를 Floor `(0,-0.1,0)` `(10.5,0.2,10.5)`, Wall_N/S `(0,0.59,±5.125)` `(10.5,1.22,0.25)`, Wall_E/W `(±5.125,0.59,0)` `(0.25,1.22,10)`로 바꾼다. 같은 값으로 `tray_colliders.cs`를 써서 `PrefabUtility.LoadPrefabContents`로 프리팹을 열고 `Colliders` 자식 다섯 개의 `BoxCollider.center/size`만 바꾼 뒤 `SaveAsPrefabAsset` → `UnloadPrefabContents`. 반환값으로 다섯 콜라이더의 center/size를 출력한다. Expected: 위 값과 일치.

- [ ] **Step 6: Commit**

```bash
git add docs/superpowers/plans/dice-assets-scripts docs/superpowers/plans/casino-backdrop-scripts/gen_slots.py Assets/Art/Dice/Meshes/DiceTray_Casino.asset Assets/Art/Dice/Prefabs/DiceTray_Casino.prefab Assets/Scenes/DiceWorkshop.unity
git commit -m "feat: remodel dice tray to a 10x10 felt with resized hold slots"
```

### Task 2: Game 씬을 새 트레이에 맞추고 큐브 자리표시자 제거

**Files:**
- Modify: `Assets/Scenes/Game.unity` (DiceTray `traySize`, DiceFix 슬롯 5개, Main Camera)
- Modify: `Assets/Scripts/Managers/GameManager.cs` (291행 호출과 634–643행 `CreateGameMasterPlaceholder` 삭제)

**Interfaces:**
- Consumes: Task 1의 홈 좌표와 벽 위치.
- Produces: 카메라가 트레이 전체 외곽(로컬 x ±5.45, z -5.45…7.85)을 화면 세로 안에 담는다.

- [ ] **Step 1: 자리표시자 삭제**

`CreateGameMasterPlaceholder()` 메서드와 그 호출을 지운다. 다른 곳에서 "Game Master (Placeholder)"를 찾는 코드가 없는지 grep으로 확인한다.

- [ ] **Step 2: 씬 값 변경**

MCP `execute_code`로 Game 씬에서: `DiceTray.traySize = (10,10)`(SerializedObject로 설정), DiceFix의 슬롯 5개 `localPosition = (x, 0.2, 6.55)` (x = -4,-2,0,2,4; 슬롯이 DiceTray 직계 자식이 아니면 월드 좌표 x-1.1로 환산), Main Camera 위치 `(-1.1, h, 1.2)`, 회전 x 90°. 높이 `h`는 처음 14로 두고 Step 3 스크린샷에서 트레이 외곽 위아래로 화면 높이의 약 5% 여백이 남도록 조정한다. 씬을 저장한다.

- [ ] **Step 3: 화면 확인과 스크린샷**

플레이 모드에서 한 번 굴리고 `manage_camera screenshot`. 트레이가 가로 중앙, 홈 줄까지 화면 안, 자리표시자 큐브 없음. `docs/thesis-screenshots/ui/02_square_tray.png`로 옮긴다.

- [ ] **Step 4: 물리 확인 (Review Focus 1, 2)**

플레이 모드에서 `execute_code`로 굴림 20회(리롤 포함) 후 매번 모든 활성 주사위의 트레이 로컬 위치가 |x| < 5, |z| < 5 인지, 주사위 5개를 모두 고정했을 때 각 주사위가 홈 중심 ±0.3 안에 있는지 확인한다. Expected: 위반 0건. 콘솔 오류 0건. 플레이 모드를 끈다.

- [ ] **Step 5: Commit**

```bash
git add Assets/Scenes/Game.unity Assets/Scripts/Managers/GameManager.cs
git commit -m "feat: center camera on square tray and drop Game Master placeholder cube"
```

### Task 3: 화면 이름을 Null로

**Files:**
- Modify: `Assets/Scripts/UI/Panel/GamePanel.cs:101,113,116`, `Assets/Scripts/UI/Panel/GameMasterScorePanel.cs:35`, `Assets/Scripts/Dialogue/GameMasterDialogue.cs:223`, `Assets/Scripts/Tutorial/YachtTutorial.cs:28,44`, `Assets/Scripts/Managers/GameManager.cs:425,434,575`
- Modify (본문에 있을 때만): `Assets/Data/Dialogue/GameMaster.xlsx` → 임포터로 `Assets/Resources/Dialogue/GameMaster.json` 재생성

- [ ] **Step 1: 문자열 교체**

정확한 문구:
- `GamePanel` 101: `"Null’s turn"`; 113: `$"You {game.TotalPoint}   /   Null {game.OpponentTotal}"`; 116: `$"Null: {game.OpponentLastPlay}"` (Task 5에서 위치가 옮겨지지만 문구는 이것)
- `GameMasterScorePanel` 35: `"Null"`
- `GameMasterDialogue` 223: `_speaker.text = "Null";`
- `YachtTutorial` 28: `"You recorded 9 practice points. Ready to face Null?"`; 44: `"연습으로 9점을 기록했습니다! 이제 Null과 대결해 보세요."`
- `GameManager` 425/434/575: "Game Master" → "Null" (나머지 문장 그대로)

- [ ] **Step 2: 대사 데이터**

`grep -n "게임마스터\|Game Master\|게임 마스터" Assets/Resources/Dialogue/GameMaster.json`. 걸리면 xlsx 원본의 해당 셀을 Null로 고치고 `GameMasterDialogueImporter`로 JSON을 다시 만든다(xlsx 편집은 openpyxl). 걸리지 않으면 건너뛴다.

- [ ] **Step 3: 남은 노출 확인 (Review Focus 5)**

Run: `grep -rn "\"[^\"]*Game Master[^\"]*\"\|게임마스터\|게임 마스터" Assets/Scripts Assets/Resources/Dialogue --include=*.cs --include=*.json`
Expected: `DialogueTable.cs`의 예외 메시지("Invalid Game Master dialogue data.")와 `CreateAssetMenu` 메뉴 이름만 남는다(둘 다 게임 화면에 안 나옴).

- [ ] **Step 4: 테스트와 Commit**

MCP `run_tests` EditMode → 21/21 통과.

```bash
git add Assets/Scripts Assets/Data/Dialogue Assets/Resources/Dialogue
git commit -m "feat: show the opponent as Null on screen"
```

### Task 4: 하단 바 제거, 위쪽 진행 줄, 리롤 주사위 아이콘

**Files:**
- Create: `Assets/Scripts/UI/RerollDiceIcons.cs`
- Modify: `Assets/Scripts/UI/Panel/GamePanel.cs`, `Assets/Resources/UI/Panel/GamePanel.prefab`
- Test: `Assets/Tests/Editor/RerollDiceIconsTests.cs`

**Interfaces:**
- Produces: `public sealed class RerollDiceIcons : MonoBehaviour` with `public static RerollDiceIcons Create(RectTransform parent)`, `public void SetCount(int remaining)`, `public int VisibleCount { get; }`.

- [ ] **Step 1: 실패 테스트 작성**

```csharp
[Test] public void SetCount_ShowsOneIconPerRemainingReroll()
{
    var root = new GameObject("root", typeof(RectTransform));
    var icons = RerollDiceIcons.Create((RectTransform)root.transform);
    icons.SetCount(3); Assert.AreEqual(3, icons.VisibleCount);
    icons.SetCount(0); Assert.AreEqual(0, icons.VisibleCount);
    icons.SetCount(5); Assert.AreEqual(5, icons.VisibleCount);   // 토큰·업그레이드로 늘어난 경우
    icons.SetCount(-1); Assert.AreEqual(0, icons.VisibleCount);
    Object.DestroyImmediate(root);
}
```

- [ ] **Step 2: 실패 확인**

MCP `run_tests` EditMode, filter `RerollDiceIconsTests`. Expected: 컴파일 실패(`RerollDiceIcons` 없음).

- [ ] **Step 3: `RerollDiceIcons` 구현**

가로 `HorizontalLayoutGroup`(간격 8) 아래 48×48 `Image` 아이콘을 필요한 만큼 만들어 두고 앞의 `remaining`개만 켠다(음수는 0). 아이콘 스프라이트는 프로젝트에 있는 주사위 눈 스프라이트를 쓰고(없으면 흰 둥근 사각형 + "⚀" TMP 글자), 색은 `CasinoTheme.Text`. `VisibleCount`는 켜진 아이콘 수.

- [ ] **Step 4: 테스트 통과 확인**

Expected: `RerollDiceIconsTests` PASS, 전체 22/22.

- [ ] **Step 5: `GamePanel` 정리**

- 필드 `totalGamePointNumText`, `rerollNumText`, `turnNumText`와 `RefreshTotalGamePoint`, `RefreshRerolls`의 텍스트 갱신, `TotalGamePointChanged` 구독을 지운다.
- 프리팹에서 하단 바 오브젝트(`TotalGamePointLabel/Num`, `RerollLabel/Num`, `TurnLabel/Num`와 그 배경)를 지운다(`LoadPrefabContents`로 열어 삭제 후 저장).
- `RerollDiceIcons.Create`로 아이콘 줄을 만들어 화면 아래 가운데(앵커 (0.5,0), y +40)에 두고, `RerollsChanged`와 `Refresh`에서 `SetCount(game.RerollsRemaining)`. 튜토리얼 중에도 보인다.
- `BuildDuelStatus`의 카드를 위쪽 가운데 한 줄 띠로: 앵커 (0.5,1), 피벗 (0.5,1), 위치 (0,-12), 크기 640×44, 글자 최대 22·최소 14. 내용은 `$"Duel {CurrentDuel}/{DuelCount}  ·  {status}"` 한 줄(합계와 상대 마지막 수는 Task 5에서 점수표로 간다). Continue/Practice/Token 버튼은 띠 아래(y -64)에 같은 간격으로 둔다.

- [ ] **Step 6: 화면 확인과 Commit**

플레이 모드: 하단 바 없음, 리롤 아이콘 3개 → 굴릴 때마다 하나씩 줄어 0, 토큰 사용 시 1. 콘솔 오류 0.

```bash
git add Assets/Scripts/UI Assets/Resources/UI/Panel/GamePanel.prefab Assets/Tests/Editor/RerollDiceIconsTests.cs*
git commit -m "feat: replace bottom HUD bar with reroll dice icons and a top duel line"
```

### Task 5: 양쪽 세로 점수표

**Files:**
- Modify: `Assets/Resources/UI/Panel/YachtPaperPanel.prefab`, `Assets/Scripts/UI/Panel/YachtPaperPanel.cs`
- Modify: `Assets/Scripts/UI/Panel/GameMasterScorePanel.cs` (+ 프리팹 루트 RectTransform)

**Interfaces:**
- Consumes: `GameManager.TotalPoint`, `OpponentTotal`, `OpponentLastPlay`, `OpponentProfileSummary`, `DuelChanged`, `CategoryScoresChanged`.

- [ ] **Step 1: 플레이어 점수표 (왼쪽)**

프리팹 루트를 앵커 (0,0)–(0.22,1), 오프셋 (16,16)/(-0,-16)으로 바꾼다. 안의 `PointZone`을 세로 한 줄로: PointRoot1–6을 위에서 아래로 같은 간격(제목 아래 0.84부터 합계 위 0.16까지 6등분, `GameMasterScorePanel.BuildRows`와 같은 비율). `StickerZone`은 PointZone 오른쪽이 아니라 아래 좁은 띠로 옮기거나, 공간이 모자라면 제목 줄 옆 작은 영역에 둔다(스크린샷으로 판단, 겹치면 안 됨). 맨 아래 0.04–0.14에 `TotalLabel`("Total")과 `TotalNumber`를 크게(최대 40), Forfeit(`GameEndButton`)는 합계 바로 위 작은 버튼. 프리팹 수정은 `LoadPrefabContents` 스크립트로 하고 그 스크립트를 `docs/superpowers/plans/ui-layout-scripts/scorecard_left.cs`로 남긴다.

- [ ] **Step 2: Null 점수표 (오른쪽)**

`GameMasterScorePanel`의 루트를 앵커 (0.78,0)–(1,1), 오프셋 (0,16)/(-16,-16)으로(`Awake`에서 RectTransform을 설정해 프리팹 값과 무관하게 고정). 제목 "Null" 0.90–0.97, 행 영역 0.24–0.84, 바로 아래 0.16–0.23에 상대 마지막 수(`$"Null: {OpponentLastPlay}"`, 없으면 `OpponentProfileSummary`, 최대 18), 맨 아래 0.04–0.14 합계 `$"Total   {OpponentTotal}"`(최대 40). 기존 `profileText`는 이 마지막-수 줄로 대체한다.

- [ ] **Step 3: 화면 확인과 스크린샷**

플레이 모드 1920×1080에서 한 턴 진행 후 LShift. 두 띠가 양 끝에 붙고 트레이 외곽과 겹치지 않으며, 양쪽 합계가 `TotalPoint`/`OpponentTotal`과 같다. `docs/thesis-screenshots/ui/03_scorecards_open.png`.

- [ ] **Step 4: 초광폭 확인 (Review Focus 3)**

Game 뷰를 2560×1080으로 바꿔 다시 LShift 스크린샷(저장하지 않아도 됨). 띠가 트레이를 가리지 않는다. 16:9보다 좁은 비율(예: 5:4)은 지원 대상이 아니므로 겹치더라도 고치지 않고 보고에만 적는다.

- [ ] **Step 5: Commit**

```bash
git add Assets/Resources/UI/Panel Assets/Scripts/UI/Panel docs/superpowers/plans/ui-layout-scripts docs/thesis-screenshots/ui
git commit -m "feat: show tall player and Null scorecards on both sides"
```

### Task 6: 전체 검증

- [ ] **Step 1:** MCP `run_tests` EditMode → 22/22 통과.
- [ ] **Step 2:** 플레이 모드로 한 대결을 끝까지(승리 → 상점 → 다음 대결 시작) 진행. 화면 어디에도 "Game Master", "FinalPoint", "CurrentTurn", 큐브가 없고 콘솔 오류 0. 플레이 모드를 끈다.
- [ ] **Step 3:** 대결 진행 중 화면을 `docs/thesis-screenshots/ui/04_duel_in_progress.png`로 저장하고 `Assets/Screenshots`(+ `.meta`)를 지운다.
- [ ] **Step 4:** Commit

```bash
git add docs/thesis-screenshots/ui
git commit -m "docs: capture square tray layout screenshots"
```
