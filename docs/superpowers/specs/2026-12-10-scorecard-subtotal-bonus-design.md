# 점수표 소계 Bonus 설계

## 의도
기본 Yacht Dice의 상단 보너스를 이 게임의 점수표(칸을 바꿀 수 있는 6칸)에 맞게 바꿔 넣는다. 목적은 **전략 분기**다. 플레이어는 대결마다 "Bonus를 노리고 여섯 칸을 고르게 채울지, 포기하고 스티커가 붙은 칸에 몰아넣을지"를 고민하게 된다. Bonus 달성 판정은 스티커가 얹히기 전의 **주사위 점수**로만 하므로, 점수표는 주사위 점수와 실제 점수를 구분해서 보여줘야 한다.

## 목표 / 비목표 / 실패 조건
- 목표
  - 칸별 기준과 소계 기준 계산, Bonus 부여(플레이어·Null 공통).
  - 칸마다 주사위 점수와 실제 점수를 함께 기록·표시.
  - Bonus 진행 상황(소계 / 기준, 진행 막대, 달성 표시)을 두 점수표에 표시.
  - Bonus 배율과 기준 완화량을 받는 **자리**(인자)만 만든다. 값은 1배·완화 0.
- 비목표
  - Bonus 스티커 자체(효과 종류, 그림, 이름, 상점 후보, CSV). 다음 세션.
  - Null이 Bonus를 일부러 노리는 전략. Null의 칸 선택·남길 주사위 규칙은 그대로다.
  - Null 밴드(목표 점수 범위)·상점 경제 재보정. Bonus로 합계가 달라지므로 필요하지만 별도 작업이다.
- 실패 조건: 스티커로 늘어난 점수가 Bonus 판정에 섞임 / Bonus가 합계를 읽는 어느 한 곳(Null 목표 계산, 숨은 보정, 승패, 결과 화면, 크레딧)에서 빠짐 / 기존 테스트가 깨짐.

## 사용자 결정
- **칸별 기준(주사위 점수)**: 숫자 N칸(1~20) = N × 3. 초이스·포카드·풀하우스 = 15. 스몰 스트레이트 = 8. 라지 스트레이트 = 15. 요트 = 25. (최대 점수의 절반, 소수는 올림. 숫자 칸만 원래 Yacht처럼 ×3.)
- **소계 기준** = 현재 점수표에 있는 칸들의 기준 합. 기본 1~6 점수표는 63.
- **달성 조건**: 기록된 칸들의 주사위 점수 합 ≥ 소계 기준. 칸별로 따지지 않고 합으로 따진다.
- **Bonus = 고정 35점.** 기준에 닿는 순간 바로 합계에 들어간다(6칸을 다 채울 때까지 기다리지 않음).
- **Null에게도 같은 규칙**을 자기 점수표 기준으로 적용한다.
- 족보를 교체하면 기준도 다시 계산한다(교체는 상점에서만 일어나므로 대결 중에는 고정).
- Null의 목표 점수 계산·턴 계획은 Bonus를 포함한 합계를 본다.
- 스티커는 이번에 만들지 않고 자리만 둔다.
- **표시**: 플레이어 점수표의 각 칸은 "주사위 | 점수" 두 열. 합계 위에 Bonus 줄(“Bonus +35”와 “소계 / 기준”)과 진행 막대.
- **구현 방식**: 점수표 상태(`ScorecardState`)가 주사위 점수와 Bonus를 직접 갖는다(아래 접근 1).

## 작업 순서와 저장소 상태 (사용자 결정)
- 이번 작업은 `feat/ui-prefabs` 위에서 한다(프리팹화된 점수표가 여기에만 있다).
- 미병합 `feat/hidden-adjustment`는 Null 턴 계획을 `Decision/NullTurnPlanner.cs`로 바꿨고 `Sim/DuelSimulator.cs`를 갖고 있으며 `turns.csv` 끝에 Null 열 세 개를 붙였다. **시뮬레이터·`NullTurnPlanner`·기대값 엔진에 Bonus를 연결하는 일은 그 브랜치가 병합된 뒤의 후속 작업**이다. 봇과 기대값 계산이 Bonus를 가치로 계산할지는 그때 정한다.
- 이번에 `GameMasterTurnPlanner`의 재굴림 판정은 고친다(현재 브랜치의 Null이 실제로 쓰는 경로다). 병합 후에는 쓰이지 않게 될 수 있다.
- `turns.csv`의 `bonus` 열은 병합 때 Null 열들과 순서 충돌이 난다. 병합하는 쪽에서 `bonus`를 맨 끝으로 정리한다.
- 작업 폴더에 다른 세션의 미커밋 변경이 있다(`GameManager.cs`, `UIPanelPrefabTests.cs`, `Strings.xlsx`, `Strings.json` 등). **겹치지 않는 부분(규칙, 상태, 테스트)을 먼저 만들고**, 겹치는 파일은 그 변경이 커밋된 뒤에 손댄다. 커밋은 내 파일만 골라서 한다.

## 접근
1. **`ScorecardState`가 직접 갖는다 (채택).** 칸마다 두 점수를 기록하고, 기준·Bonus 값을 받아 `Total`에 Bonus를 포함한다. 합계를 읽는 곳은 지금처럼 `Total`만 보면 되고, 플레이어와 Null이 같은 클래스를 쓰므로 규칙이 한 곳에 있다. 에디터 없이 테스트된다.
2. `GameManager`가 `Total` 위에 Bonus를 얹는다 (기각). `Total`을 직접 읽는 곳을 모두 고쳐야 하고, 점수표만 넘겨받는 Null 턴 계획에서 Bonus가 빠지기 쉽다.
3. Bonus를 7번째 칸으로 둔다 (기각). "칸을 다 채우면 대결 종료" 판정과 칸 번호 체계가 흔들린다.

## 설계 (아래는 설계자 판단)

### 규칙: `SubtotalBonusRules` (새 순수 정적 클래스, `Assets/Scripts/Score/`)
- `const int BaseBonus = 35`.
- `int Threshold(YachtPointEnum category)`: 위 표. `NONE` 등 점수 없는 값은 0.
- `int Threshold(IReadOnlyList<YachtPointEnum> categories, int relax = 0)`: 칸 기준 합 − relax, 최소 1.
- `int BonusValue(double multiplier = 1.0)`: 35 × 배율, 반올림(`MidpointRounding.AwayFromZero`, 기존 배율 스티커와 같은 방식).
- 칸 기준은 주사위 종류와 무관한 고정값이다(D6 5개 기준의 최대치). 면이 많은 주사위로 초이스 최대가 30을 넘어도 기준은 15다.

### 상태: `ScorecardState`
- `TryRecord(int slot, int score, int diceScore)` 추가. 기존 `TryRecord(slot, score)`는 `diceScore = score`로 위임(Null과 기존 테스트용).
- `GetDiceScore(slot)`, `DiceSubtotal`.
- `SetBonus(int threshold, int value)`: 대결 시작 때 한 번. 설정하지 않으면 Bonus 없음(기존 동작·기존 테스트 유지).
- `BonusThreshold`, `BonusValue`, `BonusEarned`(= 설정됨 && `DiceSubtotal >= BonusThreshold`), `Bonus`(달성 시 `BonusValue`, 아니면 0).
- `Total` = 칸 점수 합 + `Bonus`. `Reset()`은 점수만 지우고 Bonus 설정은 유지.
- `TotalIfRecorded(int score, int diceScore)`: 이 점수를 기록하면 되는 합계(이번 기록으로 Bonus가 터지면 포함). Null 턴 계획용.

### 연결: `GameManager`, `GameMasterTurnPlanner`
- 플레이어 점수표와 Null 점수표를 만들거나 대결을 시작하는 지점, 그리고 족보가 바뀌는 지점에서 `SetBonus(SubtotalBonusRules.Threshold(칸 목록), SubtotalBonusRules.BonusValue())`를 호출한다. 배율·완화 인자는 지금은 기본값이고, 나중에 스티커가 이 호출에 값을 넣는다.
- 플레이어 기록: `TryRecord(slot, result.DisplayScore, result.BaseScore)`.
- Null의 재굴림 중단 판정 `scorecard.Total + score >= targetAfterTurn`을 `scorecard.TotalIfRecorded(score, score) >= targetAfterTurn`으로 바꾼다. 칸 선택(`ChooseSlot`)과 남길 주사위는 그대로.
- 공개 조회: `GameManager`에 플레이어·Null 각각의 주사위 칸 점수, 소계, 기준, Bonus 값, 달성 여부를 읽는 멤버를 추가한다(이름은 구현자 재량).
- 튜토리얼 중에는 점수를 기록하지 않으므로 Bonus도 변하지 않는다.
- 결과: `TotalPoint`가 Bonus를 포함하므로 승패, 숨은 보정의 `RollState`, 결과 화면, 대결 승리 크레딧이 모두 Bonus를 반영한다(의도된 결과).

### 플레이 로그
- `turns.csv` 끝에 `bonus` 열을 추가한다: 이 기록으로 Bonus를 얻었으면 그 값(35), 아니면 0. 기존 열 순서는 그대로다.
- `score`는 지금처럼 칸의 실제 점수, `base_score`는 주사위 점수. `duels.csv`의 합계는 Bonus 포함 값이 된다.

### 화면
- **칸(`YachtPointContainerOnes.prefab`, `YachtPointContainer`)**: 점수 상자 왼쪽에 작은 주사위 점수 상자를 추가한다. 기록된 칸은 두 값 모두 기록 색, 미리보기는 둘 다 미리보기 색, 빈 칸은 둘 다 "-". 스티커로 두 값이 다르면 실제 점수를 강조색(테마의 붉은색)으로 쓴다.
- **플레이어 점수표(`YachtPaperPanel.prefab`)**: 칸들 위에 열 제목 "주사위" / "점수". 합계 위 빈자리에 Bonus 줄: 왼쪽 "Bonus +35", 오른쪽 "18 / 63", 그 아래 진행 막대(소계/기준, 최대 100%). 달성하면 "+35"가 기록 색으로 진해지고 막대가 가득 찬다. 달성 전에는 "+35"가 흐린 색이다.
- **Null 점수표(`GameMasterScorePanel.prefab`)**: 칸은 지금처럼 점수 열 하나(스티커가 없어 두 값이 같다). Bonus 줄과 진행 막대는 플레이어와 같은 모양으로 넣는다.
- Bonus 줄+막대는 두 패널이 같이 쓰는 요소 프리팹 하나(`Assets/Resources/UI/Elements/`)와 작은 뷰 컴포넌트로 만든다.
- 미리보기 상태에서 Bonus 줄은 기록된 값만 보여준다(미리보기 점수를 소계에 미리 더하지 않는다).
- 번역 키(Strings.xlsx → Strings.json): `ui.scorecard.dice`(주사위), `ui.scorecard.score`(점수), `ui.scorecard.bonus`(Bonus). 숫자 표기는 번역하지 않는다.

### 테스트 (EditMode)
- `SubtotalBonusRules`: 12개 족보와 숫자 7~20의 칸 기준, 기본 점수표 합 63, 완화·배율 인자.
- `ScorecardState`: 주사위 점수 분리 기록, 기준 도달 시점의 Bonus와 `Total`, 스티커 점수만으로는 미달성, `TotalIfRecorded`, Bonus 미설정 시 기존 동작, `Reset`.
- `GameMasterTurnPlanner`: 이번 기록으로 Bonus가 터져 목표에 닿으면 재굴림을 멈춘다.
- 프리팹 테스트(`UIPanelPrefabTests` 방식): 새 참조가 비어 있지 않은지.

## 구현자에게 맡기는 것
- 새 멤버·컴포넌트 이름, 프리팹 안의 정확한 위치·크기·색(기존 테마 값 사용), 진행 막대 구현 방식(Image fill 등).
- 플레이 로그 열을 채우기 위한 `TurnLogEntry` 변경 형태.

## 완료 기준
- 새 테스트와 기존 EditMode 테스트 전부 통과.
- 실제 플레이로 확인: 스티커가 붙은 칸에서 두 열이 다르게 보이고, 소계가 기준에 닿는 순간 플레이어·Null 모두 합계에 35가 더해진다.
- 스크린샷을 `docs/thesis-screenshots/subtotal/NN_*.png`로 남긴다(진행 중, 달성 직후, Null 달성).
