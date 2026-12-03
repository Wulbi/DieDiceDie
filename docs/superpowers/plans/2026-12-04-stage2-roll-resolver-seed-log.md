# 2단계: 굴림 결정 지점, 시드, 기록 Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** 플레이어와 상대의 모든 굴림 눈값을 순수 C# 부품 한 곳(`RollResolver`)에서 정한다. 플레이어 굴림도 런 시드로 재현되게 하고, 굴림·턴·대결·런을 CSV로 기록하며, 방금 굴림의 확률을 보여주는 개발용 창을 단다.

**Architecture:** 새 폴더 `Assets/Scripts/Rolls/`(네임스페이스 `DieDiceDie.Rolls`)에 화면·물리와 무관한 `RollResolver`, 보정 모듈 자리인 `IRollAdjuster`, 기록 부품 `PlayLogWriter`를 둔다. 이 단계에는 보정 모듈이 하나도 없다(조건 이름 `none`). `DiceTray`는 더 이상 눈값을 뽑지 않고 항상 `selectedFaces`를 받는다. `GameManager`가 굴림 직전에 `RollResolver`를 부르고 결과를 `DiceTray`에 넘긴 뒤 기록한다. 상대 턴 계획(`GameMasterTurnPlanner`)도 논리적 굴림마다 같은 `RollResolver`를 부른다. 3단계 시뮬레이터가 이 부품들을 그대로 쓴다.

**Tech Stack:** Unity 6000.3.10f1, C#, NUnit EditMode 테스트 (`Assets/Tests/Editor`, 어셈블리 `DieDiceDie.Score.Tests`), MCP for Unity(`http://127.0.0.1:8080/mcp`).

**Spec:** `docs/superpowers/specs/2026-12-03-run-structure-and-probability-systems-design.md` 5.2절, 7절("2단계 계획에 넣을 것")

## Global Constraints

- 보정 모듈이 하나도 없으면 결과는 균등 무작위와 통계적으로 같아야 한다. 이 단계의 조건 이름은 `none`이다.
- `DiceTray`는 눈값을 직접 뽑지 않는다. 튜토리얼의 지정 눈값은 예외로 유지한다(튜토리얼 굴림은 `RollResolver`를 거치지 않고 기록하지도 않는다).
- 플레이어 굴림용 난수원은 런 시드에서 파생한다. 기존 `_profileRandom`, `_opponentRollRandom`의 파생 순서와 값은 바꾸지 않는다(새 난수원은 그 둘 다음에 `runRandom.Next()`로 만든다).
- 물리 연출용 난수(힘, 회전, 생성 회전)는 재현 대상이 아니다. `UnityEngine.Random`을 그대로 쓴다.
- 기록 필드(스펙 5.2 그대로):
  - 굴림: 런 시드, 조건 이름, 대결 번호, 턴, 주체, 굴림 순번, 주사위별 (면 구성, 고정 여부, 보정 전 확률, 보정 후 확률, 개입 모듈, 결과 눈값)
  - 턴: 고른 칸과 족보, 기록 점수, 사용한 리롤 수
  - 대결: 대결 번호, 같은 번호에서의 시도 순번(무승부 재대결마다 증가), 밴드 이름, 상대 목표 점수, 양쪽 최종 점수, 결과(승, 무, 패)
  - 상대의 리롤은 한 번에 계획되지만 논리적 굴림마다 한 줄씩 기록한다.
  - 런: 도달한 대결 번호, 클리어 여부, 누적 점수. `StartNewRun`이 진행도를 초기화하기 전에 기록한다.
- 저장 형식은 CSV(UTF-8, 쉼표 구분, 소수점은 `CultureInfo.InvariantCulture`)다. 실제 플레이는 `Application.persistentDataPath/PlayLogs/<yyyyMMdd_HHmmss>/`에 쓴다. 시뮬레이션 출력 경로 `SimOutput/`는 3단계가 쓰지만, 이 단계에서 `.gitignore`에 `/SimOutput/`를 추가해 둔다.
- 개발용 창은 F2로 켜고 끄며 기본은 꺼짐이다. 일반 플레이 화면에는 조건 이름이나 확률이 보이지 않는다.
- 이 계획이 명시한 파일만 수정한다. 커밋하면 안 되는 경로: `Packages/*`, `ProjectSettings/*`, `.claude/`, `Assets/_Recovery*`, `UModelerXPackages/`, `docs/concept-art/`, `.superpowers/`.
- `Assets/` 아래 새 파일은 Unity가 만든 `.meta`를 함께 커밋한다. 커밋은 `git add <파일>`로 지정한다. 커밋 메시지는 영어이고 끝에 `Co-Authored-By: Claude Opus 5.5 <noreply@anthropic.com>`를 붙인다.

**테스트 실행:** Unity 에디터가 열려 있으므로 MCP로 실행한다. 먼저 `refresh_unity`(`{"mode":"force","scope":"all","compile":"request","wait_for_ready":true}`)로 컴파일하고 `read_console`(`types:["error"]`)에서 `error CS`가 없는지 본다. 그다음 `run_tests`(`{"mode":"EditMode"}`)로 받은 `job_id`를 `get_test_job`으로 끝날 때까지 확인한다. 기존 88개 + 이 계획의 새 테스트가 모두 통과해야 한다. (`.glb`/`.gltf` 임포터 충돌 오류 두 줄은 다른 작업에서 온 기존 오류라 무시한다.)

## Review Focus

1. **고정 주사위가 섞인 리롤:** 5개 중 2개를 고정하고 리롤하면 `RollResolver`에는 굴리는 3개만 들어가고, `DiceTray`가 같은 순서의 3개 주사위에 눈값을 넣어야 한다. 순서가 어긋나면 기록된 눈값과 화면의 눈값이 달라진다. → Task 2 테스트 `CollectRollingDice_SkipsFixedDiceInTrayOrder`, Task 4 플레이 확인(기록 CSV의 결과 눈값 = 화면 눈값)
2. **굴림 실패가 난수를 소비하지 않음:** 주사위가 아직 구르는 중에 Space를 눌러 굴림이 거절되면 `RollResolver`를 부르지 않아야 한다. 그래야 같은 입력이면 같은 눈값이 나온다. → Task 2에서 `TryCollectRollingDice`가 false면 해결하지 않음, 테스트 `CollectRollingDice_FailsWhileAnyDieIsRolling`
3. **면 수가 6이 아닌 주사위와 바뀐 면 값:** 상점에서 면 값을 바꾼 주사위나 D4 같은 주사위도 확률 배열 길이가 면 수와 같고 결과 눈값이 바뀐 면 값이어야 한다. → Task 1 테스트 `Resolve_UsesEachDiesOwnFaceCountAndValues`
4. **무승부 재대결 순번과 런 종료 기록:** 무승부 뒤 재대결은 시도 순번 2가 되고 대결 번호는 그대로여야 하며, 패배·포기·중단 뒤 새 런이 시작되기 전에 런 한 줄이 기록돼야 한다. → Task 2 테스트 `RecordTie_IncrementsAttemptWithoutAdvancingDuel`, `RecordWin_ResetsAttempt`, Task 4 플레이 확인
5. **기록이 게임을 멈추지 않음:** 기록 폴더를 만들 수 없거나 쓰기가 실패해도 게임은 계속돼야 한다(경고 한 번만 남기고 기록 끔). → Task 3 테스트 `Writer_DisabledWhenDirectoryCannotBeCreated`

---

### Task 1: `RollResolver` 순수 부품

**Files:**
- Create: `Assets/Scripts/Rolls/RollActor.cs`, `Assets/Scripts/Rolls/RollRequest.cs`, `Assets/Scripts/Rolls/IRollAdjuster.cs`, `Assets/Scripts/Rolls/RollResolution.cs`, `Assets/Scripts/Rolls/RollResolver.cs`
- Test: `Assets/Tests/Editor/RollResolverTests.cs`

**Interfaces:**
- Produces (네임스페이스 `DieDiceDie.Rolls`, 모두 `public`):
  - `enum RollActor { Player, Opponent }`
  - `sealed class RollRequest` — 생성자 `RollRequest(RollActor actor, IReadOnlyList<int[]> rollingFaceValues, IReadOnlyList<int> fixedValues, RollState state)`. 속성 `Actor`, `RollingFaceValues`(굴리는 주사위마다 면 값 배열, 배열 길이 = 면 수), `FixedValues`(고정된 주사위 눈값), `State`.
  - `readonly struct RollState` — 생성자 `(int duel, int turn, int rerollsRemaining, int playerTotal, int opponentTotal)`, 같은 이름의 속성. 4단계 보정 모듈의 입력이다.
  - `interface IRollAdjuster { string Name { get; } bool Adjust(RollRequest request, int dieIndex, double[] weights); }` — `weights`를 제자리에서 고치고, 바꿨으면 true를 반환한다.
  - `sealed class DieRollRecord` — `int[] FaceValues`, `double[] BaseProbabilities`, `double[] FinalProbabilities`, `string[] Modules`(개입한 모듈 이름, 없으면 빈 배열), `int FaceIndex`, `int Value`.
  - `sealed class RollResolution` — `RollRequest Request`, `IReadOnlyList<DieRollRecord> Dice`, `int[] FaceIndices`(굴리는 주사위 순서대로), `string Condition`.
  - `sealed class RollResolver` — 생성자 `RollResolver(string condition, IReadOnlyList<IRollAdjuster> adjusters)`, `static RollResolver Uniform()`(조건 `"none"`, 모듈 없음), `string Condition { get; }`, `RollResolution Resolve(RollRequest request, System.Random random)`.

- [ ] **Step 1: 실패하는 테스트 작성** — `RollResolverTests`:
  - `Resolve_SameSeedGivesSameFaces`: 6면 주사위 5개, 시드 1234의 `System.Random` 두 개로 각각 `Uniform().Resolve` → `FaceIndices`가 같다.
  - `Resolve_WithoutAdjusters_IsUniformAndUnchanged`: 6면 주사위 1개를 60000번 해결(시드 7) → 각 면 횟수가 10000 ± 400 안이고, 모든 기록에서 `BaseProbabilities`와 `FinalProbabilities`가 각각 1/6(±1e-9), `Modules.Length == 0`, `Condition == "none"`.
  - `Resolve_AppliesAdjusterAndRecordsItsName`: 0번 면 가중치를 0으로 만드는 테스트용 모듈(`Name = "ZeroFirst"`) → 1000번 해결해도 `FaceIndex != 0`, `FinalProbabilities[0] == 0`, 나머지는 0.2(±1e-9), `BaseProbabilities`는 여전히 1/6, `Modules`는 `{"ZeroFirst"}`.
  - `Resolve_AdjusterReturningFalseIsNotRecorded`: 아무것도 안 바꾸고 false를 반환하는 모듈 → `Modules.Length == 0`.
  - `Resolve_UsesEachDiesOwnFaceCountAndValues`: 면 값 `{1,1,6,6}`(4면)과 `{2,3,4,5,6,6}`(6면) → 기록의 확률 배열 길이 4와 6, `Value == FaceValues[FaceIndex]`.
  - `Resolve_RejectsAllZeroWeights`: 모든 가중치를 0으로 만드는 모듈 → `InvalidOperationException`.

- [ ] **Step 2: 테스트 실행, 실패 확인** — 컴파일 오류(형식 없음)로 실패한다.

- [ ] **Step 3: 구현** — `Resolve`는 굴리는 주사위마다 가중치 배열을 1.0으로 채워 보정 전 확률을 기록하고, 모듈을 등록 순서대로 호출한 뒤 보정 후 확률을 기록하고, `random.NextDouble() * 합계`의 누적 위치로 면을 고른다(주사위마다 `NextDouble` 정확히 한 번). 음수 가중치가 나오면 `InvalidOperationException`. 확률은 가중치를 합계로 나눈 값이다.

- [ ] **Step 4: 테스트 실행, 통과 확인**

- [ ] **Step 5: Commit**

```bash
git add Assets/Scripts/Rolls Assets/Scripts/Rolls.meta Assets/Tests/Editor/RollResolverTests.cs Assets/Tests/Editor/RollResolverTests.cs.meta
git commit -m "feat: add RollResolver as the single roll decision point"
```

### Task 2: 게임을 `RollResolver`에 연결하고 런 시드로 재현

**Files:**
- Modify: `Assets/Scripts/Dice/DiceTray.cs` (`_faceRandom` 제거, `TryCollectRollingDice` 추가, `TryRollDice`는 `selectedFaces` 필수)
- Modify: `Assets/Scripts/Score/GameMasterTurnPlanner.cs` (`public`으로, 면 값 배열과 `RollResolver`를 받게)
- Modify: `Assets/Scripts/Growth/RunProgress.cs` (시도 순번)
- Modify: `Assets/Scripts/Managers/GameManager.cs`
- Test: `Assets/Tests/Editor/DiceTrayRollingTests.cs`(새), `Assets/Tests/Editor/GameMasterTurnPlannerTests.cs`(새), `Assets/Tests/Editor/RunProgressTests.cs`

**Interfaces:**
- Consumes: Task 1의 `RollResolver`, `RollRequest`, `RollState`, `RollResolution`, `RollActor`.
- Produces:
  - `DiceTray.TryCollectRollingDice(List<Die> rolling, List<int> fixedValues) : bool` — `TryRollDice`와 같은 순서(`_dice` 순서, null·고정 제외)로 굴릴 주사위를 모은다. 어느 주사위든 구르는 중이거나 면 수가 0이면 false. 굴릴 주사위가 0개여도 false. `fixedValues`에는 `GetFixedDice()`의 `TopValue`를 넣는다.
  - `DiceTray.TryRollDice(bool reroll, bool quick, IReadOnlyList<int> selectedFaces)` — `selectedFaces`가 null이면 false.
  - `GameMasterTurnPlanner.PlanFaces(IReadOnlyList<int[]> diceFaceValues, IReadOnlyList<YachtPointEnum> categories, ScorecardState scorecard, int targetScore, int rerollLimit, RollResolver resolver, RollState state, System.Random random, List<RollResolution> rolls, out int rerollsUsed) : int[]` — 첫 굴림과 리롤마다 `resolver.Resolve`를 한 번 부르고(리롤은 keep 값이 아닌 주사위만 굴리는 주사위로, keep 값 주사위는 `fixedValues`로) 그 결과를 `rolls`에 차례로 넣는다. 멈춤 조건과 keep 규칙은 지금과 같다. `RollState.RerollsRemaining`은 그 굴림 시점의 남은 리롤 수로 채운다.
  - `RunProgress.Attempt : int` (1부터), `RunProgress.RecordTie()` — 시도 순번 +1. `RecordWin()`과 `Reset()`은 1로 되돌린다.
  - `DiceTray.CollectRolling<T>(IReadOnlyList<T> dice, Func<T,bool> isFixed, Func<T,bool> isRolling, Func<T,int> faceCount, List<T> rolling) : bool` — `public static`. `TryCollectRollingDice`와 `TryRollDice`가 함께 쓰는 수집 규칙(null 제외, 고정 제외, 순서 유지, 구르는 중이거나 면 수 0이면 false, 0개면 false). `Die` 없이 테스트하려고 분리한다.
  - `GameManager`: `public RollResolution LastRoll { get; }`, `public string RollCondition => _rollResolver.Condition`, `public int CurrentAttempt => _run.Attempt`, `public event Action<RollResolution> RollResolved`(플레이어·상대 논리적 굴림마다 한 번).

- [ ] **Step 1: 실패하는 테스트 작성**
  - `RunProgressTests`: `RecordTie_IncrementsAttemptWithoutAdvancingDuel`(Attempt 1 → RecordTie 두 번 → 3, `CurrentDuel` 그대로), `RecordWin_ResetsAttempt`, `Reset_ResetsAttempt`.
  - `GameMasterTurnPlannerTests`: `PlanFaces_SameSeedSameFacesAndRolls`(같은 시드 두 번 → 같은 면과 같은 `rolls` 개수), `PlanFaces_RecordsOneResolutionPerLogicalRoll`(`rerollLimit` 2, 목표 점수를 매우 높게 → `rolls.Count == rerollsUsed + 1`, 두 번째 해결의 `RollingFaceValues.Count + FixedValues.Count == 5`), `PlanFaces_NoRerollBandRollsOnce`(`rerollLimit` 0 → `rolls.Count == 1`).
  - `DiceTrayRollingTests`(`CollectRolling`을 `(string name, bool fixed, bool rolling, int faces)` 튜플 목록으로 시험): `CollectRollingDice_SkipsFixedDiceInTrayOrder`(A 고정 아님, B 고정, C 고정 아님 → `{A, C}`), `CollectRollingDice_FailsWhileAnyDieIsRolling`(고정된 주사위가 아닌 하나가 구르는 중 → false), `CollectRollingDice_FailsWhenNothingToRoll`(모두 고정 → false).

- [ ] **Step 2: 테스트 실행, 실패 확인**

- [ ] **Step 3: `DiceTray`, `GameMasterTurnPlanner`, `RunProgress` 구현**

- [ ] **Step 4: `GameManager` 연결**
  - `ResetGameProgress`: `_opponentRollRandom` 다음 줄에 `_playerRollRandom = new System.Random(runRandom.Next());`.
  - 필드 `readonly RollResolver _rollResolver = RollResolver.Uniform();`, 턴 안의 굴림 순번 `_rollIndexThisTurn`(턴 시작·`BeginRound`에서 0).
  - `RollDice`(튜토리얼이 아닐 때): 주사위 생성 후 `TryCollectRollingDice`가 false면 지금처럼 정리하고 반환(난수 소비 없음). true면 `RollState(CurrentDuel, _currentTurn, _rerollsRemaining, TotalPoint, OpponentTotal)`로 해결해 `FaceIndices`를 `TryRollDice`에 넘긴다. 성공하면 `_rollIndexThisTurn++`, `LastRoll` 갱신, `RollResolved` 호출.
  - `PlayOpponentTurn`: `_opponentTemplates`의 면 값 배열을 만들어 새 `PlanFaces`를 부르고, 받은 `rolls`마다 `LastRoll` 갱신과 `RollResolved`를 순서대로 호출한다.
  - `ContinueFromRoundResult`의 `Tie` 분기에서 `_run.RecordTie()`.

- [ ] **Step 5: 테스트 실행, 통과 확인** — 전체 EditMode.

- [ ] **Step 6: Commit**

```bash
git add Assets/Scripts/Dice/DiceTray.cs Assets/Scripts/Score/GameMasterTurnPlanner.cs Assets/Scripts/Growth/RunProgress.cs Assets/Scripts/Managers/GameManager.cs Assets/Tests/Editor/RunProgressTests.cs Assets/Tests/Editor/GameMasterTurnPlannerTests.cs Assets/Tests/Editor/GameMasterTurnPlannerTests.cs.meta Assets/Tests/Editor/DiceTrayRollingTests.cs Assets/Tests/Editor/DiceTrayRollingTests.cs.meta
git commit -m "feat: route player and opponent rolls through RollResolver with seeded player rolls"
```

### Task 3: CSV 기록

**Files:**
- Create: `Assets/Scripts/Rolls/PlayLogWriter.cs`, `Assets/Scripts/Rolls/PlayLogEntries.cs`
- Modify: `Assets/Scripts/Managers/GameManager.cs`, `.gitignore` (`/SimOutput/` 한 줄)
- Test: `Assets/Tests/Editor/PlayLogWriterTests.cs`

**Interfaces:**
- Consumes: Task 1 `RollResolution`, Task 2 `GameManager.RollResolved`, `RunProgress.Attempt`.
- Produces (`DieDiceDie.Rolls`):
  - `readonly struct LogContext(int runSeed, string condition, int duel, int attempt, int turn)` — 같은 이름의 속성.
  - `readonly struct TurnLogEntry(LogContext context, RollActor actor, int slot, string category, int score, int baseScore, int rerollsUsed)`
  - `readonly struct DuelLogEntry(LogContext context, string band, int targetScore, int playerTotal, int opponentTotal, string outcome)` — outcome은 `win`/`tie`/`loss`/`interrupted`.
  - `readonly struct RunLogEntry(int runSeed, string condition, int reachedDuel, bool cleared, int totalGamePoint)`
  - `sealed class PlayLogWriter : IDisposable` — 생성자 `PlayLogWriter(string directory)`(폴더를 만들고 네 파일에 머리줄을 쓴다; 실패하면 `Enabled = false`, `Debug.LogWarning` 한 번), 테스트용 생성자 `PlayLogWriter(TextWriter rolls, TextWriter turns, TextWriter duels, TextWriter runs)`. 메서드 `WriteRoll(LogContext, int rollIndex, RollResolution)`, `WriteTurn(TurnLogEntry)`, `WriteDuel(DuelLogEntry)`, `WriteRun(RunLogEntry)`, `bool Enabled`. 쓸 때마다 `Flush`한다. 쓰기 중 예외가 나면 `Enabled = false`로 바꾸고 경고 한 번.
- 파일과 열(머리줄 그대로):
  - `rolls.csv`: `run_seed,condition,duel,attempt,turn,actor,roll_index,die_index,faces,fixed,base_probs,final_probs,modules,value` — 주사위 한 개가 한 줄이다. 굴리는 주사위가 먼저(die_index 0부터), 고정 주사위가 그 뒤에 `fixed=1`, 확률·모듈 칸은 빈 값으로 온다. `faces`·`base_probs`·`final_probs`·`modules`는 `;`로 잇고, 확률은 소수 넷째 자리(`0.1667`). actor는 `player`/`opponent`.
  - `turns.csv`: `run_seed,condition,duel,attempt,turn,actor,slot,category,score,base_score,rerolls_used`
  - `duels.csv`: `run_seed,condition,duel,attempt,band,target_score,player_total,opponent_total,outcome`
  - `runs.csv`: `run_seed,condition,reached_duel,cleared,total_game_point`
  - 쉼표·따옴표·줄바꿈이 들어간 문자열 칸은 큰따옴표로 감싸고 안의 큰따옴표는 두 번 쓴다.

- [ ] **Step 1: 실패하는 테스트 작성** — `PlayLogWriterTests`(`StringWriter` 네 개 사용):
  - `Headers_AreWrittenOnce`: 생성 직후 각 writer 첫 줄이 위 머리줄과 같다.
  - `WriteRoll_WritesOneLinePerDieIncludingFixed`: 굴리는 주사위 2개 + 고정 값 `{4}`인 해결 → 머리줄 뒤 3줄, 마지막 줄 `fixed` 칸 1, `value` 4, 첫 줄 `base_probs`가 `0.1667;0.1667;0.1667;0.1667;0.1667;0.1667`.
  - `Numbers_UseInvariantCulture`: `CultureInfo.CurrentCulture`를 `de-DE`로 바꾼 상태에서 써도 `0.1667`(쉼표 아님). 테스트 끝에 원래 문화권으로 되돌린다.
  - `TextFields_AreQuoted`: band 이름 `Tac,tical "A"` → `"Tac,tical ""A"""`.
  - `Writer_DisabledWhenDirectoryCannotBeCreated`: 기존 파일 경로를 폴더로 넘기면 `Enabled == false`이고 `WriteRun`이 예외 없이 끝난다(`LogAssert.Expect(LogType.Warning, ...)`로 경고 한 번 확인).

- [ ] **Step 2: 테스트 실행, 실패 확인**

- [ ] **Step 3: `PlayLogWriter` 구현**

- [ ] **Step 4: `GameManager` 연결**
  - `Start`에서 `Application.persistentDataPath/PlayLogs/<yyyyMMdd_HHmmss>`로 writer를 만들고 `OnDestroy`에서 `Dispose`.
  - 굴림: `RollResolved`가 일어나는 지점에서 `WriteRoll`(roll_index는 플레이어는 `_rollIndexThisTurn - 1`, 상대는 `rolls` 안의 순서).
  - 턴: 플레이어는 `TryCommitSlotScore`에서 기록 성공 직후 (`rerollsUsed = _rollIndexThisTurn - 1`, `score = result.DisplayScore`, `baseScore = result.BaseScore`). 상대는 `RecordOpponentScore`에서(`baseScore = score`, 상대는 퍽이 없다).
  - 대결: `CompleteRound` 맨 앞에서(튜토리얼 중에는 기록하지 않음). `RecordWin`보다 먼저 쓰므로 duel·attempt는 그 대결의 값이다.
  - 런: `StartNewRun` 맨 앞, `ResetGameProgress` 전에. `reached_duel = CurrentDuel`, `cleared = RunCleared`, `total_game_point = TotalGamePoint`.
  - 튜토리얼 굴림·점수는 기록하지 않는다.

- [ ] **Step 5: 테스트 실행, 통과 확인** — 전체 EditMode.

- [ ] **Step 6: Commit**

```bash
git add Assets/Scripts/Rolls/PlayLogWriter.cs Assets/Scripts/Rolls/PlayLogWriter.cs.meta Assets/Scripts/Rolls/PlayLogEntries.cs Assets/Scripts/Rolls/PlayLogEntries.cs.meta Assets/Scripts/Managers/GameManager.cs Assets/Tests/Editor/PlayLogWriterTests.cs Assets/Tests/Editor/PlayLogWriterTests.cs.meta .gitignore
git commit -m "feat: log rolls, turns, duels and runs to CSV"
```

### Task 4: 개발용 확률 창과 플레이 검증

**Files:**
- Create: `Assets/Scripts/Rolls/RollDebugOverlay.cs`
- Modify: `Assets/Scripts/Managers/GameManager.cs` (`Awake`에서 `gameObject.AddComponent<RollDebugOverlay>()`, 씬 파일은 건드리지 않음)
- Create: `docs/thesis-screenshots/stage2/01_roll_debug_overlay.png`
- Test: `Assets/Tests/Editor/RollDebugOverlayTests.cs`

**Interfaces:**
- Consumes: `GameManager.LastRoll`, `GameManager.RollCondition`, `GameManager.RollResolved`.
- Produces: `RollDebugOverlay : MonoBehaviour` — F2(입력 시스템 `Keyboard.current.f2Key`, 구 입력 `KeyCode.F2`; `GameManager`의 Shift/Space 처리와 같은 `#if ENABLE_INPUT_SYSTEM` 방식)로 켜고 끈다. 기본 꺼짐. `OnGUI`로 화면 왼쪽 위에 조건 이름, 주체, 대결/턴/굴림 순번, 주사위마다 "면 값: 보정 전 % → 적용 %"와 개입 모듈을 그린다. 고정 주사위는 "고정 4"처럼 한 줄.

- [ ] **Step 1: 구현** (IMGUI라 단위 테스트 없음. 표시 문자열을 만드는 `public static string Format(RollResolution roll)`을 분리하고 그것만 테스트한다.)
- [ ] **Step 2: 테스트** — `RollDebugOverlayTests.Format_ShowsBaseAndFinalPercentPerFace`: 6면 균등 해결 → 문자열에 `none`과 `16.7% → 16.7%`가 들어 있다. 전체 EditMode 실행, 모두 통과.
- [ ] **Step 3: 플레이 확인** (MCP. 플레이 전에 활성 씬이 `Assets/Scenes/Game.unity`, `isDirty=false`, `isPlaying=false`인지 확인하고, 이미 플레이 중이면 중단하고 보고한다. 끝나면 플레이 모드를 끈다.)
  - `GameManager.StartGame()` → 대사 창을 닫고(`GameMasterDialogue._view`의 `_blocking=false`, 비활성화) → 굴림 → 주사위 2개 고정 → 리롤 → 점수 기록 → 상대 턴 끝까지.
  - 기록 폴더의 `rolls.csv`에서 플레이어 리롤 줄의 `value`가 화면 `TopValues`와 같고, 고정 주사위 2개가 `fixed=1`로 있는지 확인한다(Review Focus 1).
  - 상대 줄이 `rerolls_used + 1`개의 roll_index로 있는지 확인한다.
  - F2를 켠 화면을 `01_roll_debug_overlay.png`로 저장한다(F2 대신 `RollDebugOverlay`의 `Visible`을 리플렉션 또는 공개 속성으로 켜도 된다).
  - 포기(`ForfeitRun`) → 계속 → `runs.csv`에 한 줄, `duels.csv`의 outcome `loss`.
  - 콘솔 오류 0개(기존 임포터 오류 두 줄 제외). `Assets/Screenshots`와 `.meta`는 지운다.
- [ ] **Step 4: Commit**

```bash
git add Assets/Scripts/Rolls/RollDebugOverlay.cs Assets/Scripts/Rolls/RollDebugOverlay.cs.meta Assets/Scripts/Managers/GameManager.cs Assets/Tests/Editor/RollDebugOverlayTests.cs Assets/Tests/Editor/RollDebugOverlayTests.cs.meta docs/thesis-screenshots/stage2
git commit -m "feat: add F2 roll probability overlay and verify stage 2 logs"
```
