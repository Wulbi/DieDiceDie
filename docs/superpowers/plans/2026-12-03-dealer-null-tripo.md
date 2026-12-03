# 딜러 Null — Tripo Studio MCP로 모델 만들어 교체하기 구현 계획

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:executing-plans (권장 — 크레딧 단계마다 사용자 승인이 필요해 한 세션이 순서대로 진행한다) or superpowers:subagent-driven-development to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** T포즈 시안으로 Tripo에서 Null 모델을 생성·리깅하고 동작 프리셋을 입혀 FBX로 받아, 임시 모델(Seed-san) 자리에 Humanoid로 교체한다.

**Architecture:** Tripo 쪽은 "쓰기 1번 → 작업 완료 확인 → 결과 확인 → 사용자 승인" 순서의 관문 3개(생성, 리깅, 동작)로 나눈다. Unity 쪽은 이미 끝난 구성(`CensorBoxAim`, IK 리그, `Null.controller`, 툰 변환기)을 그대로 쓰고, `assemble_dealer.cs`를 새 아바타 경로로 다시 돌려 `Dealer_Null`을 조립한다. 모델은 `Null.fbx`, 동작은 `Null_Motions.fbx`로 나눠 동작을 다시 받아도 씬이 참조하는 모델 파일이 바뀌지 않게 한다.

**Tech Stack:** Tripo Studio MCP(`mcp__tripo__*`, 스킬 `tripo-studio-mcp`), Unity 6000.3.10f1 / URP 17.3, FBX Humanoid 임포트(`ModelImporter`), Animation Rigging, NUnit EditMode, MCP for Unity(`execute_code`, `run_tests`).

**Spec:** `docs/superpowers/specs/2026-12-03-dealer-null-character-design.md` (2026-12-03 개정: 접근 D)

**이전 계획:** `docs/superpowers/plans/2026-12-03-dealer-null-character.md` Task 1~6은 완료. 이 계획이 그 Task 7을 대체한다.

## Global Constraints

- **크레딧:** Tripo의 쓰기 호출(생성, 리깅, 리타깃, 동작 생성, 내보내기)은 매번 "무엇을, 예상 크레딧 얼마"를 말하고 사용자 승인을 받은 뒤 1번만 보낸다. 아래 크레딧 수치는 스킬의 참고값이며 실제 차감액이 아니다. 잔액은 도구로 볼 수 없으니 사용자에게 묻는다.
- **멱등 키:** 쓰기마다 아래 표의 `idempotency_key`를 쓴다. 응답이 불확실하면(타임아웃, task_id 없음) 다시 보내지 말고 `tripo_get_model_task_by_idempotency_key`로 원래 작업을 찾는다. 찾지 못하면 멈추고 사용자에게 보고한다. 일부러 다시 만들 때만 키 끝 번호를 올린다(`-v2`).
- **기록:** 쓰기마다 도구 이름, 키, `task_id`, 결과 `model_id`/`export_id`를 계획 작업 폴더의 ledger(`.superpowers/sdd/2026-12-03-dealer-null-tripo/progress.md`, git-ignored)에 적는다. 서명된 URL과 업로드 grant는 ledger·로그·커밋에 남기지 않는다.
- **완료 확인:** `tripo_get_model_task`를 task_id로 30초 이상 간격으로 읽는다. `success` 전에는 다음 단계로 가지 않는다. `fail`/`expire`/`cancel`이면 멈추고 보고한다. 진행률 100%는 성공이 아니다. 호출이 권한·플랜·입력 문제로 거절되면(`isError`) 다른 호출로 우회하지 말고 거절 내용을 사용자에게 보고한다.
- **다운로드:** 받기 전에 파일 이름·출처(Tripo 계정의 자기 산출물)·크기를 사용자에게 말하고 승인받는다. 받은 파일은 먼저 스크래치패드의 빈 폴더에 두고 확인한 뒤 프로젝트로 복사한다. 링크가 만료됐으면 같은 asset/export를 다시 읽어 새 링크를 받는다.
- **업로드:** 시안 이미지를 Tripo로 보내는 것은 사용자가 요청한 일이다. 그 밖의 프로젝트·사용자 정보는 보내지 않는다.
- **도구 위치:** `mcp__tripo__*`는 서버 등록(2026-12-03) 뒤에 시작한 세션에서만 직접 보인다. 안 보이는 세션에서는 `claude -p "<지시>" --allowedTools "<필요한 mcp__tripo__ 도구만>"`로 호출한다.
- 카지노는 미터 단위, `Casino` 노드 위치 (10.1, -22.01, 0), 스케일 28. `Dealer_Null` 월드 (10.1, −22.01, 21.0), Y 180°, 스케일 28. `Model` 트랜스폼 스케일은 1(키는 FBX 임포터 배율로 맞춘다 — `CensorBoxAim`이 `animator.transform.lossyScale.x`를 읽는다).
- 툰 셰이더 `DieDiceDie/Toon`, 외곽선 2px, 카지노 그늘 기준 (0.52, 0.40, 0.50).
- Unity 조작 전: 다른 세션이 idle인지, 활성 씬이 dirty가 아닌지 확인. 끝나면 `Assets/Scenes/Game.unity`를 dirty 아닌 활성 씬으로 되돌린다. 머티리얼 변경에 `Undo.RecordObject`를 쓰지 않는다. MCP는 `AssetDatabase.DeleteAsset`을 막으니 삭제는 `git rm` + 새로 고침.
- 씬을 저장하면 UModelerX가 메시를 `UModelerXData/Editor/Trash`로 옮긴다. 그 이동분도 같은 커밋에 넣는다.
- 커밋하지 않는 것: `ProjectSettings/*`, `UModelerXPackages/`, `Assets/_Recovery/`, `docs/concept-art/`, `Packages/manifest.json`·`packages-lock.json`의 UModelerX 줄. `git add`는 경로를 하나씩 적는다.
- 문서는 한국어, 커밋 메시지는 영어 conventional commit + `Co-Authored-By: Claude Fable 5.2 <noreply@anthropic.com>`. 푸시하지 않는다.
- 단계마다 스크린샷을 `docs/thesis-screenshots/null/NN_tripo_*.png`로 남긴다(기존 01~20 다음 번호).

### 쓰기 호출 표 (순서대로)

| # | 도구 | idempotency_key | 참고 크레딧 | 관문 |
|---|---|---|---|---|
| 1 | `tripo_multiview_to_model` (또는 `tripo_image_to_model`) | `null-gen-v1` | 유료 플랜 HD v3.5: 30 + 2K 텍스처 10 = **40** / Basic HD v2.5 단일 이미지: 15 + 10 = **25** | A |
| 2 | `tripo_rig_model` | `null-rig-v1` | **20** | B |
| 3 | `tripo_export_model` (모델만) | `null-export-model-v1` | 0 (월 내보내기 횟수 1 사용) | B |
| 4~8 | `tripo_retarget_model` × 5 | `null-motion-<clip>-v1` | 10 × 5 = **50** | C |
| 9 | `tripo_export_model` (동작 포함) | `null-export-motions-v1` | 0 (월 내보내기 횟수 1 사용) | C |

합계 참고값: 유료 플랜 약 **110**, Basic 약 **95**. `delight` 옵션은 가격표에 없어 추가 비용 여부를 모른다. 다시 생성하면 1번 비용이 한 번 더 든다. `text_to_motion`으로 동작을 바꾸면 클립당 20 + 리타깃 10이 더 든다.

## Review Focus

1. **손가락 본이 없거나 손가락이 붙은 모델** — Humanoid는 손가락 없이도 유효 판정이 나므로, 양손 손가락 본이 있는지를 따로 검사한다. (Task 3 테스트)
2. **단위·방향이 다른 FBX** — 키가 1.65m가 아니거나 뒤를 보고 들어오면 박스가 얼굴을 못 가린다. `Model` 스케일 1에서 키 1.65m ± 0.03, 얼굴이 모델 +Z를 향해야 한다. (Task 3 테스트)
3. **새 머리 크기에서 얼굴 노출** — Seed-san용 `faceOffsetMeters`가 그대로면 박스가 어긋난다. 실제 얼굴 메시 27행 검사가 모두 통과해야 한다. (Task 4, Task 5 검증)
4. **동작이 딜러를 자리에서 밀어냄 / 대기가 끊김** — 프리셋에 루트 이동이 섞이면 딜러가 테이블로 걸어 들어간다. 클립은 루트 잠금, Idle·Talking은 루프. (Task 5 테스트 + 플레이 모드 위치 확인)
5. **박스를 든 오른팔을 따라 머리카락이 늘어남** — 스프링 본이 없고 자동 스킨이라 옆머리가 팔 가중치를 받을 수 있다. (Task 4 스크린샷, 사용자 판정)

---

## File Structure

| 파일 | 책임 |
|---|---|
| `docs/superpowers/plans/null-scripts/crop_tripo_views.ps1` | 시안에서 FRONT·SIDE·BACK을 잘라 내는 재현 스크립트 |
| `Assets/Art/Characters/Null/Model/Null.fbx` (+ `Textures/`) | Tripo 리깅 모델(동작 없음). 씬이 참조한다 |
| `Assets/Art/Characters/Null/Animations/Null_Motions.fbx` | 동작 5개를 구운 FBX. 클립만 쓴다 |
| `Assets/Art/Characters/Null/ToonMaterials/` | `VrmToonConverter.ConvertAll` 결과 |
| `Assets/Art/Characters/Null/CREDITS.md` | 생성 도구·날짜·모델 버전·입력 시안·라이선스 조건 |
| `Assets/Art/Characters/Null/Null.controller` | 베이스 레이어에 Idle/Talking/Bow/Thinking 상태 추가 |
| `docs/superpowers/plans/null-scripts/import_null_fbx.cs`, `setup_null_motions.cs` | MCP `execute_code`용 재현 스크립트(임포터 설정, 컨트롤러 구성) |
| `docs/superpowers/plans/null-scripts/assemble_dealer.cs` | `AvatarPath`·`ToonDir` 상수만 Null 경로로 변경 |
| `Assets/Tests/Editor/NullModelTests.cs` | 모델·동작·씬 교체 검사 (EditMode, 기존 `DieDiceDie.Score.Tests.asmdef`) |
| `docs/superpowers/plans/2026-12-03-dealer-null-notes.md` | 구성·설정값·발견한 것 기록 |

---

### Task 1: 계정 조건 확인과 입력 이미지 준비 (크레딧 0)

**Files:**
- Create: `docs/superpowers/plans/null-scripts/crop_tripo_views.ps1`, 작업 폴더의 `tripo-input/front.png`, `right.png`, `back.png`

**Interfaces:**
- Produces: 잘라 낸 뷰 3장의 경로, 사용자 답(플랜 등급, 크레딧 잔액), 생성 분기(멀티뷰 v3.5 또는 단일 이미지 v2.5).

- [ ] **Step 1: 사용자에게 묻기** — Tripo Studio 화면의 (1) 플랜 등급(Basic / Starter 이상), (2) 크레딧 잔액. 함께 알릴 것: Basic이면 멀티뷰 생성 불가, 내보내기는 HD v2.5 모델만·월 15개. Basic(무료) 산출물의 공개·라이선스 조건은 Studio 약관에서 사용자가 확인한다(논문용 게임에 쓰는 자산).
- [ ] **Step 2: 분기 정하기** — 유료 플랜: `tripo_multiview_to_model`, `family: hd`, `model_version: v3.5-20261108`. Basic: `tripo_image_to_model`(FRONT 한 장), `model_version: v2.5-20250123`. 잔액이 표의 합계보다 적으면 어디까지 진행할지 사용자와 정한다.
- [ ] **Step 3: 뷰 자르기** — `crop_tripo_views.ps1 -Sheet <시안 png> -OutDir <출력 폴더>`: `docs/concept-art/null/2026-12-03-white-hair/null-b-tpose-3d-reference.png`(1536×1024)에서 FRONT(왼쪽 인물), SIDE(가운데), BACK(오른쪽)을 따로 PNG로 저장한다. 글자 라벨("FRONT" 등, y≈800 아래)과 아래쪽 소품(CENSORED 박스)은 넣지 않는다. 인물이 잘리지 않게 여백을 둔다. SIDE의 인물은 보는 사람 기준 오른쪽을 보고 있으므로 캐릭터의 **오른쪽 면**이다 → `right.png`.
- [ ] **Step 4: 확인** — 세 장을 열어 본다: 각 장에 인물 한 명만, 손끝·머리끝·구두가 잘리지 않음, 라벨·소품 없음. 사용자에게 세 장을 보여 주고 "이 이미지를 Tripo에 올린다"는 확인을 받는다.

### Task 2: 모델 생성 — 관문 A

**Interfaces:**
- Consumes: Task 1의 뷰 이미지와 분기.
- Produces: 승인된 `model_id`(ledger에 `NULL_MODEL_ID`).

- [ ] **Step 1: 승인 요청** — "모델 생성 1회, 참고 40크레딧(Basic 분기는 25)" + 설정 요약을 말하고 승인받는다.
- [ ] **Step 2: 이미지 업로드** — 이미지마다 `tripo_create_image_upload_grant`(`content_type: image/png`, `size_bytes`: 실제 바이트 수) → 응답의 `upload_url`에 `required_headers` 그대로 PUT(`curl --fail --upload-file`, 리다이렉트를 따라가지 않는다) → `object_key`를 적어 둔다. URL은 출력하지 않는다.
- [ ] **Step 3: 생성 호출 (1번만)** — 유료 분기: `tripo_multiview_to_model`에 `front`/`right`/`back` = 각 `object_key`. Basic 분기: `tripo_image_to_model`에 `image_key` = front의 `object_key`. 공통 인자: `idempotency_key: null-gen-v1`, `family: hd`, `texture: true`, `texture_quality: standard`, `pbr: false`, `delight: true`, `face_limit: 50000`. `quad`, `geometry_quality`, `symmetry`, `generate_parts`는 보내지 않는다. 보내기 전에 연결된 스키마에서 필드 이름을 확인한다.
- [ ] **Step 4: 완료 확인** — `tripo_get_model_task` → `success` → `model_ids[0]`로 `tripo_get_model_asset`. ledger에 기록.
- [ ] **Step 5: 사용자 확인 (관문 A)** — 사용자가 Tripo Studio에서 모델을 돌려 보고 판정한다. 기준(설계 §6 체크리스트): 흰 긴 머리와 뒤 리본, 흰 셔츠·검은 조끼·붉은 넥타이·검은 바지·구두, **손가락 다섯 개가 서로 떨어져 있음**, 팔이 T포즈로 몸·머리카락과 붙지 않음, 인물 하나만 생성됨. 미리보기 이미지가 응답에 있으면 받아서 `docs/thesis-screenshots/null/21_tripo_generated.png`로 저장한다(다운로드 승인 포함).
- [ ] **Step 6: 떨어지면** — 무엇이 틀렸는지 적고 선택지를 사용자에게 낸다: 설정을 바꿔 다시 생성(`null-gen-v2`, 같은 비용), 단일 이미지↔멀티뷰 전환, 또는 접근 B(VRoid)로 복귀. 승인 없이 다시 생성하지 않는다.

### Task 3: 리깅, FBX 받기, Humanoid 임포트 — 관문 B

**Files:**
- Create: `Assets/Art/Characters/Null/Model/Null.fbx`(+ 추출 텍스처 `Model/Textures/`), `Assets/Art/Characters/Null/CREDITS.md`, `docs/superpowers/plans/null-scripts/import_null_fbx.cs`, `Assets/Tests/Editor/NullModelTests.cs`

**Interfaces:**
- Consumes: `NULL_MODEL_ID`.
- Produces: `NULL_RIGGED_ID`(리깅 작업의 새 `model_ids[0]` — 원본과 다른 ID), `Assets/Art/Characters/Null/Model/Null.fbx`(Humanoid, `Model` 스케일 1에서 키 1.65m, +Z 정면).

- [ ] **Step 1: 실패하는 테스트** — `NullModelTests.cs`:

```csharp
const string ModelPath = "Assets/Art/Characters/Null/Model/Null.fbx";

[Test] public void NullModel_IsValidHumanoid()
// ModelImporter.animationType == Human; 메인 GameObject의 Animator.avatar != null, isValid, isHuman

[Test] public void NullModel_HasFingerBonesOnBothHands()
// 인스턴스의 Animator.GetBoneTransform: Left/Right × {ThumbProximal, IndexProximal, MiddleProximal, RingProximal, LittleProximal} 모두 non-null

[Test] public void NullModel_Is165cmAtUnitScale()
// 인스턴스 localScale == Vector3.one; 모든 Renderer bounds를 합친 높이 1.65 ± 0.03, 바닥 y ≈ 0 ± 0.02

[Test] public void NullModel_FacesPlusZ()
// 회전 없는 인스턴스에서 RightHand.position.x > LeftHand.position.x + 0.5f
// (Unity에서 +Z를 보는 캐릭터는 오른손이 +X에 있다. 뒤를 보고 들어오면 부호가 뒤집힌다)

[Test] public void NullModel_TriangleBudget()
// 모든 메시 삼각형 합 <= 80000
```

- [ ] **Step 2: 실패 확인** — `run_tests`(EditMode, `NullModelTests`) → FAIL(파일 없음).
- [ ] **Step 3: 승인 요청** — "리깅 1회, 참고 20크레딧 + 내보내기 1회(크레딧 0, 월 횟수 1)".
- [ ] **Step 4: 리깅 (1번만)** — `tripo_rig_model`: `idempotency_key: null-rig-v1`, `source_model_id: NULL_MODEL_ID`, `topology: biped`, `spec: unity`. 완료 확인 후 새 `model_ids[0]`을 `NULL_RIGGED_ID`로 기록.
- [ ] **Step 5: 내보내기 (1번만)** — `tripo_export_model`: `idempotency_key: null-export-model-v1`, `source_model_id: NULL_RIGGED_ID`, `format: fbx`, `texture_packaging: embedded`, `texture_size: 2048`, `name: Null`. `animations`, `fbx_preset`, `export_orientation`은 보내지 않는다. 완료 후 `task.export_id` → `tripo_get_model_export` → 파일 이름·크기를 사용자에게 말하고 승인받아 스크래치패드 빈 폴더로 받는다. FBX 머리말(`Kaydara FBX Binary`)과 크기를 확인하고 `Assets/Art/Characters/Null/Model/Null.fbx`로 복사한다.
- [ ] **Step 6: 임포터 설정** — `import_null_fbx.cs`(execute_code): `ModelImporter`에 `animationType = Human`, `avatarSetup = CreateFromThisModel`, `importAnimation = false`, `materialImportMode = ImportStandard`, 텍스처를 `Model/Textures/`로 추출(`ExtractTextures`), 키가 1.65m가 되도록 `globalScale` 설정(먼저 배율 1로 임포트해 높이를 재고 `1.65 / 높이`를 넣는다), 방향이 틀리면 `bakeAxisConversion`. 다시 임포트한 뒤 Humanoid 자동 매핑 결과(매핑 안 된 필수 본, 손가락 본 30개 중 몇 개)를 로그로 낸다. 자동 매핑이 실패하면 `humanDescription.human`을 본 이름으로 직접 채운다.
- [ ] **Step 7: 통과 확인** — `run_tests` → PASS. `Null.fbx`의 에셋 미리보기(`AssetPreview`)를 `22_tripo_rigged_tpose.png`로 저장(씬은 건드리지 않는다).
- [ ] **Step 8: 손가락 본이 없으면 (관문 B)** — `NullModel_HasFingerBonesOnBothHands`가 실패하면 멈추고 선택지를 낸다: `spec: mixamo`로 원본을 다시 리깅(`null-rig-v2`, 20크레딧 + 내보내기 1회), 손가락 없이 진행(게임 중 손 연출을 포기 — 설계 §3 반목표에 걸림), 접근 B로 복귀.
- [ ] **Step 9: CREDITS.md** — 생성 도구(Tripo Studio), 날짜, 모델 버전, 입력 시안 경로, 리그 규격, 사용자 플랜과 그 플랜의 산출물 조건(Task 1에서 사용자가 확인한 내용)을 적는다. ID와 URL은 적지 않는다.
- [ ] **Step 10: Commit**

```bash
git add Assets/Art/Characters/Null/Model Assets/Art/Characters/Null/Model.meta Assets/Art/Characters/Null/CREDITS.md Assets/Art/Characters/Null/CREDITS.md.meta Assets/Tests/Editor/NullModelTests.cs Assets/Tests/Editor/NullModelTests.cs.meta docs/superpowers/plans/null-scripts/import_null_fbx.cs docs/superpowers/plans/null-scripts/crop_tripo_views.ps1 docs/thesis-screenshots/null
git commit -m "feat: import Tripo-generated dealer Null as Humanoid FBX"
```

### Task 4: `Dealer_Null`을 Null 모델로 교체 (크레딧 0)

**Files:**
- Modify: `docs/superpowers/plans/null-scripts/assemble_dealer.cs`(상수 2개), `Assets/Scenes/CasinoBackdrop.unity`, `Assets/Tests/Editor/NullModelTests.cs`
- Create: `Assets/Art/Characters/Null/ToonMaterials/`

**Interfaces:**
- Consumes: `Null.fbx`; `VrmToonConverter.ConvertAll(GameObject modelRoot, string outFolder)`; `CensorBoxAim.faceOffsetMeters`; `verify_face_coverage.cs`.
- Produces: 씬의 `Dealer_Null/Model`이 `Null.fbx` 인스턴스, 베이스 레이어 기본 상태는 아직 `TPose`, 새 `faceOffsetMeters` 값(노트에 기록).

- [ ] **Step 1: 실패하는 테스트** — `NullModelTests.cs`에 추가(씬 열기·닫기는 `DealerNullSceneTests`의 `OpenCasino`/`CloseCasino` 방식):

```csharp
[Test] public void Dealer_UsesNullModel()
// Dealer_Null/Model의 PrefabUtility.GetCorrespondingObjectFromSource 경로 == ModelPath, Model.localScale == Vector3.one

[Test] public void Dealer_NullRenderersUseToonShader()
// Model 아래 모든 Renderer의 sharedMaterials: shader.name == "DieDiceDie/Toon",
// 에셋 경로가 "Assets/Art/Characters/Null/ToonMaterials/"로 시작

[Test] public void NullToonMaterials_UseCasinoShadeDepth()
// 기존 StandInToonMaterials_UseCasinoShadeDepth와 같은 휘도 검사를 Null ToonMaterials 폴더에 적용
```

- [ ] **Step 2: 실패 확인** — FAIL(Model이 아직 Seed-san).
- [ ] **Step 3: 스크립트 읽고 상수 바꾸기** — `assemble_dealer.cs`를 끝까지 읽는다. `AvatarPath = "Assets/Art/Characters/Null/Model/Null.fbx"`, `ToonDir = "Assets/Art/Characters/Null/ToonMaterials"`로 바꾼다. `Null_Base_TPose.anim`이 이미 있으면 다시 만들지 않는 구조라면, 새 아바타의 쉬는 자세로 다시 만들도록 그 부분만 고친다(이유를 주석 한 줄로). 파일 머리말의 "Seed-san" 설명도 맞게 고친다.
- [ ] **Step 4: 조립 실행** — 다른 세션 idle·활성 씬 not dirty 확인 → execute_code로 실행 → 로그 확인(`Dealer_Null` 재생성, 변환된 머티리얼 수, 리그 본 연결). 기존 `DealerNullSceneTests` 전부와 새 테스트 → PASS. `StandInIsValidHumanoidWithFingers`는 임시 모델 에셋 검사라 그대로 통과해야 한다.
- [ ] **Step 5: 얼굴 오프셋 맞추기** — `CensorBoxAim.faceOffsetMeters`를 새 머리에 맞춘다: 머리 본에서 두 눈 사이 중점까지의 오프셋(머리 본 로컬, 미터)을 얼굴 메시 정점으로 재어 넣는다. 플레이 모드에서 `verify_face_coverage.cs`를 `HeadYawDeg` 0, +40, −40으로 실행 → 27행 모두 PASS(가려지지 않은 얼굴 정점 0, 앞쪽 반구에서 손–Grip ≤ 0.03m). 실패하면 오프셋 → `boxSizeMeters` 순으로 조정한다(박스 크기를 바꾸면 `CensorBox.prefab`과 `CensorBoxPrefabTests`도 함께).
  - `verify_face_coverage.cs`가 얼굴 메시를 VRM 구조(메시 이름 등)로 찾고 있으면, 머리 본 가중치가 큰 정점 중 머리 본 앞쪽 반구에 있는 것으로 찾도록 고친다.
- [ ] **Step 6: 스크린샷과 머리카락 판정** — `Presentation Camera`, 정면 클로즈업, 좌우 45°, 뒤, 위에서 본 장면을 `23~28_tripo_dealer_*.png`로 저장. 사용자에게 보여 주고 판정받는다: 오른팔을 든 자세에서 옆머리·뒷머리가 팔을 따라 늘어나는지, 카지노와 톤이 맞는지. 늘어나면 선택지: 그대로 수용, 다시 생성(머리카락을 몸에서 떼는 방향), 접근 B.
- [ ] **Step 7: 씬 복구와 Commit** — `Game.unity`를 활성·not dirty로 되돌린다.

```bash
git add Assets/Art/Characters/Null/ToonMaterials Assets/Art/Characters/Null/ToonMaterials.meta Assets/Art/Characters/Null/Animations Assets/Art/Characters/Null/Null.controller Assets/Scenes/CasinoBackdrop.unity Assets/Tests/Editor/NullModelTests.cs docs/superpowers/plans/null-scripts/assemble_dealer.cs docs/superpowers/plans/null-scripts/verify_face_coverage.cs docs/thesis-screenshots/null
# + UModelerXData 아래 씬 저장으로 옮겨진 메시(git status로 확인해 경로를 적는다)
git commit -m "feat: swap stand-in for Tripo-generated dealer Null"
```

### Task 5: 동작 프리셋 — 관문 C

**Files:**
- Create: `Assets/Art/Characters/Null/Animations/Null_Motions.fbx`, `docs/superpowers/plans/null-scripts/setup_null_motions.cs`
- Modify: `Assets/Art/Characters/Null/Null.controller`, `Assets/Tests/Editor/NullModelTests.cs`

**Interfaces:**
- Consumes: `NULL_RIGGED_ID`, `Null.fbx`의 Avatar.
- Produces: 클립 `Null_Idle`, `Null_Bow`, `Null_Talking_A`, `Null_Talking_B`, `Null_Thinking`. `Null.controller` 베이스 레이어: 기본 상태 `Idle`; 파라미터 트리거 `Talk`, `Bow`, `Think`, 정수 `TalkVariant`(0 = A, 1 = B); `Idle → Talking_A`(Talk, TalkVariant == 0), `Idle → Talking_B`(Talk, TalkVariant == 1), `Idle → Bow`(Bow), `Idle → Thinking`(Think); 각 상태는 끝나면 `Idle`로(exit time, 전환 0.25초). 오른팔 레이어는 그대로.

동작 매핑(첫 시도, 프리셋):

| 클립 | `motion_id` | idempotency_key |
|---|---|---|
| `Null_Idle` | `preset:biped:idle` | `null-motion-idle-v1` |
| `Null_Bow` | `preset:biped:bow` | `null-motion-bow-v1` |
| `Null_Talking_A` | `preset:biped:agree` | `null-motion-talka-v1` |
| `Null_Talking_B` | `preset:biped:complain_01` | `null-motion-talkb-v1` |
| `Null_Thinking` | `preset:biped:look_around` | `null-motion-think-v1` |

- [ ] **Step 1: 실패하는 테스트**

```csharp
const string MotionsPath = "Assets/Art/Characters/Null/Animations/Null_Motions.fbx";

[Test] public void NullMotions_ImportAsHumanoidClips()
// ModelImporter.animationType == Human, sourceAvatar == Null.fbx의 Avatar;
// LoadAllAssetsAtPath의 AnimationClip(미리보기 "__preview__" 제외) 이름 집합 ==
// { Null_Idle, Null_Bow, Null_Talking_A, Null_Talking_B, Null_Thinking }; 각 length > 0.5f; isHumanMotion

[Test] public void NullMotions_LoopAndStayInPlace()
// AnimationUtility.GetAnimationClipSettings: Idle·Talking_A·Talking_B는 loopTime true;
// 다섯 개 모두 loopBlendOrientation, loopBlendPositionY, loopBlendPositionXZ true (루트를 포즈에 굽기)

[Test] public void NullController_HasDialogueStates()
// 베이스 레이어 defaultState.name == "Idle"; 상태 이름 ⊇ { Idle, Talking_A, Talking_B, Bow, Thinking };
// 파라미터: Talk/Bow/Think(Trigger), TalkVariant(Int); 레이어 1은 여전히 RightArm 마스크 + HoldBox
```

- [ ] **Step 2: 실패 확인** — FAIL.
- [ ] **Step 3: 프리셋 확인과 승인 요청** — `tripo_list_motion_presets`(`topology: biped`, `page_size: 50`)로 위 5개 ID가 지금도 있는지 확인(읽기, 크레딧 0). 사용자에게 매핑 표를 보여 주고 Studio에서 프리셋 미리보기를 볼 수 있으면 바꿀 것이 있는지 묻는다. "리타깃 5회, 참고 50크레딧 + 내보내기 1회" 승인을 받는다. 먼저 Idle 하나만(10크레딧) 받아 Unity까지 확인하고 나머지를 진행하는 방식도 제안한다.
- [ ] **Step 4: 리타깃 (클립마다 1번, 하나씩 순서대로)** — `tripo_retarget_model`: `source_model_id: NULL_RIGGED_ID`, `motion_id`, `motion_source: preset`, 표의 키. 동시에 여러 개 보내지 않는다(플랜의 동시 작업 수 제한). 각 `task_id`를 표 순서대로 ledger에 기록.
- [ ] **Step 5: 동작 포함 내보내기 (1번만)** — `tripo_export_model`: `idempotency_key: null-export-motions-v1`, `source_model_id: NULL_RIGGED_ID`, `format: fbx`, `texture_packaging: embedded`, `texture_size: 512`, `name: Null_Motions`, `animations: [표 순서의 리타깃 task_id 5개]`. 받는 절차는 Task 3 Step 5와 같다 → `Assets/Art/Characters/Null/Animations/Null_Motions.fbx`.
- [ ] **Step 6: 임포트와 컨트롤러** — `setup_null_motions.cs`(execute_code): `Null_Motions.fbx` 임포터에 `animationType = Human`, `avatarSetup = CopyFromOther`, `sourceAvatar = Null.fbx의 Avatar`, `globalScale = Null.fbx와 같은 값`, `materialImportMode = None`. `clipAnimations`를 FBX의 take 순서(= `animations` 배열 순서)대로 위 5개 이름으로 정하고, 루프·루트 잠금을 Step 1 테스트대로 설정. take 수가 5가 아니면 멈추고 실제 take 이름·길이를 보고한다. 이어서 `Null.controller` 베이스 레이어를 Interfaces대로 구성한다(기본 상태가 `TPose`면 `Idle`로 바꾸고 `TPose` 상태는 남겨도 된다. 다시 실행해도 같은 결과).
- [ ] **Step 7: 통과 + 재생 검증** — `run_tests` 전체 EditMode → PASS(기존 63개 + 새 테스트). 플레이 모드에서:
  - `assemble_dealer.cs`를 다시 실행했을 때 로그에 `base default state 'Idle' kept`가 나오는지 확인.
  - Idle 10초, 각 트리거 재생 뒤 `Dealer_Null/Model`의 Hips 수평 위치가 시작점에서 0.05m(미터 기준) 안에 있는지 로그로 확인.
  - `verify_face_coverage.cs`를 Idle 재생 중과 Talking_A 재생 중에 `HeadYawDeg` 0/±40으로 실행 → 모두 PASS.
  - 각 동작 중간 프레임을 `Presentation Camera`로 캡처해 `29~33_tripo_motion_*.png` 저장.
- [ ] **Step 8: 사용자 확인 (관문 C)** — 스크린샷(가능하면 짧은 녹화)을 보여 주고 판정받는다: 말하기·생각으로 읽히는지, 왼손 몸짓이 자연스러운지(오른팔은 박스를 든 자세로 덮인다). 어색한 칸은 선택지를 낸다: 다른 프리셋(10크레딧), `tripo_text_to_motion`으로 생성(20 + 리타깃 10), Mixamo 클립(사용자 다운로드, `null-handoff-checklist.md` §4 — Humanoid 클립이라 그대로 붙는다). 바꾸면 Step 5~7을 새 키(`-v2`)로 반복한다.
- [ ] **Step 9: 씬 복구와 Commit**

```bash
git add Assets/Art/Characters/Null/Animations Assets/Art/Characters/Null/Null.controller Assets/Tests/Editor/NullModelTests.cs docs/superpowers/plans/null-scripts/setup_null_motions.cs docs/thesis-screenshots/null
# 씬을 저장했다면 Assets/Scenes/CasinoBackdrop.unity와 UModelerXData 이동분도
git commit -m "feat: add Tripo motion presets to dealer Null"
```

### Task 6: 기록과 마무리 (크레딧 0)

**Files:**
- Create: `docs/superpowers/plans/2026-12-03-dealer-null-notes.md`
- Modify: `docs/superpowers/specs/2026-12-03-dealer-null-character-design.md`(상태 줄), 메모리 `dealer-null-progress.md`

- [ ] **Step 1: 노트** — 실제로 쓴 생성 설정, 리그 규격, 임포터 배율, `faceOffsetMeters`, 동작 매핑(바꾼 것 포함), 쓴 크레딧(사용자가 Studio에서 확인한 값), 관문에서 사용자가 내린 판정, 남은 약점(머리카락, 손가락 등)을 적는다. Tripo ID·URL은 적지 않는다.
- [ ] **Step 2: 설계 완료 기준 대조** — 설계 §8의 항목을 하나씩 확인하고 결과를 노트에 표로 적는다. 통과하지 못한 항목은 그대로 적는다.
- [ ] **Step 3: 상태 갱신** — 설계 문서 상태 줄, 메모리 파일(Task 7 → 완료/남은 것). `Game.unity`가 활성·not dirty인지, 콘솔에 새 오류가 없는지 확인.
- [ ] **Step 4: Commit**

```bash
git add docs/superpowers/plans/2026-12-03-dealer-null-notes.md
git commit -m "docs: record Tripo-generated dealer Null setup"
```

설계·계획 문서(`docs/superpowers/specs/…-design.md`, 이 파일, 이전 계획)는 아직 untracked다. 커밋 여부는 사용자에게 묻는다.

---

## 범위 밖

- Game 씬에 딜러 넣기, 대화 시스템 연결, 게임 중 손 연출.
- `.glb/.gltf` 임포터 충돌 콘솔 오류(UModelerX와 UniGLTF) — FBX로 받으므로 이 계획은 건드리지 않는다.
- 임시 모델(Seed-san) 에셋 삭제 — 남겨 둔다.
