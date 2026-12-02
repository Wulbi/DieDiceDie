# 1단계: 10대결 런 골조 Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** 런을 10번의 대결로 만들고, 대결 번호에 따라 상대 밴드가 정해지며, 패배 또는 10승 클리어로 런이 끝나게 한다.

**Architecture:** 런 진행도는 화면과 무관한 순수 클래스 `RunProgress`가 가진다. 상대 밴드는 `GameMasterScoreProfile`이 대결 번호를 받아 해당 범위의 밴드 중에서 기존 가중치 추첨으로 고른다. `GameManager`는 둘을 연결하고, `GamePanel`은 진행도를 표시한다.

**Tech Stack:** Unity 6000.3.10f1, C#, NUnit EditMode 테스트 (`Assets/Tests/Editor`, 어셈블리 `DieDiceDie.Score.Tests`).

**Spec:** `docs/superpowers/specs/2026-12-03-run-structure-and-probability-systems-design.md` 5.1절

## Global Constraints

- 런은 10번의 대결이다. 한 번 지면 런이 끝나고, 10번을 모두 이기면 클리어로 끝난다.
- 임시 난이도 곡선: 대결 1~3은 Standard, 4~7은 Tactical, 8~10은 Veteran. 밴드의 점수·리롤·주사위 수치는 바꾸지 않는다.
- 무승부는 같은 상대와 재대결하고 대결 번호는 오르지 않는다.
- 6턴 6칸 점수표, 승리 후 상점 구조는 바꾸지 않는다.
- 상대의 목표 점수 범위는 화면 어디에도 표시하지 않는다. 밴드 이름, 주사위 구성, 리롤 횟수는 표시한다.
- 밴드 추첨은 런 시드(`_profileRandom`)를 따른다.
- 보정 로직(DDA, 니어미스, Pity)과 기록 기능은 이 단계에 넣지 않는다.
- 이 계획이 명시한 파일만 수정한다. 작업 트리에 이 계획과 무관한 변경이 있어도 건드리지 않는다.
- `Assets/` 아래에 새 파일을 만들면 Unity가 생성한 `.meta` 파일을 함께 커밋한다. 테스트 실행 명령이 Unity를 띄우므로 그때 생성된다.
- 커밋은 `git add <이 태스크의 파일>`로 파일을 지정해서 한다. `git add -A`와 `git add .`는 쓰지 않는다.

**테스트 실행 명령** (Unity 에디터가 이 프로젝트를 열고 있으면 실패하므로 닫고 실행한다. 종료 코드 0이 통과다.):

```bash
"/c/Program Files/Unity/Hub/Editor/6000.3.10f1/Editor/Unity.exe" -batchmode -projectPath . -runTests -testPlatform EditMode -testFilter "<테스트 클래스 이름>" -testResults Logs/editmode-results.xml -logFile Logs/editmode.log; echo "exit=$?"
```

실패 시 `Logs/editmode-results.xml`에서 실패한 테스트를, 컴파일 오류는 `Logs/editmode.log`에서 `error CS`를 찾는다.

## Review Focus

1. 대결 번호에 해당하는 밴드가 에셋에 하나도 없을 때(예: 인스펙터에서 대결 수를 12로 올림) 멈추거나 예외가 나지 않고 추첨이 실패를 반환해야 한다. → Task 1 테스트 `DuelBeyondConfiguredRangeSelectsNothing`
2. 같은 시드로 두 번 추첨하면 대결 1~10의 밴드 순서가 같아야 한다. → Task 1 테스트 `SameSeedSelectsSameBands`
3. 클리어한 뒤에 승리를 또 기록해도 승수가 대결 수를 넘지 않아야 한다. → Task 2 테스트 `WinsNeverExceedDuelCount`
4. 패배 후 새 런은 대결 1번부터 시작해야 한다. → Task 2 테스트 `ResetReturnsToFirstDuel`, Task 3 수동 확인
5. 무승부 재대결에서 대결 번호와 상대 밴드가 그대로여야 한다. → Task 3 수동 확인

---

### Task 0: 기준 커밋 (사용자 결정 필요)

이 계획이 수정하는 파일 중 `GameManager.cs`, `GamePanel.cs`에는 커밋되지 않은 변경이 있고, `GameMasterScoreProfile.cs`, 그 에셋, `Assets/Scripts/Growth/`는 아직 git에 추가되지 않았다. 이 상태에서 태스크별 커밋을 하면 기존 작업이 태스크 커밋에 섞이고, 커밋된 트리만으로는 컴파일되지 않는다.

- [ ] **Step 1: 사용자에게 현재 작업 트리를 먼저 커밋할지 묻는다.** 현재 브랜치가 `main`이므로 작업 브랜치를 만들지도 함께 묻는다. 답을 받기 전에는 어떤 커밋도 하지 않는다.
- [ ] **Step 2: 사용자가 기준 커밋을 원하지 않으면** 이후 태스크의 커밋 단계를 모두 건너뛰고, 변경은 작업 트리에만 남긴다.

---

### Task 1: 밴드의 대결 번호 범위와 번호별 추첨

**Files:**
- Modify: `Assets/Scripts/Score/GameMasterScoreProfile.cs`
- Modify: `Assets/Resources/GameMasterScoreProfile.asset`
- Modify: `Assets/Scripts/Managers/GameManager.cs` (`SelectOpponentProfile`의 호출 한 줄만)
- Test: `Assets/Tests/Editor/GameMasterScoreProfileTests.cs` (새 파일)

**Interfaces:**
- Produces:
  - `GameMasterScoreProfile.Band.MinDuel : int`, `Band.MaxDuel : int` (1부터 시작, 양 끝 포함)
  - `bool GameMasterScoreProfile.TrySelectBand(System.Random random, int scoreSlotCount, int duelNumber, out Band selected)` — 기존 3인자 버전을 대체한다.

- [ ] **Step 1: 실패하는 테스트 작성**

`Assets/Tests/Editor/GameMasterScoreProfileTests.cs`. 실제 에셋을 `Resources.Load<GameMasterScoreProfile>("GameMasterScoreProfile")`로 불러 검증한다. 칸 수는 6이다.

```csharp
using DieDiceDie.Score;
using NUnit.Framework;
using UnityEngine;

public class GameMasterScoreProfileTests
{
    const int Slots = 6;

    static GameMasterScoreProfile Load()
    {
        var profile = Resources.Load<GameMasterScoreProfile>("GameMasterScoreProfile");
        Assert.That(profile, Is.Not.Null);
        return profile;
    }

    [TestCase(1, "Standard")]
    [TestCase(3, "Standard")]
    [TestCase(4, "Tactical")]
    [TestCase(7, "Tactical")]
    [TestCase(8, "Veteran")]
    [TestCase(10, "Veteran")]
    public void DuelNumberSelectsItsBand(int duel, string expected)
    {
        var profile = Load();
        for (int seed = 0; seed < 50; seed++)
        {
            Assert.That(profile.TrySelectBand(new System.Random(seed), Slots, duel, out var band), Is.True);
            Assert.That(band.DisplayName, Is.EqualTo(expected));
            Assert.That(duel, Is.InRange(band.MinDuel, band.MaxDuel));
        }
    }

    [TestCase(0)]
    [TestCase(11)]
    public void DuelBeyondConfiguredRangeSelectsNothing(int duel)
    {
        Assert.That(Load().TrySelectBand(new System.Random(1), Slots, duel, out var band), Is.False);
        Assert.That(band, Is.Null);
    }

    [Test]
    public void SameSeedSelectsSameBands()
    {
        var profile = Load();
        var first = new System.Random(1234);
        var second = new System.Random(1234);
        for (int duel = 1; duel <= 10; duel++)
        {
            profile.TrySelectBand(first, Slots, duel, out var a);
            profile.TrySelectBand(second, Slots, duel, out var b);
            Assert.That(a, Is.SameAs(b));
        }
    }
}
```

- [ ] **Step 2: 테스트가 실패하는지 확인**

Run: 테스트 실행 명령, `-testFilter "GameMasterScoreProfileTests"`
Expected: 컴파일 오류 (`TrySelectBand`에 4인자 오버로드 없음, `MinDuel` 없음)

- [ ] **Step 3: `Band`에 대결 범위 추가**

`GameMasterScoreProfile.Band`에 `[SerializeField, Min(1)] int minDuel = 1;`, `[SerializeField, Min(1)] int maxDuel = 10;`과 공개 속성 `MinDuel`, `MaxDuel`을 추가한다. `HasValidConfiguration`은 `maxDuel < minDuel`이면 false를 반환한다.

- [ ] **Step 4: `TrySelectBand`에 `duelNumber` 인자 추가**

시그니처를 `TrySelectBand(System.Random random, int scoreSlotCount, int duelNumber, out Band selected)`로 바꾼다. 가중치 합산과 추첨 양쪽에서 `duelNumber`가 `[MinDuel, MaxDuel]` 밖인 밴드를 건너뛴다. 해당하는 밴드가 없으면 `selected = null`로 false를 반환한다. 범위 밖 밴드의 설정이 잘못되어 있어도 그 밴드 때문에 실패하지 않는다.

- [ ] **Step 5: 에셋에 범위 기입**

`Assets/Resources/GameMasterScoreProfile.asset`의 각 밴드에 `rerollsPerTurn` 줄 다음으로 추가한다.

| 밴드 | minDuel | maxDuel |
|---|---|---|
| Standard | 1 | 3 |
| Tactical | 4 | 7 |
| Veteran | 8 | 10 |

- [ ] **Step 6: `GameManager`의 호출부를 컴파일되게 수정**

`SelectOpponentProfile`의 `TrySelectBand(_profileRandom, _activeYachtPointTypes.Count, out _opponentBand)`에 세 번째 인자로 `1`을 임시로 넣는다. Task 3에서 실제 대결 번호로 바꾼다.

- [ ] **Step 7: 테스트 통과 확인**

Run: 테스트 실행 명령, `-testFilter "GameMasterScoreProfileTests"`
Expected: `exit=0`, 9개 케이스 통과

- [ ] **Step 8: 커밋**

```bash
git add Assets/Scripts/Score/GameMasterScoreProfile.cs Assets/Resources/GameMasterScoreProfile.asset Assets/Scripts/Managers/GameManager.cs Assets/Tests/Editor/GameMasterScoreProfileTests.cs Assets/Tests/Editor/GameMasterScoreProfileTests.cs.meta
git commit -m "feat: select Game Master band by duel number"
```

---

### Task 2: 런 진행도 `RunProgress`

**Files:**
- Create: `Assets/Scripts/Growth/RunProgress.cs`
- Test: `Assets/Tests/Editor/RunProgressTests.cs`

**Interfaces:**
- Produces (namespace `DieDiceDie.Growth`):

```csharp
public sealed class RunProgress
{
    public const int DefaultDuelCount = 10;
    public RunProgress(int duelCount = DefaultDuelCount); // duelCount < 1이면 ArgumentOutOfRangeException
    public int DuelCount { get; }
    public int Wins { get; }
    public int CurrentDuel { get; }   // 1부터 시작. Min(Wins + 1, DuelCount)
    public bool IsCleared { get; }    // Wins == DuelCount
    public void RecordWin();          // 클리어 상태에서는 아무것도 하지 않는다
    public void Reset();              // Wins = 0
}
```

무승부와 패배는 이 클래스에 기록하지 않는다. 무승부는 상태를 바꾸지 않고, 패배는 호출자가 `Reset()`을 부른다.

- [ ] **Step 1: 실패하는 테스트 작성**

```csharp
using System;
using DieDiceDie.Growth;
using NUnit.Framework;

public class RunProgressTests
{
    [Test]
    public void StartsAtFirstDuelOfTen()
    {
        var run = new RunProgress();
        Assert.That(run.DuelCount, Is.EqualTo(10));
        Assert.That(run.CurrentDuel, Is.EqualTo(1));
        Assert.That(run.Wins, Is.Zero);
        Assert.That(run.IsCleared, Is.False);
    }

    [Test]
    public void WinAdvancesToNextDuel()
    {
        var run = new RunProgress();
        run.RecordWin();
        Assert.That(run.CurrentDuel, Is.EqualTo(2));
        Assert.That(run.IsCleared, Is.False);
    }

    [Test]
    public void TenthWinClearsTheRun()
    {
        var run = new RunProgress();
        for (int i = 0; i < 9; i++)
            run.RecordWin();
        Assert.That(run.CurrentDuel, Is.EqualTo(10));
        Assert.That(run.IsCleared, Is.False);
        run.RecordWin();
        Assert.That(run.IsCleared, Is.True);
        Assert.That(run.CurrentDuel, Is.EqualTo(10));
    }

    [Test]
    public void WinsNeverExceedDuelCount()
    {
        var run = new RunProgress(2);
        for (int i = 0; i < 5; i++)
            run.RecordWin();
        Assert.That(run.Wins, Is.EqualTo(2));
        Assert.That(run.CurrentDuel, Is.EqualTo(2));
    }

    [Test]
    public void ResetReturnsToFirstDuel()
    {
        var run = new RunProgress();
        for (int i = 0; i < 10; i++)
            run.RecordWin();
        run.Reset();
        Assert.That(run.CurrentDuel, Is.EqualTo(1));
        Assert.That(run.Wins, Is.Zero);
        Assert.That(run.IsCleared, Is.False);
    }

    [Test]
    public void DuelCountMustBePositive()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new RunProgress(0));
    }
}
```

- [ ] **Step 2: 테스트가 실패하는지 확인**

Run: 테스트 실행 명령, `-testFilter "RunProgressTests"`
Expected: 컴파일 오류 (`RunProgress` 없음)

- [ ] **Step 3: `RunProgress` 구현**

위 Interfaces 블록의 시그니처대로 `Assets/Scripts/Growth/RunProgress.cs`에 작성한다.

- [ ] **Step 4: 테스트 통과 확인**

Run: 테스트 실행 명령, `-testFilter "RunProgressTests"`
Expected: `exit=0`, 6개 통과

- [ ] **Step 5: 커밋**

```bash
git add Assets/Scripts/Growth/RunProgress.cs Assets/Scripts/Growth/RunProgress.cs.meta Assets/Tests/Editor/RunProgressTests.cs Assets/Tests/Editor/RunProgressTests.cs.meta
git commit -m "feat: add RunProgress for ten-duel runs"
```

---

### Task 3: `GameManager` 연결과 화면 표시

**Files:**
- Modify: `Assets/Scripts/Managers/GameManager.cs`
- Modify: `Assets/Scripts/UI/Panel/GamePanel.cs` (`duelStatus.text`와 `continueLabel.text`를 만드는 부분, 95~132행 부근)

**Interfaces:**
- Consumes: Task 1의 `TrySelectBand(random, scoreSlotCount, duelNumber, out band)`, Task 2의 `RunProgress`
- Produces (`GameManager` 공개 멤버):
  - `int CurrentDuel` — 지금 진행 중이거나 방금 끝난 대결의 번호. `BeginRound`에서만 갱신된다.
  - `int DuelCount`
  - `bool RunCleared`

- [ ] **Step 1: `GameManager`에 런 진행도 추가**

- 직렬화 필드 `[SerializeField, Min(1)] int duelsPerRun = RunProgress.DefaultDuelCount;`를 추가한다.
- `RunProgress _run`을 `Awake`에서 `ResetGameProgress()` 호출 전에 `new RunProgress(duelsPerRun)`으로 만든다.
- `ResetGameProgress()`에서 `_run.Reset()`을 부르고 `CurrentDuel = _run.CurrentDuel`로 맞춘다. 첫 `BeginRound` 전에 화면이 `Duel 0/10`을 보이지 않게 하기 위해서다.
- `BeginRound`에서 `keepOpponentProfile`이 false일 때 `CurrentDuel = _run.CurrentDuel`로 갱신한 뒤 밴드를 뽑는다. 무승부 재대결(`keepOpponentProfile: true`)은 `CurrentDuel`을 바꾸지 않는다.
- `SelectOpponentProfile`은 Task 1에서 넣은 임시값 `1` 대신 `CurrentDuel`을 넘긴다.
- `DuelCount => _run.DuelCount`, `RunCleared => _run.IsCleared`를 노출한다.

- [ ] **Step 2: 승리와 클리어 처리**

- `CompleteRound`에서 `outcome == DuelOutcome.Win`이면 기존 점수·재화 지급 뒤에 `_run.RecordWin()`을 부른다.
- 같은 메서드의 대사 선택에서, 승리이고 `RunCleared`이면 `"round_win"` 대신 `"run_clear"`를 재생한다. 이 키가 대사표에 없으면 `GameMasterDialogue.TryPlay`가 false를 반환하고 아무 일도 일어나지 않으며, 그대로 둔다.
- `ContinueFromRoundResult`의 `DuelOutcome.Win` 분기: `RunCleared`이면 상점을 열지 않고 패배 분기와 같은 새 런 시작 절차를 실행한다. 패배 분기의 본문(템플릿 주사위 복원, `ResetGameProgress`, 이벤트 발행, `BeginRound`, `PlayDuelIntroduction`)을 `void StartNewRun()`으로 뽑아 두 분기가 함께 쓴다.

- [ ] **Step 3: 상대 요약에서 목표 범위 제거**

`SelectOpponentProfile`의 `OpponentProfileSummary`를 `"{밴드 이름} · {주사위 구성} · Rerolls: {n}/turn"` 형식으로 바꾼다. `Target {min}–{max}` 부분만 빠진다. `GameMasterScorePanel`은 이 문자열을 그대로 쓰므로 수정하지 않는다.

- [ ] **Step 4: `GamePanel` 표시**

- 연습 모드가 아닐 때 상태 줄 맨 앞에 `Duel {game.CurrentDuel}/{game.DuelCount}   |   `를 붙인다.
- `RoundResult`에서 승리이고 `game.RunCleared`이면 상태 문구는 `"Run cleared"`, 계속 버튼 문구는 `"New run"`이다. 그 외 문구는 그대로 둔다.

- [ ] **Step 5: 컴파일과 기존 테스트 확인**

Run: 테스트 실행 명령, `-testFilter` 없이 전체 실행
Expected: `exit=0`. `Logs/editmode.log`에 `error CS`가 없다.

- [ ] **Step 6: 플레이 확인 (사람이 에디터에서 수행)**

에디터에서 `Assets/Scenes/Game.unity`를 열고 `GameManager`의 `Duels Per Run`을 2로 낮춰 플레이한다. 확인 후 10으로 되돌린다. 씬 파일의 변경은 커밋하지 않는다.

| 상황 | 기대 결과 |
|---|---|
| 런 시작 | 상태 줄이 `Duel 1/2`로 시작하고, 상대 요약에 `Target`이 없다 |
| 무승부 | Rematch 후에도 `Duel` 번호와 상대 밴드 이름이 그대로다 |
| 1번 대결 승리 → 상점 → 다음 | `Duel 2/2`가 된다 |
| 2번 대결 승리 | `Run cleared`와 `New run` 버튼이 보이고, 누르면 상점 없이 `Duel 1/2`의 새 런이 시작되며 재화와 주사위 면이 초기 상태다 |
| 패배 또는 포기 | `New run`을 누르면 `Duel 1/2`로 돌아간다 |

에이전트가 실행하는 경우 이 단계는 직접 수행할 수 없으므로, 표를 사용자에게 전달하고 확인을 요청한다. 확인 전에는 완료로 보고하지 않는다.

- [ ] **Step 7: 커밋**

```bash
git add Assets/Scripts/Managers/GameManager.cs Assets/Scripts/UI/Panel/GamePanel.cs
git commit -m "feat: ten-duel run with clear state and duel progress display"
```

---

## 이 계획 밖의 후속 작업

- 클리어 대사: `Assets/Data/Dialogue/GameMaster.xlsx`의 Dialogue 시트에 `run_clear` 행을 추가하면 자동으로 재생된다. 엑셀 원본 편집이라 사용자가 한다.
- 대결 번호별 후보 밴드 추가와 수치 조정: 3단계 시뮬레이터 결과로 한다.
