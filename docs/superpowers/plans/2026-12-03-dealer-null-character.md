# 딜러 Null 캐릭터 구현 계획

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** VRoid로 만든 Null(VRM)을 Humanoid로 임포트하고, 어떤 카메라에서도 얼굴을 가리는 검열 박스와 Mixamo 애니메이션을 붙여 카지노 테이블 뒤에 세운다. 사용자 모델이 오기 전에는 VRoid 샘플 아바타로 같은 구성을 먼저 완성한다.

**Architecture:** 박스 위치·회전은 순수 함수 `CensorBoxSolver`가 머리 위치와 활성 카메라로 계산하고, `CensorBoxAim`이 매 프레임 박스와 오른팔 IK 목표를 옮긴다. 손은 Animation Rigging의 Two Bone IK로 박스 손잡이를 따라간다. 모델은 Humanoid 기준이라 임시 모델 → Null VRM 교체 때 리그·Animator를 그대로 쓴다.

**Tech Stack:** Unity 6000.3.10f1, URP 17.3, UniVRM(VRM 1.0), Animation Rigging, Mixamo FBX(Humanoid 리타깃), NUnit EditMode 테스트, MCP for Unity(`execute_code`, `run_tests`, `manage_camera`).

**Spec:** `docs/superpowers/specs/2026-12-03-dealer-null-character-design.md`

## Global Constraints

- 카지노는 미터 단위, `Casino` 노드 위치 (10.1, -22.01, 0), 스케일 28. 카지노 로컬 (x,y,z) → 월드 (10.1+28x, -22.01+28y, 28z).
- Null 서는 자리: 카지노 로컬 (0, 0, 0.75), Y 180°(플레이어 쪽을 봄). Null 루트는 `Casino_Environment` 밖, 씬의 별도 루트 `Dealer_Null`(스케일 28).
- 검열 박스 시작 크기 0.5×0.22×0.04m. 앞면(글자 면)은 박스 로컬 −Z.
- 툰 셰이더 `DieDiceDie/Toon`, 외곽선 2px. 얼굴 가림 확인 시점: `Presentation Camera`, 정면 클로즈업(얼굴 1m 앞), 좌우 45°, 위에서 내려다보기, 아래에서 올려다보기.
- 외부 다운로드: VRoid 샘플 아바타는 받기 전에 파일 이름·출처·라이선스를 사용자에게 확인받는다. Mixamo 클립과 Null VRM은 사용자가 준다.
- `Packages/manifest.json`, `packages-lock.json`, `ProjectSettings/*`에는 사용자의 커밋 안 된 변경(UModelerX 1.5 등)이 섞여 있다. 패키지를 추가해도 이 파일들은 사용자에게 물어보기 전에는 커밋하지 않는다.
- Unity 조작 전: 다른 세션이 idle인지, 활성 씬이 dirty가 아닌지 확인. 끝나면 `Game.unity`를 활성 씬으로 되돌린다. 머티리얼 변경에 `Undo.RecordObject`를 쓰지 않는다. MCP는 `AssetDatabase.DeleteAsset`을 막으니 삭제는 `git rm` + `refresh_unity`.
- 문서는 한국어, 커밋 메시지는 영어 conventional commit + `Co-Authored-By: Claude Opus 5.5 <noreply@anthropic.com>`.

## Review Focus

1. 카메라가 머리 뒤나 바로 위에 있을 때(팔이 닿을 수 없는 각도) 박스가 뒤집히거나 튀지 않고, 머리 정면에서 `maxAngleDeg`까지만 돌아간다.
2. 대화 도중 다른 카메라로 컷하면 그 프레임부터 박스가 새 카메라를 향한다(지난 카메라에 머물지 않는다).
3. 카메라가 박스 거리보다 얼굴에 가까우면(초근접 클로즈업) 박스가 카메라와 얼굴 사이에 남도록 거리를 줄인다.
4. 활성 카메라가 없을 때(`Camera.main` 없음, 에디터 미리보기) 예외 없이 머리 정면 기준으로 둔다.
5. 루트 스케일 28: 미터로 정한 거리·크기가 월드 단위로 28배가 되어야 한다. 스케일을 빠뜨리면 박스가 얼굴 속에 들어간다.

각 항목의 테스트는 Task 3에 있다.

---

## File Structure

| 파일 | 책임 |
|---|---|
| `docs/superpowers/plans/null-handoff-checklist.md` | 사용자가 VRoid·Mixamo에서 할 일 한 장 |
| `Assets/Scripts/Characters/CensorBoxSolver.cs` | 박스 자세 계산 + 얼굴 가림 판정 (순수 함수) |
| `Assets/Scripts/Characters/NullCameraTarget.cs` | "지금 활성 카메라" 결정 |
| `Assets/Scripts/Characters/CensorBoxAim.cs` | 매 프레임 박스·IK 목표 이동 (MonoBehaviour) |
| `Assets/Scripts/Characters/Editor/DieDiceDie.Characters.Editor.asmdef`, `VrmToonConverter.cs` | VRM 머티리얼 → `DieDiceDie/Toon` 변환 |
| `Assets/Art/Shaders/DieDiceDieToon.shader` | 알파 클립(`_Cutoff`, `_ALPHATEST_ON`) 추가 |
| `Assets/Art/Characters/Null/Props/CensorBox.prefab` (+ 메시·머티리얼) | 검열 박스 소품 |
| `Assets/Art/Characters/StandIn/` | 샘플 아바타 VRM과 프리팹 (임시) |
| `Assets/Art/Characters/Null/` | Null VRM, 변환 머티리얼, `Animations/`(Mixamo FBX), `Null.controller` |
| `Assets/Tests/Editor/CensorBoxSolverTests.cs`, `NullCameraTargetTests.cs`, `CensorBoxPrefabTests.cs`, `VrmToonConverterTests.cs`, `DealerNullSceneTests.cs` | EditMode 테스트 |
| `docs/superpowers/plans/casino-backdrop-scripts/bake_props.cs` | `DealerArmchair` 배치 줄 제거 |
| `docs/superpowers/plans/null-scripts/*.cs` | MCP `execute_code`용 재현 스크립트 |

테스트는 기존 `Assets/Tests/Editor/DieDiceDie.Score.Tests.asmdef`에 넣는다. Task 5에서 이 asmdef의 `references`에 `DieDiceDie.Characters.Editor`를 추가한다. 테스트 실행은 MCP `run_tests`(mode `EditMode`, 테스트 클래스 이름으로 필터) → `get_test_job`.

---

### Task 1: 사용자 핸드오프 체크리스트

**Files:**
- Create: `docs/superpowers/plans/null-handoff-checklist.md`

**Interfaces:**
- Produces: Mixamo 클립 파일 이름 규칙 `Null_<Clip>.fbx` (Task 7이 이 이름으로 찾는다). 클립: `Idle`, `Talking_A`, `Talking_B`, `Bow`, `Thinking`.

- [ ] **Step 1: 체크리스트 작성**

담을 내용: 설계 §6 외형 목록(머리·리본·눈·셔츠 커프스 금단추·조끼 금단추 4개·붉은 넥타이+금 타이핀·정장 바지·하이힐), 시안 경로 2개, VRoid 내보내기(VRM 1.0, T포즈, 머리카락·리본 스프링 본 유지, 텍스처 아틀라스 2048, 머리카락 단면 낮춤), 저장 위치 `Assets/Art/Characters/Null/Null.vrm`. Mixamo: 각 클립을 "Without Skin", Format "FBX for Unity", 30fps, "In Place"(걷는 동작이 있을 때)로 받고 위 이름으로 `Assets/Art/Characters/Null/Animations/`에 둔다. Mixamo에서 고를 동작 이름 후보(Idle / Talking 두 가지 / Bow / Thinking)와 "선 자세 동작만" 주의.

- [ ] **Step 2: 확인**

체크리스트의 경로·파일 이름이 Task 7 Interfaces와 같은지 대조한다.

- [ ] **Step 3: Commit**

```bash
git add docs/superpowers/plans/null-handoff-checklist.md
git commit -m "docs: add VRoid and Mixamo handoff checklist for dealer Null"
```

### Task 2: 패키지 설치 + 임시 아바타 임포트

**Files:**
- Modify: `Packages/manifest.json` (커밋하지 않음 — Global Constraints)
- Create: `Assets/Art/Characters/StandIn/<샘플>.vrm` 및 UniVRM이 만드는 프리팹·에셋
- Create: `Assets/Tests/Editor/DealerNullSceneTests.cs` (첫 테스트)

**Interfaces:**
- Produces: 임시 아바타 프리팹 경로 상수 `DealerNullSceneTests.StandInPrefab` (실제 경로는 임포트 결과로 정함). Animator에 유효한 Humanoid Avatar.

- [ ] **Step 1: 샘플 아바타 확인받기**

VRoid 공식 샘플 아바타(VRoid Hub 배포, VRM 1.0) 중 하나를 골라 파일 이름·배포 페이지·이용 조건을 사용자에게 보여 주고 승인을 받는다. 승인 전에는 다음 단계로 가지 않는다.

- [ ] **Step 2: 실패하는 테스트 작성**

```csharp
[Test] public void StandInIsValidHumanoidWithFingers()
{
    var go = AssetDatabase.LoadAssetAtPath<GameObject>(StandInPrefab);
    var anim = go.GetComponentInChildren<Animator>();
    Assert.That(anim.avatar.isValid && anim.avatar.isHuman);
    var inst = (GameObject)Object.Instantiate(go);
    var a = inst.GetComponentInChildren<Animator>();
    Assert.That(a.GetBoneTransform(HumanBodyBones.Head), Is.Not.Null);
    Assert.That(a.GetBoneTransform(HumanBodyBones.RightIndexProximal), Is.Not.Null);
    Object.DestroyImmediate(inst);
}
```

- [ ] **Step 3: 테스트가 실패하는지 확인** — MCP `run_tests` 필터 `DealerNullSceneTests` → FAIL(프리팹 없음).

- [ ] **Step 4: 설치·임포트**

`com.vrmc.gltf`, `com.vrmc.vrm`을 github.com/vrm-c/UniVRM의 Unity 6 지원 최신 릴리스 태그로 고정한 git URL로 추가하고, `com.unity.animation.rigging`을 Package Manager의 6000.3 호환 버전으로 추가한다. 승인받은 VRM을 `Assets/Art/Characters/StandIn/`에 넣어 UniVRM 임포트.

- [ ] **Step 5: 테스트 통과 확인** — `run_tests` → PASS. 콘솔 오류 0.

- [ ] **Step 6: Commit** (manifest·lock 제외)

```bash
git add Assets/Art/Characters/StandIn Assets/Tests/Editor/DealerNullSceneTests.cs
git commit -m "feat: import VRoid sample avatar as stand-in for dealer Null"
```

### Task 3: 박스 자세 계산과 활성 카메라 (TDD 핵심)

**Files:**
- Create: `Assets/Scripts/Characters/CensorBoxSolver.cs`, `Assets/Scripts/Characters/NullCameraTarget.cs`
- Test: `Assets/Tests/Editor/CensorBoxSolverTests.cs`, `Assets/Tests/Editor/NullCameraTargetTests.cs`

**Interfaces:**
- Produces (namespace `DieDiceDie.Characters`):
  - `public readonly struct BoxPose { public readonly Vector3 Position; public readonly Quaternion Rotation; public BoxPose(Vector3 p, Quaternion r); }`
  - `public static BoxPose CensorBoxSolver.Solve(Vector3 headPos, Vector3 headForward, Vector3 headUp, Vector3? cameraPos, float distance, float maxAngleDeg)` — 방향 = (camera − head)를 headForward 기준 `maxAngleDeg` 원뿔 안으로 제한(카메라 없음·머리와 같은 위치면 headForward). 거리 = min(distance, 0.6 × |camera − head|). `Rotation = Quaternion.LookRotation(Position − cameraPos, headUp)` (앞면 −Z가 카메라를 봄; 카메라 없으면 `LookRotation(headForward, headUp)`).
  - `public static bool CensorBoxSolver.CoversFace(Vector3 cameraPos, IReadOnlyList<Vector3> facePoints, BoxPose box, Vector2 boxSize)` — 카메라→각 얼굴 점 선분이 모두 박스 앞면 직사각형(로컬 XY, 크기 boxSize, 중심 box.Position)을 지나면 true.
  - `public static Vector3[] CensorBoxSolver.FacePoints(Vector3 headPos, Vector3 headForward, Vector3 headUp, float scale)` — 머리 기준 미터 오프셋 ×scale: 눈 (±0.035, 0.03, 0.09), 코 (0, 0, 0.11), 입 (0, −0.04, 0.09), 이마 (0, 0.08, 0.08), 턱 (0, −0.09, 0.06). (right = Cross(up, forward))
  - `public static class NullCameraTarget { public static Camera Override { get; set; } public static Camera Current { get; } }` — `Override`가 켜져 있으면 그것, 아니면 `Camera.main`.

- [ ] **Step 1: 실패하는 테스트 작성** — `CensorBoxSolverTests` (머리 (0,1.5,0), forward +Z, up +Y, distance 0.28, maxAngle 100, boxSize (0.5,0.22)):

```csharp
[Test] public void CameraAhead_BoxOnLineAndFacingCamera()      // cam (0,1.5,2): Position ≈ (0,1.5,0.28) (1e-4), Rotation*Vector3.back ≈ +Z 방향(카메라 쪽)
[Test] public void FiveSpecViewpoints_AllCoverFace()           // cam: 정면 1m (0,1.5,1), 좌45°/우45° 1m, 위 (0,2.5,0.8), 아래 (0,0.9,0.9), Presentation 근사 (0,1.6,3) → 모두 CoversFace == true
[Test] public void CameraBehind_ClampedToMaxAngle()            // cam (0,1.5,-2): Vector3.Angle(Position-head, forward) <= 100.01
[Test] public void CameraSwitch_ReaimsImmediately()            // 같은 머리로 cam A (2,1.5,2) → cam B (-2,1.5,2) 연속 Solve: 두 번째 Position.x < 0
[Test] public void VeryCloseCamera_BoxStaysBetween()           // cam (0,1.5,0.3): |Position-head| <= 0.18 그리고 CoversFace == true
[Test] public void NoCamera_UsesHeadForward()                  // cameraPos null: Position ≈ (0,1.5,0.28), 예외 없음
[Test] public void Scale28_DistancesScale()                    // head*28, distance 0.28*28, boxSize*28, FacePoints scale 28, cam 정면 28m → CoversFace == true, |Position-head| ≈ 7.84
```

`NullCameraTargetTests`: `Override`를 켜진 카메라로 두면 `Current == Override`; `Override`를 비활성 카메라로 두면 `Current == Camera.main`; 테스트 후 `Override = null`.

- [ ] **Step 2: 실패 확인** — `run_tests` 필터 `CensorBoxSolverTests`, `NullCameraTargetTests` → 컴파일 실패/FAIL.

- [ ] **Step 3: `CensorBoxSolver`, `NullCameraTarget` 구현** — 원뿔 제한은 `Vector3.RotateTowards(headForward, dir, maxAngleDeg*Deg2Rad, 0)`. `CoversFace`는 선분과 박스 평면 교점을 박스 로컬로 바꿔 |x|≤w/2, |y|≤h/2 검사(평면과 평행하거나 교점이 선분 밖이면 false).

- [ ] **Step 4: 통과 확인** — `run_tests` → 9개 PASS.

- [ ] **Step 5: Commit**

```bash
git add Assets/Scripts/Characters Assets/Tests/Editor/CensorBoxSolverTests.cs* Assets/Tests/Editor/NullCameraTargetTests.cs*
git commit -m "feat: solve censor box pose toward the active camera"
```

### Task 4: 검열 박스 소품

**Files:**
- Create: `Assets/Art/Characters/Null/Props/CensorBox.prefab`, `CensorBox_Body.asset`(메시), `CensorBox_Black.mat`, `CensorBox_Frame.mat`
- Create: `docs/superpowers/plans/null-scripts/make_censor_box.cs`
- Test: `Assets/Tests/Editor/CensorBoxPrefabTests.cs`

**Interfaces:**
- Produces: 프리팹 자식 `Body`(둥근 상자 메시, 0.5×0.22×0.04m, 중심 원점), `Frame`(앞면 붉은 테두리), `Label`(TextMeshPro, 텍스트 `CENSORED`), `Grip`(손 IK 목표 기준점: 딜러 기준 오른쪽 아래 뒷면, 로컬 (−0.17, −0.07, 0.045)). 앞면 = 로컬 −Z. (Task 6에서 수정: 박스 +X는 카메라의 오른쪽 = 딜러의 왼쪽이라 오른손은 −X, z 0.045는 손목 자리로 손바닥이 판에 묻히지 않게.)

- [ ] **Step 1: 실패하는 테스트**

```csharp
[Test] public void CensorBoxHasPartsAndSize()
{
    var go = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Art/Characters/Null/Props/CensorBox.prefab");
    Assert.That(go.transform.Find("Grip"), Is.Not.Null);
    Assert.That(go.transform.Find("Label").GetComponent<TMPro.TextMeshPro>().text, Is.EqualTo("CENSORED"));
    var size = go.transform.Find("Body").GetComponent<MeshFilter>().sharedMesh.bounds.size;
    Assert.That(size.x, Is.EqualTo(0.5f).Within(0.01f)); Assert.That(size.y, Is.EqualTo(0.22f).Within(0.01f)); Assert.That(size.z, Is.EqualTo(0.04f).Within(0.005f));
}
```

- [ ] **Step 2: 실패 확인** — FAIL(프리팹 없음).

- [ ] **Step 3: 만들기** — `make_censor_box.cs`(execute_code): `bake_props.cs`의 `AddRoundedBox`로 반지름 0.006m 둥근 상자 + UV3 외곽선 노멀, 머티리얼은 `DieDiceDie/Toon`(검정 몸체: `Tray_BlackLacquer` 값, 테두리: 붉은 발광 `_EmissionColor` (0.8,0.08,0.1)), `Label`은 LiberationSans SDF, 색 (0.93,0.9,0.82), 앞면 −Z에서 읽히게 배치. 글리프·노이즈는 나중에 `Label` 텍스트·머티리얼 교체로 넣는다.

- [ ] **Step 4: 통과 확인** — `run_tests` → PASS. 정면 스크린샷으로 글자가 −Z 쪽에서 바로 읽히는지 확인.

- [ ] **Step 5: Commit**

```bash
git add Assets/Art/Characters/Null/Props Assets/Tests/Editor/CensorBoxPrefabTests.cs* docs/superpowers/plans/null-scripts/make_censor_box.cs
git commit -m "feat: add censor box prop for dealer Null"
```

### Task 5: 툰 셰이더 알파 클립 + VRM 머티리얼 변환기

**Files:**
- Modify: `Assets/Art/Shaders/DieDiceDieToon.shader` (모든 패스)
- Create: `Assets/Scripts/Characters/Editor/DieDiceDie.Characters.Editor.asmdef`, `VrmToonConverter.cs`
- Modify: `Assets/Tests/Editor/DieDiceDie.Score.Tests.asmdef` (references에 `DieDiceDie.Characters.Editor`)
- Test: `Assets/Tests/Editor/VrmToonConverterTests.cs`

**Interfaces:**
- Produces:
  - 셰이더 프로퍼티 `_Cutoff` (Range 0–1, 기본 0.5), 키워드 `_ALPHATEST_ON` (`#pragma shader_feature_local`). 켜지면 ForwardLit·Outline·ShadowCaster·DepthOnly·DepthNormals 모두 `clip(alpha − _Cutoff)`.
  - `public struct ToonValues { public Texture BaseMap; public Color BaseColor; public Color ShadeColor; public bool AlphaClip; public float Cutoff; }`
  - `public static ToonValues VrmToonConverter.Map(Material mtoon)` — MToon10의 기본 텍스처·색, 그늘색, 알파 모드(Cutout/Transparent → AlphaClip true, Cutoff = MToon 값 또는 0.5).
  - `public static int VrmToonConverter.ConvertAll(GameObject modelRoot, string outFolder)` — 렌더러의 머티리얼을 `outFolder`에 `DieDiceDie/Toon` 복사본으로 만들고 교체, 외곽선 2px, 외곽선색 = BaseColor×(0.22,0.18,0.2), 바꾼 개수 반환.

- [ ] **Step 1: 실패하는 테스트** — `VrmToonConverterTests`: MToon10 셰이더로 만든 머티리얼에 기본색 (0.9,0.85,0.95), 그늘색 (0.6,0.5,0.7), Cutout 0.4를 넣고 `Map` → BaseColor·ShadeColor 일치, AlphaClip true, Cutoff 0.4. Opaque 머티리얼 → AlphaClip false.
  - (최종 리뷰에서 대체됨: 그늘색은 MToon 값을 그대로 복사하지 않고 설계 §7 "카지노 기준"에 맞춘다. 카지노 툰 그늘색 (0.52, 0.40, 0.50)을 MToon 그늘/기본 비율의 색조로 바꾸고 밝기는 카지노 값(휘도 ≈0.433)으로 맞춘다. Standard/Lit은 카지노 그늘색 그대로. 이 예시의 기대값은 (0.5585, 0.3791, 0.5936).)

- [ ] **Step 2: 실패 확인** — 컴파일 실패.

- [ ] **Step 3: 셰이더 수정 + `VrmToonConverter` 구현** — MToon10 프로퍼티 이름은 설치된 UniVRM의 셰이더에서 읽어 맞춘다.

- [ ] **Step 4: 통과 확인** — `run_tests` → PASS. 셰이더 오류 0. 카지노 회귀: `Presentation Camera` 스크린샷이 `docs/thesis-screenshots/casino/14_hold_slots_presentation.png`와 같아 보인다(키워드 꺼진 머티리얼은 그대로).

- [ ] **Step 5: Commit**

```bash
git add Assets/Art/Shaders/DieDiceDieToon.shader Assets/Scripts/Characters/Editor Assets/Tests/Editor/VrmToonConverterTests.cs* Assets/Tests/Editor/DieDiceDie.Score.Tests.asmdef
git commit -m "feat: add alpha clip to toon shader and VRM material converter"
```

### Task 6: 임시 아바타로 Dealer_Null 조립·배치

**Files:**
- Create: `Assets/Scripts/Characters/CensorBoxAim.cs`
- Create: `docs/superpowers/plans/null-scripts/assemble_dealer.cs`
- Modify: `Assets/Scenes/CasinoBackdrop.unity`, `Assets/Art/Casino/Prefabs/Casino_Environment.prefab`, `docs/superpowers/plans/casino-backdrop-scripts/bake_props.cs`
- Test: `Assets/Tests/Editor/DealerNullSceneTests.cs` (추가)

**Interfaces:**
- Consumes: `CensorBoxSolver.Solve/FacePoints/CoversFace`, `NullCameraTarget.Current` (Task 3), `CensorBox.prefab`의 `Grip` (Task 4), `VrmToonConverter.ConvertAll` (Task 5).
- Produces:
  - `public class CensorBoxAim : MonoBehaviour` — 필드 `Animator animator`, `Transform box`, `Transform ikTarget`, `Transform ikHint`, `float distanceMeters = 0.28f`, `float maxAngleDeg = 100f`, `Vector2 boxSizeMeters = (0.5, 0.22)`. `LateUpdate()`에서(애니메이션·리그가 끝난 이번 프레임 머리 자세를 읽는다) 머리 본(`HumanBodyBones.Head`) 위치·방향과 `NullCameraTarget.Current`로 `Solve`(거리·크기 × `transform.lossyScale.x`), 결과를 `box`에 적용, `ikTarget`을 `box`의 `Grip` 월드 자세로 맞춘다. 박스는 같은 프레임에 맞고, 손 IK는 한 프레임 뒤따른다(허용). `public bool CoversFaceFor(Camera cam)` — 현재 자세로 `CoversFace` 판정(검증용).
  - 씬 구조: 루트 `Dealer_Null`(월드 (10.1, −22.01, 21.0), Y 180°, 스케일 28) → `Model`(아바타 인스턴스, Animator) · `CensorBox`(프리팹 인스턴스) · `Rig`(RigBuilder + Rig + `RightArmIK` TwoBoneIKConstraint: root=RightUpperArm, mid=RightLowerArm, tip=RightHand, target=`IKTarget`, hint=`IKHint` · `LeftArmIK` 같은 구성의 왼팔, weight 0 — 나중 손 연출용 자리).
  - 박스 부착 방식(설계 §9가 맡긴 부분, 내 판단): 설계는 "오른손 본에 붙는 소품"이라 했지만, 박스를 손 본 자식으로 두면 손이 박스를 끌고 다녀 카메라 조준과 싸운다. 그래서 박스를 `Dealer_Null` 자식으로 두고 조준이 박스를 움직이며, 손이 IK로 `Grip`을 따라간다. 보이는 결과(손이 박스를 쥐고 있음)는 같고, 아래 Step 5에서 손-`Grip` 거리로 확인한다.
  - Animator 오른팔 레이어: Avatar Mask(오른팔) + 머슬 곡선으로 만든 정적 클립 `Null_RightArm_HoldBox.anim`(팔을 얼굴 높이로 듦).

- [ ] **Step 1: 실패하는 테스트** (`DealerNullSceneTests`에 추가, 씬을 열어 검사):

```csharp
[Test] public void DealerNullStandsBehindTable()      // Dealer_Null 존재, 월드 위치 ≈ (10.1, -22.01, 21.0) (0.1), eulerAngles.y ≈ 180, lossyScale.x ≈ 28
[Test] public void ArmchairRemovedFromEnvironment()  // Casino_Environment 아래 "DealerArmchair" 없음
[Test] public void RigTargetsRightArm()              // RightArmIK.data.root/mid/tip == animator 본 RightUpperArm/RightLowerArm/RightHand
[Test] public void LeftArmIKReadyButOff()            // LeftArmIK 존재, tip == LeftHand, weight == 0
```

씬은 `EditorSceneManager.OpenScene(path, OpenSceneMode.Additive)`로 열고 테스트 끝에 `CloseScene(scene, true)` — 사용자의 활성 씬을 바꾸지 않는다.

- [ ] **Step 2: 실패 확인** — FAIL.

- [ ] **Step 3: `CensorBoxAim` 구현 + `assemble_dealer.cs`로 조립** — 아바타 머티리얼은 `ConvertAll(model, "Assets/Art/Characters/StandIn/ToonMaterials")`. `bake_props.cs`에서 `Place(P["Casino_Armchair"], ...)` 줄을 지우고 환경 프리팹에서 `DealerArmchair` 인스턴스를 제거한다(같은 결과가 재굽기에도 유지되게). 임시 아바타는 클립이 없으므로 베이스 레이어는 비워 두고 T포즈 + 오른팔 레이어로 검증한다.

- [ ] **Step 4: 테스트 통과** — `run_tests` → PASS.

- [ ] **Step 5: 플레이 모드 시점 검증** — MCP로 플레이 모드 진입 → 6개 시점(Global Constraints)마다 임시 카메라를 만들어 `NullCameraTarget.Override`로 지정, 두 프레임 뒤 `CoversFaceFor(cam) == true`와 오른손 본–`Grip` 거리 ≤ 0.03m×28(카메라가 머리 앞쪽 반구에 있을 때)을 `execute_code`로 확인하고 `manage_camera`로 스크린샷을 `docs/thesis-screenshots/null/NN_standin_*.png`로 저장. 머리를 ±40° 돌린 상태(머리 본 회전)에서도 반복. 플레이 모드 종료. 툰 톤이 카지노와 어울리는지 `Presentation Camera` 스크린샷으로 본다.

- [ ] **Step 6: Commit**

```bash
git add Assets/Scripts/Characters/CensorBoxAim.cs* docs/thesis-screenshots/null Assets/Scenes/CasinoBackdrop.unity Assets/Art/Casino/Prefabs/Casino_Environment.prefab Assets/Art/Characters docs/superpowers/plans/casino-backdrop-scripts/bake_props.cs docs/superpowers/plans/null-scripts Assets/Tests/Editor/DealerNullSceneTests.cs
git commit -m "feat: place stand-in dealer with camera-facing censor box"
```

### Task 7: Null VRM + Mixamo 클립으로 교체 (사용자 자료 도착 후)

> **2026-12-03 대체됨:** 모델을 Tripo Studio MCP로 만들기로 해서 이 Task는 `docs/superpowers/plans/2026-12-03-dealer-null-tripo.md`가 대신한다. 아래 내용은 VRoid+Mixamo(접근 B)로 돌아갈 때만 쓴다.

**Files:**
- Create: `Assets/Art/Characters/Null/Null.vrm`(사용자 제공)과 임포트 결과, `Assets/Art/Characters/Null/ToonMaterials/`, `Assets/Art/Characters/Null/Animations/Null_*.fbx`(사용자 제공), `Assets/Art/Characters/Null/Null.controller`
- Modify: `Assets/Scenes/CasinoBackdrop.unity`, `docs/superpowers/plans/2026-12-03-casino-backdrop.md` 또는 새 문서 `docs/superpowers/plans/2026-12-03-dealer-null-notes.md`
- Test: `Assets/Tests/Editor/DealerNullSceneTests.cs` (추가)

**Interfaces:**
- Consumes: Task 1 파일 이름 `Null_Idle/Talking_A/Talking_B/Bow/Thinking.fbx`, Task 6 씬 구조(`Model`만 교체).
- Produces: `Null.controller` — 베이스 레이어 기본 상태 `Idle`, 트리거 `Talk`(Talking_A/B 무작위), `Bow`, `Think` → 재생 후 `Idle` 복귀. 오른팔 레이어는 Task 6 그대로.

- [ ] **Step 1: 실패하는 테스트**

```csharp
[Test] public void NullModelIsValidHumanoid()          // Null 프리팹 Animator avatar.isValid && isHuman, 손가락 본 존재
[Test] public void MixamoClipsImportAsHumanoid()       // 5개 FBX ModelImporter.animationType == Human, 클립 길이 > 0
[Test] public void DealerUsesNullModelAndController()  // Dealer_Null/Model의 Animator.runtimeAnimatorController 이름 == "Null"
```

- [ ] **Step 2: 실패 확인** — FAIL (자료가 없으면 여기서 멈추고 사용자에게 체크리스트 진행 상황을 묻는다).

- [ ] **Step 3: 임포트·교체** — VRM 임포트, `ConvertAll(model, "Assets/Art/Characters/Null/ToonMaterials")`, FBX를 Rig=Humanoid로 설정, 컨트롤러 생성, `Dealer_Null/Model` 교체 후 리그 본 참조 다시 연결.
  - `docs/superpowers/plans/null-scripts/assemble_dealer.cs`를 `AvatarPath` = 새 Null 아바타, `ToonDir` = `Assets/Art/Characters/Null/ToonMaterials`로 바꿔 다시 실행한다. `Rig`(IK)는 `Model` 아래에 있으므로 `Model`만 바꾸면 IK 리그가 함께 사라진다. 손으로 교체하지 말고 스크립트로 `Dealer_Null`을 다시 조립한다.
  - 베이스 레이어 기본 상태 이름 보호: 스크립트는 기본 상태가 아직 `TPose`(또는 모션 없음)일 때만 이름·모션을 다시 쓴다. Mixamo `Idle`을 기본 상태로 만든 뒤 다시 실행해도 `Idle`이 `TPose`로 바뀌지 않는지 로그(`base default state 'Idle' kept`)로 확인한다.
  - 실행 후 `SceneModelHasNoBoneTransformOverrides`가 통과하는지 본다.

- [ ] **Step 4: 통과 + 시점 검증** — `run_tests` PASS. Task 6 Step 5의 시점 검증을 `Idle`·`Talking_A` 재생 중에 반복. 머리카락이 팔·몸을 크게 뚫지 않는지 스크린샷으로 확인(뚫으면 VRM 스프링 본 콜라이더 반지름을 키운다).
  - `CensorBoxAim.faceOffsetMeters`를 새 아바타 머리에 맞게 다시 조정한다(Seed-san 값 (0, 0.05, 0.02)은 시작점일 뿐). 판정은 `CoversFaceFor`가 아니라 실제 얼굴 메시로 한다.
  - 플레이 모드에서 `docs/superpowers/plans/null-scripts/verify_face_coverage.cs`를 머리 회전(`HeadYawDeg`) 0, +40, −40으로, `Idle` 재생 중과 `Talking_A` 재생 중에 각각 실행한다. 모든 행(presentation, front, left45, right45, high, highFront = 정면 위, low, cut = LateUpdate 뒤 카메라 컷, secondCam = 메인/Override가 아닌 카메라)이 PASS여야 한다(가려지지 않은 얼굴 정점 0, `CoversFaceFor` true, 앞쪽 반구에서 손–Grip ≤ 0.03m).
  - 카지노 그늘 톤 재확인: 변환된 머티리얼의 `_ShadeColor` 휘도가 카지노 기준(≈0.433)인지 테스트(`StandInToonMaterials_UseCasinoShadeDepth`와 같은 검사를 Null ToonMaterials에도)와 `Presentation Camera` 스크린샷으로 확인한다.

- [ ] **Step 5: 기록** — 스크린샷을 `docs/thesis-screenshots/null/NN_*.png`로 저장, 노트 문서에 구성·결정·발견한 것을 적는다.

- [ ] **Step 6: Commit**

```bash
git add Assets/Art/Characters/Null Assets/Scenes/CasinoBackdrop.unity Assets/Tests/Editor/DealerNullSceneTests.cs docs/thesis-screenshots/null docs/superpowers/plans/2026-12-03-dealer-null-notes.md
git commit -m "feat: swap in dealer Null model with Mixamo animations"
```
