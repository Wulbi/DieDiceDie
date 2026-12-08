# 번역 키 기반 UI 언어 전환 (자체 LocalizedText) Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** 설정의 언어 버튼 하나로 게임 화면의 모든 글자(대사·튜토리얼·대결 HUD·점수표·상점 기계·설정)가 한국어 ↔ 영어로 바뀌게 하고, 모든 글자를 엑셀 번역표의 키로 찾게 한다. 기본 언어는 한국어.

**Architecture:** 순수 C# `Localization`(정적 조회·언어 상태·`Changed` 이벤트)과 `LocalizationTable`(검증)을 먼저 만들고, TMP에 붙이는 `LocalizedText`로 고정 글자를, `Localization.Changed` 구독으로 조합 글자를 다시 그린다. 번역표는 `Strings.xlsx` → `Strings.json`(에디터 `AssetPostprocessor`, 지금 대사 가져오기의 xlsx 읽기를 재사용). 그다음 화면을 하나씩 옮긴다. 로그는 화면용 이름과 분리한 로그용 이름(지금 영어 문자열 그대로)을 쓴다.

**Tech Stack:** Unity 6000.3.10f1, uGUI/TMP, NUnit EditMode(`Assets/Tests/Editor`, asmdef `DieDiceDie.Score.Tests`), Python 3 + openpyxl 3.1.5(번역표 xlsx 작성용, 커밋하지 않는 스크립트), MCP for Unity(`http://127.0.0.1:8080/mcp`, 도우미 `.superpowers/sdd/2026-12-03-dealer-null-character/tools`의 `mcp.py`·`wait_tests.sh`·`cs.py`).

**Spec:** `docs/superpowers/specs/2026-12-08-localization-design.md`

## Global Constraints

- 브랜치 `feat/localization`(main 2c6f87c에서 분기, 설계 커밋 ac9654c). 브랜치를 바꾸지 않는다. **push 금지**. main 병합은 사용자 확인 후.
- 커밋은 파일을 지정한 `git add`만. 절대 스테이징하지 않는다: `Packages/*`, `ProjectSettings/*`, `.claude/`, `Assets/_Recovery*`, `UModelerXPackages/`, `docs/concept-art/`, `docs/thesis/`, `docs/ui/`, `.superpowers/`, `Assets/Resources/UI/Art/Toon*`, `Assets/Screenshots.meta`.
- `Assets/Scripts/UI/Theme/CasinoTheme.cs`는 사용자의 미커밋 수정이 있다 → **수정하지 않는다**(읽기·호출만). `CasinoShell.cs`는 커밋됨(2c6f87c) → 수정 가능.
- 새 스크립트·에셋의 `.meta`를 함께 커밋한다. 커밋 메시지는 영어, 끝에 빈 줄 + `Co-Authored-By: Claude Opus 5.5 <noreply@anthropic.com>`.
- 언어 값은 `"ko"`(기본)·`"en"` 둘뿐. 저장 키는 지금 `CasinoShell`의 `PreferencePrefix + "Language"` 그대로(이미 저장된 사용자 설정 유지).
- 번역표 규칙: 열 `key, ko, en`; 키 비면 안 됨·중복 금지; **한국어 필수**, 영어 빈칸 허용(→ 한국어로 표시); 대사 키 `dlg.<event>.<n>`은 이벤트마다 1부터 빠짐없이; 값의 자리는 `{0}`, `{1}`(`string.Format`, 숫자는 호출부가 `InvariantCulture` 문자열로).
- 키 이름(여러 태스크가 공유하므로 고정): 족보 `category.ones` `category.twos` `category.threes` `category.fours` `category.fives` `category.sixes` `category.choice` `category.four_kind` `category.full_house` `category.small_straight` `category.large_straight` `category.yacht` `category.number`(값 "{0}s" / "{0} 칸"); 밴드 `band.<DisplayName 소문자>`(`band.standard` `band.tactical` `band.veteran`); 튜토리얼 `tutorial.first_roll` `tutorial.rolling` `tutorial.keep` `tutorial.reroll` `tutorial.score`(값에 `{0}` = 번역된 Threes) `tutorial.complete`; 대사 `dlg.<지금 event_id>.<line>`(이번 작업에서는 이벤트 이름을 바꾸지 않는다 — 이름 변경은 플레이 루프 작업). 나머지 UI는 `ui.<화면>.<항목>`으로 태스크가 정한다.
- 족보 한국어 초안: 에이스, 듀스, 트레이, 포, 파이브, 식스, 초이스, 포 카드, 풀 하우스, 스몰 스트레이트, 라지 스트레이트, 요트, 숫자 칸 "{0} 칸". 밴드 한국어 초안: 스탠더드, 택티컬, 베테랑.
- 번역 대상 아님: 로고 제목 "Die Dice Die", 3D 소품에 새겨진 글자("CENSORED", 네온 간판), `RollDebugOverlay`, 로그·오류 메시지, 열리지 않는 2D 상점 하위 패널(`PencilShopPanel`, `ShopSubPanels`, `StickerShopPanel`)과 `ShopPanel`·`DiceShopPanel` 프리팹의 옛 숨은 버튼 글자, 언어 전환 버튼에 쓰는 언어 이름("한국어"/"English"/"EN" — 각 언어의 자기 이름이라 고정, 내 판단).
- 플레이 로그 CSV 값은 언어와 무관하게 지금과 같아야 한다(`turns.csv` 족보 이름, `shops.csv` 연필 기록, `duels.csv` 밴드 이름).
- 에디터 작업: 스크립트 수정 뒤 `python mcp.py call refresh_unity '{"mode":"force","compile":"request","wait_for_ready":true}'` → `read_console`로 컴파일 오류 확인. 테스트: `python mcp.py call run_tests '{"mode":"EditMode"}'` → `sh wait_tests.sh <job_id>`. 플레이 모드 진입 전 활성 씬·isDirty·isPlaying 확인, 끝나면 플레이 모드를 끄고 활성 씬은 `Assets/Scenes/Game.unity`. 사용자가 같은 에디터를 쓸 수 있다 — 씬이 바뀌면 멈추고 보고.
- 에셋 삭제는 `git rm` + `refresh_unity`(`execute_code`는 `AssetDatabase.DeleteAsset`을 거부한다).

## Review Focus

1. **열린 화면에서 언어를 바꿈** — 설정을 연 채 언어를 바꾸면 설정 화면·뒤에 보이는 HUD·점수표·상점 기계 3D 글자가 다시 열지 않아도 바로 바뀐다 → Task 3~6 각 화면의 `Changed` 구독 + Task 7 플레이 확인 체크리스트의 "설정 열고 전환" 항목.
2. **번역표가 없거나 깨짐** — JSON이 없거나 형식이 틀려도 게임이 멈추지 않고 키 문자열이 보이며 오류 로그 1회 → Task 1 테스트 `Get_WithoutTable_ReturnsKeyAndLogsOnce`.
3. **로그가 언어에 따라 바뀜** — 영어 설정·한국어 설정으로 같은 판을 기록해도 CSV 값이 같다 → Task 4 `GetLogName_IgnoresLanguage`, Task 5 밴드 로그 테스트.
4. **자리 수가 틀린 번역문** — 번역자가 `{1}`을 넣었는데 인자가 하나면 예외로 화면이 죽지 않고 원문 + 경고 → Task 1 `Get_BadFormat_ReturnsRawAndWarns`.
5. **도메인 리로드를 끈 에디터에서 Play 반복** — 두 번째 Play에서 이전 언어·이전 표·이전 구독이 남지 않는다 → Task 1 `SubsystemRegistration` 초기화 + Task 7 플레이 두 번 확인.

---

### Task 0: 기준선과 전 스크린샷

**Files:** Create `docs/thesis-screenshots/localization/01_before_logo.png`, `02_before_duel.png`, `03_before_scorecards.png`, `04_before_shop.png`, `05_before_settings.png`

- [ ] **Step 1:** `git branch --show-current` → `feat/localization`. `git status --short`에 위 Global Constraints의 미커밋 파일 외에 바뀐 것이 없는지 확인.
- [ ] **Step 2:** EditMode 전체 실행 → 통과 수·건너뜀 수를 기록(이후 모든 태스크의 기준선).
- [ ] **Step 3:** Game 씬 Play(한국어 설정) → 로고, 대결 중, Shift 점수표, 상점(디버그로 승리 처리 또는 실제 승리), 설정 창을 Game 뷰 스크린샷으로 위 다섯 파일에 저장. 플레이 모드 종료.
- [ ] **Step 4:** 커밋 `docs: localization before screenshots`.

### Task 1: `Localization`, `LocalizationTable`, `LocalizedText`

**Files:**
- Create: `Assets/Scripts/Localization/Localization.cs`, `Assets/Scripts/Localization/LocalizationTable.cs`, `Assets/Scripts/Localization/LocalizedText.cs`
- Test: `Assets/Tests/Editor/LocalizationTests.cs`, `Assets/Tests/Editor/LocalizedTextTests.cs`

**Interfaces:**
- Produces (namespace `DieDiceDie`, 메인 asmdef `DieDiceDie`):
  - `[Serializable] public sealed class LocalizationTable { [Serializable] public sealed class Entry { public string key; public string ko; public string en; } public Entry[] entries; public Dictionary<string, Entry> BuildIndex(); }` — `BuildIndex`는 규칙 위반 시 `FormatException`(메시지에 키 이름): 빈 키, 중복 키, 한국어 빈칸, `dlg.<event>.<n>`의 n이 정수가 아니거나 1부터 연속이 아님. 빈 표도 거부.
  - `public static class Localization`:
    - `public const string Korean = "ko", English = "en";`
    - `public static string Language { get; set; }` — 기본 `"ko"`; `"en"`(대소문자 무시) 외 값은 `"ko"`; 값이 실제로 바뀔 때만 `Changed`.
    - `public static event Action Changed;`
    - `public static string Get(string key)` / `public static string Get(string key, params object[] args)`
    - `public static bool Has(string key)`
    - `public static void Load(LocalizationTable table)` — 표를 바로 쓴다(테스트·가져오기 검증용). `BuildIndex` 예외는 그대로 던진다.
    - `public static void Unload()` — 표를 버려 다음 조회 때 `Resources.Load<TextAsset>(ResourcePath)`에서 다시 읽게 한다.
    - `public static string ResourcePath { get; set; } = "Localization/Strings";`(테스트에서 없는 경로를 흉내 낼 때만 바꾼다).
    - 표가 없을 때(리소스 없음·JSON 오류·`BuildIndex` 예외): 오류 로그 1회, 이후 모든 `Get`은 키 문자열.
    - `[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]`에서 표·언어(`"ko"`)·`Changed` 구독자·경고 기록을 초기화.
  - `public sealed class LocalizedText : MonoBehaviour`(`[RequireComponent(typeof(TMP_Text))]`, `[SerializeField] string key`):
    - `public string Key { get; }`, `public void SetKey(string key, params object[] args)`, `public void SetArgs(params object[] args)`, `public void Refresh()`
    - `OnEnable`: `Changed` 구독 + `Refresh()`; `OnDisable`: 구독 해제. 글꼴은 건드리지 않는다. 키가 비면 글자를 바꾸지 않는다(프리팹에서 키를 아직 안 넣은 경우).

- [ ] **Step 1: 실패하는 테스트 작성** — `LocalizationTests`(`[SetUp]`에서 `Localization.Load(작은 표)`·`Language = "ko"`, `[TearDown]`에서 `Localization.Unload()`·`Language = "ko"`):
  - `Get_ReturnsKoreanByDefault`: 표 `{ui.a, "가", "A"}` → `Get("ui.a") == "가"`.
  - `Get_ReturnsEnglishWhenSelected`: `Language = "en"` → `"A"`.
  - `Get_EmptyEnglish_FallsBackToKorean`: `{ui.b, "나", ""}`, 영어 → `"나"`.
  - `Get_MissingKey_ReturnsKeyAndWarnsOnce`: `Get("ui.none")` 두 번 → 둘 다 `"ui.none"`, `LogAssert.Expect(LogType.Warning, new Regex("ui.none"))` 한 번만.
  - `Get_FormatsArgs`: `{ui.c, "도달한 판 {0} / {1}", "Duel {0}/{1}"}` → `Get("ui.c", "3", "5") == "도달한 판 3 / 5"`.
  - `Get_BadFormat_ReturnsRawAndWarns`: `{ui.d, "{0} {1}", ""}`, `Get("ui.d", "x")` → `"{0} {1}"` + 경고.
  - `Language_InvalidValue_BecomesKorean`: `Language = "fr"` → `"ko"`; `Language = "EN"` → `"en"`.
  - `Changed_FiresOnlyOnRealChange`: 카운터 구독, `"en"`, `"en"`, `"ko"` → 2.
  - `Has_ReportsKeys`.
  - `Get_WithoutTable_ReturnsKeyAndLogsOnce`: `Localization.ResourcePath = "Localization/__missing__"; Unload();` → `Get("ui.a") == "ui.a"`, `LogAssert.Expect(LogType.Error, …)` 정확히 1회, 두 번째 `Get`은 로그 없음. TearDown에서 `ResourcePath`를 기본값으로 되돌린다.
  - `BuildIndex_Rejects…` 5개: 빈 키, 중복 키, 한국어 빈칸, `dlg.x.2`만 있음(1 없음), 빈 표 → 각각 `FormatException`.
  - `BuildIndex_AcceptsConsecutiveDialogue`: `dlg.x.1`, `dlg.x.2`, `dlg.y.1` → 통과.
- [ ] **Step 2:** `LocalizedTextTests`: `new GameObject` + `TextMeshProUGUI` + `LocalizedText` → `SetKey("ui.a")` → 글자 `"가"`; `Language = "en"` 후 `Refresh()` → `"A"`; `SetKey("ui.c", "3", "5")` 후 `SetArgs("4", "5")` → `"도달한 판 4 / 5"`; 빈 키로 `Refresh()` → 원래 글자 유지. TearDown에서 오브젝트 `DestroyImmediate`.
- [ ] **Step 3:** EditMode 실행 → 두 테스트 파일이 컴파일 실패(형식 없음).
- [ ] **Step 4:** 위 Interfaces대로 세 파일 구현.
- [ ] **Step 5:** EditMode 전체 실행 → 새 테스트 통과, 기존 기준선 그대로.
- [ ] **Step 6:** 커밋 `feat: add key-based localization core and LocalizedText`.

### Task 2: 번역표 가져오기와 대사 옮기기

**Files:**
- Create: `Assets/Scripts/Localization/Editor/DieDiceDie.Localization.Editor.asmdef`(참조 `DieDiceDie`, Editor 전용), `Assets/Scripts/Localization/Editor/XlsxSheetReader.cs`, `Assets/Scripts/Localization/Editor/LocalizationImporter.cs`, `Assets/Data/Localization/Strings.xlsx`, `Assets/Data/Localization/README.md`, `Assets/Resources/Localization/Strings.json`
- Modify: `Assets/Scripts/Dialogue/GameMasterDialogue.cs`, `Assets/Tests/Editor/DieDiceDie.Score.Tests.asmdef`(참조에 `DieDiceDie.Localization.Editor` 추가)
- Delete(`git rm`): `Assets/Scripts/Dialogue/DialogueTable.cs`, `Assets/Scripts/Dialogue/Editor/`(importer + asmdef), `Assets/Data/Dialogue/GameMaster.xlsx`, `Assets/Data/Dialogue/README.md`, `Assets/Resources/Dialogue/GameMaster.json` (각 `.meta` 포함). `Assets/Resources/Dialogue/NotoSansKR-*`는 남긴다.
- Test: `Assets/Tests/Editor/LocalizationImporterTests.cs`

**Interfaces:**
- Consumes: Task 1 `LocalizationTable`, `Localization.Has/Get`.
- Produces:
  - `public static class XlsxSheetReader { public static List<string[]> ReadRows(string path, string sheetName, string[] header); }` — 지금 `GameMasterDialogueImporter.Read`의 xlsx 파싱(시트 찾기, 관계 경로 검증, 공유 문자열, 수식·오류 셀 거부, 열 범위, 반복 셀, 빈 행 건너뛰기, 헤더 일치)을 옮긴 것. 헤더 다음 행들을 `header.Length` 칸 배열로(빈 칸은 `null`) 돌려준다.
  - `public sealed class LocalizationImporter : AssetPostprocessor` — Source `Assets/Data/Localization/Strings.xlsx`, sheet `Strings`, header `key, ko, en`, Destination `Assets/Resources/Localization/Strings.json`. `public static LocalizationTable Read(string path)`(행 → `Entry`, 값 `Trim`, 끝에 `BuildIndex()`로 검증). 갱신·실패 처리는 지금 대사 가져오기와 같다(같은 내용이면 쓰지 않음, 실패 시 오류 로그 + 기존 JSON 유지).
  - `GameMasterDialogue`: 이벤트 `X`의 줄 = `Localization.Get("dlg.X.n")`(n=1.. `Has`가 false일 때까지). `TryPlay`/`TryReact` 시그니처 그대로. 없는 이벤트면 지금처럼 `false`. 카드의 다음/닫기 = `ui.dialogue.next` / `ui.dialogue.close`. 이 태스크에서는 `GameMasterDialogue.Language`를 `Localization.Language`로 넘겨주는 통로(get/set 위임)로만 남긴다(설정·튜토리얼이 계속 동작하게; Task 3에서 삭제).

- [ ] **Step 1: 번역표 작성** — openpyxl 스크립트(스크래치, 커밋 안 함)로 `Strings.xlsx`(시트 `Strings`, 헤더 `key, ko, en`) 생성. 넣을 행: 지금 `GameMaster.json`의 모든 줄을 `dlg.<eventId>.<order>`로(ko·en 그대로), `ui.dialogue.next` 다음/Next, `ui.dialogue.close` 닫기/Close. 다른 키는 이후 태스크가 같은 파일에 행을 추가한다(그때도 openpyxl로 열어 추가하거나 Excel로).
- [ ] **Step 2: 실패하는 테스트** — `LocalizationImporterTests`:
  - `Read_ProjectWorkbook_BuildsValidTable`: `LocalizationImporter.Read("Assets/Data/Localization/Strings.xlsx").BuildIndex()`가 예외 없음.
  - `ProjectJson_MatchesWorkbook`: `Resources/Localization/Strings.json`을 읽은 표와 xlsx를 읽은 표의 키·값이 같다(자동 갱신이 돌았는지).
  - `Dialogue_AllCurrentEventsExist`: `duel_intro`(2줄), `round_win`, `round_loss`, `round_tie`, `opponent_scores` 각각 `dlg.<id>.1`이 있고, `duel_intro`는 `dlg.duel_intro.2`도 있다.
  - (표 규칙 위반 거부는 Task 1의 `BuildIndex` 테스트가 덮는다. xlsx 파싱 자체는 지금 대사 가져오기 코드를 옮긴 것이라 프로젝트 파일 읽기 테스트로 충분하다.)
- [ ] **Step 3:** 실행 → 실패 확인.
- [ ] **Step 4:** `XlsxSheetReader`·`LocalizationImporter` 구현, asmdef 추가, 테스트 asmdef 참조 추가, `refresh_unity` → `Strings.json` 생성 확인.
- [ ] **Step 5:** 옮김 대조(한 번, 커밋 안 함): 삭제 전 `GameMaster.json`의 (eventId, order, en, ko) 전부가 새 표의 `dlg.*`에 같은 값으로 있는지 스크립트로 비교 → 0개 차이.
- [ ] **Step 6:** `GameMasterDialogue`를 `Localization`으로 바꾸고 `DialogueTable`·옛 가져오기·옛 데이터 `git rm`. `README.md`를 새 표 기준으로 고쳐 `Assets/Data/Localization/README.md`로(열 `key, ko, en`, 한국어 필수·영어 선택, 키 앞머리 규칙, `dlg.<event>.<n>` 규칙, 저장하면 JSON 자동 갱신, 실패 시 Console 오류·마지막 정상 JSON 유지, 원본과 JSON 함께 커밋).
- [ ] **Step 7:** EditMode 전체 → 통과. Play → 런 시작 대사가 한국어로 나오고, 카드의 언어 버튼으로 영어 전환되는지 확인. 플레이 모드 종료.
- [ ] **Step 8:** 커밋 `feat: move game master dialogue into the localization table`.

### Task 3: 언어 상태 한 곳으로 — 설정·대화 카드·튜토리얼

**Files:**
- Modify: `Assets/Scripts/Dialogue/GameMasterDialogue.cs`(`Language` 속성 삭제), `Assets/Scripts/UI/CasinoShell.cs`, `Assets/Scripts/Tutorial/YachtTutorial.cs`, `Assets/Scripts/Managers/GameManager.cs:139`(`TutorialInstruction`), `Assets/Data/Localization/Strings.xlsx`(+json)
- Test: `Assets/Tests/Editor/YachtTutorialLocalizationTests.cs`

**Interfaces:**
- Consumes: Task 1 `Localization.Language/Changed/Get`.
- Produces: `YachtTutorial.Instruction` → 현재 언어 문장(`tutorial.*` 키; `tutorial.score`는 `{0}` = `YachtScoreRules.GetDisplayName(YachtPointEnum.THREES)` — Task 4 전에는 지금의 영어 이름이 들어가고 Task 4 이후 번역됨). `GetInstruction(string)` 삭제, `GameManager.TutorialInstruction => _tutorial.Instruction`.

- [ ] **Step 1: 실패하는 테스트** — `YachtTutorialLocalizationTests`: 표를 `Localization.Load`로 넣고(`tutorial.first_roll` 등) `Start()` 후 `Instruction`이 한국어 값, `Language = "en"` 후 영어 값; `Score` 단계 문장에 `{0}` 자리가 채워져 있다(`Does.Not.Contain("{0}")`).
- [ ] **Step 2:** 실행 → 실패.
- [ ] **Step 3:** 구현.
  - `CasinoShell`: 저장값 불러오기·`ToggleLanguage`가 `Localization.Language`를 쓴다. 설정 창의 모든 글자(제목, 소리, 음량 셋, 화면 모드, **"언어"**(`ui.settings.language`, 옛 "대사 언어"), 짧은 대사 표시, 대사 글자 크기, 닫기, 전체 화면/창 모드, 표시/숨김)를 `ui.settings.*` 키로 — 고정 글자는 `LocalizedText`, 상태 글자는 `RefreshControlLabels`에서 `Localization.Get`. `Localization.Changed`에 `RefreshControlLabels` 구독(`OnEnable`/`OnDisable`).
  - `GameMasterDialogue`: 카드의 언어 버튼은 `Localization.Language`를 바꾸고 같은 `PlayerPrefs` 키에 저장(설정 화면과 같은 값; 키 문자열은 `CasinoShell`에서 공개 상수로 꺼내 함께 쓴다). `Localization.Changed` 구독으로 열린 카드 다시 그리기. 한국어 글꼴 처리(`_koreanFont`)는 `CasinoTheme.Font`가 이미 대체 글꼴을 가지므로 정리.
  - `YachtTutorial`: 두 언어 문장을 번역표로 옮김(`tutorial.*`, 지금 문장 그대로; 영어 `Score` 문장의 "Threes"와 한국어 문장의 "Threes"는 `{0}`).
- [ ] **Step 4:** EditMode 전체 → 통과. `grep -rn "GameMasterDialogue.Language" Assets/Scripts` → 0건.
- [ ] **Step 5:** Play: 설정 창을 연 채 언어 버튼 → 설정 글자가 그 자리에서 바뀜; 튜토리얼 연습 안내가 언어를 따라감; 다시 Play했을 때 저장된 언어로 시작. 종료.
- [ ] **Step 6:** 커밋 `feat: one language setting for settings, dialogue and tutorial`.

### Task 4: 족보 이름 — 화면용과 로그용 분리

**Files:**
- Modify: `Assets/Scripts/UI/Container/YachtScoreRules.cs`, `Assets/Scripts/UI/Container/YachtPointContainer.cs`, `Assets/Scripts/Managers/GameManager.cs:255-256,280-281,682-683,755`, `Assets/Tests/Editor/YachtScoreRulesTests.cs`, `Assets/Data/Localization/Strings.xlsx`(+json)
- Test: `Assets/Tests/Editor/YachtScoreRulesTests.cs`

**Interfaces:**
- Produces:
  - `YachtScoreRules.GetLogName(YachtPointEnum)` — **지금 `GetDisplayName`과 똑같은 영어 문자열**(Ones … Yacht, "4 of a Kind", 숫자 칸 "{n}s"). 언어와 무관.
  - `YachtScoreRules.GetDisplayName(YachtPointEnum)` — `category.*` 키로 현재 언어 이름(숫자 칸은 `category.number`에 `{0}` = 숫자).
  - `YachtScoreRules.GetDisplayText(YachtPointEnum) -> (string key, object[] args)` — 화면이 `LocalizedText.SetKey(key, args)`로 쓸 수 있게(숫자 칸은 args = 숫자 문자열, 나머지는 빈 배열). `GetDisplayName`은 이것을 `Localization.Get`한 결과.

- [ ] **Step 1: 테스트 고치기/추가** — `HighNumberDisplayName`을 `GetLogName(NUM12) == "12s"`로 바꾸고, 새로:
  - `GetLogName_IgnoresLanguage`: 모든 `YachtPointEnum` 값에 대해 `Language = "ko"`와 `"en"`에서 `GetLogName`이 같고, 지금 영어 이름 표(Ones…Yacht, "4 of a Kind", "Full House", "Small Straight", "Large Straight", "Choice")와 일치.
  - `GetDisplayName_FollowsLanguage`: 실제 프로젝트 표(`Localization.Unload()` 후 리소스)에서 `THREES`가 한국어 "트레이", 영어 "Threes"; `NUM12`가 "12 칸"/"12s".
- [ ] **Step 2:** 실행 → 실패.
- [ ] **Step 3:** 구현 + 번역표에 `category.*` 13행. `GameManager`의 턴 로그 두 곳·연필 로그 두 곳은 `GetLogName`. `OpponentLastPlay`(755)는 Task 5에서 바꾸므로 여기서는 로그 인자만 `GetLogName`. `YachtPointContainer`(점수표 이름)는 `Localization.Changed`를 구독해 이름을 다시 쓴다.
- [ ] **Step 4:** EditMode 전체 → 통과(고친 테스트 포함 개수 보고).
- [ ] **Step 5:** 커밋 `feat: localize category names and keep log names stable`.

### Task 5: 대결 화면 — 로고, HUD, Null 점수표, 내 점수표

**Files:**
- Modify: `Assets/Scripts/Core/UI/Panel/LogoPanel.cs`, `Assets/Scripts/UI/Panel/GamePanel.cs`, `Assets/Scripts/UI/Panel/GameMasterScorePanel.cs`, `Assets/Scripts/Managers/GameManager.cs`(`OpponentLastPlay`, `OpponentProfileSummary`), `Assets/Scripts/Score/GameMasterScoreProfile.cs`, `Assets/Resources/UI/Panel/YachtPaperPanel.prefab`("Total" TMP에 `LocalizedText`), `Assets/Data/Localization/Strings.xlsx`(+json)
- Test: `Assets/Tests/Editor/OpponentSummaryTests.cs`

**Interfaces:**
- Consumes: Task 4 `GetDisplayName`/`GetLogName`.
- Produces:
  - `GameMasterScoreProfile.Band.LocalizationKey => "band." + displayName.ToLowerInvariant()`. `DisplayName`은 그대로(로그용, `duels.csv`).
  - `GameManager.OpponentProfile`(읽기 전용 값): `public readonly struct OpponentProfileInfo { public string BandKey; public IReadOnlyList<(int count, int faces)> Dice; public int RerollsPerTurn; }` — 화면이 번역해 그린다. `OpponentProfileSummary` 문자열 속성은 삭제.
  - `GameManager.OpponentLastPlayInfo`: `public readonly struct OpponentPlayInfo { public bool HasPlay; public IReadOnlyList<int> Faces; public YachtPointEnum Category; public int Score; public int RerollsUsed; }` — `OpponentLastPlay` 문자열 속성은 삭제. 초기화 지점(693, 922)은 `HasPlay = false`.
  - `public static class OpponentText { public static string Summary(OpponentProfileInfo p); public static string LastPlay(OpponentPlayInfo p); }`(`Assets/Scripts/UI/Panel/OpponentText.cs`) — 키 `ui.opponent.summary`("{0} · {1} · 턴당 리롤 {2}" / "{0} · {1} · Rerolls: {2}/turn"), `ui.opponent.last_play`, `ui.opponent.last_play_rerolls`. 주사위 묶음 "{n}×D{f}"는 언어 무관.

- [ ] **Step 1: 실패하는 테스트** — `OpponentSummaryTests`(작은 표 `Load`):
  - `Summary_UsesTranslatedBand`: `BandKey = "band.standard"`, 주사위 `(5, 6)`, 리롤 2 → 한국어에 "스탠더드"·"5×D6"·"2", 영어에 "Standard"·"Rerolls: 2/turn".
  - `LastPlay_OmitsRerollsWhenZero` / `LastPlay_IncludesRerolls`.
  - `BandLocalizationKey_FromDisplayName`: `"Tactical"` → `"band.tactical"`.
  - `DuelLog_KeepsRawBandName`: 프로젝트 `GameMasterScoreProfile.asset`의 밴드 `DisplayName`들이 "Standard"/"Tactical"/"Veteran" 그대로(로그 값이 바뀌지 않음).
- [ ] **Step 2:** 실행 → 실패.
- [ ] **Step 3:** 구현. 번역표 행: `band.*` 3개, `ui.opponent.*`, `ui.logo.play/tutorial/quit`, `ui.duel.status.*`(your_turn, null_turn, round_won, run_cleared, you_win_round, draw, run_ended, interrupted), `ui.duel.header`("{0}/{1}번째 대결 · {2}" / "Duel {0}/{1} · {2}"), `ui.duel.continue.*`(open_shop, rematch, new_run), `ui.duel.practice.*`(learn, skip, start_duel), `ui.scorecard.total`, `ui.opponent.heading`(Null — 이름이라 양쪽 "Null"), `ui.opponent.total`. 각 패널은 `Localization.Changed`를 구독해 다시 그린다(`GamePanel.RefreshDuel`, `GameMasterScorePanel.Refresh`). 프리팹 "Total"은 `LocalizedText`(key `ui.scorecard.total`)를 붙여 저장.
- [ ] **Step 4:** EditMode 전체 → 통과.
- [ ] **Step 5:** Play: 로고·대결·점수표(Shift)·Null 점수표를 한국어/영어로 각각 확인, 대결 중 설정에서 언어 전환 → HUD·점수표가 바로 바뀜. 한 판을 두 언어로 기록한 `turns.csv`·`duels.csv` 값이 언어와 무관한지 확인(같은 칸 이름). 종료.
- [ ] **Step 6:** 커밋 `feat: localize the duel screen and opponent summary`.

### Task 6: 상점 — 세 기계, 스티커 설명, 크레딧, 상점 버튼

**Files:**
- Modify: `Assets/Scripts/Shop/GachaMachine.cs`, `Assets/Scripts/Shop/PencilSharpenerMachine.cs`(3D 시트 글자 포함), `Assets/Scripts/Shop/StickerPrinterMachine.cs`, `Assets/Scripts/Shop/StickerPrinterView.cs`, `Assets/Scripts/Stickers/StickerText.cs`, `Assets/Scripts/Growth/GrowthShopView.cs`, `Assets/Scripts/UI/Panel/ShopPanel.cs`, `Assets/Tests/Editor/StickerCatalogTests.cs`, `Assets/Tests/Editor/StickerPrinterViewTests.cs`, `Assets/Data/Localization/Strings.xlsx`(+json)
- Test: 위 두 테스트 파일

**Interfaces:**
- Consumes: Task 4 `GetDisplayName`.
- Produces: `StickerText.Describe(StickerId, StickerTuning)`·`StickerPrinterView.ReprintLabel(int)` 시그니처 그대로, 현재 언어 문장. 키: `sticker.category_flat`("{0} +{1}"), `sticker.category_mult`("{0} ×{1}"), `sticker.shop_free_reprint`, `sticker.credit_gain`("크레딧 획득 +{0}%"), `sticker.dice_reroll`, `sticker.all_flat`; `ui.shop.*`(다음 라운드, 뒤로, 크레딧 "{0}", 다시 뽑기, 무료, 크레딧 비용, 붙이기, 취소, 추가, 추가(가득 참), 교체, 가챠 제목들, 연필 세 자루 태그·제목·설명·사용 불가 사유·"이미 깎았어요" 등 지금 한국어 문장 전부).

- [ ] **Step 1: 테스트 고치기** — `StickerCatalogTests.Describe_Examples`: 프로젝트 표를 쓰고 언어를 고정해 두 언어 모두 확인. 한국어: `"포 카드 +5"`, `"에이스 ×4"`, `"파이브 ×1.6"`, `"크레딧 획득 +25%"`, `"상점 무료 다시 뽑기 +1"`. 영어: `"4 of a Kind +5"`, `"Ones ×4"`, `"Fives ×1.6"`, `"Credit gain +25%"`(영어 초안 문장과 일치하게). `StickerPrinterViewTests`: 한국어 `"무료"`·`"크레딧 4"`, 영어 `"Free"`·`"Credits 4"`. 각 테스트 TearDown에서 `Language = "ko"`.
- [ ] **Step 2:** 실행 → 실패.
- [ ] **Step 3:** 구현 + 번역표 행. 각 기계는 열려 있는 카드·3D 글자를 `Localization.Changed` 때 다시 그린다(연필깎이 3D 시트의 족보 이름 포함). `PencilSharpenerMachine`의 정적 문장 배열은 키 배열로 바꾼다.
- [ ] **Step 4:** EditMode 전체 → 통과.
- [ ] **Step 5:** Play: 상점 세 기계를 한국어/영어로 각각 조작해 카드·버튼·3D 글자 확인, 기계에 초점을 둔 채 설정에서 언어 전환 → 바로 바뀜. 종료.
- [ ] **Step 6:** 커밋 `feat: localize the shop machines and sticker text`.

### Task 7: 마무리 확인과 후 스크린샷

**Files:** Create `docs/thesis-screenshots/localization/06_after_logo_ko.png` … `15_after_settings_en.png`(로고·대결·점수표·상점·설정 × ko/en), `docs/thesis-screenshots/localization/README.md`(파일 목록 한 줄씩)

- [ ] **Step 1: 남은 하드코딩 검사** — `Assets/Scripts`(Editor·Legacy·Debug와 비대상 2D 하위 패널 제외)에서 화면에 쓰는 한국어 문자열 리터럴과 영어 문장 리터럴(`.text =`, `CasinoUI.Label/Button` 인자, `ShopChoiceCard.Option` 인자)을 스크립트로 찾아 0건(언어 이름·"Null"·"Die Dice Die"·주사위 표기 "D6" 같은 기호 제외)인지 확인. 남으면 해당 태스크 범위로 고친다.
- [ ] **Step 2:** 번역표 검사 — 영어 빈칸인 키 목록을 출력해 보고(허용되지만 사용자가 볼 수 있게).
- [ ] **Step 3:** EditMode 전체 → 통과, 기준선 대비 개수 변화 보고.
- [ ] **Step 4:** Play 두 번(도메인 리로드 끈 설정이면 그대로 연속 Play): 각 회차에 Console에 `Localization` 경고(빠진 키)가 0건, 두 번째 회차가 저장된 언어로 시작.
- [ ] **Step 5:** 체크리스트 — 한국어·영어 각각: 로고 → 튜토리얼 연습 → 대결 → Shift 점수표 → Null 점수표 → 상점 세 기계 → 설정. 그리고 **설정을 연 채 언어 전환**(설정·HUD·점수표), **상점 기계에 초점을 둔 채 전환**. 다른 언어 글자가 남은 곳이 없고(비대상 제외), 한국어가 네모로 깨진 곳이 없고, 글자가 칸을 넘치지 않는다. 위 열 장 스크린샷 저장.
- [ ] **Step 6:** 커밋 `docs: localization after screenshots`.
