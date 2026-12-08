# 번역 키 기반 UI 언어 전환 (자체 LocalizedText) 설계

작성일: 2026-12-08 · 상태: 사용자 검토 대기

## 의도

설정의 언어 버튼으로 **게임 화면의 모든 글자**가 한국어 ↔ 영어로 바뀌게 한다. 글자는 코드에 직접 쓰지 않고 **번역 키**로 찾는다. 기본 언어는 한국어다(사용자).

왜: 지금 언어 버튼은 Null 대사와 튜토리얼 안내만 바꾸고, 나머지 UI는 영어·한국어가 섞인 채 코드와 프리팹에 박혀 있다(사용자가 확인을 요청, 아래 "지금 상태"). 곧 할 플레이 루프 작업(`2026-12-08-play-loop-dialogue-beats-design.md`)이 대사와 결과 화면을 새로 만드는데, 그 글자가 처음부터 키를 쓰도록 **이 작업을 먼저 따로** 한다(사용자 결정).

## 지금 상태 (2026-12-08, main 2c6f87c 기준, `feat/shop-machines` 병합 후)

- 언어 값: `GameMasterDialogue.Language`(`"ko"`/`"en"`, 코드 기본 `"en"`). `CasinoShell`이 저장값(`PlayerPrefs`, 없으면 `"ko"`)을 불러와 넣는다. 설정 화면의 이름은 **"대사 언어"**.
- 언어를 따르는 것: Null 대사(`Assets/Data/Dialogue/GameMaster.xlsx` → `Resources/Dialogue/GameMaster.json`, 열 event_id·line·en·ko, 영어 필수), 대화창 버튼(다음/닫기), 튜토리얼 안내(`YachtTutorial`에 두 언어가 코드로 들어 있음).
- 언어를 따르지 않는 것:

  | 화면 | 지금 언어 | 위치 |
  |---|---|---|
  | 로고 (PLAY / TUTORIAL / QUIT) | 영어 | `LogoPanel.cs` |
  | 대결 상태 문구·버튼 ("You win the round", "Null's turn", "Open shop" …) | 영어 | `GamePanel.cs` |
  | Null 점수표 ("Total", "Null: …") | 영어 | `GameMasterScorePanel.cs` |
  | 족보 이름 (Ones … Yacht, "{n}s") | 영어 | `YachtScoreRules.GetDisplayName` — 점수표, Null 점수표, 스티커 설명, 연필 기계(3D 글자 포함)가 같이 씀 |
  | 내 점수표 "Total" | 영어 | `YachtPaperPanel.prefab` |
  | 설정 화면 전체 | 한국어 | `CasinoShell.cs` |
  | 상점 기계 안내·버튼·크레딧 | 한국어 | `GachaMachine`, `PencilSharpenerMachine`, `StickerPrinterView`, `StickerPrinterMachine`, `GrowthShopView` |
  | 스티커 설명 | 한국어 + 족보 이름(영어) | `StickerText.Describe` |

- 쓰이지 않는 화면: 2D 상점 하위 패널(`PencilShopPanel`, `ShopSubPanels`, `StickerShopPanel`)과 `ShopPanel`·`DiceShopPanel` 프리팹의 옛 버튼 글자는 3D 기계로 바뀐 뒤 열리지 않는다(e95a266).
- 주의: 플레이 로그가 화면용 이름을 쓴다. 턴 로그(`WriteTurn`)와 연필 상점 로그(`WriteShopLog("pencil_…")`)가 `YachtScoreRules.GetDisplayName`의 영어 이름을 그대로 CSV에 적는다. 이것이 언어를 따르게 되면 논문 데이터가 언어 설정에 따라 달라진다.

## 목표 / 비목표 / 실패 조건

- 목표
  - 번역표 하나(`key, ko, en`)를 엑셀로 편집하고, 저장하면 JSON으로 자동 갱신된다.
  - `Localization`(조회·언어 상태)과 `LocalizedText`(키를 든 TMP 컴포넌트)를 만든다.
  - 위 표의 **쓰이는 화면의 모든 글자**를 키로 옮긴다. 언어 버튼을 누르면 열려 있는 화면이 그 자리에서 바뀐다(다시 열 필요 없음).
  - Null 대사와 튜토리얼 안내도 같은 번역표로 옮긴다. 옛 대사 엑셀·가져오기는 지운다.
  - 설정의 "대사 언어"를 "언어"로 바꾼다.
  - 기본 언어는 한국어. 저장값이 없으면 한국어로 시작한다.
  - 플레이 로그의 이름은 언어와 무관하게 지금과 똑같이 남는다.
  - 기존 EditMode 테스트 통과 유지, 새 테스트로 조회·가져오기 규칙을 덮는다.
  - 전/후 스크린샷(한국어·영어 각각)을 `docs/thesis-screenshots/localization/NN_*.png`로 남긴다.
- 비목표
  - 한국어·영어 외 언어. 다만 열을 하나 더 추가하면 늘릴 수 있는 구조로 둔다.
  - 쓰이지 않는 2D 상점 하위 패널의 글자.
  - 로고 제목 "Die Dice Die"(고유 이름이라 그대로).
  - 3D 소품에 새겨진 글자: 검열 상자의 "CENSORED", 네온 간판 "Azael's Blackbox" 등 아트의 일부인 글자(내 판단: 소품 디자인이라 번역 대상이 아니다. 실패 조건 확인에서 뺀다).
  - 디버그 화면(`RollDebugOverlay`)과 로그·오류 메시지.
  - 글꼴 교체. `CasinoTheme`의 기존 글꼴(EB Garamond + 한국어 Noto Sans KR 대체)을 그대로 쓴다.
  - Unity Localization 패키지(사용자가 자체 방식을 골랐다).
- 실패 조건 (동작은 해도 실패)
  - 언어를 바꿨는데 화면 어딘가에 다른 언어 글자가 남는다(쓰이는 화면 기준, 고유 이름 제외).
  - 플레이 로그 CSV의 값이 언어 설정에 따라 달라진다.
  - 번역이 빠진 키가 조용히 빈칸으로 보인다(빠진 것을 알아챌 수 없다).
  - 한국어 글자가 네모(□)로 깨진다.
  - 언어를 바꾸면 상점 3D 기계의 글자는 그대로다.

## 접근 방식

| 방식 | 내용 | 장점 | 단점 |
|---|---|---|---|
| **A. 자체 `Localization` + `LocalizedText` (선택)** | 엑셀 번역표 → JSON, 정적 조회 클래스, TMP에 붙이는 작은 컴포넌트 | 지금 대사 엑셀 흐름·언어 버튼을 그대로 이어 쓴다. 패키지·프로젝트 설정 변경이 없다. 코드가 작다. | 복수형·성별 같은 고급 기능은 없다(이 게임엔 필요 없음). |
| B. Unity Localization 패키지 | 공식 문자열 테이블 + `LocalizeStringEvent` | 언어가 많거나 외부 번역 도구 연동에 유리 | 패키지 설치, 테이블 에셋 관리, 엑셀 가져오기를 새로 짜야 하고 프로젝트 설정이 바뀐다. |

사용자가 A를 골랐다.

## 설계

### 1. 번역표

- 원본: `Assets/Data/Localization/Strings.xlsx`의 `Strings` 시트. 열은 `key, ko, en`. 결과: `Assets/Resources/Localization/Strings.json`.
- 가져오기: 지금 `GameMasterDialogueImporter`와 같은 방식(에디터 `AssetPostprocessor`, xlsx 직접 읽기). 실패하면 Console에 오류를 남기고 마지막 정상 JSON을 유지한다.
- 규칙
  - 키는 비면 안 되고 중복될 수 없다.
  - **한국어 칸 필수**, 영어 칸은 비어도 된다(지금 대사 README의 "영어 필수"를 뒤집는다).
  - 셀에는 수식 대신 텍스트.
- 키 이름 규칙(내 판단): 점으로 나눈 소문자. 앞머리로 구분한다.
  - `ui.<화면>.<항목>` — 예: `ui.logo.play`, `ui.duel.status.your_turn`, `ui.settings.language`.
  - `category.<족보>` — 예: `category.ones`, `category.full_house`, `category.number`("{0}s" / "{0} 칸").
  - `sticker.<효과>` — 예: `sticker.credit_gain`("크레딧 획득 +{0}%").
  - `tutorial.<단계>` — 예: `tutorial.first_roll`.
  - `dlg.<이벤트>.<줄>` — Null 대사. 이벤트 `X`의 n번째 줄은 `dlg.X.n`(1부터 빠짐없이). "이벤트가 있다" = `dlg.X.1`이 있다.
- 값 안의 자리: `{0}`, `{1}` …(C# `string.Format`). 숫자는 호출하는 쪽이 문자열로 넘긴다(지금처럼 `InvariantCulture`).
- 옮기기: 지금 `GameMaster.xlsx`의 대사(event_id·line → `dlg.event_id.line`)와 위 표의 글자를 모두 옮긴다. 이미 한국어만 있는 글자는 영어 초안을, 영어만 있는 글자는 한국어 초안을 내가 쓰고 사용자가 엑셀에서 다듬는다. 족보 한국어 이름 초안은 한국어 판 Yacht에서 흔히 쓰는 이름(에이스, 듀스, 트레이, 포, 파이브, 식스, 초이스, 포 카드, 풀 하우스, 스몰 스트레이트, 라지 스트레이트, 요트)으로 둔다(내 판단, 사용자가 바꿀 수 있음).
- 옛 파일 정리: `Assets/Data/Dialogue/GameMaster.xlsx`, `Resources/Dialogue/GameMaster.json`, `GameMasterDialogueImporter`, `DialogueTable`을 지운다. `Assets/Data/Dialogue/README.md`는 새 표 설명으로 고쳐 `Assets/Data/Localization/README.md`로 옮긴다. 한국어 글꼴 파일(`Resources/Dialogue/NotoSansKR-*`)은 그대로 둔다(경로를 옮기면 글꼴 참조가 깨질 수 있다).

### 2. `Localization` (정적 클래스)

- `Language`: `"ko"`(기본) 또는 `"en"`. 바뀌면 `Changed` 이벤트를 한 번 낸다. 같은 값으로 바꾸면 이벤트 없음.
- `Get(key)`: 현재 언어 문장. 영어 칸이 비었으면 한국어. **키가 없으면 키 문자열 그대로** 돌려주고 그 키당 경고 로그 한 번(빠진 번역이 화면에서 바로 보이게).
- `Get(key, params object[] args)`: 자리 채우기. 형식이 틀리면(자리 수 불일치) 채우지 않은 원문과 경고.
- `Has(key)`: 키가 있는지.
- 표는 처음 쓸 때 `Resources`에서 한 번 읽는다. 에디터에서 JSON이 다시 만들어지면 다음 Play에서 새로 읽는다(Play 중 핫 리로드는 비목표).
- 정적 상태는 `RuntimeInitializeOnLoadMethod(SubsystemRegistration)`에서 초기화한다(지금 `GameMasterDialogue`와 같은 이유: 도메인 리로드를 끈 에디터 대비).

### 3. `LocalizedText` (MonoBehaviour)

- 같은 오브젝트의 `TMP_Text`(UI·3D 둘 다)에 붙인다. 인스펙터에 `key` 하나.
- 켜질 때와 `Localization.Changed` 때 글자를 다시 쓴다. 꺼질 때 구독을 푼다.
- 코드용: `SetKey(key)`, `SetKey(key, args)`, `SetArgs(args)`. 값만 바뀌는 글자(크레딧, 점수)는 `SetArgs`로.
- 글꼴은 건드리지 않는다. 다만 언어가 바뀔 때 한국어 글자가 네모로 깨지지 않는지 확인한다(`CasinoTheme`의 대체 글꼴 설정).
- 코드가 조합해서 만드는 글자(예: 스티커 설명 = 족보 이름 + 효과)는 컴포넌트 대신 그 화면이 `Localization.Changed`를 구독해 다시 그린다. 둘 중 어느 쪽이든 결과는 "열린 화면이 그 자리에서 바뀐다"(실패 조건).

### 4. 옮길 곳별 처리

- `LogoPanel`: 세 버튼.
- `GamePanel`: 상태 문구, '계속'·연습 버튼 문구, 대결 번호("Duel {0}/{1}").
- `GameMasterScorePanel`: "Total", "Null: …", 족보 이름.
- `YachtPaperPanel` 프리팹 "Total": 프리팹의 글자에 `LocalizedText`를 붙인다.
- `YachtScoreRules.GetDisplayName`: 화면용은 번역 키로 바꾼다. **로그용 이름 함수(`GetLogName`, 지금 영어 이름 그대로)를 따로 두고** 턴 로그·연필 상점 로그는 그것을 쓴다(실패 조건: 로그가 언어에 따라 바뀌면 안 됨).
- `StickerText.Describe`: 키와 자리로. `stickers.csv`는 이 설명이 아니라 `id.Key`와 전략 설명을 쓰므로 로그 영향은 없다(확인함).
- Null 밴드 이름(`GameMasterScoreProfile.asset`의 Standard / Tactical / Veteran): 화면에서는 번역한다. 키는 `band.<이름 소문자>`(예: `band.standard`)로 이름에서 만든다. `duels.csv`에는 지금처럼 원래 이름을 쓴다(내 판단: 족보 이름과 같은 "화면용/로그용" 분리).
- `GameManager.OpponentProfileSummary`("밴드 · 주사위 · Rerolls: n/turn")와 `OpponentLastPlay`("… | 족보 +점수 | Rerolls: n"): 지금은 만들 때 한 번 문자열로 굳는다. 값(밴드, 족보, 점수, 리롤 수)만 들고 있고 화면(`GameMasterScorePanel`)이 그릴 때 번역하도록 바꾼다. 그래야 언어를 바꿨을 때 바로 바뀐다.
- `ShopPanel`: 지금 쓰이는 "다음 라운드"·"뒤로" 버튼.
- 상점 기계(`GachaMachine`, `PencilSharpenerMachine` 3D 시트 글자 포함, `StickerPrinterView`, `StickerPrinterMachine`), `GrowthShopView`의 크레딧 표시.
- `CasinoShell`: 설정 화면 전체, "대사 언어" → "언어"(`ui.settings.language`).
- `GameMasterDialogue`: 대사 줄을 `dlg.X.n`으로 읽는다(공개 함수 `TryPlay(eventId)`·`TryReact(eventId)`는 그대로). 다음/닫기 버튼 글자를 키로. 카드 안의 EN/한국어 전환 버튼은 `Localization.Language`를 바꾼다(설정 저장도 함께). `GameMasterDialogue.Language`는 지우고 사용처를 `Localization.Language`로 바꾼다.
- `YachtTutorial`: 단계별 문장을 `tutorial.*` 키로. `GetInstruction(language)` 대신 `Localization.Get`. 문장 속 족보 이름("Threes")은 `{0}` 자리에 번역된 족보 이름을 넣는다.

### 5. 테스트

- `Localization`: 언어별 조회, 영어 빈칸 → 한국어, 없는 키 → 키 문자열, 자리 채우기와 형식 오류, `Changed`가 값이 바뀔 때만 나는지.
- 가져오기: 빈 키·중복 키·한국어 빈칸 거부, `dlg.X.n` 줄 번호 연속 검사, 옛 `GameMaster.xlsx`의 대사가 하나도 빠짐없이 옮겨졌는지(옮기는 커밋에서 한 번 대조).
- 로그 이름: `GetLogName`이 지금 `GetDisplayName`의 영어 결과와 모든 족보에서 같은지(언어 설정과 무관).
- 화면 글자를 고정해 둔 기존 테스트(`StickerCatalogTests.Describe_Examples`, `YachtScoreRulesTests.HighNumberDisplayName` 등)는 고쳐 쓴다: 언어를 정해 놓고 번역 결과를 확인하거나, 로그용 이름(`GetLogName`)을 확인하는 쪽으로(내 판단: 화면 글자가 키로 바뀌는 것이 이 작업의 목적이라 옛 문자열을 지키는 테스트는 의미가 바뀐다). "기존 테스트 통과 유지"는 이 고친 테스트를 포함한 뜻이다.
- 플레이 확인(에디터 Play): 로고 → 대결 → 점수표 → 상점 세 기계 → 설정을 한국어로 한 번, 영어로 한 번 돌며 다른 언어 글자가 남지 않는지, 열린 화면에서 언어를 바꿨을 때 바로 바뀌는지 확인하고 스크린샷을 남긴다.

## 만든 사람에게 맡기는 것

- 각 글자의 정확한 키 이름(위 규칙 안에서).
- 영어·한국어 초안 문장(사용자가 엑셀에서 다듬는다).
- 컴포넌트를 붙일지, 화면이 구독해 다시 그릴지(§3 기준 안에서).
- 영어·한국어 길이 차이로 글자가 넘치는 곳의 자동 크기 조정.
