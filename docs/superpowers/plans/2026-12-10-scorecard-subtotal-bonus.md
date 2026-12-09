# 점수표 소계 Bonus Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** 6칸 주사위 점수의 합이 칸별 기준의 합에 닿으면 플레이어와 Null 모두 Bonus 35점을 받고, 점수표가 주사위 점수·실제 점수·Bonus 진행을 구분해 보여준다.

**Architecture:** 칸별 기준은 순수 정적 클래스 `SubtotalBonusRules`가 계산한다. `ScorecardState`가 칸마다 주사위 점수를 함께 기록하고 Bonus를 `Total`에 포함하므로, 합계를 읽는 기존 코드는 그대로 둔다. `GameManager`는 점수표를 만들 때 기준을 설정하고 화면용 조회 멤버만 추가한다.

**Tech Stack:** Unity 6000.3 (C#), NUnit EditMode 테스트(`Assets/Tests/Editor`), TextMeshPro, 로컬 Unity MCP(`http://127.0.0.1:8080/mcp`, JSON-RPC: `run_tests`/`get_test_job`/`execute_code`/`refresh_unity`/`manage_editor`).

**Spec:** `docs/superpowers/specs/2026-12-10-scorecard-subtotal-bonus-design.md`

## Global Constraints

- 칸별 기준(주사위 점수): 숫자 N칸(1~20) = N × 3, 초이스·포카드·풀하우스 = 15, 스몰 스트레이트 = 8, 라지 스트레이트 = 15, 요트 = 25. 기본 1~6 점수표 합 = 63.
- Bonus = 고정 35. 달성 조건은 `주사위 점수 합 >= 기준`. 스티커로 늘어난 점수는 판정에 넣지 않는다.
- Bonus는 기준에 닿는 기록과 동시에 `Total`에 들어간다.
- 배율·완화는 인자만 둔다(기본 1.0 / 0). Bonus 스티커는 만들지 않는다.
- Null의 칸 선택(`ChooseSlot`)·남길 주사위(`ChooseKeep`)는 바꾸지 않는다.
- 브랜치는 `feat/ui-prefabs` 그대로. 작업 폴더에 다른 세션의 미커밋 변경이 있으므로 **커밋은 `git add <내 파일 경로>`로 내 파일만** 한다. `git add -A`, `git commit -a`, `git stash`, 브랜치 전환 금지.
- 커밋 메시지는 영어, 끝에 `Co-Authored-By: Claude Fable 5.2 <noreply@anthropic.com>`. push 하지 않는다.
- 테스트는 열려 있는 에디터에 MCP `run_tests`(EditMode)로 돌린다. 스크립트를 바꾼 뒤에는 `refresh_unity`로 컴파일을 먼저 끝낸다. 플레이 모드를 켜기 전에 활성 씬과 `isDirty`를 확인하고, 끝나면 끈다.
- Task 4~6은 다른 세션이 수정 중인 파일(`GameManager.cs`, `Strings.xlsx`, `Strings.json`, `UIPanelPrefabTests.cs`)을 건드린다. 시작 전에 `git status --short`로 그 파일들이 커밋됐는지 확인하고, 아직 수정 상태면 멈추고 사용자에게 묻는다.

## Review Focus

- 중복 족보·6칸이 아닌 점수표: 기준은 실제 칸 목록을 그대로 합산한다(같은 족보 두 칸이면 두 번). → Task 1 테스트.
- 스티커 점수만 높고 주사위 점수가 기준 미만: Bonus 없음. → Task 2 테스트.
- 대결 재시작(`Reset`): 점수와 달성 상태는 지워지고 기준 설정은 남는다. → Task 2 테스트.
- 상점에서 족보를 바꾼 직후: 플레이어 점수표가 새로 만들어지므로 기준이 새 칸 목록으로 다시 설정돼야 한다. → Task 4 구현 지점 + Task 7 플레이 확인.
- Bonus가 설정되지 않은 점수표(기준 없음): 진행 막대가 0으로 나누지 않고 비어 보인다. → Task 6 뷰 테스트.

---

### Task 1: 칸별 기준 규칙

**Files:**
- Create: `Assets/Scripts/Score/SubtotalBonusRules.cs`
- Test: `Assets/Tests/Editor/SubtotalBonusRulesTests.cs`

**Interfaces:**
- Produces (namespace `DieDiceDie.Score`):
  - `public const int SubtotalBonusRules.BaseBonus = 35`
  - `public static int Threshold(YachtPointEnum category)`
  - `public static int Threshold(IReadOnlyList<YachtPointEnum> categories, int relax = 0)` — 합 − relax, 최소 1. `categories`가 null이거나 비면 0.
  - `public static int BonusValue(double multiplier = 1.0)` — `Math.Round(35 * multiplier, MidpointRounding.AwayFromZero)`

- [ ] **Step 1: 실패하는 테스트 작성** (기존 테스트처럼 네임스페이스 없이)

```csharp
[TestCase(YachtPointEnum.ONES, 3)]
[TestCase(YachtPointEnum.SIXES, 18)]
[TestCase(YachtPointEnum.CHOICE, 15)]
[TestCase(YachtPointEnum.FOURKIND, 15)]
[TestCase(YachtPointEnum.FULLHOUSE, 15)]
[TestCase(YachtPointEnum.SSTRAIGHT, 8)]
[TestCase(YachtPointEnum.LSTRAIGHT, 15)]
[TestCase(YachtPointEnum.YACHT, 25)]
[TestCase(YachtPointEnum.NONE, 0)]
public void CategoryThreshold(YachtPointEnum category, int expected)
    => Assert.That(SubtotalBonusRules.Threshold(category), Is.EqualTo(expected));

[Test] public void NumberCategoriesUseFaceTimesThree()
{
    for (int face = 1; face <= YachtScoreRules.MaxNumberFace; face++)
        Assert.That(SubtotalBonusRules.Threshold(YachtScoreRules.NumberCategory(face)), Is.EqualTo(face * 3));
}

[Test] public void DefaultCardNeeds63()
    => Assert.That(SubtotalBonusRules.Threshold(YachtScoreRules.ContainerCategories), Is.EqualTo(63));

[Test] public void DuplicatesAndShortCardsSumAsListed()
    => Assert.That(SubtotalBonusRules.Threshold(new[] { YachtPointEnum.YACHT, YachtPointEnum.YACHT, YachtPointEnum.SSTRAIGHT }), Is.EqualTo(58));

[Test] public void RelaxLowersThresholdButNotBelowOne()
{
    Assert.That(SubtotalBonusRules.Threshold(YachtScoreRules.ContainerCategories, 5), Is.EqualTo(58));
    Assert.That(SubtotalBonusRules.Threshold(YachtScoreRules.ContainerCategories, 500), Is.EqualTo(1));
    Assert.That(SubtotalBonusRules.Threshold(null), Is.Zero);
}

[Test] public void BonusValueScalesAndRounds()
{
    Assert.That(SubtotalBonusRules.BonusValue(), Is.EqualTo(35));
    Assert.That(SubtotalBonusRules.BonusValue(1.5), Is.EqualTo(53)); // 52.5 rounds away from zero
}
```

- [ ] **Step 2: `refresh_unity` 후 `run_tests`(EditMode, `SubtotalBonusRulesTests`) → 컴파일 오류로 실패 확인**
- [ ] **Step 3: `SubtotalBonusRules` 구현** (숫자 판별은 `YachtScoreRules.TryGetNumberFace` 사용)
- [ ] **Step 4: 같은 테스트 실행 → 전부 통과**
- [ ] **Step 5: 커밋** — `git add Assets/Scripts/Score/SubtotalBonusRules.cs* Assets/Tests/Editor/SubtotalBonusRulesTests.cs*` / `feat: add subtotal bonus thresholds per scorecard category`

### Task 2: 점수표 상태에 주사위 점수와 Bonus

**Files:**
- Modify: `Assets/Scripts/Score/ScorecardState.cs`
- Test: `Assets/Tests/Editor/ScorecardStateTests.cs` (기존 파일에 추가)

**Interfaces:**
- Produces (모두 `ScorecardState`의 public 멤버):
  - `bool TryRecord(int slotIndex, int score, int diceScore)`; 기존 `TryRecord(int, int)`는 `diceScore = score`로 위임
  - `int? GetDiceScore(int slotIndex)`
  - `int DiceSubtotal { get; }`
  - `void SetBonus(int threshold, int value)` — `threshold <= 0`이면 Bonus 없음
  - `int BonusThreshold { get; }`, `int BonusValue { get; }` (미설정 시 둘 다 0)
  - `bool BonusEarned { get; }` = `BonusThreshold > 0 && DiceSubtotal >= BonusThreshold`
  - `int Bonus { get; }` = 달성 시 `BonusValue`, 아니면 0
  - `int Total { get; }` = 칸 점수 합 + `Bonus`
  - `int TotalIfRecorded(int score, int diceScore)` — 상태를 바꾸지 않고, 이 기록 뒤의 `Total`
  - `Reset()`은 점수만 지우고 `SetBonus` 설정은 유지

- [ ] **Step 1: 실패하는 테스트 추가**

```csharp
[Test] public void DiceScoreIsKeptApartFromScore()
{
    var card = new ScorecardState(2);
    card.TryRecord(0, 14, 9);
    card.TryRecord(1, 5);
    Assert.That(card.GetScore(0), Is.EqualTo(14));
    Assert.That(card.GetDiceScore(0), Is.EqualTo(9));
    Assert.That(card.GetDiceScore(1), Is.EqualTo(5));
    Assert.That(card.DiceSubtotal, Is.EqualTo(14));
    Assert.That(card.Total, Is.EqualTo(19));
}

[Test] public void BonusJoinsTotalWhenDiceSubtotalReachesThreshold()
{
    var card = new ScorecardState(3);
    card.SetBonus(20, 35);
    card.TryRecord(0, 10, 10);
    Assert.That(card.BonusEarned, Is.False);
    Assert.That(card.TotalIfRecorded(10, 10), Is.EqualTo(55));
    Assert.That(card.TotalIfRecorded(9, 9), Is.EqualTo(19));
    Assert.That(card.Total, Is.EqualTo(10), "TotalIfRecorded does not record");
    card.TryRecord(1, 10, 10);                      // exactly at the threshold
    Assert.That(card.BonusEarned, Is.True);
    Assert.That(card.Bonus, Is.EqualTo(35));
    Assert.That(card.Total, Is.EqualTo(55));
}

[Test] public void StickerScoreAloneDoesNotEarnBonus()
{
    var card = new ScorecardState(2);
    card.SetBonus(20, 35);
    card.TryRecord(0, 40, 10);
    card.TryRecord(1, 40, 9);
    Assert.That(card.BonusEarned, Is.False);
    Assert.That(card.Total, Is.EqualTo(80));
}

[Test] public void ResetClearsScoresButKeepsBonusSetup()
{
    var card = new ScorecardState(1);
    card.SetBonus(5, 35);
    card.TryRecord(0, 6, 6);
    card.Reset();
    Assert.That(card.Total, Is.Zero);
    Assert.That(card.DiceSubtotal, Is.Zero);
    Assert.That(card.BonusEarned, Is.False);
    Assert.That(card.BonusThreshold, Is.EqualTo(5));
    Assert.That(card.BonusValue, Is.EqualTo(35));
}

[Test] public void WithoutSetBonusNothingChanges()
{
    var card = new ScorecardState(1);
    card.TryRecord(0, 100, 100);
    Assert.That(card.BonusEarned, Is.False);
    Assert.That(card.Total, Is.EqualTo(100));
}
```

- [ ] **Step 2: 실행 → 컴파일 오류로 실패 확인**
- [ ] **Step 3: 구현.** 주사위 점수는 두 번째 `int?[]`에 둔다. 기존 `checked` 덧셈의 "넘치면 아무것도 기록하지 않음" 성질을 유지한다.
- [ ] **Step 4: `ScorecardStateTests` 전체 실행 → 기존 테스트 포함 통과**
- [ ] **Step 5: 커밋** — `feat: track dice scores and the subtotal bonus on the scorecard`

### Task 3: Null 재굴림 판정에 Bonus 반영

**Files:**
- Modify: `Assets/Scripts/Score/GameMasterTurnPlanner.cs:37`
- Test: `Assets/Tests/Editor/GameMasterTurnPlannerTests.cs`

**Interfaces:**
- Consumes: `ScorecardState.TotalIfRecorded(int score, int diceScore)`, `ScorecardState.SetBonus` (Task 2)

- [ ] **Step 1: 실패하는 테스트 추가.** 한 칸짜리 초이스 점수표, `SetBonus(5, 35)`, 목표 점수 40, 재굴림 한도 3. 5개 D6의 초이스는 항상 5 이상 30 이하이므로 Bonus 없이는 40에 못 미치고(재굴림함) Bonus가 들어가면 항상 40 이상이다.

```csharp
[Test] public void PlanFaces_StopsRerollingWhenBonusReachesTarget()
{
    var categories = new[] { YachtPointEnum.CHOICE };
    var card = new ScorecardState(1);
    card.SetBonus(5, 35);
    var rolls = new List<RollResolution>();
    GameMasterTurnPlanner.PlanFaces(FiveD6(), categories, card, 40, 3,
        RollResolver.Uniform(), new RollState(1, 1, 3, 0, 0), new Random(5), rolls, out int rerollsUsed);
    Assert.That(rerollsUsed, Is.Zero);
}
```

- [ ] **Step 2: 실행 → `rerollsUsed`가 0이 아니어서 실패 확인** (시드 5에서 첫 굴림 합이 30 미만이어야 한다. 실패하지 않으면 시드를 바꿔 실패하는 시드를 고른다.)
- [ ] **Step 3: 37행의 `scorecard.Total + (double)score >= targetAfterTurn`을 `scorecard.TotalIfRecorded(score, score) >= targetAfterTurn`으로 교체**
- [ ] **Step 4: `GameMasterTurnPlannerTests` 전체 실행 → 통과**
- [ ] **Step 5: 커밋** — `feat: count the subtotal bonus when Null decides to stop rerolling`

### Task 4: 게임 연결과 플레이 로그

> 시작 전: Global Constraints의 미커밋 파일 확인을 한다.

**Files:**
- Modify: `Assets/Scripts/Managers/GameManager.cs` (점수표 생성 ~282행, `TryCommitSlotScore` ~749행, `RecordOpponentScore` ~821행, `SelectOpponentProfile` ~1041행)
- Modify: `Assets/Scripts/Rolls/PlayLogEntries.cs`, `Assets/Scripts/Rolls/PlayLogWriter.cs:14,124`
- Create: `Assets/Scripts/Score/BonusProgress.cs`
- Test: `Assets/Tests/Editor/BonusProgressTests.cs`

**Interfaces:**
- Consumes: Task 1, Task 2의 멤버.
- Produces:
  - `public readonly struct BonusProgress { int Subtotal; int Threshold; int Value; bool Earned; float Fill; }` (`DieDiceDie.Score`), `public static BonusProgress From(ScorecardState card)` — `card`가 null이거나 기준이 0이면 전부 0/false. `Fill` = `Clamp01(Subtotal / Threshold)`.
  - `GameManager.PlayerBonus`, `GameManager.OpponentBonus` : `BonusProgress`
  - `GameManager.TryGetSlotDiceScore(int slotIndex, out int diceScore)` : `bool`
  - `TurnLogEntry` 생성자 끝에 `int bonus = 0`, 프로퍼티 `Bonus`; `turns.csv` 헤더 끝에 `,bonus`

- [ ] **Step 1: `BonusProgress.From` 실패 테스트** — null 카드 → `Threshold 0, Fill 0`; `SetBonus(20,35)` + 주사위 10 기록 → `Subtotal 10, Fill 0.5f, Earned false`; 주사위 30 기록 → `Fill 1f, Earned true, Value 35`.
- [ ] **Step 2: 실행 → 실패 확인**
- [ ] **Step 3: `BonusProgress` 구현 → 테스트 통과**
- [ ] **Step 4: `GameManager` 연결**
  - 플레이어 점수표를 만드는 곳(~282행)과 Null 점수표를 만드는 곳(~1041행) 바로 뒤에서 `card.SetBonus(SubtotalBonusRules.Threshold(칸 목록), SubtotalBonusRules.BonusValue())`. 칸 목록은 각각 `_activeYachtPointTypes`, `_opponentCategories`.
  - 플레이어 기록: `_scorecard.TryRecord(slotIndex, result.DisplayScore, result.BaseScore)`.
  - 두 `WriteTurn` 호출: 기록 전 `card.Bonus`와 기록 후 `card.Bonus`의 차이를 `bonus` 인자로 넘긴다.
  - `PlayerBonus`/`OpponentBonus`/`TryGetSlotDiceScore` 추가. 기존 멤버의 동작은 바꾸지 않는다.
- [ ] **Step 5: `PlayLogWriter`의 `TurnsHeader`와 `WriteTurn`에 `bonus` 열을 맨 끝에 추가**
- [ ] **Step 6: EditMode 테스트 전체 실행 → 통과(이번에 건드리지 않은 실패가 있으면 기존 실패인지 `git stash` 없이 실패 메시지로 판단해 보고)**
- [ ] **Step 7: 커밋** — `GameManager.cs`에 다른 세션의 변경이 남아 있으면 `git add -p`를 쓸 수 없으므로(대화형 금지) 커밋하지 말고 사용자에게 알린다. 깨끗하면 `feat: award the subtotal bonus to both scorecards and log it`

### Task 5: 번역 키

> 시작 전: `Strings.xlsx`/`Strings.json`이 커밋된 상태인지 확인한다.

**Files:**
- Modify: `Assets/Data/Localization/Strings.xlsx`, `Assets/Resources/Localization/Strings.json` (가져오기 도구 `Assets/Scripts/Localization/Editor/LocalizationImporter.cs`가 생성)

- [ ] **Step 1: 기존 `ui.scorecard.total` 행 옆에 세 행 추가** — `ui.scorecard.dice`(ko 주사위 / en Dice), `ui.scorecard.score`(ko 점수 / en Score), `ui.scorecard.bonus`(ko 보너스 / en Bonus). 다른 언어 열이 있으면 `ui.scorecard.total` 행이 채운 방식대로 채운다. 시트 구조·열 순서는 바꾸지 않는다.
- [ ] **Step 2: `LocalizationImporter`의 가져오기를 실행해 `Strings.json` 재생성** (메뉴 항목 또는 `execute_code`로 그 공개 메서드 호출)
- [ ] **Step 3: `LocalizationImporterTests` 및 번역 관련 테스트 실행 → 통과, `Strings.json`의 diff가 세 키뿐인지 확인**
- [ ] **Step 4: 커밋** — `feat: add scorecard dice, score and bonus strings`

### Task 6: 점수표 화면

> 시작 전: `UIPanelPrefabTests.cs`와 패널 프리팹이 커밋된 상태인지 확인한다. 프리팹은 MCP `execute_code`(`PrefabUtility.LoadPrefabContents` → 수정 → `SaveAsPrefabAsset`)로 편집한다. 글꼴·색은 `CasinoTheme`와 기존 합계 줄의 값을 쓴다.

**Files:**
- Create: `Assets/Scripts/UI/BonusProgressView.cs`, `Assets/Resources/UI/Elements/BonusProgress.prefab`
- Modify: `Assets/Scripts/UI/Container/YachtPointContainer.cs`, `Assets/Resources/UI/Containers/YachtPointContainerOnes.prefab`
- Modify: `Assets/Scripts/UI/Panel/YachtPaperPanel.cs`, `Assets/Resources/UI/Panel/YachtPaperPanel.prefab`
- Modify: `Assets/Scripts/UI/Panel/GameMasterScorePanel.cs`, `Assets/Resources/UI/Panel/GameMasterScorePanel.prefab`
- Test: `Assets/Tests/Editor/BonusProgressViewTests.cs`, `Assets/Tests/Editor/UIPanelPrefabTests.cs`

**Interfaces:**
- Consumes: `BonusProgress`, `GameManager.PlayerBonus`/`OpponentBonus`/`TryGetSlotDiceScore` (Task 4); 번역 키 (Task 5).
- Produces: `public sealed class BonusProgressView : MonoBehaviour` (`DieDiceDie.UI`) — 직렬화 필드 `TMP_Text label`, `TMP_Text valueText`, `TMP_Text progressText`, `Image fill`; `public void Show(BonusProgress progress)`.

**화면 규칙**
- `BonusProgressView.Show`: `label` = `ui.scorecard.bonus` 번역, `valueText` = `"+35"`(`progress.Value`), `progressText` = `"18 / 63"`, `fill.fillAmount = progress.Fill`. 달성 전 `valueText` 색은 `YachtPointContainer.EmptyScoreColor`, 달성 후 `CommittedScoreColor`. `Threshold == 0`이면 `progressText`는 `YachtPointContainer.EmptyScoreText`, 막대 0.
- 프리팹 `BonusProgress`: 한 줄(왼쪽 label+value, 오른쪽 progress) 아래에 얇은 막대(배경 Image + `Image.Type.Filled` 가로 fill).
- `YachtPointContainer`: 직렬화 필드 `TMP_Text dicePointText` 추가. 기록됨 → 주사위 점수는 `TryGetSlotDiceScore`, 미리보기 → `result.BaseScore`, 빈 칸 → `EmptyScoreText`. 색은 `pointText`와 같은 규칙. 기록됐거나 미리보기일 때 두 값이 다르면 `pointText`만 `CasinoTheme`의 붉은 강조색. 기존 `BasePoints` 프로퍼티는 주사위 점수를 담도록 유지한다(기록된 칸도).
- 칸 프리팹: 점수 상자 왼쪽에 같은 모양의 더 좁은 상자 + 텍스트. 족보 이름이 잘리지 않게 이름 영역을 줄인다.
- `YachtPaperPanel` 프리팹: 칸 영역 위에 열 제목 두 개(`ui.scorecard.dice`, `ui.scorecard.score`, 각 상자 위에 정렬), 합계 줄 위 빈자리에 `BonusProgress` 인스턴스. 패널은 `CategoryScoresChanged`에서 `Show(GameManager.Instance.PlayerBonus)`.
- `GameMasterScorePanel` 프리팹: 합계 줄 위 같은 자리에 `BonusProgress` 인스턴스. `Refresh()`에서 `Show(game.OpponentBonus)`. 행은 바꾸지 않는다.

- [ ] **Step 1: `BonusProgressViewTests` 실패 테스트** — 코드로 뷰와 자식(TMP 3개, Image 1개)을 만들고 리플렉션 없이 설정할 수 있도록 뷰에 `#if UNITY_EDITOR` `EditorSet(...)`(기존 `StickerDefinition.EditorSet` 방식)을 둔다. 검증: `default(BonusProgress)` → `fillAmount 0`, 진행 텍스트 `EmptyScoreText`; 진행 18/63 → 텍스트 `"18 / 63"`, `"+35"`, 색 `EmptyScoreColor`; 달성 → `fillAmount 1`, 색 `CommittedScoreColor`.
- [ ] **Step 2: 실행 → 실패 확인**
- [ ] **Step 3: `BonusProgressView` 구현 → 통과**
- [ ] **Step 4: `BonusProgress.prefab` 생성, `YachtPointContainer` 코드와 칸 프리팹 수정**
- [ ] **Step 5: 두 패널 코드와 프리팹 수정**
- [ ] **Step 6: `UIPanelPrefabTests`에 검증 추가** — 세 프리팹(칸, 두 패널)의 새 직렬화 참조(`dicePointText`, 각 패널의 `BonusProgressView`와 그 네 필드)가 null이 아님. 기존 테스트의 검사 방식을 따른다.
- [ ] **Step 7: EditMode 테스트 전체 실행 → 통과**
- [ ] **Step 8: 커밋** — `feat: show dice scores and bonus progress on both scorecards`

### Task 7: 플레이 확인과 스크린샷

**Files:**
- Create: `docs/thesis-screenshots/subtotal/01_bonus_in_progress.png`, `02_bonus_earned.png`, `03_null_bonus_earned.png`, `README.md`(각 장면 한 줄 설명)

- [ ] **Step 1: 활성 씬과 `isDirty` 확인 후 플레이 모드 진입, 대결 시작**
- [ ] **Step 2: 확인 항목** — (a) 빈 칸·미리보기·기록 상태에서 두 열이 규칙대로 보임, (b) 스티커가 붙은 칸에서 두 값이 다르고 실제 점수가 강조색(스티커가 없으면 `execute_code`로 `StickerBoard.Apply`), (c) 소계가 63에 닿는 기록 직후 합계가 35 늘고 막대가 가득 참, (d) Null 점수표도 같은 방식으로 동작, (e) 상점에서 족보를 바꾼 다음 대결에서 기준 숫자가 새 칸 목록의 합으로 바뀜, (f) 콘솔에 새 오류 없음.
- [ ] **Step 3: 세 장면을 캡처해 저장, 플레이 모드 종료**
- [ ] **Step 4: 커밋** — `docs: subtotal bonus screenshots`
