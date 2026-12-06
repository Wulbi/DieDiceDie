# 스티커 전략 보정 (비명시) 구현 계획

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** 라벨 프린터 스티커 28종의 효과와, 플레이어 전략 쪽으로 몰래 기울어지는 후보 뽑기(전략 가중, Pity, 거절 감소)와 다시 뽑기(1회 무료, 이후 크레딧)를 규칙으로 구현하고, 2D 임시 화면과 CSV 로그, 몬테카를로 곡선으로 확인한다.

**Architecture:** 화면과 분리된 순수 C# 클래스(`StickerCatalog`, `StrategyProfile`, `StickerOfferDrawer`, `StickerPrinterState`, `StickerHitCurve`)를 EditMode 테스트로 덮는다. charm 저장소 `CategoryCharmManager`는 이름을 바꿔 `StickerBoard`가 되고 점수 modifier를 만든다. `GameManager`는 얇은 `Try*` 메서드로 이것들을 묶고, 기존 `StickerShopPanel`이 그 메서드만 부른다.

**Tech Stack:** Unity 6000.3.10f1, uGUI/TMP, NUnit EditMode(`Assets/Tests/Editor`, asmdef `DieDiceDie.Score.Tests`), MCP for Unity(`http://127.0.0.1:8080/mcp`, JSON-RPC 직접 호출: `refresh_unity`, `run_tests`/`get_test_job`, `execute_code`, `manage_editor`, `manage_camera` screenshot).

**Spec:** `docs/superpowers/specs/2026-12-05-sticker-strategy-offers-design.md`

## Global Constraints

- 브랜치 `sticker-offers`에서 작업(main에서 분기). main 병합 전 사용자 확인, push 안 함.
- 커밋 금지: `Packages/*`, `ProjectSettings/*`, `.claude/`, `Assets/_Recovery*`, `UModelerXPackages/`, `docs/concept-art/`.
- `Assets/Scripts/UI/Theme/CasinoTheme.cs`, `Assets/Scripts/UI/CasinoShell.cs`는 수정하지 않는다(읽기·호출만).
- 확률·전략·Pity·보정 조건은 일반 플레이 화면에 표시하지 않는다(설계 실패 조건).
- 결과는 조작 방식(누르는 속도·간격)과 무관하다. 스티커 난수는 런 시드에서 기존 네 줄기(`_profileRandom`, `_opponentRollRandom`, `_playerRollRandom`, `_shopRandom`) **뒤에** 파생한 `_stickerRandom` 하나만 쓴다.
- 스티커·Pity·거절 상태·리롤 보너스는 런 리셋 시 모두 비운다.
- 수치 초기값(전부 `StickerTuning` 필드): 기본 가중치 10(28종 모두), α 1.0, Pity β 0.5·상한 3.0·확정 0(끔), 거절 γ 0.6·하한 0.2, 무료 다시 뽑기 방문당 1, 유료 비용 4 + 2×(이번 방문 유료 횟수), 족보 +5, 특수 족보 ×1.5, 숫자 배율 1+3/N, 전체 +2, 크레딧 +25%/장, 세기 일반 칸 1·연필 칸 2.
- EditMode 실행: MCP `run_tests`(mode `EditMode`) → `get_test_job`으로 완료까지 조회. 에디터가 프로젝트를 열고 있으면 배치 모드 `-runTests`는 실패한다.
- 커밋 메시지는 영어, 끝에 `Co-Authored-By: Claude Opus 5.5 <noreply@anthropic.com>`.

## Review Focus

1. **패널을 닫았다 다시 열기** — 같은 띠가 그대로 보이고 무료 횟수·p·r이 변하지 않아야 한다 → Task 5 `EnsureFirstPrint_SecondCallKeepsStrip`, Task 7 플레이 확인.
2. **크레딧 부족한 유료 다시 뽑기** — 아무것도 바뀌지 않아야 한다(띠, p, r, 크레딧) → Task 5 `TryReprint_NotEnoughCredits_ChangesNothing`.
3. **고른 뒤 다시 뽑기·두 번 고르기·방문 밖 조작** — 모두 거부 → Task 5 `AfterPick_ReprintAndPickRejected`, `OutsideVisit_Rejected`.
4. **같은 족보 배율 스티커 여러 장** — 배율을 곱한 뒤 한 번만 반올림 → Task 2 `TwoMultipliers_MultiplyThenRoundOnce`.
5. **점수표 길이가 런 시작 목록과 다름**(인스펙터 수정 등) — 예외 없이, 원래 목록을 넘는 칸은 연필 칸으로 센다 → Task 3 `LongerScorecard_ExtraSlotsCountAsPencil`.

---

### Task 0: 브랜치와 문서

- [ ] **Step 1:** `superpowers:using-git-worktrees`로 `sticker-offers` 작업 공간을 만든다. main 작업 트리의 다음 파일을 복사해 온다: 이 계획, 설계 문서(`docs/superpowers/specs/2026-12-05-sticker-strategy-offers-design.md`), 수정된 `docs/superpowers/specs/2026-12-03-run-structure-and-probability-systems-design.md`(HEAD와의 차이는 Pity 대체 메모뿐인지 `git diff`로 확인). `2026-12-04-shop-machines-design.md`는 main에서도 미추적 문서라 가져오지 않는다.
- [ ] **Step 2:** EditMode 전체 실행 → 전부 통과, 통과 개수를 기준선으로 기록.
- [ ] **Step 3:** 커밋 `docs: add sticker strategy offers design and plan`.

### Task 1: 스티커 정의와 수치

**Files:**
- Create: `Assets/Scripts/Stickers/StickerId.cs`, `Assets/Scripts/Stickers/StickerCatalog.cs`, `Assets/Scripts/Stickers/StickerTuning.cs`, `Assets/Scripts/Stickers/StickerText.cs`
- Test: `Assets/Tests/Editor/StickerCatalogTests.cs`

**Interfaces — Produces** (네임스페이스 `DieDiceDie.Stickers`):
- `public enum StickerEffect { CategoryFlat, CategoryMult, ShopFreeReprint, CreditGain, DiceReroll, AllFlat }`
- `public readonly struct StickerId : IEquatable<StickerId>` — `StickerEffect Effect`, `YachtPointEnum Category`(Common은 `NONE`), `bool IsCommon`, `string Key`(`"FOURKIND.flat"`, `"ONES.mult"`, `"common.free_reprint"`, `"common.credit_gain"`, `"common.dice_reroll"`, `"common.all_flat"`), `static StickerId Flat(YachtPointEnum c)`, `static StickerId Mult(YachtPointEnum c)`, `static StickerId Common(StickerEffect e)`.
- `public static class StickerCatalog` — `IReadOnlyList<StickerId> All`(28종, 순서: ONES..YACHT 각 [Flat, Mult], 그 뒤 Common [ShopFreeReprint, CreditGain, DiceReroll, AllFlat]), `int NumberFace(YachtPointEnum c)`(ONES=1..SIXES=6, 그 외 0).
- `[Flags] public enum StickerModules { None = 0, Strategy = 1, Pity = 2, Reject = 4, All = 7 }`
- `[Serializable] public sealed class StickerTuning` — 공개 필드: `modules = All`, `baseWeight = 10`, `strategyAlpha = 1f`, `pityStep = 0.5f`, `pityMax = 3f`, `pityGuaranteeAfter = 0`, `rejectFactor = 0.6f`, `rejectFloor = 0.2f`, `freeReprintsPerVisit = 1`, `reprintBaseCost = 4`, `reprintCostStep = 2`, `categoryFlatBonus = 5`, `specialMultiplier = 1.5f`, `numberMultiplierK = 3f`, `allFlatBonus = 2`, `creditGainPercent = 25`, `strengthPerSlot = 1`, `strengthPerPencilSlot = 2`. 메서드 `double MultiplierFor(YachtPointEnum c)`(숫자 N이면 `1 + K/N`, 특수 족보면 `specialMultiplier`), `string ConditionName`(None→`"none"`, Strategy→`"strategy"`, Pity→`"pity"`, Reject→`"reject"`, All→`"all"`, 그 밖의 조합은 켜진 이름을 `+`로 이음).
- `public static class StickerText` — `string Describe(StickerId id, StickerTuning t)`: CategoryFlat → `"{YachtScoreRules.GetDisplayName(c)} +5"`, CategoryMult → `"{이름} ×{배율:0.##}"`(InvariantCulture), Common → `"상점 무료 다시 뽑기 +1"`, `"크레딧 획득 +25%"`, `"주사위 리롤 +1"`, `"모든 기록 +2"`(수치는 tuning에서).

- [ ] **Step 1: 실패 테스트 작성** — `Catalog_Has28UniqueStickers`(개수 28, Key 중복 없음, Common 4), `NumberMultipliers_MatchSpec`(ONES 4.0, TWOS 2.5, THREES 2.0, FOURS 1.75, FIVES 1.6, SIXES 1.5, 오차 1e-9), `SpecialMultiplier_Is1Point5`(CHOICE·FOURKIND·FULLHOUSE·SSTRAIGHT·LSTRAIGHT·YACHT), `ConditionNames`(5개 조건 + `Strategy|Pity` → `"strategy+pity"`), `Describe_Examples`(`Flat(FOURKIND)` → `"4 of a Kind +5"`, `Mult(ONES)` → `"Ones ×4"`, `Mult(FIVES)` → `"Fives ×1.6"`, CreditGain → `"크레딧 획득 +25%"`).
- [ ] **Step 2:** EditMode 실행 → 컴파일 실패(타입 없음).
- [ ] **Step 3:** 위 타입들 구현.
- [ ] **Step 4:** EditMode 실행 → 새 테스트 통과, 기존 통과 유지.
- [ ] **Step 5:** 커밋 `feat: define sticker catalog and tuning`.

### Task 2: 점수 효과와 StickerBoard (charm 이름 변경)

**Files:**
- Move: `Assets/Scripts/Charms/CategoryCharmManager.cs(.meta)` → `Assets/Scripts/Stickers/StickerBoard.cs(.meta)` (`git mv`로 `.meta`와 함께 → GUID `2c73067a534690540b6c92dc164b3f10` 유지). 빈 `Assets/Scripts/Charms` 폴더와 그 `.meta` 삭제.
- Create: `Assets/Scripts/Stickers/AllFlatBonusModifier.cs`, `Assets/Scripts/Stickers/CategoryMultiplierModifier.cs`
- Modify: `Assets/Scripts/Score/FlatCategoryBonusModifier.cs`
- Test: `Assets/Tests/Editor/StickerBoardTests.cs`

**Interfaces:**
- Consumes: Task 1 `StickerId`, `StickerEffect`, `StickerTuning`.
- Produces:
  - `public class StickerBoard : MonoBehaviour`(네임스페이스 `DieDiceDie.Stickers`, 옛 `CategoryBonusCharmDefinition`·`categoryBonuses`·`OnValidate` 삭제): `void Configure(StickerTuning t)`(설정 전엔 `new StickerTuning()`), `IReadOnlyList<StickerId> Applied`, `int Count(StickerEffect e)`, `void Apply(StickerId id)`, `void Reset()`, `IReadOnlyList<ICategoryScoreModifier> Modifiers`, `event Action ModifiersChanged`(Apply·Reset마다). `Awake`에 기대지 않는다(테스트에서 `AddComponent` 직후 사용).
  - Modifiers 구성: CategoryFlat 한 장마다 `FlatCategoryBonusModifier(c, flatBonus, order: 0)`, AllFlat 한 장마다 `AllFlatBonusModifier(allFlatBonus, order: 0)`, 배율 스티커가 있는 족보마다 하나의 `CategoryMultiplierModifier(c, 배율들의 곱, order: 100)`.
  - 모든 스티커 modifier는 `evaluation.IsValid && evaluation.BaseScore > 0`일 때만 적용. 배율 결과는 `Math.Round(score * factor, MidpointRounding.AwayFromZero)`.

- [ ] **Step 1: 실패 테스트 작성** (`YachtScoreEvaluator`에 `board.Modifiers`를 넘겨 평가):
  - `CategoryFlat_OnlyItsCategory`: Flat(FULLHOUSE), 주사위 {2,2,3,3,3} → Full House 13 → 18, Choice 13 그대로.
  - `Mult_AfterFlat_RoundsHalfUp`: Flat(FOURKIND)+Mult(FOURKIND), {4,4,4,4,6} → (22+5)×1.5 = 40.5 → 41.
  - `NumberMult_Ones`: Mult(ONES), {1,1,1,5,6} → 3 → 12.
  - `TwoMultipliers_MultiplyThenRoundOnce`: Mult(FIVES)×2, {5,5,5,2,3} → 15×2.56 = 38.4 → 38.
  - `AllFlat_EveryNonZeroRecord`: AllFlat, Choice {1,2,3,4,6} 16 → 18.
  - `ZeroBase_NoStickerEffect`: Flat(YACHT)+Mult(YACHT)+AllFlat, {1,2,3,4,6}로 Yacht → 0 그대로.
  - `Count_And_Reset`: DiceReroll 2장 → `Count`=2, `Reset` 후 0·`Applied` 비어 있음.
  - `ModifiersChanged_FiresOnApplyAndReset`.
- [ ] **Step 2:** EditMode 실행 → 컴파일 실패.
- [ ] **Step 3:** 파일 이동·구현. `FlatCategoryBonusModifier.Apply`의 조건을 `IsValid && BaseScore > 0`으로 바꾼다. `GameManager`·`YachtPointContainer`의 타입 참조는 컴파일만 되도록 `StickerBoard`로 바꾼다(필드·속성 이름 변경은 Task 7).
- [ ] **Step 4:** EditMode 실행 → 통과.
- [ ] **Step 5:** 커밋 `feat: turn the charm manager into the sticker board with score effects`.

### Task 3: 전략 판단

**Files:** Create `Assets/Scripts/Stickers/StrategyProfile.cs` · Test `Assets/Tests/Editor/StrategyProfileTests.cs`

**Interfaces — Produces:**
- `public enum StickerTier { Top, Weaker, Off, Common }`
- `public sealed class StrategyProfile` — `static StrategyProfile Evaluate(IReadOnlyList<YachtPointEnum> current, IReadOnlyList<YachtPointEnum> original, StickerTuning t)`; `int Strength(YachtPointEnum c)`; `int MaxStrength`; `bool HasStrategy`(점수표에 있는 족보들의 세기가 모두 같지 않을 때만 true); `StickerTier TierOf(StickerId id)`(Common → Common; 전략 없음 → 모든 족보 스티커 Off; 세기 = 최대 → Top; 0 < 세기 < 최대 → Weaker; 0 → Off); `string Describe()`(전략 없음이면 `"none"`, 아니면 세기 내림차순 `"FOURKIND:2;YACHT:2;THREES:1;..."`, 동률은 열거형 순서).
- 세기: 칸마다 `strengthPerSlot`, 단 `i >= original.Count` 또는 `current[i] != original[i]`이면 `strengthPerPencilSlot`. `NONE` 칸은 무시.

- [ ] **Step 1: 실패 테스트 작성** — `RunStart_NoStrategy`(ONES..SIXES 그대로 → `HasStrategy` false, 모든 족보 스티커 Off, `Describe` `"none"`), `PencilTwoSlots_TopAndWeaker`(ONES→FOURKIND, TWOS→YACHT → FOURKIND·YACHT 2, THREES..SIXES 1, `TierOf(Flat(YACHT))` Top, `TierOf(Mult(SIXES))` Weaker, `TierOf(Flat(CHOICE))` Off, `TierOf(Common(CreditGain))` Common), `DuplicateCategory_Sums`(ONES→SIXES → SIXES 1+2 = 3 Top), `LongerScorecard_ExtraSlotsCountAsPencil`(original 6칸, current 7칸에 7번째 YACHT → YACHT 2, 예외 없음), `NoneSlotsIgnored`.
- [ ] **Step 2:** 실행 → 실패. **Step 3:** 구현. **Step 4:** 실행 → 통과.
- [ ] **Step 5:** 커밋 `feat: read the player's strategy from the scorecard`.

### Task 4: 후보 뽑기

**Files:** Create `Assets/Scripts/Stickers/StickerOfferDrawer.cs`, `Assets/Scripts/Stickers/StickerPrint.cs` · Test `Assets/Tests/Editor/StickerOfferDrawerTests.cs`

**Interfaces:**
- Consumes: Task 1·3.
- Produces:
  - `public sealed class StickerPrint` — `IReadOnlyList<StickerId> Shown`(3장), `double[] BaseProbs`, `double[] FinalProbs`(띠의 각 장이 첫 장으로 뽑힐 확률: 기본 가중치 기준 / 최종 가중치 기준), `double TopProbBase, TopProbFinal`(Top 등급 합 확률), `double StrategyProbBase, StrategyProbFinal`(Top+Weaker 합 확률), `IReadOnlyList<string> Modules`(실제로 가중치를 바꾼 모듈 이름, 순서 `strategy`→`pity`→`reject`), `StrategyProfile Profile`, `int PityAtPrint`.
  - `public static class StickerOfferDrawer` — `StickerPrint Draw(StrategyProfile profile, int pity, IReadOnlyDictionary<StickerId, int> rejections, StickerTuning t, System.Random random)`; `double WeightOf(StickerId id, StrategyProfile profile, int pity, int rejections, StickerTuning t)`.
- 가중치 = `baseWeight` × 전략 배수 × Pity 배수 × 거절 배수. 꺼진 모듈은 1.
  - 전략(`Strategy` 켜짐, `HasStrategy`, 세기 s > 0): `1 + α·s/MaxStrength`.
  - Pity(`Pity` 켜짐, `HasStrategy`, Top 등급): `min(1 + β·pity, pityMax)`.
  - 거절(`Reject` 켜짐, r > 0): `max(γ^r, rejectFloor)`.
- 추출: `StickerCatalog.All` 순서로 풀을 만들고 `CategoryOfferDrawer.Draw`와 같은 방식(`random.NextDouble() * total`로 누적 차감)으로 3장 비복원 추출. `pityGuaranteeAfter > 0 && HasStrategy && pity >= pityGuaranteeAfter`이면 첫 장만 Top 등급 안에서 같은 방식으로 뽑는다.

- [ ] **Step 1: 실패 테스트 작성**
  - `Weights_MatchSpecFormula`: 프로필 = Task 3의 `PencilTwoSlots`, pity 1 → `Flat(YACHT)` 10×2×1.5 = 30, `Mult(SIXES)` 10×1.5 = 15, `Flat(CHOICE)` 10, Common 10; r=1인 `Flat(CHOICE)` 6, r=5 → 10×0.2 = 2(하한).
  - `PityCapped`: pity 10 → Top 배수 3.0.
  - `NoStrategy_AllEqual`: 런 시작 프로필, pity 3, 모든 모듈 → 28종 모두 10.
  - `ModulesOff_Base`: `modules = None` → 위 프로필에서도 모두 10, `Modules` 비어 있음.
  - `Draw_ThreeDistinct_SeedReproducible`: 같은 시드 두 번 → 같은 3장, 서로 다름.
  - `Draw_NoneCondition_IsUniform`: 런 시작 프로필, 시드 고정 28000회 첫 장 빈도 → 각 1/28 ± 0.006.
  - `Guarantee_FirstCardTop`: `pityGuaranteeAfter = 2`, pity 2 → 1000회 모두 첫 장 Top.
  - `TopProb_Reported`: `PencilTwoSlots`, pity 0, 모듈 None → `TopProbBase` = 4/28.
- [ ] **Step 2:** 실행 → 실패. **Step 3:** 구현. **Step 4:** 실행 → 통과.
- [ ] **Step 5:** 커밋 `feat: draw sticker offers with strategy, pity and rejection weights`.

### Task 5: 프린터 상태 (방문·다시 뽑기·Pity·거절)

**Files:** Create `Assets/Scripts/Stickers/StickerPrinterState.cs` · Test `Assets/Tests/Editor/StickerPrinterStateTests.cs`

**Interfaces:**
- Consumes: Task 4 `StickerOfferDrawer.Draw`, `StickerPrint`.
- Produces:
  - `public readonly struct StickerPrintOutcome` — `StickerPrint Print`, `int VisitPrintIndex`(0 = 첫 인쇄), `bool Paid`, `int Cost`, `int PityBefore`, `int PickedIndex`(-1 = 안 고름), `StickerTier PickedTier`.
  - `public sealed class StickerPrinterState` — `StickerPrinterState(StickerTuning t)`; `int PityCount`; `bool VisitOpen`; `bool HasStrip`; `bool Picked`; `IReadOnlyList<StickerId> Strip`; `int FreeReprintsLeft`; `int PaidReprintsThisVisit`; `int NextReprintCost`(무료가 남았으면 0, 아니면 `base + step × PaidReprintsThisVisit`); `bool CanReprint(int credits)`; `void BeginVisit(int extraFreeReprints)`(무료 = `freeReprintsPerVisit + extra`); `bool EnsureFirstPrint(StrategyProfile p, System.Random r)`(방문 중이고 띠가 없을 때만 인쇄하고 true); `bool TryReprint(StrategyProfile p, int credits, System.Random r, out int cost)`; `bool TryPick(int index, out StickerId picked)`; `void EndVisit()`; `void ResetRun()`; `event Action<StickerPrintOutcome> PrintResolved`.
- 규칙:
  - `TryReprint` 성공 시 순서: 직전 띠의 `PrintResolved`(PickedIndex -1) → 띠 3장 각 r += 1 → 직전 인쇄의 `Profile.HasStrategy`이면 p += 1 → 무료 차감 또는 유료 횟수 += 1 → 새 인쇄. 실패(방문 밖, 띠 없음, 고른 뒤, `cost > credits`)면 아무 상태도 바꾸지 않는다.
  - `TryPick` 성공 시: 그 인쇄의 `Profile.TierOf(id)`가 Top이면 p = 0, `PrintResolved`(PickedIndex, Tier). 고른 뒤에는 다시 뽑기·고르기 모두 false.
  - `EndVisit`: 띠가 있고 안 골랐으면 `PrintResolved`(-1). 띠·r·무료·유료 횟수를 비우고 `VisitOpen` false. p는 유지.
  - `ResetRun`: 열린 방문이 있으면 `EndVisit()` 후 p = 0.

- [ ] **Step 1: 실패 테스트 작성** — 프로필은 Task 3 `PencilTwoSlots`, 시드 고정.
  - `EnsureFirstPrint_SecondCallKeepsStrip`: 두 번째 호출 false, 같은 띠, 무료·p 그대로.
  - `FirstReprintFree_ThenCost4_6_8`: `NextReprintCost` 0 → 다시 뽑기 → 4 → 6 → 8(크레딧 100 가정), `extraFreeReprints` 1이면 두 번 무료.
  - `TryReprint_NotEnoughCredits_ChangesNothing`: 무료 소진 후 credits 3 → false, 띠·p·r·`PaidReprintsThisVisit` 그대로, `PrintResolved` 없음.
  - `Reprint_IncrementsPityAndRejections`: 다시 뽑기 1회 → p 1, 직전 3장 각각의 `WeightOf`가 거절 1회 값(×0.6) 반영.
  - `NoStrategy_PityNotCounted`: 런 시작 프로필로 다시 뽑기 3회 → p 0.
  - `PickTop_ResetsPity_PickWeaker_Keeps`: p 2에서 Top 고름 → 0 / Weaker·Common 고름 → 2 유지(띠를 원하는 내용으로 만들 수 있게 `StickerPrinterState`에 `internal` 테스트용 주입 지점을 둔다: `internal void SetStripForTest(StickerPrint print)`, `[assembly: InternalsVisibleTo("DieDiceDie.Score.Tests")]`가 없으면 추가).
  - `AfterPick_ReprintAndPickRejected`, `OutsideVisit_Rejected`(BeginVisit 전·EndVisit 후 모든 조작 false).
  - `Pity_PersistsAcrossVisits_ResetRunClears`: 방문1에서 p 2 → EndVisit → BeginVisit → p 2 → ResetRun → 0.
  - `Rejections_ClearedPerVisit`: 다음 방문 첫 인쇄의 가중치에 이전 거절이 없다.
  - `PrintResolved_OncePerPrint`: 첫 인쇄 + 다시 뽑기 2회 + 고르기 → 이벤트 3번(마지막만 PickedIndex ≥ 0), 안 고르고 EndVisit → 마지막 이벤트 PickedIndex -1.
- [ ] **Step 2:** 실행 → 실패. **Step 3:** 구현. **Step 4:** 실행 → 통과.
- [ ] **Step 5:** 커밋 `feat: add sticker printer visit state with reprints and pity`.

### Task 6: stickers.csv 기록

**Files:** Modify `Assets/Scripts/Rolls/PlayLogWriter.cs`, `Assets/Scripts/Rolls/PlayLogEntries.cs` · Test `Assets/Tests/Editor/PlayLogWriterTests.cs`

**Interfaces — Produces:**
- `public readonly struct StickerPrintLogEntry` — `int RunSeed, string Condition, int Duel, int VisitPrintIndex, bool Paid, int Cost, int PityBefore, string StrategyScores, string[] ShownKeys, double[] BaseProbs, double[] FinalProbs, double TopProbBase, double TopProbFinal, double StrategyProbBase, double StrategyProbFinal, string[] Modules, string PickedKey(빈 문자열 = 안 고름), string PickedTier(top/weaker/off/common 또는 빈 문자열)`.
- `PlayLogWriter`: 디렉터리 생성자가 `stickers.csv`도 연다. TextWriter 생성자에 선택 인자 `TextWriter stickers = null` 추가(기존 호출 그대로 컴파일). `public void WriteStickerPrint(StickerPrintLogEntry e)`.
- 헤더: `run_seed,condition,duel,visit_print_index,cost_type,cost,pity_before,strategy_scores,shown,base_probs,final_probs,top_prob_base,top_prob_final,strategy_prob_base,strategy_prob_final,modules,picked,picked_tier`. `cost_type`은 `free`/`credit`, 목록은 `;`로 잇고 확률은 기존 `JoinProbs` 형식(`0.0000`).

- [ ] **Step 1: 실패 테스트 작성** — `WriteStickerPrint_WritesHeaderAndRow`(헤더 일치, 예시 행의 열 18개, `shown` = `"FOURKIND.flat;ONES.mult;common.credit_gain"`, `cost_type` `credit`, 안 고름이면 `picked`·`picked_tier` 빈칸), `NoStickerWriter_IgnoresStickerRows`(4개 writer 생성자로 `WriteStickerPrint` 호출 시 예외 없음).
- [ ] **Step 2:** 실행 → 실패. **Step 3:** 구현. **Step 4:** 실행 → 통과(기존 `PlayLogWriterTests` 포함).
- [ ] **Step 5:** 커밋 `feat: log sticker prints to stickers.csv`.

### Task 7: GameManager 연결

**Files:**
- Modify: `Assets/Scripts/Managers/GameManager.cs`, `Assets/Scripts/Growth/RunGrowthState.cs`, `Assets/Scripts/UI/Container/YachtPointContainer.cs`, `Assets/Scripts/UI/Panel/ShopSubPanels.cs`
- Create: `Assets/Scripts/Stickers/StickerEffects.cs`
- Test: `Assets/Tests/Editor/StickerEffectsTests.cs`, `Assets/Tests/Editor/RunGrowthStateTests.cs`(없으면 생성)

**Interfaces:**
- Consumes: Task 2 `StickerBoard`, Task 3 `StrategyProfile.Evaluate`, Task 5 `StickerPrinterState`, Task 6 `WriteStickerPrint`.
- Produces:
  - `RunGrowthState.TrySpendCredits(int amount) : bool`(음수거나 잔액 초과면 false, 성공 시 차감 + `Changed`).
  - `StickerEffects.ScaleCredits(int points, int percent) : int` = `points * (100 + percent) / 100`(정수 나눗셈, 오버플로는 `long`으로 계산 후 `int.MaxValue`로 자름).
  - `GameManager`: `[SerializeField, FormerlySerializedAs("categoryCharms")] StickerBoard stickerBoard`, `public StickerBoard Stickers`(옛 `CategoryCharms`), `[SerializeField] StickerTuning stickerTuning = new()`, `public StickerTuning StickerTuning`, `public IReadOnlyList<StickerId> StickerStrip`, `public bool StickerPicked`, `public int NextStickerReprintCost`, `public bool CanReprintStickers`(`CanUseShop && printer.CanReprint(Growth.Credits)`), `public bool TryOpenStickerPrinter()`, `public bool TryReprintStickers()`, `public bool TryPickSticker(int index)`, `public event Action StickerPrinterChanged`.
- 연결 지점:
  - `Awake`: `stickerBoard.Configure(stickerTuning)`, `_stickerPrinter = new StickerPrinterState(stickerTuning)`, `PrintResolved` → `stickers.csv` 기록(`RunSeed`, `stickerTuning.ConditionName`, `CurrentDuel`).
  - `ResetGameProgress`: `_shopRandom` 다음 줄에 `_stickerRandom = new System.Random(runRandom.Next())`; `stickerBoard?.Reset()`; `_stickerPrinter.ResetRun()`.
  - 승리 → 상점 진입: `_stickerPrinter.BeginVisit(stickerBoard.Count(StickerEffect.ShopFreeReprint))`. `StartNextLoop`(검사 통과 후): `_stickerPrinter.EndVisit()`.
  - 전략 프로필: `StrategyProfile.Evaluate(_activeYachtPointTypes, yachtPointTypes, stickerTuning)`.
  - 유료 다시 뽑기: `TryReprint`가 성공하고 cost > 0이면 `Growth.TrySpendCredits(cost)`.
  - 고르기: `stickerBoard.Apply(id)`. 최대 리롤 = `startingRerolls + stickerBoard.Count(DiceReroll)`로 다시 계산하고 `RefillRerolls()`.
  - 크레딧: `Growth.AwardCredits(StickerEffects.ScaleCredits(TotalPoint, stickerTuning.creditGainPercent * stickerBoard.Count(StickerEffect.CreditGain)))`.
  - 삭제: `TryPurchaseRerollUpgrade`, `CanPurchaseRerollUpgrade`, `diceShopRerollBonus`, `_diceShopRerollUpgradeUsedThisShop`. `DiceShopPanel`의 리롤 버튼은 숨기고 그 핸들러·새로고침을 지운다(주사위 면 고치기 버튼은 그대로).
  - `YachtPointContainer`: `CategoryCharms` → `Stickers` 구독.
  - 기존 Score Perk 경로(`Growth.ApplyScorePerk`)는 그대로.

- [ ] **Step 1: 실패 테스트 작성** — `ScaleCredits`(40, 0 → 40 / 40, 25 → 50 / 41, 25 → 51 / 40, 50 → 60), `TrySpendCredits`(잔액 10에서 4 → true·6, 7 → false·6 그대로, -1 → false).
- [ ] **Step 2:** 실행 → 실패. **Step 3:** 위 연결 구현. **Step 4:** EditMode 전체 → 통과.
- [ ] **Step 5: 플레이 확인(MCP)** — 활성 씬·`isDirty` 확인 후 플레이 → `execute_code`로 `GameManager.Instance.Stickers != null` 확인(씬 참조가 GUID로 살아 있음), 승리해서 상점으로 들어간 뒤 `TryOpenStickerPrinter` → `TryReprintStickers` ×2(두 번째는 크레딧 차감 확인) → `TryPickSticker(0)` → `StartNextLoop` → `Application.persistentDataPath/PlayLogs/<최신>/stickers.csv`의 줄 3개 확인 → 플레이 종료.
- [ ] **Step 6:** 커밋 `feat: wire the sticker printer, effects and credits into GameManager`.

### Task 8: 2D 임시 화면

**Files:** Modify `Assets/Scripts/UI/Panel/StickerShopPanel.cs`

**Interfaces — Consumes:** Task 7의 `GameManager` 스티커 API, Task 1 `StickerText.Describe`.

- [ ] **Step 1:** `OnEnter`에서 `TryOpenStickerPrinter()`를 부르고, 띠 3장을 표시한다. 각 칸: 기존 아틀라스 그림(CategoryFlat → Lucky Star, CategoryMult → Rainbow, AllFlat → Little Devil, 그 외 Common → Four-leaf Clover), `StickerText.Describe` 문구, "고르기" 버튼. 아래: "다시 뽑기 (무료)" 또는 "다시 뽑기 (크레딧 n)"(`CanReprintStickers`가 아니면 비활성), "크레딧 n" 표시, 고른 뒤에는 "골랐습니다: …"와 모든 고르기·다시 뽑기 비활성, "돌아가기"(패널만 닫음, 띠 유지). `StickerPrinterChanged`·`Growth.Changed`에 새로고침을 구독·해제한다. 확률·전략·Pity 문구는 넣지 않는다.
- [ ] **Step 2:** EditMode 전체 → 통과.
- [ ] **Step 3: 플레이 확인(MCP)** — 상점 → 스티커 패널: 첫 띠 → 돌아가기 → 다시 열기(같은 띠) → 무료 다시 뽑기 → 유료 다시 뽑기(크레딧 감소) → 고르기 → 다음 대결에서 고른 족보 칸의 점수 미리보기에 보너스 반영. 스크린샷 `docs/thesis-screenshots/stickers/01_printer_first.png`, `02_printer_paid_reprint.png`, `03_picked.png`, `04_score_preview_bonus.png`.
- [ ] **Step 4:** 커밋 `feat: show the sticker printer rules in the interim 2D panel` (스크린샷 포함).

### Task 9: 몬테카를로 곡선

**Files:** Create `Assets/Scripts/Stickers/StickerHitCurve.cs` · Test `Assets/Tests/Editor/StickerHitCurveTests.cs` · Output `docs/thesis/data/sticker_hit_curves.csv`

**Interfaces:**
- Consumes: Task 3·4·5.
- Produces: `public static class StickerHitCurve` — `double[] Compute(StrategyProfile profile, int startPity, StickerTuning t, int maxPrints, int trials, int seed)`(결과 `[k-1]` = 한 방문에서 k번째 인쇄까지 Top 등급이 한 장이라도 나온 비율, 누적). 한 시행 = 새 `StickerPrinterState`에 p = `startPity`로 방문을 열고, Top이 나올 때까지 크레딧 제한 없이 다시 뽑기. `void WriteCsv(TextWriter w, IEnumerable<(string scorecard, string condition, int startPity, double[] curve)> rows)` — 헤더 `scorecard,condition,start_pity,k,hit_rate`. (`startPity`를 넣을 수 있게 `StickerPrinterState`에 `internal void SetPityForTest(int)` 또는 생성자 선택 인자를 둔다.)

- [ ] **Step 1: 실패 테스트 작성** (점수표 FOURKIND·YACHT = Task 3 `PencilTwoSlots`, trials 20000, seed 12345)
  - `None_FirstPrint_MatchesAnalytic`: `modules = None`, k=1 → 1 − C(24,3)/C(28,3) = 0.3822 ± 0.015.
  - `Curves_AreNonDecreasing`(모든 조건).
  - `All_BeatsNone_FromSecondPrint`: k = 2..10에서 all > none.
  - `Pity_StartPityRaisesFirstPrint`: pity 조건, k=1에서 startPity 4 > startPity 0.
- [ ] **Step 2:** 실행 → 실패. **Step 3:** 구현. **Step 4:** 실행 → 통과.
- [ ] **Step 5:** MCP `execute_code`로 CSV 생성: 점수표 3개(FOURKIND·YACHT = ONES→FOURKIND·TWOS→YACHT, 스트레이트 = ONES→SSTRAIGHT·TWOS→LSTRAIGHT, 숫자 6 몰기 = ONES→SIXES) × 조건 5개(none, strategy, pity, reject, all) × startPity {0, 2, 4} × k 1..10, trials 20000, seed 12345 → `docs/thesis/data/sticker_hit_curves.csv`. 파일을 열어 행 수 450 + 헤더를 확인한다.
- [ ] **Step 6:** EditMode 전체 → 통과, 기준선 + 새 테스트 수 기록. 커밋 `feat: add sticker hit-rate Monte Carlo and thesis data`.

## 끝난 뒤

- 논문 원고(초록, §4.4.4, Pity 도식)는 사용자 허락을 받은 뒤 별도로 고친다.
- `superpowers:finishing-a-development-branch`로 병합 여부를 사용자와 정한다.
