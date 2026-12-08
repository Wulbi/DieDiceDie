# 스티커 데이터 설명

## sticker_hit_curves.csv

열: `scorecard,condition,start_pity,k,hit_rate`

- `hit_rate`: 한 번의 상점 방문에서 처음 k번 인쇄 안에 **가장 강한 전략의 스티커**(Top 등급: 카테고리 세기가 최댓값인 스티커)가 한 장 이상 나온 시행의 누적 비율이다. 전략 스티커 전체가 아니다. 예를 들어 fourkind_yacht에서 Top 등급은 28장 중 4장이고, Top과 Weaker를 합치면 28장 중 12장이다.
- 족보판(scorecard) 3종:
  - `fourkind_yacht`: ONES→FOURKIND, TWOS→YACHT
  - `straights`: ONES→SSTRAIGHT, TWOS→LSTRAIGHT
  - `sixes`: ONES→SIXES
  - 원래 목록은 ONES..SIXES이다.
- 조건 5종(`condition`)은 모듈 조합이다: none, strategy, pity, reject, all. 각 시행은 크레딧 무제한으로 적중하거나 10번 인쇄할 때까지 다시 뽑는다.
- 설정: 시행 20000회, 시드 12345.
- 각 시행은 (시드, 시행 번호)에서 파생한 자체 난수열을 쓴다. 따라서 k=1에서 차이가 날 수 없는 조건끼리는 값이 정확히 같다.
- none, strategy, reject 행은 Pity 모듈이 꺼져 있어 `start_pity` 값과 관계없이 동일하다.
- 재생성: `StickerHitCurveTests.RegenerateThesisCsv`(Explicit)를 Unity Test Runner에서 실행한다.

## shop_hit_curves.csv

열: `machine,scenario,condition,start_pity,k,hit_rate,mean_credits`

- 기계 3종과 시나리오(전략): `gacha`/`same_value`(D4를 한 번 고름), `special_pencil`/`straights`(SSTRAIGHT를 칸에 씀), `printer`/`fourkind_yacht`(FOURKIND·YACHT를 칸에 씀).
- 가상 플레이어는 한 번의 방문 안에서 top 항목(가장 강한 전략 카테고리에 닿는 항목)이 나올 때까지 고르지 않고 계속 이용한다. 크레딧 무제한, 무료 이용 0회, 할인 0, 가격은 방문 안의 가격 사다리대로 오른다. `start_pity`는 이전 방문에서 쌓인 Pity를 대신한다.
- `hit_rate`: 첫 적중이 k번째 이용 이내인 시행의 누적 비율. `mean_credits`: 1..min(k, 적중 이용)번째 이용에 쓴 크레딧의 시행 평균(적중한 시행은 그 뒤로 내지 않는다).
- 게임과 같은 `OfferMachine`·`ShopOfferDrawer`·`ShopVisitLedger` 코드로 계산한다. 시행 20000회, 시드 12345, 시행마다 (시드, 시행 번호)에서 파생한 난수열(조건과 무관).
- 재생성: `ShopHitCurvesTests.RegenerateThesisCsv`(Explicit).

## stickers.csv

런마다 `Application.persistentDataPath/PlayLogs/<run>/`에 기록된다.

열: `run_seed,condition,duel,visit_print_index,cost_type,cost,pity_before,strategy_scores,shown,base_probs,final_probs,top_prob_base,top_prob_final,strategy_prob_base,strategy_prob_final,modules,picked,picked_tier`

주의:
- `pity_before`는 Pity 모듈이 없는 조건에서도 계속 증가한다. 그 조건에서는 효과가 없는 반사실적 카운터이므로, 분석할 때는 `modules`에 `pity`가 포함된 행만 걸러서 쓴다.
- stickers.csv의 `condition`은 스티커 조건이고, rolls, turns, duels, runs의 `condition`은 주사위 조건이다. 파일을 합칠 때는 `condition`이 아니라 `run_seed`로 조인한다.
- `visit_print_index` 0은 첫 인쇄이며 `cost_type=free`로 기록된다.

## 런 시뮬레이터의 상점 방문 번호

- 런 시뮬레이터(`RunSimulator`)의 상점 기록(`ShopEvent.Visit`, `RunRecord.CreditsLeftPerVisit`·`WeightsPerVisit`의 순서)에서 **방문 번호는 방금 이긴 대결 번호**다(게임의 `LastDuelNumber`와 같음, 1..4). 다섯 번째 대결 승리는 런 클리어라 상점이 없다.
- 게임 로그 `shops.csv`의 `duel` 열은 승리로 이미 올라간 **다음 대결 번호**(`CurrentDuel`)다. 따라서 같은 방문이 게임 로그에서는 시뮬레이터 번호 + 1로 찍힌다(1번 대결을 이기고 들른 상점: 시뮬레이터 1, `shops.csv` 2). 두 자료를 나란히 놓을 때는 `shops.csv`의 `duel`에서 1을 뺀다.
- 무승부 뒤에는 상점 없이 같은 대결 번호·같은 밴드로 다시 붙는다(게임의 `PlayLoopFlow`와 같은 규칙).
