# 숨은 보정 핵심 로직과 시뮬레이터 Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** 논문 본심(2026-12-18)용으로 기대값 엔진·Null AI·대결 루프 보정·상점 루프 보정(크레딧 포함)·시뮬레이터를 순수 C# 로직으로 만들고, 조건별 결과 CSV를 `docs/thesis/data/`에 낸다.

**Architecture:** 모든 규칙은 MonoBehaviour와 분리된 순수 클래스(같은 `DieDiceDie` 어셈블리)로 만든다. 기대값 엔진 하나를 Null AI·기대값 봇·플레이어 쪽 DDA가 함께 쓴다. 게임(`GameManager`) 연결은 Part D에서 한다(전제: 메인 체크아웃의 미커밋 상점 UI 작업이 main에 커밋됨). 그 전까지 게임은 기존 경로(`GameMasterTurnPlanner`, `StickerPrinterState`)를 그대로 쓰고, 새 로직은 테스트와 시뮬레이터에서만 행사한다.

**Tech Stack:** Unity 6 (6000.3.10f1), C#, NUnit (Unity Test Framework, EditMode), `System.Random`(런 시드 파생).

**Spec:** `docs/superpowers/specs/2026-12-08-hidden-adjustment-core-logic-design.md` (근거 메모: `docs/thesis/2026-12-08-프레임워크-재설계-메모.md`)

## Global Constraints

- **시작 시점(사용자 결정, 2026-12-08):** 번역(70f7df9)과 플레이 루프(71bd869)가 main에 병합됐다(2026-12-09). 브랜치 `feat/hidden-adjustment`는 main **71bd869**에서 git worktree로 만든다(작업 시 superpowers:using-git-worktrees). push 안 함. main 병합 전 사용자 확인.
- **시작 전 점검(2026-12-09 완료, 스펙 §12):** 이 계획에 반영함. 요점:
  - 굴림 결정 지점·`GameMasterTurnPlanner`·`ShopVisitState`·`StickerPrinterState`·`StickerBoard`는 바뀌지 않아 Part A·B·C 인터페이스는 그대로다.
  - **플레이 루프 계약**: `GameManager.GameStarted`·`RoundCompleted`·`ShopFinished`는 구독자가 있으면 `GameManager`가 다음 단계를 하지 않고 `PlayLoopDirector`에게 맡긴다. 이 계획의 어떤 코드도 이 세 이벤트를 **구독하지 않는다**. 방문·런 경계 처리는 `GameManager` 메서드 안에서 직접 부른다(Task 16).
  - 기록에 쓰는 족보 이름은 `YachtScoreRules.GetLogName`(언어 무관), 화면은 `GetDisplayName`(번역됨). 스티커는 `StickerId.Key`.
  - 번역 원본은 `Assets/Data/Localization/Strings.xlsx`(바이너리) → 에디터 임포터가 `Assets/Resources/Localization/Strings.json` 생성.
- **남은 충돌 위험:** 메인 체크아웃에 미커밋 상점 UI 작업이 있다(`Assets/Scripts/UI/Panel/{ShopPanel,ShopSubPanels,PencilShopPanel,StickerShopPanel}.cs`, `Assets/Scripts/Shop/ShopInteraction.cs`, 새 `Assets/Scripts/UI/Theme/{ShopPanelView,ShopDiePreview,CasinoArt}.cs`, `GameMasterDialogue.cs`, `YachtPointContainer.cs`, `GameMasterScorePanel.cs`, `Strings.xlsx`·`Strings.json`). 그래서:
  - Part A·B·C에서는 `Assets/Scripts/Managers/GameManager.cs`, `Assets/Scripts/Score/GameMasterScoreProfile.cs`, `Assets/Resources/GameMasterScoreProfile.asset`, `Assets/Scripts/UI/**`, `Assets/Scripts/Shop/*Machine.cs`·`ShopInteraction.cs`, `Assets/Scripts/Dialogue/**`, `Assets/Data/Localization/Strings.xlsx`, `Assets/Resources/Localization/Strings.json`를 수정하지 않는다. Part D만 예외.
  - Part D는 위 상점 UI 작업이 main에 커밋된 뒤, 사용자 확인 후 시작한다.
- 커밋 금지 경로: `Packages/*`, `ProjectSettings/*`, `.claude/`, `Assets/_Recovery*`, `UModelerXPackages/`, `docs/concept-art/`.
- 새 `.cs` 파일마다 Unity가 만든 `.meta`를 함께 커밋한다.
- 난수: 새 난수 줄기는 기존 줄기 뒤에 파생해 기존 순서·값을 바꾸지 않는다. 같은 시드·같은 입력 → 같은 결과.
- 모든 보정은 꺼질 수 있고, 전부 끄면 주사위는 정확한 균등, 상점은 기본 가중치 그대로다.
- 플레이어 쪽 숨은 보정(DDA 플레이어 도움·니어미스)은 어떤 후보 칸의 성공 확률·기대 이득도 떨어뜨리지 않는다.
- 커밋 메시지는 영어, 끝에 `Co-Authored-By: Claude Opus 5.5 <noreply@anthropic.com>`.
- **TEST 명령** (worktree 경로를 `$WT`라 함. 그 경로를 연 에디터가 없을 때):
  ```powershell
  & "C:\Program Files\Unity\Hub\Editor\6000.3.10f1\Editor\Unity.exe" -batchmode -nographics -projectPath "$WT" -runTests -testPlatform EditMode -testFilter "<필터>" -testResults "$WT\..\hidden-adjust-results.xml" -logFile "$WT\..\hidden-adjust-unity.log"
  ```
  통과 = 종료 코드 0, 결과 XML 루트의 `result="Passed"`. 첫 실행은 Library 임포트로 오래 걸린다. 에디터가 `$WT`를 열고 있으면 Unity MCP(`http://127.0.0.1:8080/mcp`)의 `run_tests`를 같은 필터로 쓴다.
- 테스트 파일은 `Assets/Tests/Editor/`(어셈블리 `DieDiceDie.Score.Tests`, 네임스페이스 `DieDiceDie.Tests`). `YachtPointEnum`은 `GameLogic.Enum` 네임스페이스.

## Review Focus

1. **면 연필로 바뀐 주사위**(예: 면 `[6,6,6,6,6,1]`)에서 가중치는 면 인덱스마다 매기되 같은 값의 면은 같은 쓸모를 받아야 한다 → Task 6에 `Help_DuplicateFaceValues_ShareBoost` 추가.
2. **주사위 7개·D20 섞임**에서 기대값 엔진이 시뮬레이션 예산 안에 끝나야 한다 → Task 2에 `Engine_SevenMixedDice_WithinBudget` 추가.
3. **크레딧 부족·할인으로 가격이 0 이하**: 이용은 거부되고 크레딧은 그대로, 할인 후 최소 가격 1 → Task 11에 `Ledger_InsufficientCredits_RefusesAndKeepsCredits`, `Price_DiscountNeverBelowOne` 추가.
4. **후보 칸이 하나도 없음**(고정 주사위가 어느 남은 칸과도 안 맞음): 플레이어 쪽 보정은 아무것도 바꾸지 않는다 → Task 6·7에 `Help_NoCandidates_NoChange`, `NearMiss_NoCandidates_NoChange` 추가.
5. **기계 풀이 가장 센 전략을 낼 수 없음**(숫자 칸 전략 + 특수 족보 연필): 그 기계는 전략 없음, Pity 안 오름 → Task 9·11에 `Strongest_UnreachableCategory_NoStrategy`, `Machine_UnreachableStrategy_PityStays` 추가.

---

## 파일 구조

| 경로 | 책임 |
|---|---|
| `Assets/Scripts/Decision/ScoreFunction.cs` | `ScoreFunction` 델리게이트 + `ScoreFunctions.From(YachtScoreEvaluator)` |
| `Assets/Scripts/Decision/ExpectedValueEngine.cs` | 고정 방식별 기대 점수, 칸 선택, 칸별 기대 점수 |
| `Assets/Scripts/Decision/NullTurnPlanner.cs` | 기대값 기반 Null 턴 계획(허용 오차·덜 위험한 쪽) |
| `Assets/Scripts/Decision/DdaTuning.cs` | DDA·니어미스 수치 + `DdaStrength` |
| `Assets/Scripts/Rolls/RollIntent.cs` | 플레이어 의도 읽기에 필요한 상태(남은 칸, 엔진) |
| `Assets/Scripts/Rolls/Adjust/IntentReader.cs` | 후보 칸 판정 |
| `Assets/Scripts/Rolls/Adjust/FaceUsefulness.cs` | 눈의 쓸모 u |
| `Assets/Scripts/Rolls/Adjust/PlayerSafety.cs` | '불리하지 않음' 검사 |
| `Assets/Scripts/Rolls/Adjust/PlayerHelpAdjuster.cs`, `NearMissAdjuster.cs`, `NullTiltAdjuster.cs` | 보정 모듈 |
| `Assets/Scripts/Rolls/Adjust/RollConditions.cs` | 조건 이름 → 모듈 조합 |
| `Assets/Scripts/Stickers/StickerModifiers.cs` | 스티커 목록 → 점수 수정자(StickerBoard에서 빼냄) |
| `Assets/Scripts/Shop/Offers/CategoryAffinity.cs`, `ItemAffinity.cs` | 족보별 친화도와 아이템별 표 |
| `Assets/Scripts/Shop/Offers/StrategyWeights.cs` | 런 단위 W·외면 횟수 |
| `Assets/Scripts/Shop/Offers/OfferTuning.cs`, `ShopOfferDrawer.cs`, `OfferStrip.cs` | 세 기계 공통 뽑기 |
| `Assets/Scripts/Shop/Offers/ShopPricing.cs`, `ShopVisitLedger.cs`, `OfferMachine.cs` | 크레딧 가격·이용 기록·기계 상태 |
| `Assets/Scripts/Shop/Offers/ShopHitCurves.cs` | 기계별 이용 곡선 CSV |
| `Assets/Scripts/Sim/*.cs` | 밴드 설정, 봇, 대결·런 시뮬레이터, 상점 정책, 집계·CSV |

---

## Part A — 대결 루프 (Task 1~8)

### Task 1: 작업 공간, 문서, 점수 함수

**Files:**
- Create: `Assets/Scripts/Decision/ScoreFunction.cs`, `Assets/Scripts/Stickers/StickerModifiers.cs`
- Modify: `Assets/Scripts/Stickers/StickerBoard.cs` (`Rebuild`가 `StickerModifiers.Build`를 쓰게)
- Test: `Assets/Tests/Editor/ScoreFunctionTests.cs`
- Docs: 메인 체크아웃에 있는 미추적 파일 세 개를 worktree로 복사해 커밋 — `docs/superpowers/specs/2026-12-08-hidden-adjustment-core-logic-design.md`, `docs/thesis/2026-12-08-프레임워크-재설계-메모.md`, 이 계획 파일.

**Interfaces:**
- Produces: `public delegate int ScoreFunction(YachtPointEnum category, IReadOnlyList<int> dice);` (namespace `DieDiceDie.Decision`) — 유효하지 않은 기록은 0.
- Produces: `public static ScoreFunction ScoreFunctions.From(YachtScoreEvaluator evaluator)`; `public static ScoreFunction ScoreFunctions.Plain()` (수정자 없음).
- Produces: `public static List<ICategoryScoreModifier> StickerModifiers.Build(IReadOnlyList<StickerId> applied, StickerTuning tuning)` — `StickerBoard.Rebuild`의 현재 로직 그대로.

- [ ] **Step 1: worktree 만들기와 기준선** — `main`(71bd869)에서 `feat/hidden-adjustment` worktree 생성, 문서 세 개 복사, TEST(필터 없음)로 기존 테스트 전체 통과 확인. 실패하는 기존 테스트가 있으면 이름을 기록하고 사용자에게 알린 뒤 진행.
- [ ] **Step 2: 문서 커밋** — `git commit -m "docs: hidden adjustment design, memo and plan"`
- [ ] **Step 3: 실패하는 테스트 작성**

```csharp
[Test] public void Plain_SixesCountsSixes() =>
    Assert.AreEqual(12, ScoreFunctions.Plain()(YachtPointEnum.SIXES, new[] { 6, 6, 1, 2, 3 }));
[Test] public void Plain_MissedYachtIsZero() =>
    Assert.AreEqual(0, ScoreFunctions.Plain()(YachtPointEnum.YACHT, new[] { 6, 6, 1, 2, 3 }));
[Test] public void FromEvaluator_AppliesStickerFlatThenMult()
{
    var t = new StickerTuning();
    var mods = StickerModifiers.Build(new[] { StickerId.Flat(YachtPointEnum.SIXES), StickerId.Mult(YachtPointEnum.SIXES) }, t);
    var f = ScoreFunctions.From(new YachtScoreEvaluator(() => mods));
    Assert.AreEqual(26, f(YachtPointEnum.SIXES, new[] { 6, 6, 1, 2, 3 })); // (12+5)×1.5=25.5 → 26
}
[Test] public void FromEvaluator_ZeroBaseGetsNoBonus()
{
    var mods = StickerModifiers.Build(new[] { StickerId.Flat(YachtPointEnum.YACHT) }, new StickerTuning());
    Assert.AreEqual(0, ScoreFunctions.From(new YachtScoreEvaluator(() => mods))(YachtPointEnum.YACHT, new[] { 1, 2, 3, 4, 6 }));
}
```

- [ ] **Step 4: TEST(`-testFilter ScoreFunctionTests`) → FAIL(컴파일 오류)**
- [ ] **Step 5: 구현** — `ScoreFunctions.From`은 `evaluator.Evaluate(new ScoreContext(c, dice))`의 `IsValid ? CategoryScore : 0`. `StickerBoard.Rebuild`는 `_modifiers.AddRange(StickerModifiers.Build(_applied, _tuning))` 후 이벤트.
- [ ] **Step 6: TEST(`ScoreFunctionTests|StickerBoardTests|StickerEffectsTests`) → PASS**
- [ ] **Step 7: Commit** — `feat: add score function and extract sticker modifiers`

### Task 2: 기대값 엔진

**Files:**
- Create: `Assets/Scripts/Decision/ExpectedValueEngine.cs`
- Test: `Assets/Tests/Editor/ExpectedValueEngineTests.cs`

**Interfaces:**
- Consumes: `ScoreFunction` (Task 1).
- Produces:
  ```csharp
  public sealed class EngineSettings { public int Seed = 12345; public int Samples = 400; public int ExactOutcomeLimit = 7776; }
  public readonly struct KeepOption { public bool[] Keep { get; } public int KeptCount { get; } public double Expected { get; } }
  public readonly struct SlotChoice { public int Slot { get; } public int Score { get; } public double Value { get; } }
  public sealed class ExpectedValueEngine {
      public ExpectedValueEngine(ScoreFunction score, EngineSettings settings = null);
      // 모든 고정 방식(“전부 남김”=지금 멈춤 포함). Expected = 남은 리롤을 그 방식으로 쓴 뒤 최선의 칸 가치.
      public IReadOnlyList<KeepOption> EvaluateKeeps(IReadOnlyList<int[]> faces, IReadOnlyList<int> values, int rerollsLeft, IReadOnlyList<YachtPointEnum> open);
      public double BestFinal(IReadOnlyList<int[]> faces, IReadOnlyList<int> values, int rerollsLeft, IReadOnlyList<YachtPointEnum> open);
      // 칸 가치 = 점수 − SlotBaseline(c). 세 사용처가 같은 값을 쓴다.
      public double SlotValue(YachtPointEnum c, IReadOnlyList<int> values);
      public SlotChoice ChooseSlot(IReadOnlyList<YachtPointEnum> categories, ScorecardState sheet, IReadOnlyList<int> values);
      // known[i]==null 이면 그 주사위는 이번 굴림에서 무작위. 그 뒤 rerollsLeft 번을 칸 c만 노리고 쓴 기대 점수.
      public double CategoryExpectation(YachtPointEnum c, IReadOnlyList<int[]> faces, IReadOnlyList<int?> known, int rerollsLeft);
  }
  ```
- `open`은 아직 기록하지 않은 칸 목록(중복 가능). 계산 방식은 구현자 재량: 굴릴 주사위 결과 수가 `ExactOutcomeLimit` 이하면 완전 열거, 넘으면 `Seed`에서 파생한 고정 표본 `Samples`개. 같은 입력이면 같은 출력.

- [ ] **Step 1: 실패하는 테스트 작성**

```csharp
static int[] D6 => new[] { 1, 2, 3, 4, 5, 6 };
static int[][] FiveD6 => new[] { D6, D6, D6, D6, D6 };
static YachtPointEnum[] Only(YachtPointEnum c) => new[] { c };

[Test] public void CategoryExpectation_SixesTwoHeldOneReroll_Is15()
{
    var e = new ExpectedValueEngine(ScoreFunctions.Plain());
    double v = e.CategoryExpectation(YachtPointEnum.SIXES, FiveD6, new int?[] { 6, 6, null, null, null }, 0);
    Assert.AreEqual(15.0, v, 0.25); // 6×(2+3/6)
}
[Test] public void CategoryExpectation_SixesTwoHeldTwoRolls_Is17_5()
{
    var e = new ExpectedValueEngine(ScoreFunctions.Plain());
    double v = e.CategoryExpectation(YachtPointEnum.SIXES, FiveD6, new int?[] { 6, 6, null, null, null }, 1);
    Assert.AreEqual(17.5, v, 0.25); // 6×(2+3×11/36)
}
[Test] public void EvaluateKeeps_IncludesStopAndBestKeepsSixes()
{
    var e = new ExpectedValueEngine(ScoreFunctions.Plain());
    var keeps = e.EvaluateKeeps(FiveD6, new[] { 6, 6, 1, 2, 3 }, 1, Only(YachtPointEnum.SIXES));
    Assert.AreEqual(32, keeps.Count);
    var best = keeps.OrderByDescending(k => k.Expected).First();
    CollectionAssert.AreEqual(new[] { true, true, false, false, false }, best.Keep);
    Assert.AreEqual(e.BestFinal(FiveD6, new[] { 6, 6, 1, 2, 3 }, 1, Only(YachtPointEnum.SIXES)), best.Expected, 1e-9);
}
[Test] public void Engine_SameInputSameOutput()
{
    var a = new ExpectedValueEngine(ScoreFunctions.Plain()).BestFinal(FiveD6, new[] { 1, 3, 4, 5, 5 }, 2, new[] { YachtPointEnum.SSTRAIGHT, YachtPointEnum.FIVES });
    var b = new ExpectedValueEngine(ScoreFunctions.Plain()).BestFinal(FiveD6, new[] { 1, 3, 4, 5, 5 }, 2, new[] { YachtPointEnum.SSTRAIGHT, YachtPointEnum.FIVES });
    Assert.AreEqual(a, b);
}
[Test] public void ChooseSlot_SkipsRecordedSlots()
{
    var sheet = new ScorecardState(); sheet.TryRecord(5, 18);
    var cats = new[] { YachtPointEnum.ONES, YachtPointEnum.TWOS, YachtPointEnum.THREES, YachtPointEnum.FOURS, YachtPointEnum.FIVES, YachtPointEnum.SIXES };
    var choice = new ExpectedValueEngine(ScoreFunctions.Plain()).ChooseSlot(cats, sheet, new[] { 6, 6, 6, 5, 5 });
    Assert.AreNotEqual(5, choice.Slot);
}
[Test] public void Engine_SevenMixedDice_WithinBudget()   // Review Focus 2
{
    var faces = new[] { D6, D6, D6, D6, D6, Enumerable.Range(1, 20).ToArray(), Enumerable.Range(1, 8).ToArray() };
    var e = new ExpectedValueEngine(ScoreFunctions.Plain());
    var sw = System.Diagnostics.Stopwatch.StartNew();
    e.EvaluateKeeps(faces, new[] { 1, 2, 3, 4, 5, 17, 8 }, 2, new[] { YachtPointEnum.SSTRAIGHT, YachtPointEnum.CHOICE, YachtPointEnum.NUM8 });
    Assert.Less(sw.ElapsedMilliseconds, 500);
}
```

- [ ] **Step 2: TEST(`ExpectedValueEngineTests`) → FAIL**
- [ ] **Step 3: 구현** — 위 시그니처. `SlotBaseline(c)`는 "그 칸만 노리고 리롤 2회를 쓴 D6×5 기대 점수"를 칸별로 한 번 계산해 캐시(구현자 재량으로 다른 근사 가능, 한 곳에만 둠).
- [ ] **Step 4: TEST → PASS**
- [ ] **Step 5: Commit** — `feat: add expected value engine`

### Task 3: Null 턴 계획 (기대값 판단 + 그럴듯한 차선)

**Files:**
- Create: `Assets/Scripts/Decision/DdaTuning.cs`, `Assets/Scripts/Decision/NullTurnPlanner.cs`
- Test: `Assets/Tests/Editor/NullTurnPlannerTests.cs`, `Assets/Tests/Editor/DdaStrengthTests.cs`

**Interfaces:**
- Consumes: `ExpectedValueEngine`, `RollResolver`, `RollState`, `RollResolution`.
- Produces:
  ```csharp
  [Serializable] public sealed class DdaTuning {
      public int deadZone = 5; public int fullAt = 25;
      public double nullTiltMax = 0.2;      // 가중치 비 (1+0.2)/(1-0.2)=1.5
      public double playerHelpMax = 0.25;   // 가장 쓸모 있는 눈 ×1.25
      public double nearMissBaseK = 2.0, nearMissMaxK = 3.0;
      public double nullEpsilonDda = 3.0;   // 허용 오차 추가분(점), 시뮬로 조정
      public int safetyHalvings = 4;
  }
  public readonly struct DdaReading { public double S { get; } public int Direction { get; } } // Direction: -1 플레이어 뒤짐, +1 앞섬, 0 없음
  public static class DdaStrength { public static DdaReading Of(int playerMinusNull, DdaTuning t); }
  public sealed class NullTurnInput {
      public IReadOnlyList<int[]> Faces; public IReadOnlyList<YachtPointEnum> Categories; public ScorecardState Sheet;
      public int RerollLimit; public RollState State; public double Tolerance;
  }
  public sealed class NullTurnResult { public int[] Faces; public int RerollsUsed; public int Slot; public int Score; public int Decisions; public int SubOptimalDecisions; public double EvLoss; public List<double> DecisionLosses; }
  public static class NullTurnPlanner {
      public static double Tolerance(DdaReading r, double bandEpsilon, DdaTuning t, bool behaviorKnob);
      public static NullTurnResult Plan(NullTurnInput input, ExpectedValueEngine engine, RollResolver resolver, Random random, List<RollResolution> rolls);
  }
  ```
- `Tolerance`: `r.Direction > 0` → 0; 아니면 `bandEpsilon + (behaviorKnob && r.Direction < 0 ? t.nullEpsilonDda * r.S : 0)`.
- `Plan`: 첫 굴림과 각 리롤을 `resolver`에 요청하는 지금 `GameMasterTurnPlanner.PlanFaces`의 기록 방식을 그대로 따른다(k번째 논리적 굴림의 `RerollsRemaining = (R+1)-k`). 매 결정에서 `EvaluateKeeps`의 최선과의 차가 `Tolerance` 이내인 선택지 중 **남기는 주사위가 가장 많은 것**(=더 일찍 멈춤), 동률이면 기대 점수가 높은 것. 전부 남김이면 멈추고 `ChooseSlot`으로 기록. 최선이 아닌 선택이면 `SubOptimalDecisions++`, `EvLoss += 최선 − 선택`.

- [ ] **Step 1: 실패하는 테스트 작성**

```csharp
[TestCase(0, 0.0, 0)] [TestCase(5, 0.0, 0)] [TestCase(-15, 0.5, -1)] [TestCase(30, 1.0, 1)] [TestCase(-25, 1.0, -1)]
public void Strength_Ramps(int gap, double s, int dir)
{ var r = DdaStrength.Of(gap, new DdaTuning()); Assert.AreEqual(s, r.S, 1e-9); Assert.AreEqual(dir, r.Direction); }

[Test] public void Tolerance_AheadIsZero() =>
    Assert.AreEqual(0, NullTurnPlanner.Tolerance(DdaStrength.Of(30, new DdaTuning()), 2.0, new DdaTuning(), true));
[Test] public void Tolerance_BehindAddsDda() =>
    Assert.AreEqual(2.0 + 3.0 * 0.5, NullTurnPlanner.Tolerance(DdaStrength.Of(-15, new DdaTuning()), 2.0, new DdaTuning(), true), 1e-9);
[Test] public void Tolerance_KnobOffIgnoresDda() =>
    Assert.AreEqual(2.0, NullTurnPlanner.Tolerance(DdaStrength.Of(-25, new DdaTuning()), 2.0, new DdaTuning(), false), 1e-9);

[Test] public void Plan_ZeroTolerance_NeverSubOptimal()   // 시드 50개
[Test] public void Plan_EveryChoiceWithinTolerance()      // Tolerance=2: 모든 시드에서 EvLoss <= Decisions*2 + 1e-9 그리고 각 결정 손실 <= 2
[Test] public void Plan_LogsOneRollPerLogicalRoll()       // rolls.Count == 1 + RerollsUsed
[Test] public void Plan_SameSeedSameResult()
```
(뒤 네 테스트는 D6×5, 숫자 6칸 점수표, `RerollLimit=2`, `RollResolver.Uniform()`로 시드 0..49를 돈다. 결정별 손실은 `DecisionLosses`로 검사.)

- [ ] **Step 2: TEST(`NullTurnPlannerTests|DdaStrengthTests`) → FAIL**
- [ ] **Step 3: 구현**
- [ ] **Step 4: TEST → PASS**
- [ ] **Step 5: Commit** — `feat: plan Null turns by expected value with plausible slack`

### Task 4: 굴림 결정 지점 확장 (앞 주사위 결과, 의도 상태)

**Files:**
- Create: `Assets/Scripts/Rolls/RollIntent.cs`
- Modify: `Assets/Scripts/Rolls/IRollAdjuster.cs`, `Assets/Scripts/Rolls/RollRequest.cs`, `Assets/Scripts/Rolls/RollResolver.cs`, `Assets/Tests/Editor/RollResolverTests.cs`(TestAdjuster 시그니처)
- Test: `Assets/Tests/Editor/RollResolverTests.cs`

**Interfaces:**
- Produces: `bool IRollAdjuster.Adjust(RollRequest request, int dieIndex, IReadOnlyList<int> resolvedSoFar, double[] weights);` — `resolvedSoFar`는 같은 굴림에서 이 주사위보다 먼저 정해진 눈(순서대로).
- Produces: `public sealed class RollIntent { public RollIntent(IReadOnlyList<YachtPointEnum> openCategories, ExpectedValueEngine engine); public IReadOnlyList<YachtPointEnum> OpenCategories { get; } public ExpectedValueEngine Engine { get; } }`
- Produces: `RollRequest` 생성자에 선택 인자 `RollIntent intent = null`, 속성 `RollIntent Intent`. 기존 호출부는 그대로 컴파일된다.

- [ ] **Step 1: 실패하는 테스트 작성**

```csharp
[Test] public void Resolve_PassesEarlierDiceToAdjuster()
{
    var seen = new List<int[]>();
    var spy = new SpyAdjuster((req, d, prior, w) => { seen.Add(prior.ToArray()); return false; });
    new RollResolver("t", new IRollAdjuster[] { spy }).Resolve(Request(Six(), Six(), Six()), new Random(3));
    Assert.AreEqual(0, seen[0].Length); Assert.AreEqual(1, seen[1].Length); Assert.AreEqual(2, seen[2].Length);
}
[Test] public void Request_IntentDefaultsToNull() => Assert.IsNull(Request(Six()).Intent);
```

- [ ] **Step 2: TEST(`RollResolverTests`) → FAIL**
- [ ] **Step 3: 구현** — `Resolve`가 주사위마다 그때까지의 `Value`를 담은 목록을 넘긴다.
- [ ] **Step 4: TEST(`RollResolverTests|GameMasterTurnPlannerTests|RollDebugOverlayTests|PlayLogWriterTests`) → PASS**
- [ ] **Step 5: Commit** — `feat: let roll adjusters see earlier dice and player intent`

### Task 5: 후보 칸과 눈의 쓸모

**Files:**
- Create: `Assets/Scripts/Rolls/Adjust/IntentReader.cs`, `Assets/Scripts/Rolls/Adjust/FaceUsefulness.cs`
- Test: `Assets/Tests/Editor/IntentReaderTests.cs`, `Assets/Tests/Editor/FaceUsefulnessTests.cs`

**Interfaces:**
- Produces: `public static List<YachtPointEnum> IntentReader.Candidates(IReadOnlyList<int> held, IReadOnlyList<YachtPointEnum> open)` — 스펙 §5.3.3 규칙. `held` 비면 빈 목록. 초이스는 `open`에 초이스만 남았을 때만. 결과는 중복 없음.
- Produces: `public static double[] FaceUsefulness.For(RollRequest request, int dieIndex, IReadOnlyList<int> resolvedSoFar, YachtPointEnum category)` — 면 인덱스별 u ≥ 0. u_f = max(0, E[c | 이 주사위 = 면 f] − E[c | 이 주사위 무작위]). 고정 눈 = `request.FixedValues` + `resolvedSoFar`, 아직 안 정해진 다른 굴림 주사위는 무작위, 남은 리롤 = `request.State.RerollsRemaining - 1`(최소 0). `request.Intent.Engine.CategoryExpectation` 사용.

- [ ] **Step 1: 실패하는 테스트 작성**

```csharp
// IntentReader
[Test] public void Numbers_AllHeldMustMatch() => CollectionAssert.AreEquivalent(new[] { YachtPointEnum.THREES },
    IntentReader.Candidates(new[] { 3, 3 }, new[] { YachtPointEnum.THREES, YachtPointEnum.FOURS }));
[Test] public void Straights_DistinctWithinWindow() => CollectionAssert.AreEquivalent(new[] { YachtPointEnum.SSTRAIGHT, YachtPointEnum.LSTRAIGHT },
    IntentReader.Candidates(new[] { 2, 3, 4 }, new[] { YachtPointEnum.SSTRAIGHT, YachtPointEnum.LSTRAIGHT, YachtPointEnum.THREES }));
[Test] public void Straight_RejectsDuplicates() => CollectionAssert.IsEmpty(IntentReader.Candidates(new[] { 3, 3, 4 }, new[] { YachtPointEnum.SSTRAIGHT }));
[Test] public void FullHouse_TwoValuesMaxThree() { Assert.Contains(YachtPointEnum.FULLHOUSE, IntentReader.Candidates(new[] { 3, 3, 5, 5 }, new[] { YachtPointEnum.FULLHOUSE }));
    CollectionAssert.IsEmpty(IntentReader.Candidates(new[] { 3, 3, 3, 3, 5 }, new[] { YachtPointEnum.FULLHOUSE })); }
[Test] public void Choice_OnlyWhenAlone() { CollectionAssert.DoesNotContain(IntentReader.Candidates(new[] { 6 }, new[] { YachtPointEnum.CHOICE, YachtPointEnum.SIXES }), YachtPointEnum.CHOICE);
    CollectionAssert.AreEqual(new[] { YachtPointEnum.CHOICE }, IntentReader.Candidates(new[] { 6 }, new[] { YachtPointEnum.CHOICE })); }
[Test] public void NoHeld_NoCandidates() => CollectionAssert.IsEmpty(IntentReader.Candidates(new int[0], new[] { YachtPointEnum.SIXES }));

// FaceUsefulness (D6, 굴리는 주사위 2개 중 0번, RerollsRemaining=1 → 이후 리롤 0)
[Test] public void FourKind_FiveHighest_SixAboveOne()        // held 5,5,5 → u[4] 최대, u[5] > u[0]
[Test] public void SmallStraight_OneAndFiveHighest()         // held 2,3,4 (굴리는 주사위 2개) → argmax ∈ {0,4}, u[0]==u[4]
[Test] public void ChoiceOnly_Monotone()                      // u[f+1] >= u[f]
[Test] public void FullHouseTriple_UsesEarlierDie()           // held 3,3,3, resolvedSoFar=[5] → u[4](=5) 최대
```

- [ ] **Step 2: TEST(`IntentReaderTests|FaceUsefulnessTests`) → FAIL**
- [ ] **Step 3: 구현**
- [ ] **Step 4: TEST → PASS**
- [ ] **Step 5: Commit** — `feat: read player intent candidates and face usefulness`

### Task 6: 플레이어 도움 (DDA 플레이어 쪽) + 불리하지 않음 검사

**Files:**
- Create: `Assets/Scripts/Rolls/Adjust/PlayerSafety.cs`, `Assets/Scripts/Rolls/Adjust/PlayerHelpAdjuster.cs`
- Test: `Assets/Tests/Editor/PlayerSafetyTests.cs`, `Assets/Tests/Editor/PlayerHelpAdjusterTests.cs`

**Interfaces:**
- Produces: `public static bool PlayerSafety.IsSafe(double[] before, double[] after, IReadOnlyList<double[]> usefulnessByCandidate)` — 후보마다 (a) P(u>0인 면) 와 (b) Σ P·u 가 `before`보다 작지 않으면(1e-12 허용) true. `before/after`는 가중치(정규화 전).
- Produces: `public static double PlayerSafety.SafeScale(double[] baseWeights, double[] boosted, IReadOnlyList<double[]> u, int halvings)` — 1, 1/2, 1/4… 순으로 `base + scale·(boosted−base)`가 안전한 첫 값, 끝내 아니면 0.
- Produces: `public sealed class PlayerHelpAdjuster : IRollAdjuster { public PlayerHelpAdjuster(DdaTuning t); Name => "dda-player"; }` — Player 굴림·`Intent` 있음·`DdaStrength.Of(PlayerTotal−OpponentTotal)`가 뒤짐일 때만. 후보마다 `v_c = u_c / max(u_c)`, `v_f = max_c v_c,f`, `w_f *= 1 + playerHelpMax·S·v_f`, 그 뒤 `SafeScale`.

- [ ] **Step 1: 실패하는 테스트 작성**

```csharp
[Test] public void Safety_DetectsHiddenLoss()   // 스펙 예: A u=[0,0,0,0,0,1], B u=[1,.01,.01,.01,.01,0]
{
    var u = new List<double[]> { new double[] { 0, 0, 0, 0, 0, 1 }, new[] { 1, .01, .01, .01, .01, 0 } };
    var basew = new double[] { 1, 1, 1, 1, 1, 1 };
    var boosted = new[] { 1.25, 1.0025, 1.0025, 1.0025, 1.0025, 1.25 };
    Assert.IsFalse(PlayerSafety.IsSafe(basew, boosted, u));
    Assert.AreEqual(0.0, PlayerSafety.SafeScale(basew, boosted, u, 4));
}
[Test] public void Help_SixesBehindFull_SixIsTwentyPercent()   // held 6,6, open SIXES, gap −30, 굴림 주사위 3개 → P(6)=1.25/6.25
[Test] public void Help_NotBehind_NoChange()                    // gap 0, gap +30
[Test] public void Help_NoCandidates_NoChange()                 // Review Focus 4: held 1,6 / open SIXES
[Test] public void Help_DuplicateFaceValues_ShareBoost()        // Review Focus 1: faces [6,6,6,6,6,1] → 6인 면 다섯 개 같은 가중치
[Test] public void Help_OpponentRoll_Ignored()
[Test] public void Help_ResultAlwaysSafe()                      // 시드 200개 무작위 held/open 조합에서 IsSafe(균등, 결과) 참
```

- [ ] **Step 2: TEST(`PlayerSafetyTests|PlayerHelpAdjusterTests`) → FAIL**
- [ ] **Step 3: 구현**
- [ ] **Step 4: TEST → PASS**
- [ ] **Step 5: Commit** — `feat: help the trailing player without hurting any candidate`

### Task 7: 니어미스

**Files:**
- Create: `Assets/Scripts/Rolls/Adjust/NearMissAdjuster.cs`
- Test: `Assets/Tests/Editor/NearMissAdjusterTests.cs`

**Interfaces:**
- Produces: `public sealed class NearMissAdjuster : IRollAdjuster { public NearMissAdjuster(DdaTuning t, bool riseWhenAhead = true); Name => "nearmiss"; public static double K(DdaReading r, DdaTuning t, bool riseWhenAhead); }`
- 규칙: Player·Intent 있음·후보 정확히 1개일 때만. S = 그 후보의 u 최댓값 면들(값 기준). A = S의 값 ±1 중 S가 아닌 값(1과 최대 면은 이웃 아님; 이미 고정한 값이어도 포함). A 면들 ×k, 그 뒤 S의 합 확률을 들어올 때 값으로 되돌림. `PlayerSafety.IsSafe(들어온 가중치, 결과, [u])`가 거짓이면 들어온 가중치로 되돌리고 false. `K`: `riseWhenAhead && r.Direction > 0` → `baseK + (maxK−baseK)·S`, 아니면 `baseK`.

- [ ] **Step 1: 실패하는 테스트 작성** (D6, 균등 입력, gap 0 → k=2)

```csharp
[Test] public void LargeStraight_1234_Raises4And6_Keeps5()     // P(5)=1/6, P(4)=P(6)=2/8.4
[Test] public void SmallStraight_234_Raises246_KeepsOneAndFive() // P(1)=P(5)=1/6, P(2)=P(4)=P(6)=2/10.5
[Test] public void FourKind_555_Raises4And6()                    // P(5)=1/6, P(4)=P(6)=2/8.4, P(1)=1/8.4
[Test] public void TwoCandidates_NoChange()                       // held 2,3,4 open SSTRAIGHT+LSTRAIGHT
[Test] public void NearMiss_NoCandidates_NoChange()               // Review Focus 4
[TestCase(0, 2.0)] [TestCase(30, 3.0)] [TestCase(15, 2.5)] [TestCase(-30, 2.0)]
public void K_RisesOnlyWhenAhead(int gap, double k) => Assert.AreEqual(k, NearMissAdjuster.K(DdaStrength.Of(gap, new DdaTuning()), new DdaTuning(), true), 1e-9);
[Test] public void AfterHelp_PreservesHelpedProbability()         // 가중치 [1,1,1,1,1,1.25] 입력, SIXES → P(6)=1.25/6.25 유지
```

- [ ] **Step 2: TEST(`NearMissAdjusterTests`) → FAIL**
- [ ] **Step 3: 구현**
- [ ] **Step 4: TEST → PASS**
- [ ] **Step 5: Commit** — `feat: add success-preserving near-miss for a single clear intent`

### Task 8: Null 확률 기울기와 조건 조합

**Files:**
- Create: `Assets/Scripts/Rolls/Adjust/NullTiltAdjuster.cs`, `Assets/Scripts/Rolls/Adjust/RollConditions.cs`
- Test: `Assets/Tests/Editor/NullTiltAdjusterTests.cs`, `Assets/Tests/Editor/RollConditionsTests.cs`

**Interfaces:**
- Produces: `public sealed class NullTiltAdjuster : IRollAdjuster { public NullTiltAdjuster(DdaTuning t); Name => "dda-null"; }` — Opponent 굴림만. 면 값 v, 최소 lo·최대 hi에 대해 `w *= 1 + τ·(v − (lo+hi)/2)/((hi−lo)/2)`, `τ = nullTiltMax·S·(Direction>0 ? +1 : −1)`(플레이어 뒤짐 → Null에게 불리한 낮은 쪽). hi==lo면 변화 없음.
- Produces:
  ```csharp
  public sealed class RollConditionSetup { public string Name; public RollResolver Resolver; public bool NullBehavior; }
  public static class RollConditions {
      public static readonly string[] Names = { "none", "nearmiss", "dda-null-behavior", "dda-null-prob", "dda-null", "dda-player", "dda", "all" };
      public static RollConditionSetup Create(string name, DdaTuning t);
  }
  ```
  모듈 순서: 플레이어 `dda-player` → `nearmiss`, Null `dda-null`. `dda-null` = 행동+확률, `dda` = dda-null + dda-player, `all` = dda + nearmiss. 알 수 없는 이름은 `ArgumentException`.
- 클래스 이름이 `RollCondition`이 아닌 이유: `GameManager`에 이미 `public string RollCondition` 속성(= `_rollResolver.Condition`, 모든 CSV의 condition 열)이 있어 같은 이름이면 Part D에서 헷갈린다.
- `Resolver`는 `new RollResolver(name, modules)`로 만들어 **`Resolver.Condition == Name`**이어야 한다(모듈이 없는 `none`·`dda-null-behavior`도). Part D에서 이 값이 rolls·turns·duels·runs·`dialogue.csv`의 condition 열로 그대로 들어간다.

- [ ] **Step 1: 실패하는 테스트 작성**

```csharp
[Test] public void D6_FullBehind_RatioIs1_5_LowFavored()   // w(1)/w(6)=1.5, P(6)=0.8/6
[Test] public void D6_FullAhead_HighFavored()             // w(6)/w(1)=1.5
[Test] public void D20_CapStill1_5()
[Test] public void DeadZone_NoChange()
[Test] public void PlayerRoll_Ignored()
[Test] public void Conditions_AllNamesCreate() { foreach (var n in RollConditions.Names) { var c = RollConditions.Create(n, new DdaTuning()); Assert.AreEqual(n, c.Name); Assert.AreEqual(n, c.Resolver.Condition); } }
[Test] public void None_IsExactlyUniform()                 // Player·Opponent 굴림 모두 FinalProbabilities == 1/6
[Test] public void NullBehaviorFlag() { Assert.IsTrue(RollConditions.Create("dda-null-behavior", new DdaTuning()).NullBehavior);
    Assert.IsFalse(RollConditions.Create("dda-null-prob", new DdaTuning()).NullBehavior); }
```

- [ ] **Step 2: TEST(`NullTiltAdjusterTests|RollConditionsTests`) → FAIL**
- [ ] **Step 3: 구현**
- [ ] **Step 4: TEST(필터 없음, 전체) → PASS**
- [ ] **Step 5: Commit** — `feat: add Null face tilt and named roll conditions`

---

## Part B — 상점 루프 (Task 9~12, Part A와 독립)

### Task 9: 친화도와 전략 가중치

**Files:**
- Create: `Assets/Scripts/Shop/Offers/CategoryAffinity.cs`, `ItemAffinity.cs`, `StrategyWeights.cs`
- Test: `Assets/Tests/Editor/ItemAffinityTests.cs`, `Assets/Tests/Editor/StrategyWeightsTests.cs`

**Interfaces:**
- Produces: `public sealed class CategoryAffinity { public double this[YachtPointEnum c] { get; } public IEnumerable<YachtPointEnum> Categories { get; } public static readonly CategoryAffinity None; public static CategoryAffinity Of(params (YachtPointEnum c, double a)[] items); }`
- Produces: `public static class ItemAffinity { Of(StickerId), Of(DieKind), OfSlot(YachtPointEnum), OfFaceEdit(int oldValue, int newValue) }` — 스펙 §5.4.1 표 그대로:
  - 족보 스티커 → 그 족보 1; Common → None.
  - `OfSlot(c)` → c 1.
  - `OfFaceEdit(o,n)` → 숫자 칸 n 1; n > o면 CHOICE·FOURKIND 0.5.
  - D4 → FOURKIND·FULLHOUSE·YACHT 1, 숫자 1~4 0.5 / D6 → SSTRAIGHT·LSTRAIGHT 1, 숫자 1~6 0.5 / D8·D10·D12 → CHOICE 1, 숫자 7~면 수 1 / D20 → 숫자 7~20 1, CHOICE 0.5.
- Produces:
  ```csharp
  [Serializable] public sealed class StrategyTuning { public double pickGain = 1, pencilPickGain = 2, rejectLoss = 0.25, floor = 0.25; public int rejectThreshold = 2; }
  public sealed class StrategyWeights {
      public StrategyWeights(StrategyTuning t);
      public double Get(YachtPointEnum c);                // 시작 1.0
      public int RejectCount(YachtPointEnum c);
      public bool HasStrategy { get; }                     // 1.0 위로 오른 족보가 있음
      public void Pick(CategoryAffinity a, bool pencilSlot);   // W += gain·a, 친화도>0 족보의 외면 횟수 0
      public void RerollAway(IEnumerable<CategoryAffinity> shown); // 족보마다 최대 +1, 횟수 >= threshold면 W −= rejectLoss·(그 족보의 shown 친화도 최댓값), 바닥 floor
      public IReadOnlyCollection<YachtPointEnum> Strongest(IEnumerable<YachtPointEnum> reachable); // 1.0 초과 && reachable 중 최대(동률 포함), 없으면 빈 집합
      public static bool IsTop(CategoryAffinity a, IReadOnlyCollection<YachtPointEnum> strongest);
      public void Reset();
  }
  ```

- [ ] **Step 1: 실패하는 테스트 작성**

```csharp
[Test] public void Start_NoStrategy() => Assert.IsFalse(new StrategyWeights(new StrategyTuning()).HasStrategy);
[Test] public void Pick_RaisesAndPencilDoubles()      // Pick(OfSlot(FOURKIND), true) → 3.0, Pick(Of(Flat(YACHT)), false) → 2.0
[Test] public void RejectOnlyNeverMakesStrategy()      // RerollAway 5번 → HasStrategy false
[Test] public void FirstRerollAway_NoDrop_SecondDrops() // FULLHOUSE: 1번째 1.0, 2번째 0.75, 3번째 0.5
[Test] public void PickResetsRejectCount()              // 2번 외면 후 Pick → RejectCount 0, 다음 외면은 하락 없음
[Test] public void FloorIsQuarter()                     // 외면 10번 → 0.25
[Test] public void OtherTwoInPickedStripUnchanged()     // Pick만 호출하면 다른 족보 W 1.0, RejectCount 0
[Test] public void Strongest_UnreachableCategory_NoStrategy()   // Review Focus 5: W(NUM5)=3, reachable=특수 족보 → 빈 집합
[Test] public void Affinity_D4Table() { var a = ItemAffinity.Of(DieKind.D4); Assert.AreEqual(1, a[YachtPointEnum.YACHT]); Assert.AreEqual(0.5, a[YachtPointEnum.ONES]); Assert.AreEqual(0, a[YachtPointEnum.SSTRAIGHT]); }
[Test] public void Affinity_FaceEditUp() { var a = ItemAffinity.OfFaceEdit(2, 6); Assert.AreEqual(1, a[YachtPointEnum.SIXES]); Assert.AreEqual(0.5, a[YachtPointEnum.CHOICE]); }
```

- [ ] **Step 2: TEST(`ItemAffinityTests|StrategyWeightsTests`) → FAIL**
- [ ] **Step 3: 구현**
- [ ] **Step 4: TEST → PASS**
- [ ] **Step 5: Commit** — `feat: add run-level strategy weights and item affinities`

### Task 10: 세 기계 공통 뽑기

**Files:**
- Create: `Assets/Scripts/Shop/Offers/OfferTuning.cs`, `OfferStrip.cs`, `ShopOfferDrawer.cs`
- Test: `Assets/Tests/Editor/ShopOfferDrawerTests.cs`

**Interfaces:**
- Produces:
  ```csharp
  [Flags] public enum OfferModules { None = 0, Strategy = 1, Pity = 2, Reject = 4, All = 7 }
  [Serializable] public sealed class OfferTuning { public OfferModules modules = OfferModules.All; public double alpha = 1.0, pityStep = 0.5, pityMax = 3.0, rejectFactor = 0.6, rejectFloor = 0.2; public string ConditionName { get; } } // none/strategy/pity/reject/all, 조합은 "strategy+pity"식
  public sealed class OfferStrip<T> { public IReadOnlyList<T> Shown; public double[] BaseProbs; public double[] FinalProbs; public double TopProbBase, TopProbFinal; public IReadOnlyList<string> Modules; public int PityAtDraw; public bool HadTop; }
  public static class ShopOfferDrawer {
      public static OfferStrip<T> Draw<T>(IReadOnlyList<T> pool, Func<T, double> baseWeight, Func<T, CategoryAffinity> affinity,
          StrategyWeights weights, int pity, Func<T, int> rejections, OfferTuning t, bool allowRepeats, int count, Random random);
  }
  ```
- 가중치 = base × 전략 배수 × Pity 배수 × 거절 배수(스펙 §5.4.2 1~4). 전략 배수: 아이템 점수 `Σ a_c·W_c`를 풀 안에서 min-max 정규화해 `1 + alpha·정규화`(전략 없음이거나 최대=최소면 1). Pity 배수: `Strongest(풀이 닿는 족보)`의 top 아이템에 `min(1 + pityStep·pity, pityMax)`. 거절: `max(rejectFactor^r, rejectFloor)`. `allowRepeats=false`면 비복원, 풀 크기 < count면 풀 크기만큼. `HadTop` = 띠에 top이 있었나(전략 없으면 false). `TopProb*` = 첫 장이 top일 확률.

- [ ] **Step 1: 실패하는 테스트 작성**

```csharp
[Test] public void None_EqualsBaseWeights()            // 가챠 풀·기본 가중치(2,5,4,3,2,1), modules None → FinalProbs == BaseProbs
[Test] public void None_GachaMatchesGachaRoller()      // allowRepeats=true, 같은 시드에서 GachaRoller.Roll과 같은 3개
[Test] public void NoRepeats_ThreeDistinct()           // 스티커 풀 200 시드
[Test] public void Strategy_TopItemTwiceLowest()       // W(FOURKIND)=2, 나머지 1 → FOURKIND 스티커 최종/기본 비 = 2.0 (alpha 1)
[Test] public void Pity_CappedAtThree()                // pity 10 → 배수 3.0
[Test] public void Reject_FloorPointTwo()              // r=5 → 0.2
[Test] public void SameSeedSameStrip()
```

- [ ] **Step 2: TEST(`ShopOfferDrawerTests`) → FAIL**
- [ ] **Step 3: 구현**
- [ ] **Step 4: TEST → PASS**
- [ ] **Step 5: Commit** — `feat: add shared offer drawer for gacha, pencil and printer`

### Task 11: 크레딧 가격, 이용 기록, 기계 상태, 할인 스티커

**Files:**
- Create: `Assets/Scripts/Shop/Offers/ShopPricing.cs`, `ShopVisitLedger.cs`, `OfferMachine.cs`
- Modify: `Assets/Scripts/Stickers/StickerId.cs`(`StickerEffect`에 `ShopDiscount`를 **맨 끝에** 추가하고, `Key`의 switch에 `case StickerEffect.ShopDiscount: return "common.shop_discount";` 추가 — 지금 `default`가 `common.all_flat`이라 빠뜨리면 키가 겹친다), `Assets/Scripts/Stickers/StickerCatalog.cs`(Common에 `ShopDiscount` 추가 → 29종), 관련 테스트의 개수 기대값 28 → 29
- Modify: `Assets/Scripts/Stickers/StickerText.cs` — 이제 키 방식(`Localization.Get`)이다. `default`가 `sticker.all_flat`이라 case를 빠뜨리면 할인 스티커가 "모든 기록 +N"으로 보인다. `case StickerEffect.ShopDiscount: return Localization.Get("sticker.shop_discount", new ShopPricing().discountPercentPerSticker.ToString(inv));`를 추가한다.
- 건드리지 않음: `Strings.xlsx`·`Strings.json`(메인 체크아웃에 미커밋 편집이 있고 xlsx는 바이너리라 병합 충돌). 표에 `sticker.shop_discount` 행이 생기기 전까지 `Localization.Get`은 키 문자열을 그대로 돌려준다 → 행 추가는 Task 16. `StickerArt.Uv`는 `default`(네잎클로버)로 충분. Part D 전까지 게임 안에서 이 스티커는 효과가 없고 문구도 키 그대로다 — 이 브랜치는 Part D 전에 main에 병합하지 않는다.
- `ShopFreeReprint`의 문구(`sticker.shop_free_reprint`, 지금 "상점 무료 다시 뽑기 +1")와 그 문구를 고정한 `StickerCatalogTests.Describe_Examples`는 의미가 '무료 이용 +1'로 바뀌는 Task 16에서 함께 고친다.
- Test: `Assets/Tests/Editor/ShopPricingTests.cs`, `ShopVisitLedgerTests.cs`, `OfferMachineTests.cs`

**Interfaces:**
- Produces:
  ```csharp
  public enum ShopMachineKind { Gacha, NumberPencil, SpecialPencil, FacePencil, Printer }
  [Serializable] public sealed class ShopPricing {
      public int gachaBase = 12, numberPencilBase = 8, specialPencilBase = 10, facePencilBase = 8, printerBase = 10;
      public int discountPercentPerSticker = 25, maxDiscountPercent = 50;
      public int Base(ShopMachineKind m); public int Step(ShopMachineKind m);           // Step = ceil(Base/2)
      public int Price(ShopMachineKind m, int paidUsesThisVisit, int discountStickers);   // ceil((base+step·n)·(1−d)), 최소 1
  }
  public sealed class ShopVisitLedger {
      public ShopVisitLedger(ShopPricing p);
      public void BeginVisit(int freeUsesPerMachine, int discountStickers); // freeUsesPerMachine = ShopFreeReprint 장수
      public int PaidUses(ShopMachineKind m); public int FreeUsesLeft(ShopMachineKind m);
      public int NextPrice(ShopMachineKind m);                               // 무료 남으면 0
      public bool TryCharge(ShopMachineKind m, ref int credits, out int cost); // 부족하면 false, credits 그대로
  }
  public sealed class OfferMachine<T> {
      public OfferMachine(ShopMachineKind kind, Func<T, CategoryAffinity> affinity);
      public OfferStrip<T> Current { get; } public bool PickedCurrent { get; } public int Pity { get; }
      public int Rejections(T item);
      // 호출 전 Ledger.TryCharge 성공이 전제. 직전 띠가 있고 안 골랐으면: 띠 항목 r+1, weights.RerollAway(친화도들).
      // 그다음 draw(pity, rejections) 결과를 Current로. 전략(이 기계 풀 기준)이 있고 !HadTop이면 Pity+1.
      public OfferStrip<T> Use(StrategyWeights weights, Func<int, Func<T, int>, OfferStrip<T>> draw, bool machineHasStrategy);
      public bool TryPick(int index, StrategyWeights weights, bool pencilSlot, IReadOnlyCollection<YachtPointEnum> strongest, out T picked); // top이면 Pity=0
      public void EndVisit();   // Current·거절 비움, Pity 유지
      public void ResetRun();   // 전부 0
  }
  ```

- [ ] **Step 1: 실패하는 테스트 작성**

```csharp
[TestCase(ShopMachineKind.Gacha, 0, 12)] [TestCase(ShopMachineKind.Gacha, 1, 18)] [TestCase(ShopMachineKind.Gacha, 2, 24)]
[TestCase(ShopMachineKind.SpecialPencil, 1, 15)] [TestCase(ShopMachineKind.NumberPencil, 1, 12)] [TestCase(ShopMachineKind.Printer, 2, 20)]
public void Price_Ladder(ShopMachineKind m, int n, int price) => Assert.AreEqual(price, new ShopPricing().Price(m, n, 0));
[TestCase(1, 9)] [TestCase(2, 6)] [TestCase(3, 6)]   // 가챠 12, −25%→9, −50%→6, 상한 50%
public void Price_Discount(int stickers, int price) => Assert.AreEqual(price, new ShopPricing().Price(ShopMachineKind.Gacha, 0, stickers));
[Test] public void Price_DiscountNeverBelowOne()      // Review Focus 3: base 1로 바꾼 pricing, 할인 2장 → 1
[Test] public void Ledger_FirstUseIsPaid()             // BeginVisit(0,0) → NextPrice(Gacha)=12
[Test] public void Ledger_FreeUseDoesNotClimb()        // BeginVisit(1,0): 0 → 12 → 18
[Test] public void Ledger_PerMachineLadders()          // Gacha 두 번 뒤 Printer 첫 가격 10
[Test] public void Ledger_NewVisitResetsLadder()
[Test] public void Ledger_InsufficientCredits_RefusesAndKeepsCredits()   // Review Focus 3: credits 5 → false, 5
[Test] public void Machine_ReopenKeepsStrip()          // Use 후 Current 같은 객체, Use를 다시 부르지 않으면 바뀌지 않음
[Test] public void Machine_ReuseWithoutPick_CountsRejection()   // 두 번째 Use 시 첫 띠 항목 Rejections 1, weights.RerollAway 호출됨(첫 외면은 W 그대로)
[Test] public void Machine_ReuseAfterPick_NoRejection()
[Test] public void Machine_PityOnlyWhenNoTop()          // HadTop=false 띠 → +1, HadTop=true 띠 → 그대로
[Test] public void Machine_PickTopResetsPity()
[Test] public void Machine_UnreachableStrategy_PityStays()     // Review Focus 5: machineHasStrategy=false → Pity 0 유지
[Test] public void Machine_EndVisitKeepsPity_ResetRunClears()
[Test] public void Catalog_HasDiscountSticker() => Assert.AreEqual(29, StickerCatalog.All.Count);
[Test] public void Discount_HasOwnKeyAndText()   // Key == "common.shop_discount"; Describe(ShopDiscount) != Describe(AllFlat) (표에 행이 없어도 키 문자열이라 다름)
```

- [ ] **Step 2: TEST(`ShopPricingTests|ShopVisitLedgerTests|OfferMachineTests|StickerCatalogTests`) → FAIL**
- [ ] **Step 3: 구현**
- [ ] **Step 4: TEST(필터 없음, 전체) → PASS** — 스티커 개수가 바뀐 기존 테스트(카탈로그·히트 곡선·문구)는 29 기준으로 고친다. `StickerHitCurveTests`의 고정 기대값이 깨지면 그 값만 새 풀 기준으로 갱신(Explicit CSV 재생성은 하지 않음).
- [ ] **Step 5: Commit** — `feat: add paid shop uses, per-machine price ladders and discount sticker`

### Task 12: 기계별 이용 곡선 CSV

**Files:**
- Create: `Assets/Scripts/Shop/Offers/ShopHitCurves.cs`
- Test: `Assets/Tests/Editor/ShopHitCurvesTests.cs`

**Interfaces:**
- Produces: `public static class ShopHitCurves { public const string CsvHeader = "machine,scenario,condition,start_pity,k,hit_rate,mean_credits"; public static (double[] hit, double[] credits) Compute(ShopMachineKind m, string scenario, OfferTuning t, int startPity, int maxUses, int trials, int seed); public static void WriteThesisCsv(TextWriter w, int trials, int seed); }`
- 시나리오(설계자 판단): 가챠 `same_value`(Pick(Of(D4)) 1번), 특수 연필 `straights`(Pick(OfSlot(SSTRAIGHT)), true), 프린터 `fourkind_yacht`(Pick(OfSlot(FOURKIND)),true + Pick(OfSlot(YACHT)),true). 가상 플레이어는 top이 나올 때까지 계속 이용(크레딧 무제한), k = 1..10, 시작 Pity {0,2,4}, 조건 none/strategy/pity/reject/all. 시행마다 (seed, trial)에서 파생한 난수(기존 `StickerHitCurve`와 같은 방식). `mean_credits` = k번째 이용까지 쓴 평균 크레딧(무료 0회, 할인 0).

- [ ] **Step 1: 실패하는 테스트 작성**

```csharp
[Test] public void HitRateNonDecreasingInK()
[Test] public void AllAtLeastNoneAtK3()        // 세 기계 모두, trials 2000
[Test] public void PityEqualsNoneAtK1_WhenStartPity0()   // 시작 Pity 0, k=1: pity 조건 적중률 == none (같은 난수열)
[Test, Explicit("Regenerates docs/thesis/data/shop_hit_curves.csv (20000 trials, seed 12345).")]
public void RegenerateThesisCsv()   // StickerHitCurveTests.RegenerateThesisCsv와 같은 경로 방식
```

- [ ] **Step 2: TEST(`ShopHitCurvesTests`) → FAIL**
- [ ] **Step 3: 구현**
- [ ] **Step 4: TEST → PASS**, 그다음 Explicit 테스트를 이름으로 실행(`-testFilter ShopHitCurvesTests.RegenerateThesisCsv`)해 CSV 생성
- [ ] **Step 5: Commit** — `feat: add per-machine shop hit curves and thesis CSV` (CSV 포함)

---

## Part C — 시뮬레이터 (Task 13~15, Part A·B 이후)

### Task 13: 대결 시뮬레이터와 봇

**Files:**
- Create: `Assets/Scripts/Sim/SimBand.cs`, `PlayerLoadout.cs`, `IPlayerBot.cs`, `EvBot.cs`, `RandomBot.cs`, `DuelSimulator.cs`
- Test: `Assets/Tests/Editor/DuelSimulatorTests.cs`

**Interfaces:**
- Consumes: Task 2·3·4·8 (엔진, `NullTurnPlanner`, `RollIntent`, `RollConditions`), Task 1(`StickerModifiers`, `ScoreFunctions`).
- Produces:
  ```csharp
  public sealed class SimBand { public string Name; public int MinDuel, MaxDuel, SelectionWeight, Rerolls; public double Epsilon; public DieKind[] Dice; public YachtPointEnum[] Categories; }
  public static class SimBands { public static SimBand[] Default(); public static SimBand Pick(SimBand[] bands, int duel, Random r); }
  public sealed class PlayerLoadout { public List<int[]> DiceFaces; public List<YachtPointEnum> Categories; public List<StickerId> Stickers; public int BaseRerolls = 2; public PlayerLoadout Clone(); public static PlayerLoadout Start(); }
  public interface IPlayerBot { bool[] ChooseKeep(IReadOnlyList<int[]> faces, IReadOnlyList<int> values, int rerollsLeft, IReadOnlyList<YachtPointEnum> open, ExpectedValueEngine engine); int ChooseSlot(IReadOnlyList<YachtPointEnum> cats, ScorecardState sheet, IReadOnlyList<int> values, ExpectedValueEngine engine); }
  public sealed class DuelSetup { public PlayerLoadout Player; public SimBand Band; public RollConditionSetup Condition; public DdaTuning Dda; public IPlayerBot Bot; public int Duel; public Random PlayerRolls, NullRolls, Profile; }
  public sealed class DuelRecord { public int PlayerTotal, NullTotal; public int Outcome; /* 1 승, 0 무, -1 패 */ public List<RollResolution> Rolls; public int NullDecisions, NullSubOptimal; public double NullEvLoss; public List<double> DdaStrengths; public int NearMissApplied, NearMissNoOp; }
  public static class DuelSimulator { public static DuelRecord Play(DuelSetup s); }
  ```
- `SimBands.Default()` 초기값(설계자 판단, Task 15에서 조정): Standard 1~2 가중치 55 리롤 2 ε 4.0 D6×5 / Tactical 3~4 30 리롤 2 ε 2.0 D6×4+D8 / Veteran 5 15 리롤 2 ε 0.5 D6×5. 모두 숫자 6칸.
- 턴 순서(게임과 같음): 플레이어 턴(첫 굴림 + 리롤 최대 `BaseRerolls + DiceReroll 스티커 장수`, 봇이 고정·멈춤 결정, 매 굴림 `RollRequest`에 `RollIntent(남은 칸, 엔진)`) → 기록 → Null 턴(`NullTurnPlanner.Plan`, Tolerance는 `DdaStrength.Of(플레이어−Null)`로) → 기록. 6턴 후 총점 비교. 점수는 `ScoreFunctions.From(new YachtScoreEvaluator(() => StickerModifiers.Build(...)))`. 플레이어 첫 굴림은 고정 주사위가 없어 플레이어 쪽 보정 없음.
- 진행 순서를 시뮬레이터에 두는 것은 스펙 §11-2 결정. Part D에서 게임과의 일치 테스트를 붙인다.

- [ ] **Step 1: 실패하는 테스트 작성**

```csharp
[Test] public void SameSeedsSameDuel()
[Test] public void SixTurnsEach_AllSlotsFilled()
[Test] public void NoneCondition_AllRollsUniform()       // 모든 기록의 FinalProbabilities == BaseProbabilities
[Test] public void EvBotBeatsRandomBot()                  // 200판 평균 총점 EvBot > RandomBot + 10
[Test] public void NullLogsOneRollPerLogicalRoll()
```

- [ ] **Step 2: TEST(`DuelSimulatorTests`) → FAIL**
- [ ] **Step 3: 구현**
- [ ] **Step 4: TEST → PASS**
- [ ] **Step 5: Commit** — `feat: add headless duel simulator with EV and random bots`

### Task 14: 런 시뮬레이터와 상점 정책

**Files:**
- Create: `Assets/Scripts/Sim/IShopPolicy.cs`, `NoShopPolicy.cs`, `StrategyFollowPolicy.cs`, `SimShop.cs`, `RunSimulator.cs`
- Test: `Assets/Tests/Editor/RunSimulatorTests.cs`

**Interfaces:**
- Consumes: Task 9~11 (`StrategyWeights`, `ShopOfferDrawer`, `OfferMachine`, `ShopVisitLedger`, `ShopPricing`, `ItemAffinity`), Task 13, `RunProgress`, `RunGrowthState`, `StickerEffects.ScaleCredits`, `PlayerDiceRules`, `PencilRules`, `GachaRoller`의 기본 가중치(`ShopTuning.GachaWeights`), `CategoryOfferDrawer.CreateDefaultWeights`·`PencilRules.SpecialWeights`, `StickerCatalog.PoolFor`.
- Produces:
  ```csharp
  public sealed class SimShop { // 한 런의 상점 상태: 세 OfferMachine + ledger + weights + pricing, 다섯 행동 실행
      public SimShop(OfferTuning t, StrategyTuning st, ShopPricing p, Random shopRandom);
      public StrategyWeights Weights { get; } public ShopVisitLedger Ledger { get; }
      public void BeginVisit(PlayerLoadout l); public void EndVisit(); public void ResetRun();
      public OfferStrip<DieKind> UseGacha(ref int credits); public bool TakeGacha(int index, PlayerLoadout l, int replaceIndex);
      public OfferStrip<YachtPointEnum> UseSpecialPencil(ref int credits); public bool TakeSpecial(int index, PlayerLoadout l, int slot);
      public OfferStrip<StickerId> UsePrinter(ref int credits, PlayerLoadout l); public bool TakeSticker(int index, PlayerLoadout l);
      public bool UseNumberPencil(ref int credits, PlayerLoadout l, int slot, int n);   // 성공 시 Weights.Pick(OfSlot(숫자 n), true)
      public bool UseFacePencil(ref int credits, PlayerLoadout l, int die, int face, int value); // 성공 시 Pick(OfFaceEdit)
      public List<ShopEvent> Events { get; } // 로그용: 기계, 방문, 순번, 비용, pity 전, W 요약, 띠, 확률, 모듈, 고른 것, top 여부
  }
  public interface IShopPolicy { void Visit(SimShop shop, PlayerLoadout loadout, ref int credits, Random r); }
  public sealed class RunSetup { public RollConditionSetup Roll; public OfferTuning Offers; public DdaTuning Dda; public StrategyTuning Strategy; public ShopPricing Pricing; public SimBand[] Bands; public IPlayerBot Bot; public IShopPolicy Policy; public int Seed; }
  public sealed class RunRecord { public bool Cleared; public int ReachedDuel; public List<DuelRecord> Duels; public List<ShopEvent> ShopEvents; public List<int> CreditsLeftPerVisit; public List<Dictionary<YachtPointEnum,double>> WeightsPerVisit; }
  public static class RunSimulator { public static RunRecord Run(RunSetup s); }
  ```
- 런: 대결 최대 5회(`RunProgress`), 승리 → 크레딧 `ScaleCredits(플레이어 총점, 25×CreditGain 장수)` → 상점(정책) → 다음 대결; 무승부 → 같은 밴드 재대결; 패배 → 끝. 난수 줄기: 시드에서 profile → nullRolls → playerRolls → shop 순으로 파생(새 줄기는 뒤에).
- **다음 단계는 게임과 같은 규칙으로 정한다:** 대결이 끝나면 `DieDiceDie.PlayLoop.PlayLoopFlow.Next(LoopEvent, 0)`(순수 static, 게임의 `PlayLoopDirector`가 쓰는 것)을 불러 `LoopDestination`대로 간다 — `DuelWon` → `Shop`, `ShopFinished` → `Duel`, `DuelTied` → `Rematch`, `DuelLost` → `RunResult`(런 끝), `DuelWonRunCleared` → `RunResult`(클리어). 대사 비트(`Beat`)와 런 종료 연출은 시뮬레이터에서 무시. `DuelInterrupted`·`DuelForfeited`·`Halt`는 시뮬레이터에 생기지 않는다. 이렇게 진행 순서 규칙을 따로 쓰지 않는다(스펙 §5.6 '규칙 공유').
- **방문 번호** = 방금 이긴 대결 번호(게임의 `LastDuelNumber`와 같음, 1..4). 게임의 `shops.csv` duel 열은 승리로 이미 올라간 **다음** 대결 번호(`CurrentDuel`)이므로, README에 둘의 차이를 적는다.
- `ShopEvent`의 띠·고른 것은 언어와 무관한 이름으로 남긴다: 족보 `YachtScoreRules.GetLogName`, 스티커 `StickerId.Key`, 주사위 `DieKind` 이름. `GetDisplayName`(번역됨)은 쓰지 않는다.
- `StrategyFollowPolicy`(스펙 §5.6): 첫 방문에 특수 연필을 한 번 이용해 첫 띠의 첫 특수 족보를 0번 칸에 넣어 방향을 정함. 이후 각 추첨 기계에서: 띠에 top이 있으면 고르고 그 기계 끝, 없으면 다음 가격이 남은 크레딧의 절반 이하일 때만 재이용, 아니면 그 기계 끝. 가챠 주사위는 추가(가능하면) 아니면 가장 작은 면 수 주사위 교체. 숫자 칸·면 연필은 쓰지 않음.

- [ ] **Step 1: 실패하는 테스트 작성**

```csharp
[Test] public void SameSeedSameRun()
[Test] public void NoShop_CreditsOnlyGrow()
[Test] public void Shop_CreditsNeverNegative()                       // 300런
[Test] public void FollowPolicy_BuildsStrategy()                     // 2번째 방문 시작 시 Weights.HasStrategy
[Test] public void LossEndsRun_TieRematchesSameBand()
[Test] public void Flow_FollowsPlayLoopFlow()                       // 승리 뒤에만 상점 방문이 생기고(ShopEvents의 방문 번호 = 이긴 대결), 무승부 뒤엔 같은 대결 번호·같은 밴드
```

- [ ] **Step 2: TEST(`RunSimulatorTests`) → FAIL**
- [ ] **Step 3: 구현**
- [ ] **Step 4: TEST → PASS**
- [ ] **Step 5: Commit** — `feat: add run simulator with shop policies`

### Task 15: 집계·CSV·밴드 조정

**Files:**
- Create: `Assets/Scripts/Sim/SimMetrics.cs`, `Assets/Scripts/Sim/SimCsv.cs`
- Create: `Assets/Tests/Editor/SimThesisDataTests.cs`
- Modify: `docs/thesis/data/README.md`, `Assets/Scripts/Sim/SimBand.cs`(조정된 기본값)

**Interfaces:**
- Produces: `public static class SimMetrics { public static ConditionSummary Summarize(string condition, IReadOnlyList<RunRecord> runs); }` — 스펙 §5.6 지표 전부: 대결 번호별 승·무·패, 런 클리어율, 최종 점수 차 분포(히스토그램 구간 5점), 보정 전후 확률 차 평균·최대, 니어미스 빈도(실패한 플레이어 리롤 주사위 중 A 값 비율), 니어미스 no-op 수, 후보 칸 성공률, DDA 세기 분포, Null 차선 비율·평균 손실, 크레딧(방문당 이용 수, 방문 끝 남은 크레딧, 기계별 지출 비중), 방문별 W 평균.
- Produces: `SimCsv.WriteSummary(TextWriter, IEnumerable<ConditionSummary>)`, `WriteDuelCurve`, `WriteScoreGapHistogram`, `WriteBotComparison`.
- 출력 파일(`docs/thesis/data/`): `sim_summary.csv`, `sim_duel_winrates.csv`, `sim_score_gap_hist.csv`, `sim_bot_comparison.csv`, `sim_shop_credits.csv`.
- CSV의 족보·스티커 값은 `GetLogName`·`StickerId.Key`(언어 무관). 조건 열은 `RollConditions.Names`의 이름 그대로(게임 로그의 condition 열과 같은 값).

- [ ] **Step 1: 실패하는 테스트 작성**

```csharp
[Test] public void Summary_CountsMatchRuns()          // 50런 → 대결 수 합 == 각 런 Duels.Count 합
[Test] public void Summary_NoneHasZeroAdjustment()    // none 조건: 확률 차 평균 0
[Test, Explicit("Runs all conditions (N per condition) and writes docs/thesis/data/sim_*.csv")]
public void RegenerateThesisData()                     // N 기본 2000, 조건 RollConditions.Names 전체 × EvBot × StrategyFollow, RandomBot은 none·all
[Test, Explicit("Band calibration: prints duel win rates for current SimBands.Default()")]
public void CalibrateBands()
```

- [ ] **Step 2: TEST(`SimThesisDataTests`) → FAIL**
- [ ] **Step 3: 구현**
- [ ] **Step 4: TEST → PASS**
- [ ] **Step 5: 밴드 조정** — `CalibrateBands`를 돌려 none 조건·EvBot·StrategyFollow의 대결 승률이 1~2번째 75%, 3~4번째 65%, 5번째 55%(각 ±5%p)가 될 때까지 `SimBands.Default()`의 ε·리롤·주사위 구성을 조정. ε는 "실수로 보이지 않는" 범위(대략 4점 이하)에서만 키우고, 모자라면 리롤(Standard 1회 등)·주사위 구성으로 가름. 최종 값과 승률을 README에 기록.
- [ ] **Step 6: `RegenerateThesisData` 실행**(시간을 재서 README에 기록; 하루 안에 끝나지 않으면 N을 줄이고 그 사실을 README에 적음)
- [ ] **Step 7: README 갱신** — 파일별 열 설명, 조건 이름 뜻, 시드, N, 밴드 값, 재생성 방법. 게임 로그 쪽: condition 열이 rolls·turns·duels·runs·`dialogue.csv`에 같이 들어간다는 것, 방문 번호(시뮬레이터 = 이긴 대결)와 `shops.csv` duel 열(다음 대결)의 차이.
- [ ] **Step 8: Commit** — `feat: add simulation metrics and thesis data` (CSV·README 포함)

---

## Part D — 게임 연결 (미커밋 상점 UI 작업이 main에 커밋된 뒤, 사용자 확인 후 시작)

### Task 16: GameManager 연결과 실제 플레이 확인

**전제:** 메인 체크아웃의 미커밋 상점 UI 작업(Global Constraints "남은 충돌 위험")이 main에 커밋됨. 이 브랜치를 그 main 위로 rebase 또는 merge(사용자 결정). 시작 전 사용자에게 확인하고, 그 시점의 상점 화면 구조(기계 → 선택 패널)를 다시 읽어 아래 '상점 화면' 항목의 파일을 확정한다.

**플레이 루프 계약 (지키지 않으면 흐름이 깨짐):**
- `GameManager.GameStarted`·`RoundCompleted`·`ShopFinished`를 **구독하지 않는다.** 구독자가 있으면 `GameManager`는 다음 단계를 직접 하지 않고 구독자에게 맡긴다 → 보정 코드가 구독하면 `PlayLoopDirector`가 없는 씬에서 진행이 멈추고, 있는 씬에서는 진행이 겹친다.
- 경계 처리는 아래 `GameManager` 메서드 안에서 직접 부른다:

| 경계 | 위치 (main 71bd869) | 할 일 |
|---|---|---|
| 상점 방문 시작 | `EnterShop()` (승리 뒤 after_duel 대사가 끝난 다음 `PlayLoopDirector`나 예비 경로가 부름; 지금 `_shopVisit.Reset()`·`_stickerPrinter.BeginVisit(...)`) | `ShopVisitLedger.BeginVisit(ShopFreeReprint 장수, ShopDiscount 장수)`, 세 `OfferMachine`의 방문 시작, 연필 띠를 `CategoryOfferDrawer.Draw` 대신 특수 연필 `OfferMachine`으로 |
| 상점 방문 끝 | `FinishShop()` (옛 `StartNextLoop`; 지금 `_stickerPrinter.EndVisit()` 뒤 `ShopFinished` 또는 `StartNextDuel`) | 세 `OfferMachine.EndVisit()` — `ShopFinished`를 부르기 **전에** |
| 런 리셋 | `StartNewRun()` → `ResetGameProgress()` | `StrategyWeights.Reset()`, 세 `OfferMachine.ResetRun()`, 크레딧 0 |
| 무승부 재대결 | `StartRematch()` (`_run.RecordTie()` 후 `BeginRound(keepOpponentProfile: true)`) | 변경 없음(DDA는 턴마다 새로 계산) |

- `ProgressPhase.Dialogue`(대사 비트 동안)에는 굴림·상점 조작이 막혀 있다. 보정 코드는 `Phase`를 보지 않는다.

**Files (예상):**
- Modify: `Assets/Scripts/Managers/GameManager.cs`
  - 굴림 조건: 지금 `readonly RollResolver _rollResolver = RollResolver.Uniform();` → 직렬화 필드(조건 이름, 기본 "none")로 `RollConditions.Create`를 만들어 `_rollResolver = setup.Resolver`, `_nullBehavior = setup.NullBehavior`. `GameManager.RollCondition`(= `_rollResolver.Condition`)이 rolls·turns·duels·runs·`dialogue.csv`의 condition 열이 되므로 조건 이름이 그대로 남는지 확인.
  - Null 턴: `PlayOpponentTurn()`의 `GameMasterTurnPlanner.PlanFaces(...)`·`RecordOpponentScore`의 `GameMasterTurnPlanner.ChooseSlot(...)`을 `NullTurnPlanner.Plan` 한 번으로 바꾼다(Tolerance = `NullTurnPlanner.Tolerance(DdaStrength.Of(TotalPoint − OpponentTotal), 밴드 ε, dda, _nullBehavior)`). `RecordOpponentScore`는 주사위가 실제로 멈춘 뒤의 `_topValues`로 칸을 고르므로, 그 자리에서는 `engine.ChooseSlot(OpponentCategories, _opponentScorecard, _topValues)`를 부르고 Plan이 정한 칸과 같은지 `Debug.Assert`로 확인한다(planned faces = `_topValues`). 결과의 눈·칸·점수·리롤 수로 지금처럼 `OpponentLastPlayInfo = new OpponentPlayInfo(true, faces, category, score, rerollsUsed)`를 채운다(화면은 이 값을 번역해 보여줌). 굴림마다 `rolls.csv` 한 줄·`RollResolved`는 지금 루프 그대로.
  - 플레이어 굴림: 지금 `new RollRequest(RollActor.Player, ...)`(약 1255행)에 `RollIntent(남은 칸, 엔진)`을 넘긴다. 엔진의 점수 함수는 `stickerBoard`의 수정자.
  - 상점: `ShopVisitState` → `ShopVisitLedger`·`OfferMachine` 세 개·`StrategyWeights`, 프린터 `StickerPrinterState` 경로를 `OfferMachine<StickerId>`로 교체, `ShopFreeReprint` = 무료 이용 +1, `ShopDiscount` 반영, 크레딧 차감. 경계 호출은 위 표대로. `CanUseShopAction`/`ShopVisit`을 쓰는 화면(지금 `GachaMachine`, `PencilSharpenerMachine`, `PencilShopPanel`, `ShopSubPanels`)이 이용 횟수·가격을 읽을 수 있게 속성을 바꾼다.
- Modify: `Assets/Scripts/Score/GameMasterScoreProfile.cs`·`Assets/Resources/GameMasterScoreProfile.asset` — 밴드별 ε 필드 추가, Task 15의 조정값(리롤·주사위·ε) 반영. 밴드 `displayName`은 바꾸지 않는다(화면 이름 키가 `"band." + displayName.ToLowerInvariant()`라 이름을 바꾸면 번역 키도 새로 필요).
- Modify (상점 화면, 전제 충족 뒤 확정): 가격 표시와 재이용 허용만 최소로(연출 없음). 미커밋 작업 기준으로는 기계(`GachaMachine`, `PencilSharpenerMachine`, `StickerPrinterMachine`)가 2D 선택 패널(`ShopSubPanels`, `PencilShopPanel`, `StickerShopPanel`, `ShopPanelView`)을 여는 구조라 가격·재이용 버튼은 패널 쪽에 들어갈 가능성이 크다. 새 문구는 `Localization.Get` 키(`ui.shop.*` 규칙).
- Modify: `Assets/Data/Localization/Strings.xlsx` (→ 에디터 임포터가 `Assets/Resources/Localization/Strings.json` 재생성, 둘 다 커밋)
  - 새 행 `sticker.shop_discount`: ko "상점 가격 −{0}%", en "Shop prices −{0}%".
  - `sticker.shop_free_reprint` 문구를 '무료 이용 +1'(ko "상점 무료 이용 +1", en "Free shop use +1")로, `StickerCatalogTests.Describe_Examples`의 고정 문구도 함께.
  - 가격·재이용 화면 문구 키.
  - xlsx는 바이너리라 다른 작업과 동시에 고치지 않는다.
- Modify: `PlayLogWriter`/`PlayLogEntries` — 스펙 §5.5 열 추가, 상점 이용 로그. 족보 값은 `YachtScoreRules.GetLogName`, 스티커는 `StickerId.Key`(언어 무관; `GetDisplayName`은 번역되므로 쓰지 않음). 지금 생성자 `PlayLogWriter(rolls, turns, duels, runs, stickers, shops, dialogue)`의 인자 순서를 깨지 않게 새 파일은 끝에 선택 인자로 추가. 기존 `PlayLogWriterTests`의 헤더 기대값은 열이 늘어난 만큼 갱신.
- Modify: `RollDebugOverlay` — 조건 이름·DDA 세기·후보 칸 표시(F2, 개발용).
- Test: `Assets/Tests/Editor/SimGameParityTests.cs` — 같은 시드·같은 봇 입력으로 게임 쪽 대결 진행(가능한 순수 경로)과 `DuelSimulator`의 점수가 같음.
- Test: `Assets/Tests/Editor/PlayLoopFlowTests.cs`·`GameMasterDialogueEventTests.cs`·`RunResultTextTests.cs`가 계속 통과(플레이 루프를 건드리지 않았다는 확인).

- [ ] **Step 1: 사용자 확인과 브랜치 정리** — 전제 확인, main 위로 rebase/merge, 상점 화면 파일 확정
- [ ] **Step 2: 일치 테스트 작성 → FAIL**
- [ ] **Step 3: Null 턴·굴림 조건 연결 → 일치 테스트 PASS, 전체 TEST PASS**
- [ ] **Step 4: 상점(가격·재이용·프린터 교체·스티커 의미) 연결 → 전체 TEST PASS**
- [ ] **Step 5: 로그·F2 화면 연결 → 전체 TEST PASS**
- [ ] **Step 6: Unity MCP로 한 런 플레이** — 게임 시작 → intro 대사 → 대결 → after_duel 대사 → 상점(가챠 재이용, 프린터 재이용) → after_shop 대사 → 다음 대결, 그리고 패배 → 결과 화면 → 새 런(Pity·W·크레딧이 0으로). 대사 비트가 빠지거나 두 번 나오지 않음(플레이 루프 계약 확인), 일반 화면에 보정 흔적 없음, F2에는 모듈 표시, 로그 줄 확인(`dialogue.csv`의 condition 열 포함). 스크린샷 `docs/thesis-screenshots/hidden-adjust/NN_*.png`.
- [ ] **Step 7: Commit** — `feat: wire hidden adjustments, Null planner and paid shop into the game`
