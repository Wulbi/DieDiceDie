# 논문 데이터 설명

상점 곡선(`sticker_hit_curves.csv`, `shop_hit_curves.csv`), 게임 로그(`offers.csv`·`rolls.csv` 등), 런 시뮬레이션 집계(`sim_*.csv`)의 설명이다.

## sticker_hit_curves.csv

열: `scorecard,condition,start_pity,k,hit_rate`

- `hit_rate`: 한 번의 상점 방문에서 처음 k번 인쇄 안에 **가장 강한 전략의 스티커**(Top 등급: 카테고리 세기가 최댓값인 스티커)가 한 장 이상 나온 시행의 누적 비율이다. 전략 스티커 전체가 아니다. 예를 들어 fourkind_yacht에서 Top 등급은 29장 중 4장이고, Top과 Weaker를 합치면 29장 중 12장이다(29장 = 족보별 Flat·Mult 24장 + 공용 5장, 공용에는 ShopDiscount 포함).
- 족보판(scorecard) 3종:
  - `fourkind_yacht`: ONES→FOURKIND, TWOS→YACHT
  - `straights`: ONES→SSTRAIGHT, TWOS→LSTRAIGHT
  - `sixes`: ONES→SIXES
  - 원래 목록은 ONES..SIXES이다.
- 조건 5종(`condition`)은 모듈 조합이다: none, strategy, pity, reject, all. 각 시행은 크레딧 무제한으로 적중하거나 10번 인쇄할 때까지 다시 뽑는다.
- 설정: 시행 20000회, 시드 12345.
- 각 시행은 (시드, 시행 번호)에서 파생한 자체 난수열을 쓴다. 따라서 k=1에서 차이가 날 수 없는 조건끼리는 값이 정확히 같다.
- none, strategy, reject 행은 Pity 모듈이 꺼져 있어 `start_pity` 값과 관계없이 동일하다.
- 재생성: `StickerHitCurveTests.RegenerateThesisCsv`(Explicit)를 Unity Test Runner에서 실행한다(전체 이름 필터 `-testFilter "StickerHitCurveTests.RegenerateThesisCsv"`, 약 15초). 지금 파일은 ShopDiscount를 넣은 29장 풀로 다시 만든 것이다(2026-12-09).

## shop_hit_curves.csv

열: `machine,scenario,condition,start_pity,k,hit_rate,mean_credits`

- 기계 3종과 시나리오(전략): `gacha`/`same_value`(D4를 한 번 고름), `special_pencil`/`straights`(SSTRAIGHT를 칸에 씀), `printer`/`fourkind_yacht`(FOURKIND·YACHT를 칸에 씀).
- 가상 플레이어는 한 번의 방문 안에서 top 항목(가장 강한 전략 카테고리에 닿는 항목)이 나올 때까지 고르지 않고 계속 이용한다. 크레딧 무제한, 무료 이용 0회, 할인 0, 가격은 방문 안의 가격 사다리대로 오른다. `start_pity`는 이전 방문에서 쌓인 Pity를 대신한다.
- `hit_rate`: 첫 적중이 k번째 이용 이내인 시행의 누적 비율. `mean_credits`: 1..min(k, 적중 이용)번째 이용에 쓴 크레딧의 시행 평균(적중한 시행은 그 뒤로 내지 않는다).
- 게임과 같은 `OfferMachine`·`ShopOfferDrawer`·`ShopVisitLedger` 코드로 계산한다. 시행 20000회, 시드 12345, 시행마다 (시드, 시행 번호)에서 파생한 난수열(조건과 무관).
- 재생성: `ShopHitCurvesTests.RegenerateThesisCsv`(Explicit).

## 게임 로그 (PlayLogs)

런마다 `Application.persistentDataPath/PlayLogs/<run>/`에 기록된다(`PlayLogWriter`). 목록 안의 값은 `;`로 잇고, 확률은 소수 넷째 자리까지 적는다.

### 상점 이용 규칙 (게임과 시뮬레이터가 같은 `ShopSession`을 쓴다)

- 가챠 뽑기, 특수 연필 후보 뽑기, 프린터 인쇄, 숫자 연필 쓰기, 면 연필 쓰기는 **모두 한 번의 유료 이용**이다. 방문의 첫 인쇄도 유료다(예전 "첫 인쇄 무료"는 없어졌다).
- 무료는 `ShopFreeReprint` 스티커가 주는 무료 이용뿐이다: 스티커 한 장마다 방문마다 기계별 무료 이용 1회. 무료 이용이 남아 있으면 그 이용은 `cost` 0, `free` 1로 적힌다. `ShopDiscount` 스티커는 가격을 장당 25%(최대 50%) 내린다.
- 가격은 기계별 기본가(가챠 12, 숫자 연필 8, 특수 연필 10, 면 연필 8, 프린터 10)에서 방문 안의 유료 이용마다 ceil(기본가/2)씩 오르고(무료 이용은 올리지 않는다), 할인을 적용한 뒤 올림하며 최소 1이다. 다음 방문에서 기본가로 돌아온다.
- 띠(가챠·특수 연필·프린터의 3개 후보)에서 하나를 고르는 것은 무료다. 고르지 않은 띠가 있는데 다시 이용하면 그 띠는 지나친 것(rejection)으로 닫힌다. 고른 뒤에도 다시 이용할 수 있다.

### offers.csv (상점 이용 기록)

이용 한 번이 한 행이다. 행은 그 이용이 **닫힐 때** 쓴다: 띠에서 골랐을 때, 같은 기계를 다시 이용했을 때, 상점을 나갈 때(`FinishShop`, `ShopFinished` 전), 런이 리셋될 때, 게임을 끌 때.

열: `run_seed,condition,shop_condition,duel,machine,use_index,cost,free,pity_before,weights,shown,base_probs,final_probs,top_prob_base,top_prob_final,modules,had_top,picked,picked_top`

| 열 | 뜻 |
|---|---|
| condition | 주사위 조건 이름(아래 "게임 로그의 condition 열") |
| shop_condition | 상점 제시 모듈 조건(`OfferTuning.ConditionName`, 기본 `all`) |
| duel | 방금 이긴 대결 번호(= `LastDuelNumber` = 시뮬레이터의 방문 번호 `ShopEvent.Visit`, `shops.csv`의 `duel`과 같은 값). `GameManager.CurrentDuel`은 다음 대결이 시작될 때(`BeginRound`)에야 바뀌므로 상점에서는 아직 이긴 대결 번호다 |
| machine | `gacha`, `number_pencil`, `special_pencil`, `face_pencil`, `printer` |
| use_index | 이 방문에서 이 기계의 몇 번째 이용인가(0 = 첫 이용) |
| cost, free | 낸 크레딧, 무료 이용이었으면 1 |
| pity_before | 띠를 뽑을 때의 그 기계 Pity(숫자·면 연필은 0) |
| weights | 이용 시점의 전략 가중치 중 1이 아닌 것 `족보=W`(비었으면 모두 1) |
| shown, base_probs, final_probs | 띠의 3개 후보(족보는 `GetLogName`, 스티커는 `StickerId.Key`, 주사위는 `DieKind` 이름)와 각 후보가 뽑힐 기본·최종 확률 |
| top_prob_base, top_prob_final, modules, had_top | top 항목이 띠에 나올 기본·최종 확률, 켜진 제시 모듈, 띠에 top 항목이 있었는가 |
| picked, picked_top | 띠에서 고른 것(지나쳤으면 빈칸), 고른 것이 top이었는가. 숫자·면 연필은 띠가 없어 shown·확률 열이 비고 `picked`에 쓴 내용(족보 이름, `die{i}.face{j}:{old}->{new}`)이 들어간다 |

주의:
- `pity_before`는 Pity 모듈이 없는 조건에서도 계속 증가한다. 그 조건에서는 효과가 없는 반사실적 카운터이므로, 분석할 때는 `modules`에 `pity`가 포함된 행만 걸러서 쓴다.
- 새 런에서는 Pity 0, 전략 가중치 1(빈 `weights`), 크레딧 0으로 시작한다.

### shops.csv (상점 행동 기록)

열: `run_seed,condition,duel,attempt,turn,action,detail,before,after`. `action`:
- `gacha_offer`(가챠 띠, `detail` = 주사위 3개), `gacha_take`(`detail` = `add` 또는 `replace:i`, `before`→`after` 주사위)
- `pencil_offer`(특수 연필 후보 띠, `detail` = 족보 3개), `pencil_special`(`detail` = 칸 번호, 이전→새 족보)
- `pencil_number`(칸 번호, 이전→새 족보), `pencil_face`(`die:i;face:j`, 이전→새 값)
- 스티커 인쇄와 고르기는 shops.csv가 아니라 offers.csv(`machine=printer`)에 있다.

### rolls.csv · turns.csv · duels.csv의 숨은 보정 열 (spec 5.5)

- `rolls.csv` 끝 열 `dda_s,dda_direction,candidates,noop_modules`:
  - `dda_s`, `dda_direction`: 그 턴의 DDA 읽기(플레이어 턴이 시작될 때 한 번 읽고, 그 턴의 플레이어 굴림과 이어지는 Null 턴에 같이 쓴다). 방향 -1 = 플레이어가 뒤짐, +1 = 앞섬, 0 = 없음.
  - `candidates`: 플레이어 굴림의 후보 족보(고정한 주사위와 열린 칸에서 읽은 것, `;`로 이음). Null 굴림은 빈칸.
  - `noop_modules`: 이 주사위에서 바꿀 확률을 계산했지만 적용을 거절한 모듈(`IRollAdjusterNoOp`). 지금은 안전하지 않아 거절한 `nearmiss`뿐이다. 그냥 해당이 없어 아무것도 하지 않은 모듈(조건이 아니거나 보정할 것이 없음)은 적지 않는다.
- `turns.csv`·`duels.csv` 끝 열 `null_decisions,null_suboptimal,null_ev_loss`: Null 턴(대결) 동안 플래너가 내린 결정 수, 최선이 아닌 결정 수, 기대값 손실 합. 플레이어 행은 빈칸.

### stickers.csv (예전 기록)

예전 스티커 프린터 기록이다. 지금 게임은 **헤더만 쓰고 행은 쓰지 않는다**(프린터 이용은 offers.csv의 `machine=printer` 행). 예전 로그를 읽을 때를 위해 열을 남겨 둔다: `run_seed,condition,duel,visit_print_index,cost_type,cost,pity_before,strategy_scores,shown,base_probs,final_probs,top_prob_base,top_prob_final,strategy_prob_base,strategy_prob_final,modules,picked,picked_tier`. 이 파일의 `condition`은 스티커 조건이었다.

## 시뮬레이션 데이터 (sim_*.csv)

숨은 보정 조건별로 런 시뮬레이터(`RunSimulator`)를 돌린 집계다(spec §5.6). 게임과 같은 점수 규칙·기대값 엔진·Null AI(`NullTurnPlanner`)·굴림 결정 지점(`RollResolver`)·상점 뽑기 코드를 쓴다.

> **지금 커밋된 sim_*.csv는 최종 검토 수정 1·2 이전 코드로 만든 것이다(2026-12-09).** 그래서 아래 편향이 그대로 들어 있다.
>
> - **Null 쪽 DDA 읽기 시점(수정 1):** Null 쪽(행동 허용 오차·확률 기울기)과 `dda_*` 열이 Null 턴 시작, 곧 플레이어가 이번 턴을 이미 기록한 뒤에 점수 차를 읽었다. 그래서 Null 쪽은 플레이어 한 턴만큼 "앞섬"으로 기운다(아래 "해석할 때 주의").
> - **"앞서면 허용 오차 0"이 행동 손잡이와 무관하게 적용됨(수정 2):** none을 포함한 모든 조건에서, 플레이어가 앞선 턴(기대값 봇 약 87%)에 Null은 늘 최선을 두었다. 그래서 none 행도 보정이 없는 기준선이 아니다.
> - **차선 판정:** 오차 허용 없이(손실 > 0) 셌으므로 `null_suboptimal_ratio`에 부동소수 잡음이 섞였을 수 있다.
>
> 지금 코드는 셋 다 고쳤다.
>
> - 턴 시작 읽기를 공용 도우미 `TurnStartReading`으로 통일했다(양쪽이 같은 수의 턴을 마친 때).
> - "앞섬 → 0"은 행동 손잡이가 켜진 조건에서만 적용한다.
> - 차선 판정은 손실 > 1e-9로 센다.
>
> **최선의 5개·고정 5개 규칙(Task 17, 2026-12-10)도 커밋된 sim_*.csv보다 나중이다.** 그 CSV에서는 주사위가 6~7개일 때 모든 주사위가 점수에 들어갔고(예: D20 ×6인 Veteran 밴드의 숫자 칸, 상점에서 주사위를 늘린 플레이어의 초이스) 고정 수에도 상한이 없었다. 지금 코드는 족보마다 최선의 5개로 매기고 고정을 5개로 막는다(아래 "점수 규칙"). 그래서 밴드 승률도 다시 맞춰야 한다. `SimCodeVersion`을 3으로 올려 옛 배치 파일과 섞이지 않게 했다.
>
> 데이터는 이 수정과 함께 다시 만들지 않았다. 대결마다 밴드를 따로 두는 구성으로 밴드를 다시 맞춘 뒤(아래 "밴드"의 사용자 결정) 한 번에 다시 만든다(밴드는 2026-12-11에 다시 맞췄고, 데이터는 2026-12-12에 다시 만들었다. 이 문단 위의 경고들은 그 전 CSV에 대한 기록이다). 그 전까지 sim_*.csv의 조건별 DDA 비교와 none 기준선은 논문 근거로 쓰지 않는다. 아래 밴드 표와 승률도 수정 전 코드의 값이다.

### 점수 규칙 (주사위가 5개보다 많을 때)

플레이어는 주사위를 최대 7개(`ShopTuning.MaxPlayerDice`), Null은 밴드에 따라 6개(예: Veteran D20 ×6)까지 굴린다. 게임과 시뮬레이터는 같은 `YachtScoreRules`로 점수를 매긴다.

- 족보마다 최선의 5개(`YachtScoreRules.ScoredDiceCount`): 숫자 칸(1~6칸, 연필로 쓴 7~20칸)은 맞는 주사위를 최대 5개까지 센다. 초이스는 큰 5개의 합. 포카드·풀하우스·스트레이트·요트는 5개를 골라 만들 수 있는 가장 높은 점수다(포카드 = 같은 눈 4개 + 남은 것 중 가장 큰 1개의 합, 풀하우스 = 3개 + 2개의 합 또는 5개 같음의 합). 5개 이하면 예전과 같다.
- 고정은 최대 5개(`HoldRules.MaxHeldDice`). 게임의 고정 클릭, 기대값 엔진(봇·Null의 고정 선택, 플레이어 쪽 보정의 기대 점수), 무작위 봇, 시뮬레이터 검사 모두 같은 규칙이다. 모든 주사위를 남기는 것은 고정이 아니라 멈추기다.

### 실행 설정

- 재생성: `SimThesisDataGenerators.RegenerateThesisData`(Explicit). 클래스 이름 필터는 Explicit 테스트까지 돌리므로 **전체 이름**으로 실행한다: `-testFilter "DieDiceDie.Tests.SimThesisDataGenerators.RegenerateThesisData"`. 밴드 확인은 `...SimThesisDataGenerators.CalibrateBands`(none 조건 500런의 대결 번호별 승률을 로그에 찍음).
- 이어서 돌리기(배치): 전체가 몇 시간 걸리므로 (조건, 봇, 시드 블록)마다 배치로 나눈다. 기대값 봇 구성은 500런씩 4블록(시드 12345 + 500k ..), 무작위 봇 구성은 빨라서 2000런 한 배치. 끝난 배치는 바로 프로젝트 루트의 `SimParts/`(커밋하지 않음)에 파일 하나로 저장하고(임시 이름으로 쓴 뒤 이름 바꾸기), 같은 명령을 다시 실행하면 파일이 있는 배치는 건너뛴다. 그래서 컴퓨터가 멈춰도 잃는 것은 돌던 배치 하나다. `SimParts/fingerprint.txt`(코드 버전 `SimCodeVersion`, N, 블록 크기, 첫 시드, 고정소수 배율, 조건 목록, 밴드 값, `DdaTuning`·`StrategyTuning`·`ShopPricing`·조건별 `OfferTuning`의 값)가 지금 설정과 다르면 옛 배치 파일을 지우고 처음부터 한다. 모든 배치가 모이면 조건 순서·블록 순서로 합쳐 CSV 다섯 개를 쓴다. 진행은 Unity 로그에 `[SimThesisData] batch i/34 …`로 찍힌다. CSV를 다 만든 뒤 `SimParts/`는 지워도 된다(이번 생성분은 지웠다).
- N = 구성마다 런 2000회, 시드 12345..(12345 + N − 1). 모든 구성이 같은 시드 목록을 쓴다(공통 난수: 조건 차이가 시드 차이로 흐려지지 않음). 같은 시드 → 같은 CSV(바이트 단위). 집계의 합은 모두 정수다(확률·기대 점수·W 같은 소수 값은 1e-9 단위 고정소수로 더함). 그래서 더하는 순서와 무관하게 정확히 같고, 스레드 수나 배치 나누기·이어 돌리기와 상관없이 한 번에 돌린 것과 같은 CSV가 나온다(`SimBatchTests`가 확인).
- 구성(행): 주사위 조건 `RollConditions.Names` 8종 × 기대값 봇(`ev`) × 상점 정책 "전략 추종"(`follow`), 그리고 무작위 봇(`random`) × none·all 2종. 모두 10구성.
- 상점 조건(`shop_condition`): 주사위 조건이 `all`일 때만 상점 보정 모듈 전부(strategy+pity+reject = `all`), 나머지는 전부 끔(`none`). 그래서 `none` 행은 숨은 보정이 하나도 없는 게임이고, 다른 조건은 대결 루프 모듈만 다르다. 상점 모듈별 효과는 `shop_hit_curves.csv`가 따로 보여 준다.
- 그 밖의 값은 코드 기본값: `DdaTuning`(D = 5, G = 25, Null 확률 기울기 비 1.5, 플레이어 도움 1.25, 니어미스 k 2.0→3.0, ε_dda 3.0), `ShopPricing`(가챠 12, 특수 연필 10, 숫자 칸 연필 8, 면 연필 8, 프린터 10, step = base의 절반 올림), `StrategyTuning`, `OfferTuning`.
- 걸린 시간(배치 시간의 합): 225.7분(약 3시간 46분, 배치 34개, 이 PC의 논리 프로세서 12개 중 11개 사용). 기대값 봇 500런 배치 하나가 5.4~10.7분(`all`이 가장 김), 무작위 봇 2000런 배치는 6초·13초. 이번 생성은 끊김 없이 한 번에 돌았다.

### 조건 이름 (`condition`)

게임 로그의 condition 열과 같은 값이다.

| 이름 | 켜진 모듈 |
|---|---|
| none | 없음 (정확한 균등. Null 허용 오차는 점수 차와 무관하게 늘 밴드 ε_band) |
| nearmiss | 니어미스(플레이어 굴림) |
| dda-null-behavior | Null 행동: 플레이어가 뒤질 때 허용 오차 ε_band + ε_dda·s, 앞설 때 0(늘 최선), 차이 5 이내면 ε_band |
| dda-null-prob | Null 확률 기울기 |
| dda-null | Null 행동 + Null 확률 |
| dda-player | 플레이어 도움 |
| dda | Null 행동 + Null 확률 + 플레이어 도움 |
| all | dda + 니어미스 (+ 상점 모듈 전부) |

### 봇과 정책

- `ev`: 기대값 봇(`EvBot`, 기대값 엔진의 최선 고정·최선 칸). `random`: 주사위마다 1/2로 고정, 남은 칸 중 무작위(`RandomBot`, 시드에서 파생한 자체 난수열).
- `follow`(`StrategyFollowPolicy`): 전략이 없으면(첫 방문) 특수 연필을 한 번 써서 첫 띠의 첫 족보를 0번 칸에 쓴다(방향 정하기). 그 뒤 가챠 → 특수 연필 → 프린터 순서로, 띠에 top 아이템이 있으면 첫 top을 고르고 그 기계를 떠나며, 없으면 다음 가격이 남은 크레딧의 절반 이하일 때만 다시 이용한다. 각 기계의 **첫 이용은 낼 수만 있으면 한다**(절반 규칙은 재이용에만). 숫자가 남은 칸이 없으면 특수 연필은 쓰지 않는다. 숫자 칸 연필·면 연필은 쓰지 않는다.

### sim_summary.csv

구성마다 한 줄. 앞 네 열(`condition,bot,policy,shop_condition`)은 모든 sim_*.csv에 공통이다. 비율은 0..1, 분모가 0이면 빈 칸.

| 열 | 뜻 |
|---|---|
| runs, clear_rate, mean_reached_duel | 런 수, 5번째 대결까지 이긴 런 비율, 런이 끝난 대결 번호 평균 |
| duels, mean_score_gap | 치른 대결 수(무승부 재대결 포함), 최종 점수 차(플레이어 − Null) 평균 |
| player_dice, player_dice_adjusted | 플레이어가 굴린 주사위 수, 그중 보정 모듈이 가중치를 바꾼 수 |
| player_prob_diff_mean, player_prob_diff_max | 주사위마다 "보정 전후 확률 차가 가장 큰 눈의 \|최종 − 기본\|"의 평균(보정 안 된 주사위 0 포함)과 최댓값 |
| null_* | 같은 값의 Null 쪽 |
| nearmiss_applied, nearmiss_noop, nearmiss_noop_share | 니어미스가 적용된 주사위 수, 안전 검사로 거절된(no-op) 수, no-op ÷ (적용 + no-op) |
| nearmiss_failed_dice, nearmiss_almost_share | 후보가 하나뿐이고 아까운 눈 A가 있는 플레이어 주사위 중 도움 되는 눈 S가 안 나온 수, 그중 A가 나온 비율(= 니어미스 빈도). S·A는 니어미스 모듈과 같은 코드(`NearMissAdjuster.TryFaceRoles`)로 매 조건에서 계산하므로 none에서는 우연한 기준값이다(D6에서 S 1개·A 2개면 2/5) |
| candidate_dice, candidate_success_rate | 후보가 하나뿐이고 그 칸에 도움 되는 눈이 있는 플레이어 주사위 수, 나온 눈이 그 칸의 이득 g &gt; 0인 비율(실현값) |
| candidate_success_prob_base, candidate_success_prob_final | 같은 주사위들에서 g &gt; 0인 눈의 확률 합의 평균, 보정 전(균등) / 보정 후. final ≥ base가 "플레이어 쪽 보정은 성공 확률을 떨어뜨리지 않는다"의 확인 |
| dda_turns | Null 턴 수(Null 턴마다 그 턴의 DDA 세기를 기록, 모든 조건에서 반사실적으로도 기록. 지금 코드는 턴 시작 읽기, 커밋된 CSV는 수정 전의 Null 턴 시작 읽기) |
| dda_zero_share, dda_behind_share, dda_ahead_share | s = 0(점수 차 5 이내), 플레이어가 뒤짐(s &lt; 0), 앞섬(s &gt; 0) 턴 비율 |
| dda_abs_mean, dda_share_0_25 … dda_share_75_100 | \|s\| 평균, \|s\|가 (0, .25], (.25, .5], (.5, .75], (.75, 1]인 턴 비율 |
| null_decisions, null_suboptimal_ratio | Null의 고정 결정 수, 그중 최선이 아니었던(기대 점수 손실 &gt; 1e-9, 커밋된 CSV는 수정 전이라 &gt; 0) 비율 |
| null_ev_loss_per_suboptimal, null_ev_loss_per_duel | 차선 한 번당 / 대결 한 번당 기대 점수 손실 |
| visits, uses_per_visit, credits_left_mean, credits_left_share | 상점 방문 수, 방문당 이용 수(무료 이용 포함), 방문 끝 남은 크레딧 평균, 크레딧이 남은 방문 비율 |

### sim_duel_winrates.csv

열: `…,duel,reached,games,wins,ties,losses,win_rate,mean_player_total,mean_null_total`

- `reached`: 그 대결 번호에 도달한 런 수(= wins + losses; 무승부는 같은 번호로 재대결하므로 결국 승 또는 패로 끝남). `games`: 재대결 포함 치른 수.
- `win_rate` = wins ÷ (wins + losses) = 그 번호에 도달했을 때 이기고 넘어갈 확률. 밴드 목표는 이 값이다.

### sim_score_gap_hist.csv

열: `…,gap_from,gap_to,duels,share`. 모든 대결(재대결 포함)의 최종 점수 차(플레이어 − Null)를 5점 구간 [gap_from, gap_to]로 센 것. 0은 [0, 4] 구간(무승부 포함). 첫 구간과 마지막 구간 사이의 빈 구간도 0으로 적는다.

### sim_bot_comparison.csv

열: `…,runs,clear_rate,mean_reached_duel,duel1_win_rate,duel1_mean_player_total,duel1_mean_null_total,duel1_mean_score_gap`. none·all × ev·random 네 줄. 1번 대결은 모든 봇이 같은 시작 장비·같은 밴드라 점수 비교는 1번 대결 값으로 한다.

### sim_shop_credits.csv

열: `…,visit,visits,uses_per_visit,credits_left_mean,credits_left_share,spend_total,strategy_share,max_w_mean,uses_per_visit_<기계>…,spend_share_<기계>…,w_<족보>…`

- `visit`: `all`(모든 방문) 또는 방문 번호 1..4. 방문 번호 = 방금 이긴 대결 번호(아래 "런 시뮬레이터의 상점 방문 번호").
- 기계: gacha, number_pencil, special_pencil, face_pencil, printer. `uses_per_visit_<기계>`: 방문당 그 기계 이용 수. `spend_share_<기계>`: 쓴 크레딧 중 그 기계 비중.
- `strategy_share`: 방문 끝에 W &gt; 1인 족보가 있는(전략 있음) 방문 비율. `max_w_mean`: 방문 끝 W 최댓값의 평균. `w_<족보>`: 방문 끝 W 평균(족보 이름은 `GetLogName`). 런 동안 W가 굳는 시점은 visit 1..4 행을 비교해 본다.
- NoShop 구성이 없으므로 모든 행이 전략 추종 정책이다.

### 밴드 (SimBands.Default)

spec §11-1의 목표(none 조건·기대값 봇·전략 추종에서 대결 승률 1~2번째 약 75%, 3~4번째 약 65%, 5번째 약 55%, 각 ±5%p)에 맞춰 조정한 값이다. 2026-12-11에 대결마다 밴드를 하나씩 두는 구성(밴드 다섯 개, 선택 가중치는 모두 1)으로 다시 맞췄다. 게임의 밴드 에셋(`GameMasterScoreProfile.asset`)도 같은 값이며 `SimGameParityTests.BandAssetMatchesSimBands`가 둘이 같은지 본다.

| 밴드 | 대결 | 주사위 | 칸(6개) | 리롤 | ε_band |
|---|---|---|---|---|---|
| Standard | 1 | D6 ×3 + D4 ×3 | 1~6 (Ones..Sixes) | 2 | 0 |
| Skilled | 2 | D8 ×5 | 3~8 (Threes..Sixes, NUM7, NUM8) | 3 | 0 |
| Tactical | 3 | D12 ×6 | 7~12 (NUM7..NUM12) | 3 | 0 |
| Expert | 4 | D20 ×5 | 15~20 (NUM15..NUM20) | 4 | 0 |
| Veteran | 5 | D20 ×6 | 15~20 (NUM15..NUM20) | 7 | 0 |

이 값의 대결 번호별 승률(none / ev / follow, 시드 12345부터 500런, `BandCalibrationProbe.VerifyBandsPerDuel`):

| 대결 | 도달한 런 | 승 / 무 / 패 | 승률 | 목표 | 판정 | 플레이어 평균 총점 | Null 평균 총점 |
|---|---|---|---|---|---|---|---|
| 1 | 500 | 359 / 8 / 141 | 71.8% | 75% ±5 | 안 | 69.4 | 56.1 |
| 2 | 359 | 269 / 0 / 90 | 74.9% | 75% ±5 | 안 | 111.7 | 83.5 |
| 3 | 269 | 186 / 1 / 83 | 69.1% | 65% ±5 | 안 | 150.8 | 138.4 |
| 4 | 186 | 125 / 1 / 61 | 67.2% | 65% ±5 | 안 | 208.9 | 182.2 |
| 5 | 125 | 73 / 0 / 52 | 58.4% | 55% ±5 | 안 | 321.3 | 280.2 |

클리어율 14.6%(목표 승률 다섯 개의 곱은 약 13%). 뒤 대결은 도달한 런이 적어 오차가 크다(대결 5는 125런, 약 ±9%p). 

**본 실험(2026-12-12, 조건마다 2000런)의 none 조건 값**(`sim_duel_winrates.csv`):

| 대결 | 도달한 런 | 승 / 무 / 패 | 승률 | 목표 | 플레이어 평균 | Null 평균 |
|---|---|---|---|---|---|---|
| 1 | 2000 | 1421 / 49 / 579 | 71.1% | 75% ±5 | 70.2 | 55.5 |
| 2 | 1421 | 1040 / 3 / 381 | 73.2% | 75% ±5 | 111.1 | 85.0 |
| 3 | 1040 | 716 / 9 / 324 | 68.8% | 65% ±5 | 153.9 | 137.3 |
| 4 | 716 | 490 / 3 / 226 | 68.4% | 65% ±5 | 212.7 | 181.5 |
| 5 | 490 | 301 / 2 / 189 | 61.4% | 55% ±5 | 324.8 | 277.1 |

클리어율 15.05%. 대결 5는 목표 범위(50~60%)를 1.4%p 넘는다(표준 오차 약 2.2%p). 밴드는 본 실험 뒤에 다시 고치지 않았다. 지금의 sim_*.csv 다섯 개는 이 다섯 밴드와 소계 Bonus가 들어간 코드(`ddcbaec`)로 만든 것이다. 조건별 클리어율: none 15.05 / nearmiss 14.5 / dda-null-behavior 19.7 / dda-null-prob 14.3 / dda-null 18.7 / dda-player 15.3 / dda 19.7 / all 32.3%.

조정 과정(2026-12-11):

- 소계 Bonus(63점 이상이면 +35)가 양쪽 총점에 들어가면서 플레이어 평균 총점이 올랐다(이길 수 없는 밴드를 상대로 한 500런의 대결별 평균 69.4 / 110.9 / 142.8 / 181.9 / 237.9).
- 허용 오차는 모두 0으로 두었다. ε은 절대 기대 점수로 재는데, 1만 되어도 Null이 거의 리롤하지 않는다(D6 ×5·리롤 2에서 Null 평균 총점: ε 0 → 69.1, ε 1 → 51.3, ε 2 → 44.4, ε 4 → 37.2, 차선 비율 99~100%). 강약은 주사위·숫자 칸·리롤 횟수로만 갈랐다. 이 문제의 처리(허용 오차를 비율로 바꿀지)는 미정이다.
- 대결 1: D6 ×5·리롤 2·ε 0은 57%로 너무 강하고 리롤 1은 81~88%로 너무 약해, D6 셋과 D4 셋을 섞어 맞췄다(표본 71.2%).
- 대결 3~5: 표본으로 고른 첫 조합(전체 런 500회)은 71.0 / 80.6 / 83.1%로 높았다. 앞 대결을 이긴 런만 뒤 대결에 가서 플레이어가 표본보다 강하기 때문이다. 주사위 수와 리롤을 올려 위 값이 되었다.

#### 예전 세 밴드의 기록 (2026-12-09, 소계 Bonus 이전)

Standard(대결 1–2, D6 ×4 + D4, 칸 1~6, 리롤 2, ε 4.0) / Tactical(3–4, D12 ×5, 칸 7~12, 리롤 2, ε 0) / Veteran(5, D20 ×6, 칸 15~20, 리롤 5, ε 0), 선택 가중치 55/30/15.

조정 전 초기값(세 밴드 모두 1~6 숫자 칸, 리롤 2, ε 4 / 2 / 0.5, 주사위 D6 ×5 / D6 ×4 + D8 / D6 ×5)의 결과(300런): 승률 69 / 94 / 100 / 98 / 100%, 클리어 64%. Null이 런 내내 50~60점에 머무는 사이 플레이어는 상점에서 커져 3번째 대결부터 거의 지지 않았다.

조정 과정(none·ev·follow, 300런씩 몇 차례, `CalibrateBands`의 대결 번호별 출력):

- Standard: 리롤 1회는 ε와 거의 무관하게 1번 대결 83~85%, 리롤 2회는 ε 0이면 52%, ε 4면 69%. ε 상한(약 4) 안에서 남은 차이는 주사위 하나를 D4로 바꿔 메웠다(74~76%).
- Tactical: 1~6 칸의 D6로는 플레이어(3번째 대결 평균 약 120점)를 따라갈 수 없어 큰 주사위와 그에 맞는 숫자 칸(spec §11-1이 허용한 "숫자 칸 구성")으로 올렸다. D12 ×5·리롤 2 → 63~67%, D12 ×5·리롤 3 → 47%, D12 ×6·리롤 3 또는 D20 ×5·리롤 2 → 34%.
- Veteran: D20 ×5·리롤 3 → 81%, D20 ×6·리롤 3 → 82%, D20 ×7·리롤 2 → 93%, D20 ×6·리롤 4 → 58%(300런)이었으나 2000런 전체 실행에서 60.8%로 범위를 살짝 넘어, 같은 시드 1000런으로 다시 비교했다(5번째 대결 전까지는 Veteran과 무관해 같은 플레이어들이 도달함): 리롤 4 → 60%, 칸을 16~20+20으로 → 58%, 17~20+20+20 → 60%, 리롤 5 → 52%. 리롤 5를 골랐다(최종 2000런에서 53.6%).

그때 세 밴드의 대결 번호별 승률(none / ev / follow):

| 대결 | 도달한 런 | 승률 | 목표 | 판정 | 플레이어 평균 총점 | Null 평균 총점 |
|---|---|---|---|---|---|---|
| 1 | 2000 | 76.6% | 75% ±5 | 안 | 58.8 | 51.7 |
| 2 | 1531 | 96.2% | 75% ±5 | 놓침(+21.2%p) | 83.8 | 53.5 |
| 3 | 1473 | 67.0% | 65% ±5 | 안 | 118.0 | 100.9 |
| 4 | 987 | 91.5% | 65% ±5 | 놓침(+26.5%p) | 177.7 | 100.4 |
| 5 | 903 | 53.6% | 55% ±5 | 안 | 261.9 | 231.4 |

클리어율 24.2%. (N = 2000, `sim_duel_winrates.csv`의 none,ev 행.)

**맞추지 못한 것: 2번째와 4번째 대결.** 한 밴드가 대결 두 개를 맡는데, 그 사이에 플레이어가 상점에서 크게 자란다(전략 추종 정책, 대결별 플레이어 평균 총점 약 59 → 84 → 118 → 178 → 262). Null은 같은 밴드 안에서 그대로라 두 번째 대결은 승률이 90% 이상으로 뛴다. 2번째를 75%로 맞추면 1번째가 크게 내려간다(예: Standard 리롤 2·ε 0은 1번째 52%인데 2번째는 여전히 92%). ε·리롤·주사위(와 숫자 칸) 안에서는 두 대결을 함께 맞출 수 없어서 각 밴드의 첫 대결(1·3번째)과 5번째를 목표에 맞추고 멈췄다.

- 놓친 것: 2번째 대결 96.2%(목표 75%), 4번째 대결 91.5%(목표 65%).
- 원인: 밴드 하나가 대결 두 개를 맡고, 그 두 대결 사이에 플레이어가 상점에서 자란다.
- 사용자 결정(2026-12-09): 지금의 세 밴드를 유지하고, 나중에 대결마다 밴드를 따로 두는 구성(밴드 다섯 개)으로 다시 맞춘 뒤 데이터를 다시 만든다.

### 해석할 때 주의

- 시뮬레이터의 프린터는 상점 공용 난수열(`shop`) 하나로 세 기계를 뽑는다. 게임은 스티커 전용 난수열(`_stickerRandom`)을 따로 쓴다. 분포는 같지만 같은 시드에서 나오는 띠의 순서는 게임과 다르다(런 단위로 게임 로그와 1:1 대응하지 않음).
- DDA 세기는 조건과 무관하게 매 Null 턴 기록한다. none에서도 값이 있는 것은 "보정이 켜졌다면 이 세기였다"는 반사실값이다.
- DDA 비교 시점(커밋된 CSV, 수정 전 코드): 플레이어 쪽 보정(도움·니어미스)은 플레이어 턴 시작(양쪽이 같은 수의 턴을 마침)에 점수 차를 본다. Null 쪽(행동·확률)과 `dda_*` 열은 Null 턴 시작에 보는데, 이때 플레이어는 이번 턴을 이미 기록했고 Null은 아직이다. 그래서 Null 쪽 읽기는 플레이어 한 턴만큼 "앞섬"으로 기운다(예: 1턴에는 Null 점수가 0). `dda_ahead_share`가 높은 이유의 일부다(기대값 봇 약 0.86~0.90). 플레이어가 대부분 앞서 있다고 읽히므로 Null 확률 기울기가 든 조건(dda-null-prob·dda-null·dda)은 Null을 돕는 쪽으로 작동해 클리어율이 none보다 낮다(24.2% → 19.5~20.2%). 이 차이는 DDA의 효과가 아니라 읽기 시점이 만든 결과다. 지금 코드는 양쪽 모두 턴 시작 읽기(`TurnStartReading`)를 쓴다.
- 상점 보정 모듈은 `all`에서만 켜진다. `all`과 `dda`의 차이는 니어미스 + 상점 모듈(전략 가중·Pity·거절 감소)의 합이며, 클리어율 차이의 대부분은 상점 모듈이 전략 아이템을 더 자주 보여 준 결과다(nearmiss 단독 조건은 none과 거의 같다).
- 방문당 이용 수는 spec의 조정 목표(전략 추종 봇이 방문당 2~3회)보다 많다: none·ev 5.26회(방문 1에서 3.50회 → 방문 4에서 7.12회), all·ev 4.46회. 정책이 각 기계의 첫 이용을 낼 수만 있으면 하고(가챠·특수 연필·프린터 = 최소 3회), 수입이 점수와 함께 커져 재이용 문턱(남은 크레딧의 절반)도 쉽게 넘기 때문이다. 가격 조정은 이 작업 범위 밖이라 그대로 두었다. 크레딧은 모든 방문 끝에 남아(`credits_left_share` = 1) "모으기"는 늘 일어난다.
- 니어미스 no-op: 합산형 칸(숫자 칸이 아닌 초이스·포카드 등)에서 낮은 눈을 고정했을 때 A를 올리면 기대 점수가 떨어지므로 안전 검사가 자주 거절한다. `nearmiss_noop`으로 확인한다.

## 런 시뮬레이터의 상점 방문 번호

- 런 시뮬레이터(`RunSimulator`)의 상점 기록(`ShopEvent.Visit`, `RunRecord.CreditsLeftPerVisit`·`WeightsPerVisit`의 순서)에서 **방문 번호는 방금 이긴 대결 번호**다(게임의 `LastDuelNumber`와 같음, 1..4). 다섯 번째 대결 승리는 런 클리어라 상점이 없다.
- 게임 로그 `shops.csv`·`offers.csv`의 `duel` 열도 **방금 이긴 대결 번호**다. `GameManager.CurrentDuel`은 승리(`RecordWin`, 런 진행만 올림)가 아니라 다음 대결의 `BeginRound`에서 바뀌므로, 상점에 있는 동안은 이긴 대결 번호 그대로다(1번 대결을 이기고 들른 상점: 시뮬레이터 1, `shops.csv`·`offers.csv` 1). 두 자료는 번호를 고치지 않고 그대로 맞대면 된다.
- 무승부 뒤에는 상점 없이 같은 대결 번호·같은 밴드로 다시 붙는다(게임의 `PlayLoopFlow`와 같은 규칙).
- `sim_shop_credits.csv`의 `visit`도 시뮬레이터 번호(방금 이긴 대결)다.

## 게임 로그의 condition 열

- 게임 로그(`Application.persistentDataPath/PlayLogs/<run>/`)의 `rolls.csv`·`turns.csv`·`duels.csv`·`runs.csv`·`dialogue.csv`·`shops.csv`·`offers.csv`는 모두 `condition` 열에 같은 **주사위 조건 이름**(`GameManager.RollCondition` = 굴림 결정기의 `Condition`)을 적는다. 값은 `RollConditions.Names`의 이름(none, nearmiss, dda-null-behavior, dda-null-prob, dda-null, dda-player, dda, all)으로, `sim_*.csv`의 `condition` 열과 같다. 그래서 게임 로그와 시뮬레이션 집계를 `condition`으로 맞대어 볼 수 있다.
- `offers.csv`는 상점 제시 조건을 따로 `shop_condition` 열에 적는다. 예전 `stickers.csv`의 `condition`은 스티커 조건이었다(위 참조). 파일끼리 런 단위로 합칠 때는 `run_seed`로 조인한다.
- 족보 이름은 언어와 무관한 `YachtScoreRules.GetLogName`(예: `4 of a Kind`), 스티커는 `StickerId.Key`로 적는다. 화면 이름(`GetDisplayName`)은 언어에 따라 바뀌므로 기록에 쓰지 않는다.
