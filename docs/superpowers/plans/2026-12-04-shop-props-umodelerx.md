# 상점 소품 3종(UModelerX) Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** 가챠 머신·연필깎이·라벨 프린터 상점 소품 3개를 UModelerX 원본에서 구워 `Assets/Art/Shops/Prefabs/`에 툰 프리팹으로 만든다.

**Architecture:** `gen_shops.py`가 UModelerX DSL을 만들고, MCP `umx_parametric_shape`로 DiceWorkshop 씬의 `Shops (UModelerX source)` 아래에 원본을 생성한다. **원본의 group 하나 = 프리팹의 자식 하나**이고, group의 Transform이 곧 그 부품의 피벗이다. `bake_shops.cs`(MCP `execute_code`)는 `bake_props.cs`의 라운딩·UV3 함수를 재사용해 group마다 메시 하나(머티리얼별 서브메시)를 굽고, 같은 계층의 순수 프리팹을 저장한다. `verify_shops.cs`가 프리팹 구조·피벗·크기·컴포넌트를 검사한다.

**Tech Stack:** Unity 6000.3.10f1, URP 17.3, UModelerX 1.5.0, `DieDiceDie/Toon` 셰이더, MCP for Unity(`http://127.0.0.1:8080/mcp`, Python JSON-RPC 직접 호출)

**Spec:** `docs/superpowers/specs/2026-12-04-shop-props-umodelerx-design.md`

## Global Constraints

- 단위 미터, 프리팹 루트 피벗 = `Body` 바닥 중심(테이블 면, y = 0). 소품 앞면 = 로컬 **+Z**.
- 프리팹 이름: `Shop_DiceGacha`, `Shop_PencilSharpener`, `Shop_StickerPrinter`. 결과 폴더: `Assets/Art/Shops/{Meshes,Materials,Prefabs}/`.
- 원본: `Assets/Scenes/DiceWorkshop.unity`의 루트 `Shops (UModelerX source)`(위치 0,0,20). 굽기 후 비활성.
- 재현 스크립트: `docs/superpowers/plans/shop-props-scripts/` (`gen_shops.py`, `shop_mats.cs`, `bake_shops.cs`, `verify_shops.cs`).
- 프리팹에는 `Transform`/`MeshFilter`/`MeshRenderer`/`BoxCollider`만. UModelerX 컴포넌트·Missing Script 0.
- 모든 구운 메시에 UV3(위치별 평균 노멀, `SmoothNormalsToUV3(mesh, 28000f)`). box·cylinder는 `bake_props.cs`의 `Rounded()` 규칙(`CasinoExclusions = false`).
- 머티리얼은 기존 것 우선: `Tray_Gold`, `Tray_BlackLacquer`(Dice/Materials), `Casino_ChipRed`(몸체 크림슨), `Casino_ScorePad`, `Casino_Paper`, `Casino_Chrome`, `Casino_FeltGreen`, `Dice_D6_Ivory`, `Dice_D100_Onyx`, `Dice_D12_Amber`. 새것만 `Assets/Art/Shops/Materials/`: `Shop_DomeGlass`, `Shop_Eraser`, `Shop_PencilWood`.
- 머티리얼 스크립트는 `Undo` 금지, `EditorUtility.SetDirty` + `AssetDatabase.SaveAssets`만(2026-12-03 casino 노트). 에셋 삭제는 `git rm` 후 `refresh_unity`(`execute_code`는 `DeleteAsset` 차단).
- 연출·클릭 코드·Game 씬 배치 없음. 기존 상점 UI 손대지 않음.
- 각 작업 끝에 활성 씬을 `Assets/Scenes/Game.unity`로 되돌린다.
- 씬 저장 시 UModelerX가 메시를 Trash로 옮기면 그 이동분도 같은 커밋에 넣는다. `Packages/manifest.json`의 UModelerX 줄과 `UModelerXPackages/`는 커밋하지 않는다.
- 커밋은 파일 지정 `git add`로, **사용자 승인 후**. 이 브랜치에는 무관한 미커밋 변경이 많으니 다른 파일을 섞지 않는다.
- 진행 스크린샷: `docs/thesis-screenshots/shops/NN_*.png`.

## Review Focus

1. **돔 반투명 정렬** — 돔 안의 주사위가 유리 뒤에서 보여야 하고, 돔이 주사위 외곽선을 지우거나 주사위가 돔 앞에 그려지면 안 된다 → Task 4 Step 2 스크린샷 판정.
2. **둥근 모서리 이음새의 외곽선 끊김** — 작은 부품(0.01 m 대)에서 UV3 양자화가 맞지 않으면 선이 끊긴다 → Task 4 Step 3 굵은 외곽선 임시 검사.
3. **다시 굽기** — 크기를 고쳐 다시 구우면 메시·프리팹 GUID가 유지되어야 한다(나중에 씬 참조가 깨지지 않게) → Task 1 Step 7.
4. **테이블에 놓았을 때 뜨거나 파묻힘** — 루트 minY ≈ 0 → `verify_shops.cs` 공통 검사.
5. **나중 배치 스케일** — 카지노 프랍은 ×28 노드(`Casino`) 아래에 있다. 상점 프리팹도 같은 노드 아래에 둬야 크기가 맞는다 → Task 4 결과 노트에 기록.

---

### Task 1: 공통 파이프라인 + 가챠 머신

**Files:**
- Create: `docs/superpowers/plans/shop-props-scripts/verify_shops.cs`
- Create: `docs/superpowers/plans/shop-props-scripts/shop_mats.cs`
- Create: `docs/superpowers/plans/shop-props-scripts/gen_shops.py`
- Create: `docs/superpowers/plans/shop-props-scripts/bake_shops.cs`
- Create: `.superpowers/brainstorm/.gitignore` (내용 `*` — 시안 폴더를 git에서 제외. 자기 자신도 무시되므로 커밋 대상 아님, `.superpowers/sdd/.gitignore`와 같은 방식)
- Create (Unity): `Assets/Art/Shops/Materials/Shop_DomeGlass.mat`, `Shop_Eraser.mat`, `Shop_PencilWood.mat`, `Assets/Art/Shops/Meshes/Shop_DiceGacha_*.asset`, `Assets/Art/Shops/Prefabs/Shop_DiceGacha.prefab`
- Modify (Unity): `Assets/Scenes/DiceWorkshop.unity`

**Interfaces:**
- Produces:
  - 실행 도구(기존): `python .superpowers/sdd/2026-12-03-dealer-null-character/tools/umx.py <file.umx>` → `umx_parametric_shape`, `python …/tools/cs.py <file.cs>` → `execute_code`. 에디터 상태는 `python …/tools/mcp.py read mcpforunity://editor/state`(`ready_for_tools` 확인).
  - `gen_shops.py [gacha|sharpener|printer|all]` → 표준출력으로 DSL. 각 상점 블록은 `del "<Shop>"`로 시작해 다시 실행해도 겹치지 않는다.
  - 원본 규약: `Shops (UModelerX source)/<ShopName>/<Part>[/<SubPart>…]`. group만 부품이고 shape는 잎. group 이름 = 프리팹 자식 이름. 한 group의 메시는 그 group의 **직계** shape들만 합친다.
  - `bake_shops.cs` 맨 위 `static readonly string[] Targets` 배열에 구울 상점 이름을 적는다. 상점별 콜라이더 제외 부품은 `static readonly Dictionary<string,string[]> ColliderExclude`(`Shop_PencilSharpener` → `ScoreSheet`, `Shop_StickerPrinter` → `PaperStrip`). 출력 마지막 줄 `baked=<n> verts=<v>`.
  - 메시 에셋 이름: `<ShopName>_<Part경로를 _로>` (예: `Shop_DiceGacha_DiceInside_Die_0`). 재굽기 시 기존 에셋에 `EditorUtility.CopySerialized`(GUID 유지), 프리팹은 같은 경로에 `SaveAsPrefabAsset`.
  - `verify_shops.cs`: 세 프리팹을 모두 검사하고 프리팹마다 `PASS <name>` 또는 `FAIL <name>: <이유>`(이유 여러 개면 `;`로), 없는 프리팹은 `MISSING <name>`을 출력한다.

- [ ] **Step 1: `verify_shops.cs` 작성 (공통 검사 + 가챠 검사)**

프리팹을 `AssetDatabase.LoadAssetAtPath`로 열어 `PrefabUtility.LoadPrefabContents`로 검사하고 `UnloadPrefabContents`한다. 루트 공간 렌더러 bounds는 각 `MeshFilter.sharedMesh.bounds`의 8꼭짓점을 루트 로컬로 변환해 모은다.

공통 검사(세 프리팹 모두):
```text
- 컴포넌트: Transform/MeshFilter/MeshRenderer/BoxCollider 외 0개, null(Missing) 0개
- 루트에 BoxCollider 정확히 1개, 자식엔 0개
- 모든 MeshFilter: sharedMesh 경로가 "Assets/Art/Shops/Meshes/"로 시작, GetUVs(3) 개수 == vertexCount
- 모든 MeshRenderer: sharedMaterials에 null 없음
- 루트 bounds.min.y ∈ [-0.001, 0.003]
- Body bounds 중심 |x|,|z| ≤ 0.01
- 루트 BoxCollider 영역 == ColliderExclude 부품(자손 포함)을 뺀 모든 렌더러 bounds의 합집합 (각 면 ±0.001)
```
가챠(`Shop_DiceGacha`) 검사:
```text
- 자식 경로 존재: Body, Dome, DiceInside, Handle, Outlet
- DiceInside 자식 중 "Die_" 로 시작하는 것 6~8개, 각 자식이 MeshFilter 보유
- 루트 bounds 높이 ∈ [0.28, 0.36], x·z 폭 ∈ [0.14, 0.20]
- 모든 Die_* 렌더러 bounds 중심이 Dome 중심에서 (Dome 반지름 − 0.01) 안
- Handle: 로컬 Z축으로 180° 돌렸을 때 Handle 렌더러 bounds 중심 이동 ≤ 0.005, Handle 위치 z ∈ [0.078, 0.095] (몸체 앞면 0.08)
- Outlet bounds.max.z ≥ Body bounds.max.z − 0.005, Outlet bounds.max.y ≤ 0.07
```

- [ ] **Step 2: 실행해서 실패 확인**

Run: `python .superpowers/sdd/2026-12-03-dealer-null-character/tools/cs.py docs/superpowers/plans/shop-props-scripts/verify_shops.cs`
Expected: `MISSING Shop_DiceGacha`, `MISSING Shop_PencilSharpener`, `MISSING Shop_StickerPrinter`

- [ ] **Step 3: `shop_mats.cs`로 새 머티리얼 3개 생성**

- `Shop_Eraser`(분홍 `#E07A8A`), `Shop_PencilWood`(나무색 `#E8C79A`): `Casino_ChipRed.mat`을 `new Material(src)`로 복사하고 `_BaseColor`만 바꾼다(툰 셰이딩·외곽선 값은 그대로).
- `Shop_DomeGlass`: `Universal Render Pipeline/Lit`, Surface Transparent(`_Surface`=1, `_Blend`=0, 키워드 `_SURFACE_TYPE_TRANSPARENT`, renderQueue 3000, ZWrite 끔), `_BaseColor` = (1, 0.95, 0.9, 0.22), `_Smoothness` 0.9.
- 이미 있으면 값만 갱신한다. 출력: 세 경로와 셰이더 이름.

Run: `python …/tools/cs.py docs/superpowers/plans/shop-props-scripts/shop_mats.cs`
Expected: 3줄, 앞 둘은 `DieDiceDie/Toon`, 돔은 `Universal Render Pipeline/Lit`

- [ ] **Step 4: `gen_shops.py`의 가챠 블록 작성 후 원본 생성**

DiceWorkshop 씬을 열고(`manage_scene` 또는 `execute_code`의 `EditorSceneManager.OpenScene`) 루트 `Shops (UModelerX source)` @0,0,20 아래 `Shop_DiceGacha` @0,0,0 group을 만든다. 부품 group과 치수:

| group (피벗) | shape · 머티리얼 |
|---|---|
| `Body` @0,0,0 | 몸체 box 0.16×0.16×0.14 `Casino_ChipRed`; 바닥 받침 box 0.17×0.17×0.012 `Tray_Gold`; 중간 금 띠 box 0.162×0.162×0.01 @y0.10 `Tray_Gold`; 칼라 cylinder r0.075 h0.02 @y0.14 `Tray_Gold` |
| `Dome` @0,0.235,0 (돔 중심) | sphere r0.09 `Shop_DomeGlass`; 꼭대기 캡 sphere r0.012 @y+0.09 `Tray_Gold` |
| `DiceInside` @0,0.235,0 | 자식 group `Die_0`~`Die_6`(7개, 각 피벗 = 주사위 중심, 돔 아래쪽 절반에 무작위 회전으로 쌓기). 각 group 안 shape 하나: workshop.umx의 D6(superellipsoid)·D8·D12·D20(regpoly) 정의를 지름 ≈ 0.022가 되게 축소. 머티리얼 `Dice_D6_Ivory`/`Dice_D100_Onyx`/`Dice_D12_Amber` 섞기 |
| `Handle` @0,0.075,0.08 (앞면 원판 중심) | 원판 cylinder r0.035 h0.012 `Tray_Gold`(축이 Z가 되게 rot); 손잡이 막대 box 0.012×0.06×0.012 @z+0.012 `Tray_BlackLacquer`(원판 중심을 지나는 세로 대칭) |
| `Outlet` @0,0.045,0.08 (뚜껑 위 경첩선) | 배출구 box 0.06×0.035×0.01 `Tray_BlackLacquer` 앞면에 붙여 아래로; 뚜껑 판 box 0.056×0.03×0.004 `Tray_Gold` |

Run: `python docs/superpowers/plans/shop-props-scripts/gen_shops.py gacha > "$TEMP/gacha.umx"` 후 `python …/tools/umx.py "$TEMP/gacha.umx"`
Expected: 오류 없음. `umx_scene_dump`로 `Shop_DiceGacha` 아래 group 5개, `DiceInside` 아래 `Die_*` 7개.

- [ ] **Step 5: `bake_shops.cs` 작성 (Targets = { "Shop_DiceGacha" })**

`bake_props.cs`에서 `Rounded`, `AddRoundedBox`, `AddRoundedCylinder`, `SmoothNormalsToUV3`를 그대로 복사한다(`CasinoExclusions = false`). 그 외는 새로 쓴다:
- `GameObject BakePart(Transform srcGroup, Transform dstParent, string meshName)`: 대상 GameObject를 srcGroup과 같은 로컬 TRS로 만들고, srcGroup의 **직계** 자식 중 `MeshRenderer`가 있는 shape들을 srcGroup 로컬 공간으로 합친 메시(머티리얼별 서브메시, `Rounded` 적용)를 붙인다. 직계 shape가 없으면 메시 없이 빈 GameObject. 자식 group마다 재귀.
- 루트(`<ShopName>`)는 원본 상점 group 위치를 원점으로 하는 새 GameObject. 모든 부품을 붙인 뒤 `ColliderExclude`에 없는 부품의 렌더러 bounds(루트 로컬)를 합쳐 `BoxCollider` center/size로 쓴다.
- 저장 후 원본 `Shops (UModelerX source)`를 비활성화하고 씬을 저장한다.

Run: `python …/tools/cs.py docs/superpowers/plans/shop-props-scripts/bake_shops.cs`
Expected: 마지막 줄 `baked=1 verts=<양수>`

- [ ] **Step 6: 검사 통과 확인**

Run: `python …/tools/cs.py docs/superpowers/plans/shop-props-scripts/verify_shops.cs`
Expected: `PASS Shop_DiceGacha` (나머지 둘은 `MISSING`). 콘솔(`read_console`) 새 오류 0.

- [ ] **Step 7: 다시 굽기 GUID 유지 확인**

`execute_code`로 `Shop_DiceGacha.prefab`과 `Shop_DiceGacha_Body.asset`의 GUID를 출력 → `bake_shops.cs` 다시 실행 → 다시 출력.
Expected: 두 GUID가 전후 동일, verify `PASS Shop_DiceGacha`.

- [ ] **Step 8: 스크린샷**

`manage_camera` 스크린샷으로 `docs/thesis-screenshots/shops/01_gacha_source.png`(원본, 정면 3/4 각도), `02_gacha_prefab.png`(구운 프리팹을 원본 옆 x+0.4에 임시 배치, 찍은 뒤 삭제). 활성 씬을 `Game.unity`로 되돌린다.

- [ ] **Step 9: 커밋 (사용자 승인 후)**

```bash
git add docs/superpowers/specs/2026-12-04-shop-props-umodelerx-design.md docs/superpowers/plans/2026-12-04-shop-props-umodelerx.md docs/superpowers/plans/shop-props-scripts/ Assets/Art/Shops/ Assets/Art/Shops.meta Assets/Scenes/DiceWorkshop.unity docs/thesis-screenshots/shops/
git status   # UModelerX Trash 이동분이 있으면 그 파일도 지정해서 add
git commit -m "feat: add dice gacha shop prop baked from UModelerX source"
```

---

### Task 2: 연필깎이 (`Shop_PencilSharpener`)

**Files:**
- Modify: `docs/superpowers/plans/shop-props-scripts/verify_shops.cs` (연필깎이 검사 추가)
- Modify: `docs/superpowers/plans/shop-props-scripts/gen_shops.py` (`sharpener` 블록)
- Modify: `docs/superpowers/plans/shop-props-scripts/bake_shops.cs` (`Targets`에 추가)
- Create (Unity): `Assets/Art/Shops/Meshes/Shop_PencilSharpener_*.asset`, `Assets/Art/Shops/Prefabs/Shop_PencilSharpener.prefab`
- Modify (Unity): `Assets/Scenes/DiceWorkshop.unity`

**Interfaces:**
- Consumes: Task 1의 원본 규약, `bake_shops.cs`의 `Targets`/`ColliderExclude`, 실행 도구, 새 머티리얼 `Shop_Eraser`·`Shop_PencilWood`.

- [ ] **Step 1: `verify_shops.cs`에 연필깎이 검사 추가**

```text
- 자식 경로 존재: ScoreSheet, Body, Crank, Pencil, Pencil/Tip
- 루트 bounds 높이 ∈ [0.20, 0.30]; Body bounds 크기 x ∈ [0.11, 0.13], z ∈ [0.09, 0.11], y ∈ [0.09, 0.11]
- Body bounds.min.y ∈ [0.001, 0.004] (점수표 두께 위)
- ScoreSheet bounds 크기(루트 로컬, 회전 포함) 가로·세로가 0.16·0.225 ± 0.03, 높이 ≤ 0.004
- Crank: 위치 x ∈ [Body max.x − 0.002, Body max.x + 0.01], 위치 y·z가 Body bounds 안
- Pencil: Pencil+Tip 렌더러 bounds를 Pencil 로컬로 봤을 때 y 길이 ≥ 5 × max(x, z 길이), x·z 중심 |·| ≤ 0.002, y 길이 ∈ [0.15, 0.19]
- 꽂힌 깊이: Body max.y − (Pencil+Tip 루트 min.y) ∈ [0.015, 0.03]
- 하강 여유: Pencil을 로컬 −Y로 0.05 옮겼을 때 (Pencil+Tip 루트 min.y) > Body min.y + 0.02 (검사 뒤 원위치)
```

- [ ] **Step 2: 실행해서 실패 확인**

Run: `python …/tools/cs.py …/verify_shops.cs`
Expected: `PASS Shop_DiceGacha`, `MISSING Shop_PencilSharpener`

- [ ] **Step 3: `gen_shops.py`에 `sharpener` 블록 작성 후 원본 생성**

`Shop_PencilSharpener` @0.4,0,0 (원본 루트 기준):

| group (피벗) | shape · 머티리얼 |
|---|---|
| `ScoreSheet` @-0.02,0.001,-0.03 rot y 8° | box 0.16×0.225×0.002 `Casino_ScorePad` (몸체는 시트 뒤쪽 위에 걸침) |
| `Body` @0,0.002,0 | 바닥판 box 0.124×0.104×0.008 `Tray_BlackLacquer`; 몸체 box 0.12×0.10×0.08 @y0.008 `Casino_ChipRed`; 윗판 box 0.124×0.104×0.012 @y0.088 `Tray_Gold`; 앞면 구멍 cylinder r0.022 h0.004 `Tray_BlackLacquer`(축 Z, 앞면 +Z에 붙임); 윗면 연필 구멍 cylinder r0.009 h0.002 `Tray_BlackLacquer` + torus r1 0.011 r2 0.002 `Tray_Gold` @y0.10 |
| `Crank` @0.06,0.06,0 (옆면 축 중심) | 축 cylinder r0.006 h0.02 `Casino_Chrome`(축 X); 팔 box 0.008×0.05×0.008 `Tray_BlackLacquer`(축에서 위로); 손잡이 cylinder r0.008 h0.02 @y+0.05 `Tray_Gold`(축 X) |
| `Pencil` @0,0.098,0 (몸통과 깎인 끝의 경계, 로컬 Y = 연필 길이 방향) | 육각 몸통 cylinder r0.006 h0.13 disksegments=6 `Tray_Gold`; 금속 띠 cylinder r0.0062 h0.012 @y0.13 `Casino_Chrome`; 지우개 cylinder r0.0058 h0.012 @y0.142 `Shop_Eraser` |
| `Pencil/Tip` @0,0,0 (Pencil 기준) | 깎인 나무 cone r0.006 h0.016 뒤집어 아래로 `Shop_PencilWood`; 심 cone r0.002 h0.006 끝에 `Tray_BlackLacquer` |

Body 윗면 = 0.002 + 0.008 + 0.08 + 0.012 = 0.102. 연필 끝(최저점)은 0.098 − 0.016 = 0.082로 윗면보다 0.02 아래(Step 1 "꽂힌 깊이"), 0.05 내려도 0.032 > 0.022(하강 여유). Body는 속이 찬 상자여도 된다(연필이 안에 묻혀 보이지 않음).

Run: `python …/gen_shops.py sharpener > "$TEMP/sharpener.umx"` → `python …/tools/umx.py "$TEMP/sharpener.umx"`
Expected: 오류 없음, `umx_scene_dump`에 group 5개(`Pencil/Tip` 포함).

- [ ] **Step 4: `bake_shops.cs`의 `Targets`에 `Shop_PencilSharpener` 추가 후 실행**

Run: `python …/tools/cs.py …/bake_shops.cs`
Expected: `baked=2 verts=<양수>`

- [ ] **Step 5: 검사 통과 확인**

Run: `python …/tools/cs.py …/verify_shops.cs`
Expected: `PASS Shop_DiceGacha`, `PASS Shop_PencilSharpener`. 콘솔 새 오류 0.

- [ ] **Step 6: 스크린샷**

`03_sharpener_prefab.png`(정면 3/4, 점수표가 보이게). 활성 씬 `Game.unity`로.

- [ ] **Step 7: 커밋 (사용자 승인 후)**

```bash
git add docs/superpowers/plans/shop-props-scripts/ Assets/Art/Shops/ Assets/Scenes/DiceWorkshop.unity docs/thesis-screenshots/shops/
git commit -m "feat: add pencil sharpener shop prop with score sheet"
```

---

### Task 3: 라벨 프린터 (`Shop_StickerPrinter`)

**Files:**
- Modify: `verify_shops.cs`, `gen_shops.py`(`printer` 블록), `bake_shops.cs`(`Targets`)
- Create (Unity): `Assets/Art/Shops/Meshes/Shop_StickerPrinter_*.asset`, `Assets/Art/Shops/Prefabs/Shop_StickerPrinter.prefab`
- Modify (Unity): `Assets/Scenes/DiceWorkshop.unity`

**Interfaces:**
- Consumes: Task 1의 원본 규약·`Targets`·`ColliderExclude`(`PaperStrip`), 실행 도구, `Shop_Eraser`.

- [ ] **Step 1: `verify_shops.cs`에 프린터 검사 추가**

```text
- 자식 경로 존재: Body, PaperStrip, PaperStrip/Seg0, PaperStrip/Seg0/Seg1, PaperStrip/Seg0/Seg1/Seg2
- PaperStrip 아래 "Sticker_" 로 시작하는 자식 정확히 3개, 각자 부모가 Seg0/Seg1/Seg2 중 하나
- Body bounds 크기 x ∈ [0.11, 0.13], z ∈ [0.09, 0.11], y ∈ [0.07, 0.09]
- PaperStrip 위치 z ≥ Body max.z − 0.002
- Seg0·Seg1·Seg2 각각: 자기 로컬 공간 렌더러 bounds min.z ∈ [-0.002, 0.002], z 길이 > x 길이
- Seg2 루트 bounds.min.y ∈ [-0.001, 0.004] (테이블에 닿음), 띠 전체 길이(Seg 로컬 z 길이 합) ∈ [0.15, 0.21], 폭(x) ∈ [0.045, 0.055]
```

- [ ] **Step 2: 실행해서 실패 확인**

Expected: 앞 둘 `PASS`, `MISSING Shop_StickerPrinter`

- [ ] **Step 3: `gen_shops.py`에 `printer` 블록 작성 후 원본 생성**

`Shop_StickerPrinter` @0.8,0,0:

| group (피벗) | shape · 머티리얼 |
|---|---|
| `Body` @0,0,0 | 몸체 box 0.12×0.10×0.08 `Tray_BlackLacquer`; 금 띠 box 0.122×0.102×0.008 @y0.035 `Tray_Gold`; 윗면 화면 box 0.06×0.03×0.004 @y0.08 `Casino_FeltGreen`; 앞면 출력 슬롯 box 0.07×0.012×0.006 @y0.05 (+Z 면) `Casino_ChipRed` |
| `PaperStrip` @0,0.05,0.056 (슬롯 출구 = 슬롯 앞면) | (shape 없음) |
| `…/Seg0` @0,0,0 | box 폭 0.05 × 길이 0.04 × 두께 0.0015, 로컬 +Z로 뻗음(중심 z 0.02) `Casino_Paper` |
| `…/Seg0/Seg1` @0,0,0.04 rot x ≈ 50°(아래로 꺾임) | 같은 단면, 길이 ≈ 0.06 |
| `…/Seg0/Seg1/Seg2` @0,0,0.06 rot x로 테이블과 평행 | 같은 단면, 길이 ≈ 0.08, 끝 톱니(작은 회전 box 몇 개, 빌더 재량) |
| `Sticker_Circle` (Seg0 자식) | cylinder r0.012 h0.001 `Tray_Gold`, 띠 윗면에 |
| `Sticker_Star` (Seg1 자식) | 별 모양 `Shop_Eraser` — 방법은 빌더 재량(UModelerX 도형 또는 겹친 얇은 box) |
| `Sticker_Square` (Seg2 자식) | box 0.02×0.02×0.001 `Casino_FeltGreen` |

Seg1·Seg2 각도는 Seg2가 테이블에 닿도록(Step 1의 min.y 조건) 맞춘다.

Run: `python …/gen_shops.py printer > "$TEMP/printer.umx"` → `python …/tools/umx.py "$TEMP/printer.umx"`
Expected: 오류 없음, `umx_scene_dump`에 Seg 사슬과 Sticker 3개.

- [ ] **Step 4: `Targets`에 `Shop_StickerPrinter` 추가 후 굽기**

Expected: `baked=3 verts=<양수>`

- [ ] **Step 5: 검사 통과 확인**

Expected: `PASS` 3줄. 콘솔 새 오류 0.

- [ ] **Step 6: 스크린샷**

`04_printer_prefab.png`. 활성 씬 `Game.unity`로.

- [ ] **Step 7: 커밋 (사용자 승인 후)**

```bash
git add docs/superpowers/plans/shop-props-scripts/ Assets/Art/Shops/ Assets/Scenes/DiceWorkshop.unity docs/thesis-screenshots/shops/
git commit -m "feat: add sticker label printer shop prop"
```

---

### Task 4: 카지노 톤 대조 · 결과 노트

**Files:**
- Create: `docs/superpowers/plans/shop-props-scripts/shot_compare.cs` (임시 대조 배치 + 정리)
- Modify: `docs/superpowers/plans/2026-12-04-shop-props-umodelerx.md` (맨 끝 "결과" 절)
- Create: `docs/thesis-screenshots/shops/05_shops_on_table.png`, `06_outline_check.png`

**Interfaces:**
- Consumes: 세 프리팹, `Assets/Art/Casino/Prefabs/Props/Casino_YachtTable.prefab`, `Casino_ScorePad.prefab`, `Casino_DiceCup.prefab`.

- [ ] **Step 1: 대조 배치**

`shot_compare.cs`: DiceWorkshop 씬에 임시 루트 `__ShopCompare`(x 0, z 30)를 만들고 `Casino_YachtTable`을 놓은 뒤, 테이블 윗면(y 0.78) 위에 세 상점과 `Casino_ScorePad`·`Casino_DiceCup`을 나란히 둔다(겹치지 않게, 상점들은 +Z가 카메라 쪽). 씬은 저장하지 않는다.

- [ ] **Step 2: 톤·돔 판정 스크린샷**

`05_shops_on_table.png`(테이블 높이 눈높이, 3/4 각도). 확인: 외곽선 두께·명암이 카지노 소품과 같은 톤, 돔 너머 주사위가 보이고 주사위가 돔 앞에 그려지지 않음. **스크린샷을 사용자에게 보여 주고 돔 톤 판단을 받는다.** 툰 반투명 변형이 필요하다고 하면 이 계획 밖 후속 작업으로 기록한다(셰이더 변경).

- [ ] **Step 3: 외곽선 끊김 검사**

세 프리팹이 쓰는 툰 머티리얼의 `_OutlineWidth`를 메모리에서만 8로, 외곽선 색을 초록으로 바꿔 `06_outline_check.png`를 찍고 즉시 원래 값으로 되돌린다(저장 금지, `SetDirty` 하지 않음). Expected: 둥근 모서리 이음새에서 선이 끊기지 않음. 끊기면 해당 부품의 UV3 양자화(`q`)를 조정해 다시 굽고 verify 재실행.

- [ ] **Step 4: 정리**

`__ShopCompare` 삭제, 씬 변경 없음 확인(`EditorSceneManager.GetActiveScene().isDirty == false` 또는 다시 열기). 활성 씬 `Game.unity`로. verify 다시 실행 → `PASS` 3줄.

- [ ] **Step 5: 결과 노트 작성**

이 문서 끝에 "결과" 절: 만든 파일 목록, 부품 계층과 피벗 표(연출 붙일 때 볼 것: Handle 로컬 Z 회전, Crank 로컬 X 회전, Pencil 로컬 −Y 하강 최대 0.05, Seg 사슬 로컬 X 회전), 배치 시 ×28 `Casino` 노드 아래에 둘 것, 돔 판정 결과, 알려진 흠.

- [ ] **Step 6: 커밋 (사용자 승인 후)**

```bash
git add docs/superpowers/plans/2026-12-04-shop-props-umodelerx.md docs/superpowers/plans/shop-props-scripts/shot_compare.cs docs/thesis-screenshots/shops/
git commit -m "docs: record shop prop results and tone comparison"
```

---

## 결과 (2026-12-04)

### 만든 파일
- 프리팹: `Assets/Art/Shops/Prefabs/Shop_DiceGacha.prefab`, `Shop_PencilSharpener.prefab`, `Shop_StickerPrinter.prefab`
- 머티리얼: `Assets/Art/Shops/Materials/` (`Shop_Eraser`, `Shop_PencilWood`, `Shop_PencilBlue`/`Shop_PencilRed`/`Shop_PencilGreen`(연필 몸통, shop-machines Task 10), `Shop_DomeGlass`; 나머지는 카지노 머티리얼 재사용)
- 메시: `Assets/Art/Shops/Meshes/Shop_*_*.asset` (구운 부품 메시)
- 소스: DiceWorkshop.unity 의 `Shops (UModelerX source)` (루트 비활성 상태로 둠)
- 스크립트: `docs/superpowers/plans/shop-props-scripts/` — `gen_shops.py`, `bake_shops.cs`, `verify_shops.cs`, `shop_mats.cs`, `shot_compare.cs`
- 스크린샷: `docs/thesis-screenshots/shops/01~04`(프리팹), `05_shops_on_table.png`, `05b_gacha_dome_closeup.png`, `06_outline_check.png`, `07_sharpener_three_pencils.png`(연필 세 자루, 2026-12-07)

### 부품 계층과 피벗 (연출 붙일 때 볼 것)
모든 프리팹 루트는 원점 = 바닥 중심, 단위 m. 루트에 BoxCollider 하나. 부품은 Transform + MeshFilter + MeshRenderer 만 가진다 (예외: 연필깎이의 연필 그룹 세 개는 CapsuleCollider 도 가짐).

| 프리팹 | 부품 (부모 > 자식) | 피벗(로컬 위치) | 연출 축 |
|---|---|---|---|
| Shop_DiceGacha | Body | (0,0,0) | 고정 |
| | Dome | (0,0.235,0) | 고정 (투명, 외곽선 없음) |
| | DiceInside > Die_0..6 | (0,0.235,0) 아래 빈 오브젝트 | 돔 안 주사위 7개, 필요 시 개별 구르기 |
| | Handle | (0,0.075,0.08) | 로컬 Z 회전 |
| | Outlet | (0,0.040,0.08) | 고정 (배출구 몸통) |
| | Outlet > Lid | Outlet 기준 (0,-0.003,0.012), 피벗 = 뚜껑 윗(경첩) 모서리 | Outlet/Lid 로컬 X 회전 |
| Shop_PencilSharpener | ScoreSheet | (-0.02,0.001,-0.03), Y 8도 | 고정 (콜라이더 제외) |
| | Body | (0,0.002,0) | 고정 |
| | Crank | (0.062,0.06,0) | 로컬 X 회전 |
| | PencilSocket (빈 오브젝트) | (0,0.098,0), 회전 0, 로컬 +Y = 구멍 밖 | 꽂기 = 연필 Transform 을 소켓 위치·회전으로 맞춤 → 연필이 로컬 Y 로 회전, 로컬 −Y 로 하강 (최대 0.05) |
| | Pencil_Number (몸통 `Shop_PencilBlue`, 숫자 칸) | (0.050,0.0112,0.110), Z 90도 (눕힘, 로컬 +Y = 월드 −X) | 피벗 = 몸통/깎인 끝 경계, 로컬 +Y = 연필 길이. CapsuleCollider(축 Y) |
| | Pencil_Special (몸통 `Shop_PencilRed`, 특수 족보) | (0.042,0.0112,0.140), Z 90도 | 위와 같음 |
| | Pencil_Face (몸통 `Shop_PencilGreen`, 주사위 면) | (0.056,0.0112,0.170), Z 90도 | 위와 같음 |
| | Pencil_* > Tip | 각 연필 아래 (0,0,0) | 움직이지 않음, 교체/숨김만 |
| | (연필 내부) | 몸통 메시 = PS_Shaft·PS_Ferrule·PS_Eraser (submesh 0 = 몸통 색), Tip = PS_TipWood·PS_TipLead | 세 연필은 점수표 앞(z 0.099..0.181) 테이블 위(아래면 y≈0.0002), 크랭크 회전 범위(|z|≤약 0.061) 밖 |
| Shop_StickerPrinter | Body | (0,0,0) | 고정 |
| | PaperStrip (빈 오브젝트, 콜라이더 제외) | (0,0.05,0.056) | 종이가 나오는 입구 |
| | > Seg0 > Seg1 > Seg2 | Seg0 (0,0,0), Seg1 (0,0,0.055) 50도, Seg2 (0,0,0.065) 310도 | 사슬 로컬 X 회전, 접힘/펼침 |
| | 각 Seg 아래 Sticker_Circle/Star/Square | Seg 중심 근처 | Seg 따라감 |

### 재베이크 순서
1. DiceWorkshop 열기 → `Shops (UModelerX source)` SetActive(true) (bake 가 끝나면 비활성으로 되돌려 둔다).
2. `gen_shops.py <gacha|sharpener|printer|all>` → `umx.py` 로 DSL 실행.
3. `bake_shops.cs` (GUID 유지) → `verify_shops.cs` (PASS ×3) → 콘솔 오류 0 확인.
4. Game.unity 를 활성 씬으로 되돌림 (Game.unity 는 수정하지 않는다).

### 배치 시 주의
- 게임 씬에 놓을 때는 ×28 스케일이 걸린 `Casino` 노드의 자식으로 둔다 (프리팹은 미터 단위, 테이블 윗면 y≈0.78 기준). 스케일 노드 밖에 놓으면 28배 작게 보인다.
- 콜라이더는 ScoreSheet / PaperStrip / 연필 세 자루(Pencil_Number·Pencil_Special·Pencil_Face)를 제외하고 계산돼 있다 (배치 시 이들이 테이블 밖으로 나가도 클릭 영역은 본체 기준). 연필은 그룹마다 CapsuleCollider 로 따로 클릭한다.
- 연필깎이 높이는 이제 약 0.12 (크랭크 손잡이 끝). 서 있던 연필이 빠져서 예전 약 0.25 보다 낮다.

### 돔 판정: 현재 톤 유지 (사용자 판정 2026-12-04)
구현자 관찰 (사실만): `05b_gacha_dome_closeup.png` 에서 돔 너머로 배경과 주사위 7개(일부)가 보이고, 주사위가 돔 앞면에 그려지는 현상은 보이지 않는다. 다만 돔은 툰이 아닌 URP Lit 반투명 재질이라 외곽선이 없고 하이라이트가 사실적인 광택으로 나와 주변 툰 소품보다 약간 부드러운 인상이다. 주사위는 돔 바닥에 몰려 작고 어둡게 보인다.
사용자 판정: 지금 톤도 괜찮다 → `Shop_DomeGlass` 재질 그대로 두고, 툰 반투명 셰이더 변형은 만들지 않는다. 나중에 실제 3D 상점 장면에 놓았을 때 어색하면 그때 다시 본다.

### 톤·외곽선 대조 결과
- 외곽선 두께·명암은 카지노 소품(요트 테이블, 주사위 컵)과 같은 톤으로 보인다 (외곽선 색 = 기본색 × 0.22, 카지노 머티리얼과 같은 규칙).
- 외곽선 끊김 검사 (`06_outline_check.png`, 메모리 복사본 `_OutlineWidth` 8, 초록): 둥근 모서리 이음새에서 눈에 띄는 끊김은 없다. 선이 일부 사라져 보이는 곳이 두 군데 있다 (06 에서 확인): 프린터 본체 왼쪽 아래 모서리와, 가챠 손잡이 원판 오른쪽. 앞의 것은 테이블에 가려졌을 가능성이 있지만 확인하지 못했다(테이블 가림 미확인). 뒤의 것은 박혀 있는 원판의 외곽선이 본체에 가려진 것으로 보인다. 둘 다 이음새 문제로는 보이지 않는다. 재베이크 안 함.

### 받아들인 변형 (스펙 대비)
- UModelerX 가 반지름/수평 크기를 0.01 이상으로 고정 → 연필이 계획보다 굵음, 연필심 끝은 구슬 모양, 구멍 테두리는 토러스 대신 납작한 금색 원판.
- 프린터 Seg 길이 0.055 / 0.065 / 0.075 (계획 약 0.04 / 0.06 / -), 스티커 별은 가는 상자 3개를 교차한 별표(*) 모양.
- 외곽선 색 = 기본색 × 0.22 (카지노 머티리얼과 동일 규칙).
- bake 는 ColliderExclude 부품이 없으면 경고가 아니라 즉시 실패.

### 알려진 흠
- 돔은 외곽선이 없고 광택 톤이 다름 (사용자가 현재 톤 유지로 판정).
- 프린터 종이 폭/길이 여유가 작음 (0.0541/0.055, 0.2021/0.21).
- 별 스티커는 진짜 별이 아니라 별표 모양. 연필이 굵어 비율이 계획 그림과 다름 (세 자루 모두 같은 0.01 하한 굵기).
- `verify_shops.cs` 는 실패 케이스를 직접 돌려본 적 없음, 부품이 없으면 일찍 반환해 이후 실패 사유가 나열되지 않음.
- `shop_mats.cs` 는 툰 셰이더에 없는 `_Color` 도 설정함 (무해, 죽은 코드).
- 프린터 슬롯 깊이는 0.01 (계획 0.006, 0.01 미만은 UModelerX 가 올려 버림).
- 프린터 스티커-종이면, Seg 사슬 연결은 스크린샷으로만 확인했고 verify 에는 연결 검사가 없다.
- bake 는 빠르게 실패하므로 중간 실패 시 앞 상점은 이미 저장된 부분 상태가 된다.
- 연필 ScoreSheet 가로 여유가 0.0003 로 매우 작다.
- 돔 안 주사위는 7개 중 약 5개만 보인다.
- 비교 스크린샷 왼쪽의 회색 쐐기 모양은 DiceWorkshop 씬에 원래 있는 오브젝트로 보이며 프리팹과 무관.
