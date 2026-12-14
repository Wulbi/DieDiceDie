# 스티커 조건 + 보상 조합 구조 Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** 스티커를 "조건 블록 목록 + 보상 블록 하나"로 만든 SO로 바꾸고, 기존 31장(29 + 숫자 템플릿 2)의 동작을 그대로 옮긴 뒤 리롤·마지막 칸·전부 숫자칸(합계)·주사위 조건 스티커 6장을 추가한다.

**Architecture:** `StickerDefinition` SO가 `[SerializeReference]` 조건·보상 블록을 들고, 런타임에는 `StickerSpec`으로 바뀌어 쓰인다. 스티커 식별자 `StickerId`는 로그 키 문자열을 감싸는 값이 되고 효과는 `StickerDatabase`에서 찾는다. 점수는 칸 단위 `ScoreContext`(남은 리롤·마지막 빈칸·점수표 포함)로 계산하고, 합계 배율은 `ScorecardState`가 적용한다. 기대값 엔진은 상황(남은 리롤, 마지막 칸)에 따라 점수가 달라지는 경우를 선택적으로 계산한다.

**Tech Stack:** Unity 6000.3 (C#), NUnit EditMode 테스트(`Assets/Tests/Editor`, asmdef `DieDiceDie.Score.Tests`), 로컬 Unity MCP(`http://127.0.0.1:8080/mcp`, JSON-RPC: `run_tests`/`get_test_job`/`execute_code`/`refresh_unity`/`manage_editor`), openpyxl(엑셀 편집).

**Spec:** `docs/superpowers/specs/2026-12-11-sticker-condition-reward-design.md`

## Global Constraints

- 기준 코드: `feat/scorecard-subtotal`이 main에 병합된 뒤의 main(병합 전이면 `feat/scorecard-subtotal` fefff64). 새 브랜치 `feat/sticker-blocks`.
- 작업 폴더에는 사용자의 미커밋 변경(`Game.unity`, `Packages/*`, `ProjectSettings/*`, 논문 문서)이 있다. **`git add -A`/`git add .` 금지**, 커밋은 파일 경로를 하나씩 지정한다.
- 테스트는 열려 있는 에디터에 MCP `run_tests`(EditMode)로 돌린다. 스크립트를 바꾸면 `refresh_unity`로 컴파일을 먼저 끝낸다. `execute_code`는 `AssetDatabase.DeleteAsset`을 거부하므로 에셋 삭제는 `git rm` + `refresh_unity`. 플레이 모드를 켜기 전에 활성 씬과 `isDirty`를 확인하고, 끝나면 끈다.
- 기존 스티커 키는 바꾸지 않는다: `ONES.flat` … `YACHT.mult`, `NUM7.flat` … `NUM20.mult`, `common.free_reprint`, `common.credit_gain`, `common.dice_reroll`, `common.all_flat`, `common.shop_discount`.
- 카탈로그 순서(뽑기 난수 결과가 이 순서에 달림): ONES.flat, ONES.mult, TWOS.flat, … YACHT.flat, YACHT.mult, common.free_reprint, common.credit_gain, common.dice_reroll, common.all_flat, common.shop_discount. 새 스티커는 그 뒤에 붙인다.
- 칸 점수 = 기본 0이면 0, 아니면 round((기본 + Σ조건 맞은 더하기) × Π조건 맞은 곱하기), `MidpointRounding.AwayFromZero`, 한 번만 반올림. 곱은 적용된 스티커 순서대로 곱한다.
- 합계 = round((기록 점수 합 + Bonus) × Π조건 맞은 합계 배율), 한 번만 반올림. 배율이 1이면 지금과 같은 값.
- 배율 값은 `double`로 저장한다(float 저장 금지: 1.6 같은 값의 반올림이 지금과 달라질 수 있음). 1~6 칸과 7~20 템플릿 배율은 모두 `SlotMultByFaceReward(k = 3)`로 계산해 지금의 `1.0 + 3.0 / n`과 비트 단위로 같게 한다. 족보 칸은 `SlotMultReward(1.5)`.
- 옮기는 수치: 칸 Flat +5, 모든 칸 +2, 크레딧 +25%, 리롤 +1, 무료 다시 뽑기 +1, 상점 할인은 `ShopPricing.discountPercentPerSticker`를 읽는다.
- 텍스트 원본은 `Assets/Data/Localization/Strings.xlsx`(시트 `Strings`, 열 key/ko/en). SO는 키만 저장. 사용자 답변·커밋 메시지 규칙: 커밋 메시지는 영어.
- 진행 스크린샷은 `docs/thesis-screenshots/sticker-blocks/NN_*.png`.

## Review Focus

1. **같은 종류의 칸이 두 개인 점수표** — 마지막 빈칸 배율은 실제로 마지막 남은 칸 하나에만 걸려야 한다(같은 종류의 다른 칸 미리보기에 걸리면 안 됨). → Task 3 `LastEmptySlot_OnlyTheRemainingSlotOfDuplicateCategories`.
2. **주사위 6~7개에서 점수를 내지 않은 눈** — 1의 칸에 [1,1,6,6,6,6]을 기록할 때 "6이 3개 이상"은 걸리지 않는다. → Task 2 `ScoringDice_OnesIgnoresOtherFaces`, Task 4 `FaceCount_CountsOnlyScoringDice`.
3. **마지막 빈칸에 0점 기록** — 배율·더하기 모두 걸리지 않고 0점. → Task 4 `ZeroBase_NoRewardEvenWhenConditionsMet`.
4. **리롤 단계 스티커 여러 장** — 3장 모두 있고 리롤 3개 남으면 ×1.2×1.5×2.0 = ×3.6을 한 번만 반올림. → Task 4 `RerollStickers_StackMultiplicativelyRoundOnce`.
5. **상대(Null) 점수표** — 합계 배율 스티커가 있어도 Null의 합계는 바뀌지 않는다. → Task 8 `OpponentCard_KeepsMultiplierOne`.

---

### Task 1: 동작 보존 스냅샷 (옮기기 전 기록)

현재 코드의 스티커 결과를 텍스트 스냅샷으로 남긴다. 이후 모든 작업에서 이 스냅샷이 그대로여야 한다.

**Files:**
- Create: `Assets/Tests/Editor/StickerParitySnapshot.cs`
- Create: `Assets/Tests/Editor/StickerParityTests.cs`
- Create: `Assets/Tests/Editor/Data/sticker-parity.txt` (테스트 첫 실행이 출력한 문자열을 그대로 저장)

**Interfaces:**
- Produces: `static class StickerParitySnapshot { static string Build(); static StickerId Sticker(string key); }` — `Sticker(key)`는 이 작업에서는 현재 API(`StickerId.Flat/Mult`, `StickerId.Common(StickerEffect)`)로 키를 해석하고, Task 6에서 본문만 `StickerId.FromKey(key)`로 바뀐다.

- [ ] **Step 1: 스냅샷 빌더 작성.** `Build()`는 줄 단위 텍스트를 만든다(문화권 고정 `InvariantCulture`):
  1. 카탈로그 키 순서 한 줄.
  2. 스티커 34개(카탈로그 29 + `NUM7.flat`, `NUM7.mult`, `NUM20.flat`, `NUM20.mult`) 각각을 단독으로 붙였을 때, 손 `[1,1,1,2,3]`, `[6,6,6,5,5]`, `[2,3,4,5,6]`, `[4,4,4,4,1]`, `[6,6,6,6,6]`, `[7,7,7,1,2]`, `[1,1,6,6,6,6]` × 칸 12개 + NUM7 + NUM20의 점수(`YachtScoreEvaluator` + `StickerModifiers.Build`).
  3. 스티커마다 `StickerTotals.Of([id], null)`의 `ExtraRerolls/CreditGainPercent/ExtraFreeReprints/ShopDiscounts`와 `StickerText.Describe(id, new StickerTuning())`.
  4. `DuelSimulator.Play` 시드 1~5: 스티커 `ONES.mult, SIXES.flat, common.all_flat, common.dice_reroll, common.credit_gain`을 가진 플레이어(설정은 `DuelSimulatorTests`의 기본 설정을 복사)의 `PlayerTotal/NullTotal/Outcome`.
  5. `StickerOfferDrawer.Draw` 시드 1~10: `StrategyProfileTests`에 있는 전략 있는 프로필 하나, pity 0, 거절 없음, `new StickerTuning()` → 보여진 키 3개와 `TopProbFinal`("R" 형식).
- [ ] **Step 2: 테스트 작성.** `StickerParityTests.Snapshot_MatchesRecordedBaseline`: `Assert.AreEqual(File.ReadAllText("Assets/Tests/Editor/Data/sticker-parity.txt"), StickerParitySnapshot.Build())`. 파일이 없으면 `Build()` 결과를 그 경로에 쓰고 `Assert.Inconclusive`.
- [ ] **Step 3: `refresh_unity` 후 `run_tests`(EditMode, `StickerParityTests`) → Inconclusive, 스냅샷 파일 생성 확인.** 다시 실행 → PASS.
- [ ] **Step 4: 커밋.** 설계·계획 문서도 함께.

```bash
git add docs/superpowers/specs/2026-12-11-sticker-condition-reward-design.md docs/superpowers/plans/2026-12-11-sticker-condition-reward.md Assets/Tests/Editor/StickerParitySnapshot.cs Assets/Tests/Editor/StickerParitySnapshot.cs.meta Assets/Tests/Editor/StickerParityTests.cs Assets/Tests/Editor/StickerParityTests.cs.meta Assets/Tests/Editor/Data
git commit -m "test: snapshot current sticker results before the block rework"
```

---

### Task 2: 칸마다 "점수를 낸 주사위"

**Files:**
- Modify: `Assets/Scripts/UI/Container/YachtScoreRules.cs`
- Test: `Assets/Tests/Editor/ScoringDiceTests.cs`

**Interfaces:**
- Produces: `public static int[] ScoringDice(YachtPointEnum category, IReadOnlyList<int> dice)` — 점수가 0이거나 계산할 수 없으면 빈 배열. 순서는 오름차순.

- [ ] **Step 1: 실패 테스트 작성** (`ScoringDiceTests`):

```csharp
[TestCase(YachtPointEnum.ONES, new[] {1,1,6,6,6,6}, new[] {1,1})]           // ScoringDice_OnesIgnoresOtherFaces
[TestCase(YachtPointEnum.SIXES, new[] {6,6,6,6,6,6,1}, new[] {6,6,6,6,6})]   // 최대 다섯 개
[TestCase(YachtPointEnum.CHOICE, new[] {1,2,3,4,5,6,6}, new[] {3,4,5,6,6})]
[TestCase(YachtPointEnum.FOURKIND, new[] {4,4,4,4,1}, new[] {1,4,4,4,4})]
[TestCase(YachtPointEnum.FOURKIND, new[] {2,2,2,2,6,6,6}, new[] {2,2,2,2,6})] // 지금 점수 계산이 고르는 다섯 개와 같아야 함
[TestCase(YachtPointEnum.FULLHOUSE, new[] {3,3,3,5,5,6}, new[] {3,3,3,5,5})]
[TestCase(YachtPointEnum.SSTRAIGHT, new[] {1,2,3,4,6}, new[] {1,2,3,4})]
[TestCase(YachtPointEnum.SSTRAIGHT, new[] {2,3,4,5,6}, new[] {3,4,5,6})]     // 가장 높은 연속
[TestCase(YachtPointEnum.LSTRAIGHT, new[] {1,2,3,4,5,6}, new[] {2,3,4,5,6})]
[TestCase(YachtPointEnum.YACHT, new[] {5,5,5,5,5,2}, new[] {5,5,5,5,5})]
[TestCase(YachtPointEnum.YACHT, new[] {5,5,5,5,2}, new int[0])]              // 0점 → 빈 배열
public void ScoringDice_PerCategory(YachtPointEnum c, int[] dice, int[] expected) =>
    CollectionAssert.AreEqual(expected, YachtScoreRules.ScoringDice(c, dice));
```

  추가 테스트 `ScoringDice_SumMatchesScoreForSummedCategories`: 숫자칸·초이스·포카드·풀하우스에서 무작위 손 500개(시드 고정, 5~7개, D6)에 대해 `ScoringDice(c, dice).Sum() == TryCalculate(c, dice)`의 점수.
- [ ] **Step 2: `refresh_unity` → `run_tests`(`ScoringDiceTests`) → 컴파일 오류로 실패 확인.**
- [ ] **Step 3: `ScoringDice` 구현.** 포카드·풀하우스는 `BestFourOfAKind`/`BestFullHouse`가 고르는 조합과 같은 선택 규칙을 써야 하므로, 두 함수를 "고른 다섯 개"를 돌려주는 내부 함수 위에 다시 세운다(점수 = 그 다섯 개의 합).
- [ ] **Step 4: `run_tests`(`ScoringDiceTests`, `StickerParityTests` 및 기존 `YachtScoreRules` 테스트) → PASS.**
- [ ] **Step 5: 커밋** — `feat: report which dice scored each category`.

---

### Task 3: 칸 단위 점수 계산과 확장된 계산 정보

**Files:**
- Modify: `Assets/Scripts/Score/ScoreContext.cs`, `Assets/Scripts/Score/ICategoryScoreModifier.cs`, `Assets/Scripts/Score/YachtScoreEvaluator.cs`, `Assets/Scripts/Score/FlatCategoryBonusModifier.cs`, `Assets/Scripts/Stickers/CategoryMultiplierModifier.cs`, `Assets/Scripts/Stickers/AllFlatBonusModifier.cs`
- Modify: `Assets/Scripts/Managers/GameManager.cs` (`EvaluateCategoryScore` → `EvaluateSlotScore`, `TryCommitSlotScore`), `Assets/Scripts/UI/Container/YachtPointContainer.cs` (미리보기·버튼 상태)
- Test: `Assets/Tests/Editor/ScoreContextTests.cs`

**Interfaces:**
- Produces:
  - `ScoreContext(YachtPointEnum category, IReadOnlyList<int> dice, int rerollsRemaining, bool isLastEmptySlot, IReadOnlyList<YachtPointEnum> scorecard)`; 속성 `RerollsRemaining`, `IsLastEmptySlot`, `Scorecard`. 기존 2인자 생성자 = `(…, 0, false, null)`.
  - `ICategoryScoreModifier.Apply(in ScoreContext context, ref ScoreEvaluation evaluation)` (기존 `Apply(YachtPointEnum, ref ScoreEvaluation)` 대체).
  - `GameManager.EvaluateSlotScore(int slotIndex) : ScoreResult` — 그 칸의 종류, `_topValues`, `_rerollsRemaining`, 마지막 빈칸 여부(그 칸이 비어 있고 비어 있는 칸이 그것 하나), `_activeYachtPointTypes`로 문맥을 만든다. 튜토리얼 분기는 기존 동작 유지.
  - `static bool IsLastEmptySlot(ScorecardState card, int slotIndex)` — GameManager와 시뮬레이터가 같이 쓴다. 위치: `ScorecardState`의 인스턴스 메서드 `IsLastEmptySlot(int slotIndex)`.

- [ ] **Step 1: 실패 테스트 작성** (`ScoreContextTests`):
  - `TwoArgContext_DefaultsToNoRerollsNotLastNoScorecard`.
  - `ScorecardState_IsLastEmptySlot`: 3칸 카드에서 0, 1번을 기록하면 2번만 true, 기록된 칸은 false.
  - `LastEmptySlot_OnlyTheRemainingSlotOfDuplicateCategories`: 칸 [ONES, ONES, SIXES], 0번과 2번 기록 → `IsLastEmptySlot(1)` true, 칸 [ONES, ONES, SIXES]에서 2번만 기록 → 0, 1번 모두 false.
  - `Evaluator_PassesContextToModifiers`: `RerollsRemaining`을 기록하는 테스트용 수정자로 `Evaluate(new ScoreContext(ONES, dice, 2, true, card))` 호출 시 수정자가 받은 문맥 값 확인.
- [ ] **Step 2: `refresh_unity` → `run_tests`(`ScoreContextTests`) → 실패 확인.**
- [ ] **Step 3: 구현.** 기존 수정자 세 개는 새 `Apply` 시그니처로 옮기기만 한다(Task 6에서 지워짐). `YachtPointContainer`는 `EvaluateCategoryScore(pointType)` 두 곳을 `EvaluateSlotScore(slotIndex)`로 바꾸고, `TryCommitSlotScore`도 `EvaluateSlotScore(slotIndex)`를 쓴다(미리보기와 기록이 같은 함수). `EvaluateCategoryScore`는 다른 호출자가 없으면 지운다.
- [ ] **Step 4: `run_tests`(EditMode 전체) → PASS, `StickerParityTests` 그대로.**
- [ ] **Step 5: 커밋** — `refactor: score per slot with rerolls, last-slot and scorecard context`.

---

### Task 4: 조건·보상 블록과 런타임 스펙

데이터 구조만 만든다. 아직 게임은 옛 규칙으로 돈다.

**Files:**
- Create: `Assets/Scripts/Stickers/Blocks/StickerCondition.cs` (기반 클래스 + 조건 6종), `Assets/Scripts/Stickers/Blocks/StickerReward.cs` (기반 클래스 + 보상 8종), `Assets/Scripts/Stickers/Blocks/StickerSpec.cs`, `Assets/Scripts/Stickers/Blocks/StickerSlotModifiers.cs`, `Assets/Scripts/Stickers/Blocks/StickerBlockPickerAttribute.cs`
- Test: `Assets/Tests/Editor/StickerBlockTests.cs`

**Interfaces:**
- Produces (namespace `DieDiceDie.Stickers`):
  - `enum ConditionScope { Slot, Scorecard }`, `enum CategoryClass { Number, Combination }`, `enum RewardKind { SlotFlat, SlotMult, TotalMult, Run }`.
  - `[Serializable] abstract class StickerCondition { abstract ConditionScope Scope { get; } abstract bool IsMet(in ScoreContext context); virtual YachtPointEnum Category => YachtPointEnum.NONE; virtual void AppendArgs(List<object> args) { } }`
  - 조건: `CategoryIsCondition(YachtPointEnum category)` → 인자 칸 표시 이름; `CategoryClassCondition(CategoryClass value)`; `FaceCountAtLeastCondition(int face, int count)` → `ScoringDice`로 셈, 인자 face, count; `RerollsRemainingAtLeastCondition(int count)` → 인자 count; `LastEmptySlotCondition`; `ScorecardAllNumberCondition`(Scope Scorecard, `Scorecard`가 null·빈 목록이거나 숫자칸 아닌 항목(NONE 포함)이 있으면 false). 모든 조건은 `[SerializeField]` 필드 + 같은 값을 받는 생성자 + 인자 없는 생성자를 가진다.
  - `[Serializable] abstract class StickerReward { abstract RewardKind Kind { get; } virtual int Flat => 0; virtual double FactorFor(YachtPointEnum category) => 1.0; virtual void AddRunStats(StickerRunStats stats) { } virtual void AppendArgs(List<object> args, YachtPointEnum category, ShopPricing pricing) { } }`
  - 보상: `SlotFlatReward(int amount)` 인자 amount; `SlotMultReward(double factor)` 인자 factor `"0.##"`; `SlotMultByFaceReward(double k)` factor = 숫자칸이면 `1.0 + k / face`, 아니면 1, 인자 그 칸의 factor `"0.##"`; `TotalMultReward(double factor)`; `ExtraRerollsReward(int count)`; `CreditGainReward(int percent)` 인자 percent; `ExtraFreeReprintsReward(int count)`; `ShopDiscountReward` 인자 `(pricing ?? new ShopPricing()).discountPercentPerSticker`.
  - `sealed class StickerRunStats { int ExtraRerolls; int CreditGainPercent; int ExtraFreeReprints; int ShopDiscounts; }` (StickerTotals가 노출).
  - `sealed class StickerSpec { StickerSpec(string key, IReadOnlyList<StickerCondition> conditions, StickerReward reward, string nameKey, string descriptionKey, Sprite sprite); string Key; IReadOnlyList<StickerCondition> Conditions; StickerReward Reward; string NameKey; string DescriptionKey; Sprite Sprite; YachtPointEnum Category /* 첫 CategoryIs, 없으면 NONE */; bool IsCommon => Category == NONE; bool UsesSituation /* RerollsRemainingAtLeast 또는 LastEmptySlot 조건이 있음 */; bool Matches(in ScoreContext context); IReadOnlyList<string> Validate(); object[] DescriptionArgs(ShopPricing pricing) /* 조건 인자를 목록 순서대로, 그다음 보상 인자 */; }`
  - `Validate()` 규칙: 키가 비었음, 보상 null, `Run` 보상에 조건이 있음, `TotalMult` 보상에 Scorecard 범위가 아닌 조건이 있음, `CategoryIs`가 둘 이상 → 각각 오류 문자열.
  - `StickerSlotModifiers.Build(IReadOnlyList<StickerSpec> specs) : List<ICategoryScoreModifier>` — 조건 맞은 `SlotFlat` 합을 더하는 수정자(Order 0)와 조건 맞은 `SlotMult`/`SlotMultByFace` 곱을 한 번 곱하고 반올림하는 수정자(Order 100). 둘 다 기본 점수 ≤ 0이거나 invalid면 아무것도 안 한다.
  - `StickerBlockPickerAttribute : PropertyAttribute` (Task 5의 드로어가 씀).

- [ ] **Step 1: 실패 테스트 작성** (`StickerBlockTests`, 스펙은 코드로 만든다):
  - `CategoryFlat_MatchesLegacy`: `CategoryIs(ONES)+SlotFlat(5)`, 손 [1,1,1,2,3]의 ONES = 8, TWOS = 2.
  - `SlotMultByFace_EqualsLegacyFormula`: 숫자 1~20에 대해 `new SlotMultByFaceReward(3).FactorFor(c) == 1.0 + 3.0 / n` (정확히 같음), CHOICE는 1.0.
  - `FaceCount_CountsOnlyScoringDice`: `FaceCountAtLeast(6,3)+SlotFlat(10)`, 손 [1,1,6,6,6] → ONES 2, SIXES 28, CHOICE 30.
  - `RerollStickers_StackMultiplicativelyRoundOnce`: 세 스펙 `RerollsRemainingAtLeast(1)+SlotMult(1.2)`, `(2)+SlotMult(1.5)`, `(3)+SlotMult(2.0)`; 손 [1,2,3,4,6] CHOICE(16): 리롤 3 → `Math.Round(16*1.2*1.5*2.0)` = 58, 리롤 1 → 19, 리롤 0 → 16.
  - `ZeroBase_NoRewardEvenWhenConditionsMet`: `LastEmptySlot+SlotMult(2)`와 `LastEmptySlot+SlotFlat(5)`, YACHT 칸 0점 손, 마지막 빈칸 → 0.
  - `FlatThenMult`: `CategoryIs(SIXES)+SlotFlat(5)`와 `CategoryIs(SIXES)+SlotMultByFace(3)`, 손 [6,6,1,2,3] → round((12+5)×1.5) = 26.
  - `ScorecardAllNumber`: [ONES..SIXES] true, [ONES, CHOICE] false, null false, [ONES, NONE] false.
  - `Validate_RejectsBadCombinations`: `TotalMult` + `RerollsRemainingAtLeast` 오류, `ExtraRerolls` + 조건 오류, `CategoryIs` 두 개 오류, `ScorecardAllNumber + TotalMult(1.5)` 오류 없음.
  - `DescriptionArgs_ConditionsThenReward`: `FaceCountAtLeast(6,3)+SlotFlat(10)` → `[6, 3, 10]`; `CategoryIs(FIVES)+SlotMultByFace(3)` → `[칸 표시 이름, "1.6"]`.
- [ ] **Step 2: `refresh_unity` → `run_tests`(`StickerBlockTests`) → 실패 확인.**
- [ ] **Step 3: 블록·스펙·수정자 구현.**
- [ ] **Step 4: `run_tests`(EditMode 전체) → PASS.**
- [ ] **Step 5: 커밋** — `feat: add sticker condition and reward blocks`.

---

### Task 5: SO에 블록 필드 추가, 인스펙터 선택기, 기존 에셋 옮기기

옛 필드(`effect`, `category`)는 아직 남겨 두고, 새 필드를 채운다. 게임은 여전히 옛 규칙으로 돈다.

**Files:**
- Modify: `Assets/Scripts/Stickers/StickerDefinition.cs`
- Create: `Assets/Scripts/Stickers/Editor/DieDiceDie.Stickers.Editor.asmdef` (`Dice.Editor` asmdef와 같은 모양, references `DieDiceDie`), `Assets/Scripts/Stickers/Editor/StickerBlockPickerDrawer.cs`, `Assets/Scripts/Stickers/Editor/StickerBlockMigration.cs`
- Modify: `Assets/Data/Stickers/*.asset` 31개 (마이그레이션 결과)
- Test: `Assets/Tests/Editor/StickerDefinitionTests.cs` (기존 파일에 추가)

**Interfaces:**
- Consumes: Task 4의 블록 타입, `StickerBlockPickerAttribute`.
- Produces:
  - `StickerDefinition` 새 필드: `[SerializeField] string key`, `[SerializeReference, StickerBlockPicker] List<StickerCondition> conditions`, `[SerializeReference, StickerBlockPicker] StickerReward reward`, `[SerializeField] string descriptionKey`. 속성 `Key`, `Conditions`, `Reward`, `DescriptionKey`.
  - `StickerDefinition.ToSpec() : StickerSpec` (템플릿이 아닐 때), `StickerDefinition.ToSpec(YachtPointEnum category) : StickerSpec` (템플릿: 키 = `string.Format(key, category)`, 조건 중 `CategoryIs(NONE)`를 `CategoryIs(category)`로 바꾼 사본).
  - 템플릿 키: `{0}.flat`, `{0}.mult`.
  - `StickerBlockMigration.MigrateAll()` (메뉴 `DieDiceDie/Stickers/Migrate Legacy Effects To Blocks`): 옛 `effect`/`category`로 아래 표대로 새 필드를 채우고 저장한다.

| 옛 효과 | key | conditions | reward | descriptionKey |
|---|---|---|---|---|
| CategoryFlat (c) | `c.flat` | `CategoryIs(c)` | `SlotFlat(5)` | `sticker.category_flat` |
| CategoryMult (숫자 c) | `c.mult` | `CategoryIs(c)` | `SlotMultByFace(3)` | `sticker.category_mult` |
| CategoryMult (족보 c) | `c.mult` | `CategoryIs(c)` | `SlotMult(1.5)` | `sticker.category_mult` |
| 템플릿 Flat / Mult | `{0}.flat` / `{0}.mult` | `CategoryIs(NONE)` | `SlotFlat(5)` / `SlotMultByFace(3)` | 위와 같음 |
| ShopFreeReprint | `common.free_reprint` | — | `ExtraFreeReprints(1)` | `sticker.shop_free_reprint` |
| CreditGain | `common.credit_gain` | — | `CreditGain(25)` | `sticker.credit_gain` |
| DiceReroll | `common.dice_reroll` | — | `ExtraRerolls(1)` | `sticker.dice_reroll` |
| AllFlat | `common.all_flat` | — | `SlotFlat(2)` | `sticker.all_flat` |
| ShopDiscount | `common.shop_discount` | — | `ShopDiscount` | `sticker.shop_discount` |

- [ ] **Step 1: 실패 테스트 작성** (`StickerDefinitionTests`에 추가, 프로젝트 데이터베이스 에셋을 읽음):
  - `EveryDefinition_HasBlocksMatchingLegacyEffect`: 정의마다 `ToSpec()`(템플릿은 `ToSpec(NUM7)`)의 키·보상 타입·값·`Category`가 위 표와 같다.
  - `EveryDefinition_ValidatesClean`: `Validate()`가 빈 목록, 키가 유일.
  - `DescriptionKeys_ExistInStrings`: 모든 `DescriptionKey`가 `Strings.xlsx`에 있다(기존 이름 키 검사와 같은 방식).
- [ ] **Step 2: `refresh_unity` → `run_tests` → 실패 확인(새 필드가 비어 있음).**
- [ ] **Step 3: 필드·`ToSpec`·드로어·마이그레이션 구현.** 드로어는 `TypeCache.GetTypesDerivedFrom<StickerCondition>()` / `<StickerReward>()`의 구체 타입을 드롭다운으로 보여 주고, 고르면 `managedReferenceValue`에 새 인스턴스를 넣는다. 목록 요소에도 적용되어야 한다.
- [ ] **Step 4: MCP `execute_code`로 `StickerBlockMigration.MigrateAll()` 실행, `refresh_unity`.** 에셋 한 개를 인스펙터에서 열어 조건·보상이 보이고 드롭다운으로 바꿀 수 있는지 스크린샷 `docs/thesis-screenshots/sticker-blocks/01_inspector_blocks.png`.
- [ ] **Step 5: `run_tests`(EditMode 전체) → PASS.**
- [ ] **Step 6: 커밋** — `feat: give sticker definitions condition and reward blocks` (에셋 31개 + .cs/.meta + 스크린샷).

---

### Task 6: 블록으로 전환 — 식별자·데이터베이스·효과 계산

**Files:**
- Modify: `Assets/Scripts/Stickers/StickerId.cs`, `StickerDatabase.cs`, `StickerDefinition.cs`(옛 필드 제거), `StickerCatalog.cs`, `StickerText.cs`, `StickerBoard.cs`, `StickerModifiers.cs`, `StickerTuning.cs`, `StrategyProfile.cs`, `StickerArt.cs`(필요 시)
- Create: `Assets/Scripts/Stickers/StickerKeys.cs`, `Assets/Scripts/Stickers/StickerTotals.cs` (`StickerEffectRule.cs`에서 옮김)
- Delete: `Assets/Scripts/Stickers/StickerEffectRule.cs`, `CategoryMultiplierModifier.cs`, `AllFlatBonusModifier.cs`, `Assets/Scripts/Score/FlatCategoryBonusModifier.cs`(다른 사용처 없을 때), `Assets/Scripts/Stickers/Editor/StickerBlockMigration.cs`
- Modify: `Assets/Scripts/Shop/Offers/ItemAffinity.cs`, `Assets/Scripts/Sim/PlayerLoadout.cs`, `Assets/Scripts/Sim/RunSimulator.cs`, `Assets/Scripts/Sim/SimShop.cs`, `Assets/Scripts/Sim/DuelSimulator.cs`, `Assets/Scripts/Managers/GameManager.cs`, `Assets/Tests/Editor/StickerParitySnapshot.cs`(`Sticker(key)` 본문만)
- Test: `StickerEffect`/`StickerRules`/`StickerTuning` 효과 필드를 쓰는 기존 테스트 전부(`StickerRulesTests`는 `StickerBlockTests`·`StickerDefinitionTests`가 대신하므로 삭제)

**Interfaces:**
- Consumes: Task 4 `StickerSpec`/`StickerSlotModifiers`, Task 5 `StickerDefinition.ToSpec`.
- Produces:
  - `readonly struct StickerId : IEquatable<StickerId> { string Key; static StickerId FromKey(string key); static StickerId Flat(YachtPointEnum c) /* c+".flat" */; static StickerId Mult(YachtPointEnum c); StickerSpec Spec /* StickerDatabase.Load()?.Find(this), 모르는 키면 null */; YachtPointEnum Category => Spec?.Category ?? NONE; bool IsCommon => Category == NONE; }` — 같음 비교는 `string.Equals(…, Ordinal)`.
  - `static class StickerKeys { FreeReprint = "common.free_reprint"; CreditGain = "common.credit_gain"; DiceReroll = "common.dice_reroll"; AllFlat = "common.all_flat"; ShopDiscount = "common.shop_discount"; }`
  - `StickerDatabase.Find(StickerId id) : StickerSpec` (정확한 키 → 스펙, 아니면 키가 `NUMn.flat/mult`(7~20)이면 템플릿 `ToSpec(c)`, 결과 캐시), `IReadOnlyList<StickerSpec> Catalog` (템플릿 제외, 배열 순서).
  - `StickerTotals.Of(IEnumerable<StickerId> applied)`와 `StickerTotals.Of(IEnumerable<StickerSpec> specs)`; 속성 `ExtraRerolls`, `CreditGainPercent`, `ExtraFreeReprints`, `ShopDiscounts`, `bool UsesSituation`, `double TotalMultiplierFor(IReadOnlyList<YachtPointEnum> scorecard)`(Task 8에서 씀), `void CopyModifiersTo(List<ICategoryScoreModifier> target)`(→ `StickerSlotModifiers.Build`). 모르는 키는 건너뛴다.
  - `StickerModifiers.Build(IReadOnlyList<StickerId> applied)` (tuning 인자 제거).
  - `StickerText.Describe(StickerId id, ShopPricing pricing = null)` = `Localization.Get(spec.DescriptionKey, spec.DescriptionArgs(pricing))`; `Name`은 템플릿이면 칸 이름을 `{0}`에.
  - `StickerTuning`에서 `categoryFlatBonus`, `specialMultiplier`, `numberMultiplierK`, `allFlatBonus`, `creditGainPercent`, `MultiplierFor` 제거.
  - `StickerEffect` enum, `StickerBoard.Count(StickerEffect)` 제거.

- [ ] **Step 1: `StickerParitySnapshot.Sticker(key)` 본문을 `StickerId.FromKey(key)`로, `StickerTotals.Of([id], null)` → `StickerTotals.Of([id])`, `Describe(id, tuning)` → `Describe(id)`로 바꾼다.** 스냅샷 파일은 건드리지 않는다.
- [ ] **Step 2: 위 Interfaces대로 전환하고 호출자를 고친다.** `ItemAffinity`의 Flat/Mult 판별은 `!sticker.IsCommon`; `PlayerLoadout`의 리롤 수는 `StickerTotals.Of(Stickers).ExtraRerolls`; `RunSimulator`의 크레딧 %는 `StickerTotals.Of(loadout.Stickers).CreditGainPercent`. `StickerCatalog.All`은 `Catalog`의 키, `PoolFor`의 7~20 추가 순서(face 오름차순, flat 다음 mult)는 그대로.
- [ ] **Step 3: 기존 테스트를 새 API로 고친다.** `StickerId.Common(StickerEffect.X)` → `StickerId.FromKey(StickerKeys.X)`. 테스트에서 효과 수치를 `StickerTuning`으로 바꾸던 경우는 코드로 만든 `StickerSpec`으로 바꾼다. `StickerCatalogTests`에 `Catalog_KeepsLegacyOrder`(Global Constraints의 29개 순서) 추가.
- [ ] **Step 4: 마이그레이션 스크립트와 지운 파일은 `git rm` 후 `refresh_unity`.**
- [ ] **Step 5: `run_tests`(EditMode 전체) → PASS. `StickerParityTests`가 스냅샷 파일 수정 없이 통과해야 한다.** 실패하면 스냅샷을 고치지 말고 원인을 찾는다.
- [ ] **Step 6: 커밋** — `refactor: run stickers from condition and reward blocks`.

---

### Task 7: 기대값 엔진이 상황(남은 리롤·마지막 칸)을 본다

**Files:**
- Modify: `Assets/Scripts/Decision/ScoreFunction.cs`, `Assets/Scripts/Decision/ExpectedValueEngine.cs`, 엔진의 `ChooseSlot`을 부르는 곳(`Sim/DuelSimulator.cs`, `Decision/GameDuel.cs` 등), `Assets/Scripts/Managers/GameManager.cs`(`PlayerEngine`)
- Test: `Assets/Tests/Editor/SituationalEngineTests.cs`

**Interfaces:**
- Consumes: Task 3 `ScoreContext` 5인자 생성자, `ScorecardState.IsLastEmptySlot`; Task 6 `StickerTotals.UsesSituation`, `StickerModifiers.Build`.
- Produces:
  - `readonly struct ScoreSituation { ScoreSituation(int rerollsLeft, bool lastOpenSlot); int RerollsLeft; bool LastOpenSlot; static readonly ScoreSituation None; }`
  - `delegate int SituationalScoreFunction(YachtPointEnum category, IReadOnlyList<int> dice, ScoreSituation situation);`
  - `ScoreFunctions.Situational(YachtScoreEvaluator evaluator, IReadOnlyList<YachtPointEnum> scorecard) : SituationalScoreFunction` (점수표 목록은 복사해 고정).
  - `ExpectedValueEngine(SituationalScoreFunction score, bool situational, EngineSettings settings = null)`; 기존 생성자는 `(c, d, _) => score(c, d)`, `situational: false`로 넘긴다.
  - `ChooseSlot(IReadOnlyList<YachtPointEnum> categories, ScorecardState sheet, IReadOnlyList<int> values, int rerollsLeft)`; 기존 3인자 = `rerollsLeft: 0`.
- 동작: `situational`이 false면 지금 코드 경로와 캐시가 그대로다. true면 "리롤 r개가 남은 상태에서 멈추고 기록"하는 값이 `ScoreSituation(r, 열린 칸이 하나)`로 계산된다. 점수 표 캐시 키에 `(category, situation)`이 들어간다. `SlotBaseline`과 한 칸 목표 계산(`CategoryExpectation`)은 `ScoreSituation.None`. `ChooseSlot`의 마지막 칸 = 비어 있는 칸이 하나.
- 플레이어 엔진: `GameManager.PlayerEngine`과 `DuelSimulator`의 플레이어 엔진은 `ScoreFunctions.Situational(evaluator, 현재 점수표)`로, `situational = StickerTotals.Of(스티커).UsesSituation`. 시뮬레이터가 칸을 기록하는 점수도 같은 상황(남은 리롤, 마지막 칸)으로 계산한다. Null 엔진은 그대로 `Plain()`.

- [ ] **Step 1: 실패 테스트 작성** (`SituationalEngineTests`):
  - `NonSituational_MatchesLegacyEngine`: 같은 점수 함수로 만든 옛 생성자 엔진과 `situational: false` 엔진이 손 10개 × 리롤 0~2에서 `EvaluateKeeps` 결과가 같다.
  - `RerollMultiplier_MakesStoppingBest`: 스펙 `RerollsRemainingAtLeast(1)+SlotMult(2.0)`, 열린 칸 [CHOICE], 손 [6,6,6,6,5], 리롤 2 → 멈추기(모두 유지) 기대값 = 58, 다른 모든 선택지보다 크다. 같은 손을 `situational: false`로 계산하면 멈추기 = 29.
  - `LastOpenSlot_AppliesOnlyWithOneOpenSlot`: 스펙 `LastEmptySlot+SlotMult(2.0)`, 손 [1,2,3,4,6] 리롤 0: 열린 칸 [CHOICE] → 32, [CHOICE, ONES] → CHOICE 쪽 16.
  - `ChooseSlot_UsesRerollsLeft`: 칸 [ONES, CHOICE] 미기록, 스펙 `RerollsRemainingAtLeast(2)+CategoryIs(ONES)+SlotFlat(50)`, 손 [1,2,3,4,6] → 리롤 2면 ONES, 0이면 CHOICE.
- [ ] **Step 2: `refresh_unity` → `run_tests`(`SituationalEngineTests`) → 실패 확인.**
- [ ] **Step 3: 엔진 구현.** 멈춤 값(`Final`)이 레벨(남은 리롤)에 따라 다른 점수 표를 쓰도록 하고, 메모가 레벨별로 섞이지 않게 한다. 메모리 예산(`CellBudget`)은 그대로 두고 상황별 표도 예산에 포함한다.
- [ ] **Step 4: 호출자 연결**(GameManager `PlayerEngine`, DuelSimulator, `ChooseSlot` 호출부에 남은 리롤 전달).
- [ ] **Step 5: `run_tests`(EditMode 전체, `ExpectedValueEngineGoldenCases`·`SimGameParityTests`·`StickerParityTests` 포함) → PASS, 스냅샷 수정 없음.** `SimSpeedReport` 수치가 전보다 크게 느려졌는지 확인하고 기록.
- [ ] **Step 6: 커밋** — `feat: let the expected-value engine score by rerolls left and last open slot`.

---

### Task 8: 합계 배율

**Files:**
- Modify: `Assets/Scripts/Score/ScorecardState.cs`, `Assets/Scripts/Managers/GameManager.cs`(`ApplySubtotalBonus` 호출부 옆, 스티커 변경 시, `PlayerTotalMultiplier` 노출, `WriteDuelLog`), `Assets/Scripts/Sim/DuelSimulator.cs`, `Assets/Scripts/UI/Panel/YachtPaperPanel.cs`(`RefreshTotalPoint`), `Assets/Scripts/Rolls/PlayLogEntries.cs`·`PlayLogWriter.cs`(대결 줄), `Assets/Data/Localization/Strings.xlsx` + 가져온 `Assets/Resources/Localization/Strings.json`
- Test: `Assets/Tests/Editor/TotalMultiplierTests.cs`, `PlayLogWriterTests.cs`(열 추가)

**Interfaces:**
- Consumes: Task 4 `TotalMultReward`, `ScorecardAllNumberCondition`; Task 6 `StickerTotals.TotalMultiplierFor`.
- Produces:
  - `ScorecardState.SetTotalMultiplier(double factor)` (factor ≤ 0이면 `ArgumentOutOfRangeException`, `Reset`을 지나도 유지 — Bonus와 같음), `double TotalMultiplier` (기본 1), `int TotalBeforeMultiplier` (= 기록 점수 합 + Bonus), `Total` = 배율 1이면 `TotalBeforeMultiplier`, 아니면 `checked((int)Math.Round(TotalBeforeMultiplier * factor, MidpointRounding.AwayFromZero))`.
  - `StickerTotals.TotalMultiplierFor(scorecard)` = 조건이 맞은 `TotalMult` 보상 factor의 곱(조건 판정은 `new ScoreContext(NONE, null, 0, false, scorecard)`).
  - `GameManager.PlayerTotalMultiplier : double`.
  - `DuelLogEntry`에 `PlayerTotalBeforeMultiplier`를 **맨 끝 열**로 추가(열 이름 `player_total_raw`).
  - 문자열 키 `ui.scorecard.total_multiplier` = ko `×{0}`, en `×{0}`.

- [ ] **Step 1: 실패 테스트 작성** (`TotalMultiplierTests`):
  - `DefaultMultiplier_KeepsTotal`: 배율 미설정 카드의 `Total`이 기록 합 + Bonus.
  - `Multiplier_AppliesToScoresAndBonus`: 6칸 숫자 카드, Bonus 기준을 넘긴 기록 + `SetTotalMultiplier(1.5)` → `Total == round((합 + 35) × 1.5)`, `TotalBeforeMultiplier == 합 + 35`.
  - `Multiplier_SurvivesReset`.
  - `TotalMultiplierFor_AllNumberOnly`: 스펙 `ScorecardAllNumber+TotalMult(1.5)` → [ONES..SIXES] 1.5, [ONES..FIVES, CHOICE] 1.0; 두 장이면 2.25.
  - `OpponentCard_KeepsMultiplierOne`: `DuelSimulator.Play`에 이 스티커를 가진 플레이어(숫자칸만) → `record.PlayerSheet.TotalMultiplier == 1.5`, `record.NullSheet.TotalMultiplier == 1.0`.
  - `PlayLogWriterTests`: 대결 줄 마지막 열이 `player_total_raw`이고 값이 배율 전 합계.
- [ ] **Step 2: `refresh_unity` → `run_tests` → 실패 확인.**
- [ ] **Step 3: 구현.** 플레이어 카드 배율은 `ApplySubtotalBonus(_scorecard, …)`가 불리는 세 곳과 스티커가 바뀔 때(`StickerBoard.ModifiersChanged`) `AppliedStickers.TotalMultiplierFor(_activeYachtPointTypes)`로 다시 맞춘다. 상대 카드에는 설정하지 않는다. `YachtPaperPanel`은 배율이 1이 아니면 합계 뒤에 `Localization.Get("ui.scorecard.total_multiplier", 배율 "0.##")`를 붙인다. 엑셀에 키를 추가하고 `LocalizationImporter`로 `Strings.json`을 다시 만든다.
- [ ] **Step 4: `run_tests`(EditMode 전체) → PASS, `StickerParityTests` 스냅샷 수정 없음.**
- [ ] **Step 5: 커밋** — `feat: multiply the scorecard total by all-number stickers`.

---

### Task 9: 새 스티커 6장

**Files:**
- Create: `Assets/Data/Stickers/Cond_Rerolls1.asset`, `Cond_Rerolls2.asset`, `Cond_Rerolls3.asset`, `Cond_LastSlot.asset`, `Cond_AllNumberTotal.asset`, `Cond_SixesThree.asset`
- Modify: `Assets/Resources/Stickers/StickerDatabase.asset`(배열 끝에 위 순서로 추가), `Strings.xlsx`, `Strings.json`
- Test: `StickerDefinitionTests`, `StickerCatalogTests`

**Interfaces:**
- Consumes: Task 4~8 전부.

| 에셋 | key | conditions | reward | nameKey (ko / en, 자리표시) | descriptionKey | 그림(빌림) |
|---|---|---|---|---|---|---|
| Cond_Rerolls1 | `cond.rerolls_1.mult` | `RerollsRemainingAtLeast(1)` | `SlotMult(1.2)` | `sticker.name.saved_roll_1` 아낀 한 수 I / Saved Roll I | `sticker.desc.rerolls_mult` | 15-reroll-oath |
| Cond_Rerolls2 | `cond.rerolls_2.mult` | `RerollsRemainingAtLeast(2)` | `SlotMult(1.5)` | `sticker.name.saved_roll_2` 아낀 한 수 II / Saved Roll II | `sticker.desc.rerolls_mult` | 15-reroll-oath |
| Cond_Rerolls3 | `cond.rerolls_3.mult` | `RerollsRemainingAtLeast(3)` | `SlotMult(2.0)` | `sticker.name.saved_roll_3` 아낀 한 수 III / Saved Roll III | `sticker.desc.rerolls_mult` | 15-reroll-oath |
| Cond_LastSlot | `cond.last_slot.mult` | `LastEmptySlot` | `SlotMult(2.0)` | `sticker.name.final_mark` 마지막 표식 / Final Mark | `sticker.desc.last_slot_mult` | 27-last-candle |
| Cond_AllNumberTotal | `cond.all_number.total` | `ScorecardAllNumber` | `TotalMult(1.5)` | `sticker.name.number_kingdom` 숫자의 왕국 / Kingdom of Numbers | `sticker.desc.all_number_total` | 04-black-clover |
| Cond_SixesThree | `cond.six_x3.flat` | `FaceCountAtLeast(6, 3)` | `SlotFlat(10)` | `sticker.name.six_pack` 여섯의 무리 / Pack of Sixes | `sticker.desc.face_count_flat` | 06-loaded-six |

설명 문구(인자 순서 = 조건 인자, 그다음 보상 인자):

| key | ko | en |
|---|---|---|
| `sticker.desc.rerolls_mult` | `리롤이 {0}개 이상 남았을 때 기록하면 점수 ×{1}` | `Record with {0}+ rerolls left: score ×{1}` |
| `sticker.desc.last_slot_mult` | `마지막 빈칸 점수 ×{0}` | `Last empty slot: score ×{0}` |
| `sticker.desc.all_number_total` | `점수표가 전부 숫자칸이면 합계 ×{0}` | `All-number scorecard: total ×{0}` |
| `sticker.desc.face_count_flat` | `점수를 낸 주사위에 {0}이(가) {1}개 이상이면 +{2}` | `{1}+ scoring {0}s: +{2}` |

- [ ] **Step 1: 실패 테스트 작성.** `StickerCatalogTests.Catalog_EndsWithNewStickers`(29개 뒤 6개 키 순서), `StickerDefinitionTests.NewStickers_DescribeWithTheirNumbers`(예: `cond.rerolls_2.mult` ko 설명 = `리롤이 2개 이상 남았을 때 기록하면 점수 ×1.5`). 기존 검증 테스트(키 유일, `Validate`, 이름·설명 키 존재)가 새 에셋도 덮는다.
- [ ] **Step 2: `run_tests` → 실패 확인.**
- [ ] **Step 3: 에셋 6개를 MCP `execute_code`로 만들고(`ScriptableObject.CreateInstance` + 필드 설정 + `AssetDatabase.CreateAsset`), 데이터베이스 배열 끝에 추가. 엑셀에 이름 6줄·설명 4줄 추가(openpyxl, 기존 서식 유지) 후 `LocalizationImporter`로 `Strings.json` 갱신.**
- [ ] **Step 4: `run_tests`(EditMode 전체) → PASS.** `StickerParityTests`는 카탈로그 줄이 바뀌므로 실패한다 — 이때만 스냅샷 파일의 **카탈로그 줄 끝에 새 키 6개가 붙은 것 외에 다른 줄이 바뀌지 않았는지** diff로 확인하고 스냅샷을 갱신한다. 뽑기 줄(5번 블록)도 후보가 늘어 바뀌므로, 갱신 전 diff를 커밋 메시지 본문에 요약한다.
- [ ] **Step 5: 커밋** — `feat: add reroll, last-slot, all-number and sixes stickers`.

---

### Task 10: 게임에서 확인

**Files:**
- Create: `docs/thesis-screenshots/sticker-blocks/02_shop_new_stickers.png`, `03_reroll_preview.png`, `04_last_slot_preview.png`, `05_total_multiplier.png`

- [ ] **Step 1: 활성 씬·`isDirty` 확인 후 Game 씬 플레이.** 디버그 경로(기존 테스트/디버그 메뉴가 있으면 그것, 없으면 `execute_code`로 `GameManager.Instance.Stickers.Apply(StickerId.FromKey(...))`)로 새 스티커를 붙인다.
- [ ] **Step 2: 확인하고 캡처.** 상점 카드에 이름·설명이 나온다(02). 리롤 2개 남은 상태의 미리보기 점수가 배율만큼 크고 빨간색이다(03). 마지막 빈칸만 배율이 보인다(04). 숫자칸만인 점수표에서 합계 옆에 `×1.5`가 보이고 합계가 맞다(05).
- [ ] **Step 3: 플레이 모드 끄기. EditMode 전체 `run_tests` → PASS.**
- [ ] **Step 4: 커밋** — `docs: sticker block play-check screenshots`.
