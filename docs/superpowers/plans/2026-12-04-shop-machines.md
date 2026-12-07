# 상점 세 기계(가챠·연필깎이·라벨 프린터) Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** 승리 후 상점을 테이블 위 3D 기계 세 대(가챠 머신·연필깎이·라벨 프린터)를 직접 조작하는 상점으로 바꾸고, 그 뒤의 규칙(무작위 주사위 추가/교체, 연필 세 자루, 숫자 칸 1..20, 스티커 — 지금의 charm을 스티커로 통합, Null 주사위 수 설정, 상점 로그)을 만든다. 연필깎이 모델은 연필 세 자루로 고쳐 다시 굽는다.

**Architecture:** 1단계는 규칙만 만든다. 순수 C# 클래스(`ShopVisitState`, `GachaRoller`, `PencilRules`, 숫자 칸 규칙)를 EditMode 테스트로 덮고(스티커 규칙은 sticker-offers가 이미 만듦), `GameManager`가 이를 호출하는 얇은 `Try*` 메서드를 노출한다. 결과는 기존 2D 하위 패널을 최소로 고쳐 확인한다. 2단계는 Game 씬 PlayArea에 `ShopStage`(카메라·배치)와 기계별 컨트롤러를 붙인다. 컨트롤러는 같은 `GameManager.Try*`만 부르고, 부품은 자식 이름으로만 찾는다. 기계는 이미 main에 있는 실제 프리팹(`Assets/Art/Shops/Prefabs/`)을 쓰고 임시 도형은 만들지 않는다.

**Tech Stack:** Unity 6000.3.10f1, URP, uGUI/TMP, Input System(`ENABLE_INPUT_SYSTEM` 분기 유지), NUnit EditMode(`Assets/Tests/Editor`, asmdef `DieDiceDie.Score.Tests`), MCP for Unity(`http://127.0.0.1:8080/mcp`, JSON-RPC 직접 호출: `refresh_unity`, `run_tests`/`get_test_job`, `execute_code`, `manage_editor`, `manage_camera` screenshot).

**Spec:** `docs/superpowers/specs/2026-12-04-shop-machines-design.md`

## 2026-12-07 조정 (스티커 체계가 먼저 main에 들어옴)

`sticker-offers`(main 18c797c, 설계 `docs/superpowers/specs/2026-12-05-sticker-strategy-offers-design.md`)가 이 계획의 스티커 부분을 이미 구현했다: charm → `StickerBoard`(GUID 유지), 28종 `StickerId`/`StickerCatalog`, `StickerPrinterState`(방문·다시 뽑기·Pity), `GameManager.TryOpenStickerPrinter`/`TryReprintStickers`/`TryPickSticker`, `stickers.csv`, 2D `StickerShopPanel`, 리롤 업그레이드 제거(`DiceReroll` 스티커로 이동). 그래서:
- 스티커 종류·수치·뽑기는 그 설계를 따른다. 이 계획의 옛 `StickerKind`/`FaceBoost`/`StickerRoller`/`StickerState`는 만들지 않는다.
- 프린터는 `ShopVisitState`에 넣지 않는다(다시 뽑기가 있는 자체 방문 상태가 있음).
- Task 6은 남은 두 가지만: Score Charm → `AllFlat` 스티커(사용자 결정 2026-12-04), 숫자 칸 7..20 스티커 풀 확장.
- Task 8 `shops.csv`는 가챠·연필만 기록(스티커는 `stickers.csv`).
- Task 15 프린터 컨트롤러는 위 `GameManager` 프린터 API만 부른다.
- **사용자 지시(2026-12-07):** 상점 기계 셋은 Yacht 게임 테이블이 아니라 **별도의 상점 테이블** 위에 둔다(Task 11). 마우스를 올리면 하이라이트되어 고를 수 있다는 것이 보여야 한다(Task 12 호버 강조).
- **사용자 지시(2026-12-07, 범위 축소):** "연필을 돌려서 깎는 것, 프린터가 나오는 것 등의 연출은 일단 제외". Task 14·15는 클릭으로 고르고 값을 정하는 최소 조작만 만든다. 빠진 연출은 아래 **장기 플랜(연출)** 에 남기고 나중에 넣는다. 이미 만든 가챠 손잡이 돌리기(Task 13)는 그대로 둔다.
- 기준선 테스트 수는 Task 0에서 다시 센다(sticker-offers 병합 후 231 + Explicit 1로 기록됨).

## Global Constraints

- **선행 조건 (충족):** `yacht-categories`(`PencilOffers`, `CategoryOfferDrawer`, `_shopRandom`, Yacht=Full House)는 main에 병합됨(773865f). 상점 3D 소품도 main에 병합됨(3f1da00).
- 브랜치에서 작업(`feat/shop-machines`), main 병합 전 사용자 확인, **push 금지**.
- 커밋 금지: `Packages/*`, `ProjectSettings/*`, `.claude/`, `Assets/_Recovery*`, `UModelerXPackages/`, `docs/concept-art/`, `.superpowers/`. 커밋은 파일 지정 `git add`만.
- `Assets/Scripts/UI/Theme/CasinoTheme.cs`, `Assets/Scripts/UI/CasinoShell.cs`는 다른 세션의 미커밋 변경이 있으므로 **수정하지 않는다**(읽기·호출만).
- 커밋 메시지는 영어, 끝에 `Co-Authored-By: Claude Opus 5.5 <noreply@anthropic.com>`.
- 플레이 모드 진입 전 활성 씬/isDirty/isPlaying 확인. 이미 플레이 중이면 멈추지 않는다. 끝나면 플레이 모드를 나온다. 작업 후 활성 씬은 `Assets/Scenes/Game.unity`.
- 수치(상수, 한 곳에 모음 — `Assets/Scripts/Shop/ShopTuning.cs`):
  - 주사위 최대 `MaxPlayerDice = 7`, 최소 `MinPlayerDice = 1`.
  - 가챠 후보 수 `GachaOfferCount = 3`, 가중치 D4 2 · D6 5 · D8 4 · D10 3 · D12 2 · D20 1.
  - 스티커 수치는 `StickerTuning`(sticker-offers) 그대로. 여기서 새로 정하지 않는다.
  - 숫자 칸 최대 `MaxNumberFace = 20`.
  - 모든 기계 비용 `Cost = 0`(크레딧 자리).
- 방문당 1회: 가챠, 숫자 칸 연필, 특수 족보 연필, 주사위 면 연필 — 각각 따로. 프린터는 `StickerPrinterState` 규칙(다시 뽑기 포함).
- 결과는 조작 방식과 무관하다(가챠는 `_shopRandom`, 스티커는 기존 `_stickerRandom` 시드 난수만 사용).
- EditMode 실행: MCP `run_tests`(mode `EditMode`) → `get_test_job`으로 완료까지 조회. 기준선은 Task 0 Step 3에서 센 값(sticker-offers 병합 후 약 231 + Explicit 1).

## Review Focus

1. **런 리셋 후 잔여** — 패배/클리어로 새 런이 시작되면 추가한 주사위·교체한 주사위·연필로 고친 면·스티커·리롤 보너스가 전부 원래대로 → Task 3·6 테스트 + Task 9 플레이 확인.
2. **숫자 칸 7..20이 기존 화면·Null 경로를 깨지 않음** — 점수표 패널 카탈로그에 7..20 프리팹이 없고, Null 밴드·턴 계획은 1..6만 알았다 → Task 1 패널 폴백 + Task 7 턴 계획 테스트.
3. **같은 방문에 두 번 사용** — 빠른 이중 클릭·드래그 재시도로 같은 기계가 두 번 적용되면 안 됨 → Task 2 테스트, 기계 컨트롤러는 결과 적용 전에 `GameManager` 반환값만 신뢰.
4. **상점 중 UI 일시정지/GM 대사** — 설정창을 열거나 대사가 막는 동안 드래그가 적용되면 안 됨 → Task 12 입력 차단 테스트.
5. **교체로 주사위가 0개 / 추가로 8개** — 경계값 → Task 3 테스트.
6. **Score Charm을 스티커로 옮길 때 +2가 두 번 또는 0번 적용** — 옛 `ApplyScorePerk` 경로와 `AllFlat` 스티커가 함께 남거나 둘 다 빠지면 안 됨 → Task 6 테스트.
7. **연필깎이 재굽기로 기존 참조가 깨짐** — 프리팹 GUID 유지, 옛 `Pencil` 경로를 쓰는 코드가 없어야 함 → Task 10 검사.

---

## 1단계 — 규칙

### Task 0: 준비 (브랜치, 기준선, 전 스크린샷)

**Files:** Create `docs/thesis-screenshots/shop/01_before_hub.png`, `02_before_dice.png`, `03_before_pencil.png`, `04_before_sticker.png`

- [ ] **Step 1:** `git log main --oneline -12`로 yacht-categories(773865f)와 shop-props(3f1da00) 병합 확인.
- [ ] **Step 2:** 브랜치 생성 방식을 사용자에게 확인한다(이 폴더는 다른 세션과 공유 중이고 Unity가 이 폴더를 열고 있음: `git switch -c feat/shop-machines`가 다른 세션의 브랜치도 바꾼다). 승인된 방식으로 `feat/shop-machines` 생성.
- [ ] **Step 3:** EditMode 전체 실행 → 전부 통과, 개수 기록.
- [ ] **Step 4:** 플레이 모드에서 승리 후 상점까지 진행(MCP `execute_code`로 승리 상태를 만들거나 디버그 경로 사용) → 허브·주사위·연필·스티커 패널 각각 `manage_camera` screenshot을 위 경로로 저장.
- [ ] **Step 5:** 설계 문서·이 계획·스크린샷 커밋: `docs: add shop machines design, plan and before screenshots`.

### Task 1: 숫자 칸 1..20 일반화

**Files:**
- Modify: `Assets/Scripts/UI/Container/YachtPointEnums.cs`, `Assets/Scripts/UI/Container/YachtScoreRules.cs`, `Assets/Scripts/UI/Panel/YachtPaperPanel.cs`
- Test: `Assets/Tests/Editor/YachtScoreRulesTests.cs`(yacht-categories에서 생성됨)

**Interfaces — Produces:**
- `YachtPointEnum`에 `NUM7 = 13 … NUM20 = 26`을 **`NONE` 뒤에** 추가(기존 직렬화 값 0..12 불변). 이것이 "족보 종류 + 숫자" 일반화의 저장 형식이며, 코드는 아래 헬퍼로만 숫자에 접근한다.
- `YachtScoreRules.MaxNumberFace = 20`
- `static bool TryGetNumberFace(YachtPointEnum c, out int face)` — ONES..SIXES → 1..6, NUM7..NUM20 → 7..20.
- `static bool IsNumberCategory(YachtPointEnum c)`
- `static YachtPointEnum NumberCategory(int face)` — 1..20 밖이면 `NONE`.
- `GetDisplayName`: 1..6은 기존 이름, 7..20은 `$"{face}s"`.
- `TryCalculate`: 숫자 칸은 전부 `SumFace(dice, face)`.

- [ ] **Step 1: 실패 테스트**

```csharp
[TestCase(1, YachtPointEnum.ONES)] [TestCase(6, YachtPointEnum.SIXES)]
[TestCase(7, YachtPointEnum.NUM7)] [TestCase(20, YachtPointEnum.NUM20)]
public void NumberCategoryRoundTrips(int face, YachtPointEnum expected)
{
    Assert.That(YachtScoreRules.NumberCategory(face), Is.EqualTo(expected));
    Assert.That(YachtScoreRules.TryGetNumberFace(expected, out int f) && f == face);
}
[TestCase(0)] [TestCase(21)]
public void NumberCategoryOutOfRangeIsNone(int face) =>
    Assert.That(YachtScoreRules.NumberCategory(face), Is.EqualTo(YachtPointEnum.NONE));
[Test] public void EightsSumOnlyEights()
{
    Assert.That(YachtScoreRules.TryCalculate(YachtPointEnum.NUM8, new[] { 8, 8, 3, 7, 1 }, out int s));
    Assert.That(s, Is.EqualTo(16));
}
[Test] public void SpecialCategoriesAreNotNumbers() =>
    Assert.That(YachtScoreRules.IsNumberCategory(YachtPointEnum.FULLHOUSE), Is.False);
[Test] public void HighNumberDisplayName() =>
    Assert.That(YachtScoreRules.GetDisplayName(YachtPointEnum.NUM12), Is.EqualTo("12s"));
```

- [ ] **Step 2:** EditMode 실행 → 컴파일 실패(NUM7 없음).
- [ ] **Step 3:** 열거형·헬퍼 구현. `YachtPaperPanel` 패널 생성에서 카탈로그에 프리팹이 없고 `IsNumberCategory`면 `ONES` 프리팹으로 폴백(이름은 `container.Setup`이 `GetDisplayName`으로 채움).
- [ ] **Step 4:** `grep -rn "SIXES\|ContainerCategories\|Enum.IsDefined(typeof(YachtPointEnum)" Assets/Scripts`로 1..6 가정을 찾아 숫자 칸 헬퍼로 바꿀 곳을 고친다(`GameMasterScoreProfile.HasValidConfiguration`의 `Enum.IsDefined`는 새 값도 정의되어 통과 — 그대로 둠).
- [ ] **Step 5:** EditMode 실행 → 전부 통과.
- [ ] **Step 6:** 커밋 `feat: generalize number categories to faces 1..20`.

### Task 2: 방문 상태와 수치 표

**Files:**
- Create: `Assets/Scripts/Shop/ShopTuning.cs`, `Assets/Scripts/Shop/ShopVisitState.cs`
- Modify: `Assets/Scripts/Managers/GameManager.cs`(`_pencilReplacementUsedThisShop` 제거 — 리롤 업그레이드는 sticker-offers에서 이미 제거됨)
- Test: `Assets/Tests/Editor/ShopVisitStateTests.cs`

**Interfaces — Produces:**
- `namespace DieDiceDie.Shop`
- `public enum ShopAction { Gacha, NumberPencil, SpecialPencil, FacePencil }` (프린터는 `StickerPrinterState`가 따로 관리)
- `public static class ShopTuning` — Global Constraints의 상수 전부 + `static int Cost(ShopAction a) => 0`.
- `public sealed class ShopVisitState { bool IsUsed(ShopAction a); bool TryUse(ShopAction a); void Reset(); event Action Changed; }`
- `GameManager`: `public ShopVisitState ShopVisit { get; }`, `public bool CanUseShopAction(ShopAction a) => CanUseShop && !ShopVisit.IsUsed(a)`. 상점 진입(`ContinueFromRoundResult` Win 분기)과 `ResetGameProgress`에서 `ShopVisit.Reset()`.

- [ ] **Step 1: 실패 테스트** — `EachActionUsableOncePerVisit`(같은 action 두 번째 `TryUse` false, 다른 action은 true), `ResetMakesAllUsable`, `ChangedFiresOnUse`.
- [ ] **Step 2:** 실행 → 실패 확인.
- [ ] **Step 3:** 구현. 기존 `CanUsePencilReplacement` 사용처는 `CanUseShopAction(ShopAction.SpecialPencil)`로 바꾼다.
- [ ] **Step 4:** 실행 → 통과.
- [ ] **Step 5:** 커밋 `feat: track per-visit shop actions`.

### Task 3: 플레이어 주사위 목록 (추가/교체, 런 리셋)

**Files:**
- Create: `Assets/Scripts/Dice/DieKind.cs`, `Assets/Scripts/Dice/DieKindCatalog.cs`(ScriptableObject), `Assets/Resources/DieKindCatalog.asset`, `Assets/Scripts/Dice/Editor/RollDiePrefabBuilder.cs`, `Assets/Prefab/Roll/D4Dice.prefab`, `D10Dice.prefab`, `D12Dice.prefab`, `D20Dice.prefab`, `Assets/Scripts/Shop/PlayerDiceRules.cs`
- Modify: `Assets/Scripts/Managers/GameManager.cs`, `Assets/Scripts/Tutorial/YachtTutorial.cs`(필요 시)
- Test: `Assets/Tests/Editor/PlayerDiceRulesTests.cs`, `Assets/Tests/Editor/DieKindCatalogTests.cs`

**Interfaces — Produces:**
- `public enum DieKind { D4 = 4, D6 = 6, D8 = 8, D10 = 10, D12 = 12, D20 = 20 }` (값 = 면 수)
- `DieKindCatalog`: `Die GetPrefab(DieKind k)`, `static DieKindCatalog Load()`(`Resources.Load("DieKindCatalog")`). D6 → `Assets/Prefab/EmptyDice.prefab`, D8 → `Assets/Prefab/D8Dice.prefab`, 나머지 → 새 Roll 프리팹.
- `PlayerDiceRules`: `static bool CanAdd(int count)`(count < 7), `static bool CanReplace(int count, int index)`(0 ≤ index < count), `static int MaxFace(IEnumerable<int> faceCounts)`.
- `GameManager`:
  - `templateDice`(배열)는 초기값으로만 쓰고, 실제 목록은 `readonly List<Die> _playerDice`. `TemplateDice`/`TemplateDieCount`/`GetTemplateDie`는 이 목록 기준.
  - `public bool TryAddPlayerDie(DieKind kind)`, `public bool TryReplacePlayerDie(int index, DieKind kind)` — `DieStaging` 아래에 템플릿 인스턴스 생성(`isTemplate`), 교체 시 원본이 씬 원래 템플릿이면 비활성, 추가분이면 파괴. `diceTray.PrewarmDice` 갱신. `event Action PlayerDiceChanged`.
  - `public int MaxPlayerFace` — 현재 목록의 최대 면 수.
  - `StartNewRun`: 추가분 파괴, 원래 템플릿 재활성·`_originalTemplateData` 복원, 목록을 원래 5개로.

- [ ] **Step 1: 실패 테스트** — `PlayerDiceRulesTests`: `CanAdd(6)` true, `CanAdd(7)` false, `CanReplace(1, 0)` true(교체는 개수 불변이라 최소 1 유지), `CanReplace(5, 5)` false, `MaxFace(new[]{6,6,8})==8`. `DieKindCatalogTests`: 모든 `DieKind`에 대해 `GetPrefab(k) != null && GetPrefab(k).FaceCount == (int)k`, 각 프리팹에 `Rigidbody`·`Collider`.
- [ ] **Step 2:** 실행 → 실패.
- [ ] **Step 3:** `RollDiePrefabBuilder`(에디터 메뉴 + `execute_code`로 실행): `Assets/Art/Dice/Prefabs/D4|D10|D12|D20.prefab` 메시에서 면 법선을 묶어(삼각형 법선을 0.99 이상 내적으로 클러스터) `FaceSlot.localNormal`과 TMP 라벨(`EmptyDice`의 라벨 설정 복사)을 만들고 `Die`(faceValues 1..N)·`Rigidbody`·`MeshCollider(convex)`를 붙여 `Assets/Prefab/Roll/`에 저장. D4는 꼭짓점이 위로 오므로 `localNormal` = 바닥 면 법선의 반대(위 꼭짓점 방향)로 두고 라벨은 바닥 면 반대편 세 모서리 근처에 둔다. 굴려서 `TopValue`가 라벨과 일치하는지 MCP 플레이로 프리팹마다 3회 확인(스크린샷 `docs/thesis-screenshots/shop/05_roll_prefabs.png`).
- [ ] **Step 4:** 카탈로그 에셋·`PlayerDiceRules`·`GameManager` 변경 구현. `DiceFixController` 슬롯이 7개 미만이면 `DiceTray/DiceFix` 아래 슬롯을 7개로 늘린다(씬 변경, 위치는 기존 간격 연장).
- [ ] **Step 5:** 실행 → 통과. 튜토리얼 관련 테스트가 5개 D6 가정으로 깨지면 런 시작 템플릿(원래 5개) 기준으로 맞춘다.
- [ ] **Step 6:** 커밋 `feat: let the player add or replace dice of any kind`.

### Task 4: 가챠 뽑기

**Files:** Create `Assets/Scripts/Shop/GachaRoller.cs` · Modify `GameManager.cs` · Test `Assets/Tests/Editor/GachaRollerTests.cs`

**Interfaces:**
- Consumes: `DieKind`, `ShopTuning`, `ShopVisitState`, `TryAddPlayerDie`/`TryReplacePlayerDie`.
- Produces: `static DieKind[] GachaRoller.Roll(System.Random random)`(길이 3, 중복 허용). `GameManager`: `public IReadOnlyList<DieKind> GachaOffers`, `public bool TryRollGacha()`(방문당 한 번 후보를 뽑음, 이미 뽑았으면 같은 후보 유지·true), `public bool TryTakeGachaDie(int offerIndex, int replaceIndex = -1)`(-1 = 추가; 성공 시 `ShopAction.Gacha` 사용). `_shopRandom`은 yacht-categories에서 생긴 것을 사용.

- [ ] **Step 1: 실패 테스트** — `RollReturnsThree`, `SameSeedSameOffers`, `OnlyWeightedKinds`(10000회 중 D6 비율 > D20 비율, 모든 결과가 6종 안).
- [ ] **Step 2:** 실행 → 실패. **Step 3:** 구현(누적 가중치 + `random.NextDouble()`). **Step 4:** 실행 → 통과.
- [ ] **Step 5:** 커밋 `feat: draw three weighted gacha dice per shop visit`.

### Task 5: 연필 세 자루

**Files:** Create `Assets/Scripts/Shop/PencilRules.cs` · Modify `GameManager.cs` · Test `Assets/Tests/Editor/PencilRulesTests.cs`

**Interfaces — Produces:**
- `PencilRules.IsValidNumber(int n, int maxFace)` — 1 ≤ n ≤ min(maxFace, 20).
- `PencilRules.IsValidFaceValue(int value, int faceCount)` — 1 ≤ value ≤ faceCount.
- `PencilRules.SpecialWeights(IReadOnlyList<CategoryOfferWeight> all)` — 숫자 칸 항목 제외.
- `GameManager`:
  - `public bool TryWriteNumberCategory(int slot, int number)` — `ShopAction.NumberPencil`. 같은 칸이면 false.
  - `TryReplaceYachtPointType(slot, type)` — `ShopAction.SpecialPencil`, 후보 = `PencilOffers`. `PencilOffers`는 `SpecialWeights(pencilOfferWeights)`로 뽑는다(숫자 칸은 숫자 연필 몫).
  - `TrySetTemplateDieFaceValue(die, face, value)` — 범위 `IsValidFaceValue`, `ShopAction.FacePencil`.
  - 세 메서드 모두 성공 시 `YachtPointTypesChanged` 또는 `PlayerDiceChanged`.

- [ ] **Step 1: 실패 테스트** — `NumberUpToMaxFace`(`IsValidNumber(8, 8)` true, `(9, 8)` false, `(0, 20)` false, `(21, 20)` false), `FaceValueWithinDie`(`(8, 8)` true, `(7, 6)` false), `SpecialWeightsDropNumbers`(기본 가중치에서 ONES..SIXES 없음, CHOICE 있음).
- [ ] **Step 2:** 실행 → 실패. **Step 3:** 구현. **Step 4:** 실행 → 통과.
- [ ] **Step 5:** `PencilOffers`가 이제 특수 족보만 뽑는다는 점을 `docs/superpowers/specs/2026-12-04-special-yacht-categories-design.md` 끝에 한 줄 노트로 남긴다.
- [ ] **Step 6:** 커밋 `feat: split the pencil into number, special and face pencils`.

### Task 6: 스티커 마무리 (Score Charm → AllFlat, 숫자 칸 7..20 스티커)

스티커 체계 자체는 sticker-offers가 만들었다(위 "2026-12-07 조정"). 남은 것 두 가지.

**Files:** Modify `Assets/Scripts/Growth/RunGrowthState.cs`, `Assets/Scripts/Growth/GrowthShopView.cs`, `Assets/Scripts/Managers/GameManager.cs`, `Assets/Scripts/UI/Panel/ShopPanel.cs`(표시 이름만), `Assets/Scripts/Stickers/StickerCatalog.cs`, `Assets/Scripts/Stickers/StickerOfferDrawer.cs`(또는 후보 풀을 만드는 곳), `Assets/Scripts/Stickers/StrategyProfile.cs`(필요 시) · Test `Assets/Tests/Editor/RunGrowthStateTests.cs`, `StickerCatalogTests.cs`, `StickerOfferDrawerTests.cs`

**A. Score Charm → `AllFlat` 스티커 (사용자 결정 2026-12-04)**
- `GameManager.TryBuyScorePerk()` 성공 시 `Stickers.Apply(StickerId.Common(StickerEffect.AllFlat))`. 크레딧 비용·1회 한정 규칙(`RunGrowthState.CanBuyScorePerk`/`HasScorePerk`)은 그대로.
- `RunGrowthState.ApplyScorePerk`·`ScorePerkBonus` 삭제, `EvaluateCategoryScore`는 `_scoreEvaluator.Evaluate(context)`만 반환(+2는 `AllFlat` modifier가 맡음 — 기본 점수 0 기록에는 적용 안 됨, 스티커 규칙과 같음).
- 표시 이름 "Score Charm" → "Score Sticker"(GrowthShopView·ShopPanel). 설명 문구의 수치는 `StickerTuning`의 AllFlat 값에서 읽는다.
- 런 리셋 시 `Stickers`와 `HasScorePerk`가 같이 리셋되는지 확인.

**B. 숫자 칸 7..20 스티커 (sticker-offers 설계 §9 확장 지점)**
- `StickerCatalog`가 숫자 족보를 ONES..SIXES만 알던 것을 Task 1의 숫자 칸 헬퍼로 넓힌다: `NumberFace(c)`는 `YachtScoreRules.TryGetNumberFace` 사용, 숫자 N 배율 ×(1+3/N) 공식 그대로(N=8 → ×1.375).
- 후보 풀: 숫자 족보 스티커는 ONES..SIXES(기존) + 7..20 중 **현재 점수표에 그 칸이 있거나 N ≤ `MaxPlayerFace`**인 것. 기존 28종 기본 목록과 기존 테스트 기대값은 그대로 — 확장은 7..20 추가분만, 주사위가 모두 D6이고 점수표에 7 이상 칸이 없으면 풀은 지금과 정확히 같다.
- 전략 판단(`StrategyProfile`)이 NUM7..NUM20 칸을 만나도 예외 없이 숫자 전략으로 취급.

- [ ] **Step 1: 실패 테스트** — `BuyingScorePerkAppliesOneAllFlat`(구매 후 `Stickers.Count(AllFlat) == 1`, Choice 기록 점수 +2 정확히 한 번), `RunResetClearsScoreSticker`, `NumberEightMultiplier`(×1.375), `PoolIncludesNum8OnlyWhenReachable`(MaxPlayerFace 6·점수표에 NUM8 없음 → NUM8 스티커 없음; MaxPlayerFace 8 → 있음; 점수표에 NUM8 있음 → 있음), `AllD6PoolUnchanged`(기존 28종과 같음). 기존 스티커 테스트 그대로 통과.
- [ ] **Step 2:** 실행 → 실패. **Step 3:** 구현. **Step 4:** 실행 → 통과(Explicit 논문 CSV 재생성 테스트는 돌리지 않음; 기본 풀이 그대로이므로 CSV도 그대로여야 함).
- [ ] **Step 5:** 커밋 `feat: turn the score charm into an all-flat sticker and widen number stickers to 20`.

### Task 7: Null 주사위 수 설정

**Files:** Modify `Assets/Scripts/Score/GameMasterScoreProfile.cs`, `GameManager.cs`(`_opponentTemplates` 용량, 실패 메시지) · Test `GameMasterScoreProfileTests.cs`, `GameMasterTurnPlannerTests.cs`

**Interfaces:** `Band`에 `[SerializeField, Min(1)] int diceCount = DefaultDicePerHand;`, `public int DiceCount`. `DicePerHand` → `DefaultDicePerHand = 5`. `HasValidConfiguration`은 그룹 합 == `diceCount`.

- [ ] **Step 1: 실패 테스트** — `SixDiceBandValidWhenCountSix`(`ScriptableObject.CreateInstance` + `JsonUtility.FromJsonOverwrite`로 diceCount 6, 그룹 6개), `SixDiceBandInvalidWhenCountFive`, `ShippedProfileStillFive`(Resources 프로필의 모든 밴드 `DiceCount == 5`), 턴 계획: `PlansSevenMixedDice`(D6×5 + D8×2 면 배열로 `PlanFaces`가 길이 7 결과·예외 없음, 카테고리에 NUM8 포함).
- [ ] **Step 2:** 실행 → 실패. **Step 3:** 구현. **Step 4:** 실행 → 통과.
- [ ] **Step 5:** 커밋 `feat: let each Null band set its dice count`.

### Task 8: 상점 로그

**Files:** Modify `Assets/Scripts/Rolls/PlayLogEntries.cs`, `PlayLogWriter.cs`, `GameManager.cs` · Test `PlayLogWriterTests.cs`

**Interfaces:** `public readonly struct ShopLogEntry(LogContext context, string action, string detail, string before, string after)`. 새 파일 `shops.csv`, 헤더 `run_seed,condition,duel,attempt,turn,action,detail,before,after`. `PlayLogWriter` 테스트용 생성자에 `TextWriter shops` 추가(기존 호출부 갱신). 굴림 로그는 이미 `faces` 열에 면 값 전체가 있어 주사위 종류를 알 수 있으므로 열을 추가하지 않는다(설계의 "종류 열"을 이것으로 충족 — 결과 노트에 기록).

- 기록 시점: 가챠 후보 뽑음(`gacha_offer`, detail `D6;D8;D20`), 가챠 선택(`gacha_take`, detail `add`/`replace:2`, after 종류), 연필 세 종류(`pencil_number`/`pencil_special`/`pencil_face`, before/after 칸 이름 또는 면 값). 스티커는 기존 `stickers.csv`가 맡으므로 여기 넣지 않는다. `PlayLogWriter`의 기존 생성자·`stickers` 인자를 깨지 말 것.

- [ ] **Step 1: 실패 테스트** — `WritesShopHeaderAndRow`(StringWriter, 한 줄 기록 후 헤더+행 정확히 일치).
- [ ] **Step 2:** 실행 → 실패. **Step 3:** 구현 + GameManager 호출. **Step 4:** 실행 → 통과.
- [ ] **Step 5:** 커밋 `feat: log shop actions to shops.csv`.

### Task 9: 2D 하위 패널 임시 연결 + 1단계 플레이 확인

**Files:** Modify `Assets/Scripts/UI/Panel/ShopPanel.cs`, `ShopSubPanels.cs`, `PencilShopPanel.cs`

- 하위 패널은 2단계에서 3D로 대체되므로 최소 버튼만: 주사위(뽑기 → 3개 버튼 → 추가/교체 버튼 → 교체 대상), 연필(세 연필 탭 → 대상 → 값). 스티커 패널은 sticker-offers가 이미 만들었으므로 규칙 화면은 건드리지 않는다. 하위 상점은 사용 후 `ShopPanel`로 돌아가고 **다음 라운드로 자동 진행하지 않는다**(`CloseAfterSubShopSelection` 제거). 사용한 행동 버튼은 비활성.

- [ ] **Step 1:** 구현 후 `refresh_unity` → 컴파일 오류 0.
- [ ] **Step 2:** 플레이: 승리 → 상점에서 가챠·연필 셋·프린터 모두 사용 → 다음 라운드에서 (a) 추가한 D8이 굴러가고 (b) 숫자 칸 8s가 8을 셈 (c) 스티커 보너스가 점수에 더해짐 (d) `shops.csv`에 행이 있음 (e) 크레딧 상점 Score Sticker를 사면 모든 기록 +2(옛 Score Charm과 같은 결과). 이어서 강제 패배 → 새 런에서 주사위 5개 D6, 점수표·리롤·스티커 원래대로.
- [ ] **Step 3:** EditMode 전체 → 통과.
- [ ] **Step 4:** 커밋 `feat: wire new shop rules into the interim 2D shop panels`.

## 2단계 — 3D 상점

공통: 실제 프리팹 `Assets/Art/Shops/Prefabs/Shop_DiceGacha|Shop_PencilSharpener|Shop_StickerPrinter.prefab`(main 3f1da00)을 쓴다. 임시 도형 프리팹은 만들지 않는다. 부품 이름 계약(shop-props 계획 "결과" 절 + Task 10): 가챠 `Body`, `Dome`, `DiceInside/Die_0..6`, `Handle`(로컬 Z 회전), `Outlet`, `Outlet/Lid`(로컬 X 회전) · 연필깎이 `ScoreSheet`, `Body`, `Crank`(로컬 X 회전), `PencilSocket`, `Pencil_Number`, `Pencil_Special`, `Pencil_Face`(각 자식 `Tip`) · 프린터 `Body`, `PaperStrip/Seg0/Seg1/Seg2`(사슬 로컬 X 회전), 각 Seg 아래 `Sticker_Circle|Star|Square`. 프리팹은 미터 단위라 ×28 스케일이 걸린 `Casino` 노드 자식으로 둔다(테이블 윗면 y≈0.78).

### Task 10: 연필깎이 모델 — 연필 세 자루

지금 `Shop_PencilSharpener`에는 구멍에 꽂힌 `Pencil` 한 자루뿐이다. 연필 세 자루(숫자 칸 / 특수 족보 / 주사위 면)를 모델에 직접 넣는다(런타임 복제 안 함).

**Files:**
- Modify: `docs/superpowers/plans/shop-props-scripts/gen_shops.py`(sharpener), `shop_mats.cs`(연필 몸통 머티리얼 3개), `bake_shops.cs`(연필 콜라이더), `verify_shops.cs`(CheckSharpener), `docs/superpowers/plans/2026-12-04-shop-props-umodelerx.md`(결과 절 부품 표 갱신)
- Create: `Assets/Art/Shops/Materials/Shop_PencilBlue.mat`, `Shop_PencilRed.mat`, `Shop_PencilGreen.mat`(`DieDiceDie/Toon`, `_OutlineColor` = 기본색 × 0.22)
- Modify(재굽기 결과): `Assets/Art/Shops/Prefabs/Shop_PencilSharpener.prefab`(GUID 유지), `Assets/Art/Shops/Meshes/Shop_PencilSharpener_*.asset`, `Assets/UModelerXData/Runtime/Mesh/DiceWorkshop/*`(UModelerX가 다시 만든 원본 메시), `Assets/Scenes/DiceWorkshop.unity`
- Create: `docs/thesis-screenshots/shops/07_sharpener_three_pencils.png`

**계약:**
- 옛 `Pencil` 그룹 삭제. 그 피벗 자리 (0,0.098,0)에 빈 그룹 `PencilSocket`(회전 0, 로컬 +Y = 구멍 밖 방향). 연필을 꽂는 연출은 연필 Transform을 `PencilSocket`의 위치·회전으로 맞추는 것이다.
- 그룹 `Pencil_Number`, `Pencil_Special`, `Pencil_Face`: 옛 `Pencil`과 같은 내부 구성(`PS_Shaft`·`PS_Ferrule`·`PS_Eraser` + 자식 그룹 `Tip`), 피벗 = 몸통/깎인 끝 경계, 로컬 +Y = 연필 길이. 몸통만 각각 `Shop_PencilBlue` / `Shop_PencilRed` / `Shop_PencilGreen`.
- 놓는 자리: 점수표 옆 테이블 위에 세 자루를 나란히 눕힘(로컬 Z 축 90도 회전으로 눕히고 서로 X 또는 Z로 약 0.03 간격). `Body`·`ScoreSheet`·`Crank` 회전 범위와 겹치지 않고, 연필 아래면이 바닥(y=0)에 닿거나 점수표 위에 얹힘. 정확한 좌표는 빌더 재량.
- 콜라이더: 루트 `BoxCollider`는 `ScoreSheet`와 세 연필을 빼고 계산(`ColliderExclude`에 추가). 연필 그룹마다 `CapsuleCollider`(축 Y, 연필 bounds에 맞춤) — 클릭으로 어느 연필인지 고르기 위함.
- UModelerX 0.01 m 하한은 기존과 같이 처리(이미 연필이 그 하한으로 만들어져 있음).

- [ ] **Step 1:** `verify_shops.cs`의 CheckSharpener를 새 계약으로 먼저 바꾼다: 자식 `PencilSocket`·세 연필·각 `Tip` 존재, 옛 `Pencil` 없음, 세 연필 몸통 머티리얼이 서로 다름, 각 연필 길이 0.15..0.19·종횡비 기존 검사 유지, 연필을 `PencilSocket` 포즈로 옮겼을 때 기존 "구멍 정렬·−Y 0.05 하강" 검사 통과(옛 Pencil 검사를 소켓 기준으로 옮김), 세 연필이 `Body`와 겹치지 않음, 연필마다 `CapsuleCollider`, 루트 BoxCollider가 연필을 포함하지 않음. 지금 프리팹에 돌려 → **FAIL** 확인.
- [ ] **Step 2:** `shop_mats.cs`에 세 머티리얼 추가 → 실행(Undo 쓰지 않음, SetDirty + SaveAssets).
- [ ] **Step 3:** `gen_shops.py` sharpener 수정 → shop-props 계획 "재베이크 순서"대로: DiceWorkshop 열기·소스 루트 활성 → `gen_shops.py sharpener` → `umx.py` → `bake_shops.cs` → `verify_shops.cs` PASS ×3(가챠·프린터 그대로 PASS) → 소스 루트 비활성 → Game.unity 활성 씬 복귀. 콘솔 오류 0.
- [ ] **Step 4:** `git diff --stat`로 프리팹 `.meta` GUID 불변 확인. `grep -rn '"Pencil"\|Find("Pencil' Assets/Scripts` → 0건(옛 이름을 쓰는 코드 없음).
- [ ] **Step 5:** 스크린샷 `07_sharpener_three_pencils.png`(`shot_compare.cs` 방식, 활성 씬이 DiceWorkshop이 아닐 때) + shop-props 계획 결과 절 부품 표를 새 계층으로 갱신.
- [ ] **Step 6:** EditMode 전체 → 통과. 커밋 `feat: give the pencil sharpener three colored pencils and a socket`(재생성된 `Assets/UModelerXData/Runtime/Mesh/DiceWorkshop/*` 포함).

### Task 11: ShopStage — 배치·카메라·진입/퇴장

**Files:** Create `Assets/Scripts/Shop/ShopStage.cs` · Modify `Assets/Scenes/Game.unity`(PlayArea 아래 `ShopStage`), `ShopPanel.cs`(2D 하위 패널 버튼 숨김, "다음 라운드"·Growth 패널 유지)

**Interfaces — Produces:** `ShopStage : MonoBehaviour` — `[SerializeField] Transform gachaAnchor, pencilAnchor, printerAnchor, overviewPose; float blendSeconds = 0.6f`; `public Transform Machine(ShopAction a)`; `public void Focus(Transform machine)`, `public void Overview()`; `Phase == Shop`일 때 기계 표시 + 카메라를 `overviewPose`로 블렌드, 나가면 원래 카메라 포즈 복귀·기계 숨김. 기계 컨트롤러는 `ShopStage` 자식에 붙는다.

- [ ] **Step 1:** 세 실제 프리팹을 `ShopStage` 앵커 아래 인스턴스로 둘 자리 확인(×28 `Casino` 노드 기준 축척, 테이블 윗면 높이).
- [ ] **Step 2:** `ShopStage` 구현·씬 배치(좌→우 가챠·연필깎이·프린터, 플레이어 쪽 테이블 가장자리).
- [ ] **Step 3:** 플레이: 승리 → 카메라가 세 기계를 비춤 → 다음 라운드 → 대결 카메라 복귀, 기계 숨김. 스크린샷 `06_stage_overview.png`.
- [ ] **Step 4:** 커밋 `feat: show the three shop machines on the table during the shop`.

### Task 12: 공통 입력 (호버·클릭·원 드래그)

**Files:** Create `Assets/Scripts/Shop/ShopInteraction.cs`, `Assets/Scripts/Shop/CrankMath.cs`, `Assets/Scripts/Shop/ShopMachine.cs`(추상) · Test `Assets/Tests/Editor/CrankMathTests.cs`

**Interfaces — Produces:**
- `static float CrankMath.DeltaDegrees(Vector2 pivotScreen, Vector2 prevMouse, Vector2 mouse)` — -180..180 부호 있는 각 변화(시계 방향 양수). `static bool IsTooCloseToPivot(Vector2 pivot, Vector2 mouse, float minPixels = 12f)`.
- `abstract class ShopMachine : MonoBehaviour` — `public abstract ShopAction[] Actions { get; }`, `public virtual void OnFocus()`, `OnBack()`, `OnPointerDown(RaycastHit hit)`, `OnDrag(Vector2 mouse)`, `OnPointerUp()`. `public bool IsSpent` → 모든 Actions 사용 시 어둡게 + "사용함" 라벨.
- `ShopInteraction` — 카메라 레이캐스트(기존 `DiceFixController` 방식·Input System 분기), 호버 시 외곽 강조(머티리얼 `_OutlineColor` 변경 또는 크기 1.03 펄스 — 빌더 재량), 클릭 시 `ShopStage.Focus`, 우클릭/Esc/화면 "뒤로" 버튼 → `Overview`. `GameManager.Instance.CanUseShopAction`이 모두 false거나 `IsUiPaused`/`GameMasterDialogue.IsBlocking`이면 입력 무시.

- [ ] **Step 1: 실패 테스트** — `QuarterTurnClockwiseIs90`(pivot (0,0), (0,10)→(10,0) = +90), `WrapsAcross180`((-10,1)→(-10,-1)은 작은 값), `NearPivotIgnored`.
- [ ] **Step 2:** 실행 → 실패. **Step 3:** 구현. **Step 4:** 실행 → 통과.
- [ ] **Step 5:** 플레이: 호버 강조·포커스·뒤로, 설정창 열린 동안 클릭 무시.
- [ ] **Step 6:** 커밋 `feat: add shop machine hover, focus and crank drag input`.

### Task 13: 가챠 머신 컨트롤러

**Files:** Create `Assets/Scripts/Shop/GachaMachine.cs`, `Assets/Scripts/Shop/ShopChoiceCard.cs`(기계 옆 월드 공간 종이 카드: 제목 + 버튼 목록, `CasinoTheme.PaperSprite`·`CasinoTheme.ApplyButton` 호출만)

**동작(설계 §3 가챠):** `Handle` 원 드래그로 회전, 누적 360° → `GameManager.TryRollGacha()` → `Outlet` 뚜껑 열림, 캡슐 3개 굴러 나옴 → 열리며 `DieKindCatalog` 프리팹의 시각 사본(물리 끔, 축소)을 테이블에 놓음 → 클릭 → `ShopChoiceCard`("추가"/"교체", 7개면 추가 비활성) → 교체면 트레이 쪽 내 주사위 줄(시각 사본, 종류 라벨) 클릭 → `TryTakeGachaDie` 성공 시 고른 주사위가 그쪽으로 날아감, 나머지는 돔으로. 실패하면 상태 복구.

- [ ] **Step 1:** 구현. **Step 2:** 플레이: 클릭만으로는 돌지 않음(드래그 필요), 한 바퀴 후 3개, 추가/교체 각각 한 번씩(두 번의 승리) → 다음 대결에서 반영. 재방문 전까지 다시 돌릴 수 없음. 스크린샷 `07_gacha_offers.png`, `08_gacha_choice.png`.
- [ ] **Step 3:** EditMode 전체 통과. **Step 4:** 커밋 `feat: crank the gacha machine to draw and take a die`.

### Task 14: 연필깎이 컨트롤러 (세 연필, 점수표, 주사위 전개도) — 2026-12-07 범위 축소판

**Files:** Create `Assets/Scripts/Shop/PencilSharpenerMachine.cs`, `Assets/Scripts/Shop/DieNetCard.cs`(월드 공간: 내 주사위별 면 숫자 버튼), 연필 흐름 상태를 담은 순수 클래스 + EditMode 테스트. (`RubToErase`는 만들지 않음 — 장기 플랜)

**동작:** 연필은 모델의 `Pencil_Number`(파랑)·`Pencil_Special`(빨강)·`Pencil_Face`(초록)를 그대로 쓴다(`CapsuleCollider`로 고름). 연필 클릭 → 살짝 들림(고른 표시) → 종류에 맞는 대상 강조(`ScoreSheet` 위 월드 공간 칸 목록 / `DieNetCard`) → 대상 클릭 → `ShopChoiceCard`(숫자 1..`MaxPlayerFace` / `PencilOffers` / 1..그 주사위 면 수) → 해당 `GameManager.Try*` 성공 시 연필은 처음 자리로 돌아가고 회색. 뒤로/취소는 소모 없이 원위치. 한 번에 한 자루만 고른다. 세 자루를 다 쓰면 기계가 사용함.

- [ ] **Step 1:** 흐름 상태 실패 테스트 → 실패 확인 → 구현 → 통과.
- [ ] **Step 2:** 플레이: 세 연필 각각 사용 → 다음 대결 점수표·주사위 반영, 같은 연필 재사용 불가. 스크린샷 `09_pencil_pick.png`, `10_pencil_choice.png`, `11_pencil_used.png`.
- [ ] **Step 3:** 커밋 `feat: pick and write with three pencils on the score sheet`.

### Task 15: 라벨 프린터 컨트롤러 + 스티커 아이콘

**Files:** Create `Assets/Scripts/Shop/StickerPrinterMachine.cs` · Modify `Assets/Scripts/UI/Container/YachtPointContainer.cs`(붙인 족보 스티커 작은 아이콘), `Assets/Scripts/UI/Panel/StickerShopPanel.cs`(아틀라스 UV 계산을 재사용 가능한 정적 함수로 꺼냄 — 이미 있으면 그것을 씀)

**동작(2026-12-07 범위 축소판, 규칙은 sticker-offers):** `Body` 클릭 → `GameManager.TryOpenStickerPrinter()`(첫 열기에 인쇄, 이후엔 같은 띠) → 스티커 세 장이 프린터 앞 띠 위에 바로 보인다(밀려 나오는 애니메이션 없음). 각 스티커 위에 `StickerText` 이름·효과 + 아틀라스 그림(효과 종류별 고정 매핑) → 프린터 버튼 영역 클릭 = `TryReprintStickers()`(무료/크레딧 n 표시는 `NextStickerReprintCost`; 확률·전략·Pity는 절대 표시하지 않음) → 스티커 클릭 → `ShopChoiceCard`("붙이기"/"취소") → `TryPickSticker(i)`. 성공 후 남은 두 장은 흐려짐. 고르기 여부는 `StickerPicked`. (끌어서 떼어 붙이기는 장기 플랜)

- [ ] **Step 1:** 구현. **Step 2:** 플레이: 족보 스티커와 Common 스티커 각각(여러 승리에 걸쳐) 적용, 무료·유료 다시 뽑기 각 1회 → 대결 중 점수표 아이콘·점수 반영, `stickers.csv` 행이 2D 패널 때와 같은 형식. 스크린샷 `12_printer_strip.png`, `13_sticker_applied.png`.
- [ ] **Step 3:** EditMode 전체 통과. **Step 4:** 커밋 `feat: print and pick stickers from the label printer`.

### Task 16: 정리·최종 확인

**Files:** Modify `ShopPanel.cs`(하위 패널 진입 경로 제거, 하위 패널 프리팹은 남겨 두되 열리지 않음), Create `docs/thesis-screenshots/shop/README.md`

- [ ] **Step 1:** 2D 하위 패널로 가는 코드 경로 제거, `UIManager` 등록은 유지(프리팹 삭제는 하지 않음).
- [ ] **Step 2:** Task 11~15 플레이를 처음부터 한 번 더 이어서 확인(승리 → 세 기계 모두 사용 → 다음 라운드 → 패배 → 새 런 원상 복구).
- [ ] **Step 3:** EditMode 전체 → 통과 수 기록. 콘솔 새 오류 0.
- [ ] **Step 4:** 전/후 비교 스크린샷 `14_after_overview.png` + README(각 화면 설명, 테스트 수, 남은 일: 크레딧 비용, subtotal 스티커, Reroll Token 정리).
- [ ] **Step 5:** 커밋 `docs: shop machines after screenshots and notes`. main 병합은 사용자에게 묻는다.

## 장기 플랜(연출) — 2026-12-07 사용자 지시로 뒤로 미룸

지금은 규칙과 최소 조작(클릭으로 고르기)만 만든다. 아래 연출은 나중에 넣는다.

- **연필깎이:** 연필이 `PencilSocket`으로 날아가 꽂힘, `Crank` 원 드래그 두 바퀴로 깎기(시작 시 `Tip` 짧음 → 뾰족), 깎은 연필을 집어 커서를 따라다님, 대상 위 좌우 문지르기(`RubToErase`: 왕복 누적 600px 이상 + 방향 전환 3회 이상이면 완료), 글자가 써지는 연출, 쓰고 나면 `Tip` 부러짐 + 파편.
- **라벨 프린터:** `PaperStrip` 마디 각도 애니메이션으로 띠가 밀려 나옴, 인쇄 소리, 스티커를 40px 이상 끌어 띠에서 떼어 내고 대상(족보 스티커는 `ScoreSheet` 해당 칸, Common은 테이블 아무 곳)에 놓아 붙이기, 엉뚱한 곳이면 띠로 복귀.
- **가챠(남은 다듬기):** 큰 주사위(D8 등)가 캡슐 밖으로 비어져 나오는 크기 맞춤, "교체 → 취소" 뒤 카메라 다시 맞춤.
