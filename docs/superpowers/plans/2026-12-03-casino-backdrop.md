# 카지노 배경 + 야찌 테이블 (2026-12-03)

**목표:** 프로젝트 배경으로 쓸 카지노 공간을 UModelerX로 만들고, 한쪽에 다이스 트레이가 놓인 야찌 테이블을 배치해 "카지노에서 야찌를 하는" 느낌을 낸다.

**논문 연결:** 도박장 분위기(어두운 조명, 붉은 펠트, 금 장식, 네온, 슬롯머신)는 통제 착각이 잘 일어나는 맥락을 연출하는 장치다. 맞은편 게임 마스터 의자는 상대(시스템)가 있다는 감각을 공간으로 보여 준다.

## 결과물

- **씬** `Assets/Scenes/CasinoBackdrop.unity`
  - `Casino_Environment`: 구운 프리팹 인스턴스 (활성)
  - `Casino (UModelerX source)`: 편집용 UModelerX 원본 (비활성). 수정하려면 켜고 고친 뒤 `bake_props.cs`로 다시 굽는다.
  - `Yacht_PlaySet`: `DiceTray_Casino` 프리팹(Game 씬과 같은 위치 x=-1.1) + 연출용 `EmptyDice` 5개
  - `Presentation Camera`: 테이블 앞 플레이어 시점 (후처리 켜짐)
  - `GameView Camera (reference)`: Game 씬 카메라와 같은 위치·각도 (y=8, 수직 하향, FOV 60), 꺼진 상태로 참고용
- **셰이더** `Assets/Art/Shaders/DieDiceDieToon.shader` (`DieDiceDie/Toon`): 카지노·주사위·트레이 머티리얼 공용 툰 셰이더
- **프리팹** `Assets/Art/Casino/Prefabs/Casino_Environment.prefab`: 프랍 프리팹 인스턴스 52개를 담은 컨테이너 + 조명 4개 + 전역 후처리 볼륨. UModelerX 컴포넌트 없음. Game 씬 원점에 그대로 놓으면 트레이(x=-1.1)와 테이블 위치가 맞는다.
- **프랍 프리팹** `Assets/Art/Casino/Prefabs/Props/` 19종 (아래 "프랍별 프리팹 분리" 참고)
- **에셋** `Assets/Art/Casino/`: 머티리얼 28종, 텍스처(카펫 무늬·점수표·실내 반사 큐브맵, 모두 코드로 생성), 프랍 메시 20개(`Meshes/Props/`), 후처리 프로필 `Casino_PostFX.asset`
- **스크린샷** `docs/thesis-screenshots/casino/`: `01_room_shell_umodelerx`, `02_yacht_table_with_tray`, `03_background_set_wide`, `04_final_hero_postfx`, `05_game_camera_topdown`, 툰·라운딩 적용 후 `06_toon_rounded_hero`, `07_toon_rounded_wide`, `08_toon_rounded_table_closeup`, 3차 수정 `09_craps_pillar_overlap_before`, `10_craps_moved_after`, `11_props_prefab_wide`, `12_emptydice_toon`
- **재현 스크립트** `docs/superpowers/plans/casino-backdrop-scripts/`: UModelerX DSL 생성기(`gen_room.py`, `gen_table.py`, `gen_bg.py`, `chair2.umx`)와 MCP `execute_code`용 C#(머티리얼·조명·후처리·굽기)

## 구성

| 영역 | 내용 |
|---|---|
| 방 | 16×14m, 높이 4.5m. 금색 마름모 카펫, 버건디 벽, 짙은 목재 징두리 판벽, 금색 몰딩, 천장 보 4개 |
| 기둥 | 검은 대리석 기둥 4개 + 금색 받침·머리·띠 |
| 샹들리에 | 3개. 금 링 2단 + 전구 링(UModelerX RadialArray 12개·8개) + 점광원 |
| 야찌 테이블 | 1.5×0.9m 검은 펠트, 붉은 벨벳 팔걸이, 금 장식. 왼쪽 트레이, 오른쪽 금선 점수 구역(점수표·연필), 주사위 컵, 칩, 펜던트 램프 + 스포트라이트, 맞은편 게임 마스터 의자 |
| 배경 | 룰렛(37칸 기어 휠), 반원 블랙잭(ngon/quadstrip), 크랩스, 슬롯머신 10대(LinearArray, 화면 3색 교차 배열), 바(병 48개 = bezierrevolve × LinearArray), 벨벳 로프 스탠션 |
| 사인 | "Azael’s Blackbox" 네온(TMP) + 금색 네온 테두리(quadstrip closed) |
| 조명·후처리 | 점광원 3 + 스포트 1 (URP 오브젝트당 추가 광원 4개 제한에 맞춤), Bloom·ACES·Vignette·Color Adjustments |

## 규모 맞추기

카지노는 실제 미터 단위로 모델링하고 그룹 스케일 28을 줬다. 트레이 폭 12.9 unit ≈ 실제 46cm, 주사위 0.84 unit ≈ 3cm가 되도록 정한 배율이다. 주사위 물리(질량, 속도) 규격은 건드리지 않는다. 테이블 펠트 윗면(0.78m)이 월드 y=-0.17(트레이 바닥)에 오도록 그룹 위치를 (10.1, -22.01, 0)으로 맞췄다.

## 작업 중 발견한 것

- URP 점광원·스포트는 거리 제곱으로 감쇠하므로, 스케일 28 공간에서는 세기를 28²(=784)배로 줘야 같은 밝기가 된다.
- URP 그림자 거리(50)가 방보다 작아서, 방향광은 천장을 뚫고 실내를 비춘다 → 실내 씬에서는 방향광을 쓰지 않았다.
- 하늘이 없으면 기본 반사가 파란 하늘로 남는다 → 따뜻한 실내 색 큐브맵을 만들어 Custom 반사로 지정했다.
- UModelerX `gear`는 `rotation` 파라미터를 무시한다(경고). 대신 Transform `rot=`을 썼다.

## 툰 셰이딩 + 모서리 라운딩 (2차 수정)

네온 사인 문구를 "Azael’s Blackbox"로 바꾸고, 전체를 툰 셰이딩으로 전환하면서 뾰족한 모서리를 깎았다.

**툰 셰이더** `DieDiceDie/Toon` (URP 17.3용 직접 작성, SRP Batcher 호환)
- 확산광을 N·L 한 단계 띠(`_ShadeThreshold`, `_ShadeSoftness`)로 나누고, 그늘 쪽은 `_ShadeColor`를 곱한다. 주광원과 추가 광원(샹들리에 점광원, 테이블 스포트) 모두 같은 띠 규칙을 쓴다. Forward+ 클러스터 라이트 루프(`_CLUSTER_LIGHT_LOOP`)도 지원한다.
- 계단식 하이라이트(`_SpecSize`), 계단식 림 라이트(`_RimColor`의 알파 = 세기), 발광(`_EmissionColor`).
- 외곽선: 뒷면을 화면 공간에서 일정 픽셀 폭(`_OutlineWidth`)만큼 밀어내는 inverted hull 패스. 메시 UV3에 위치별 평균 노멀이 있으면 그것을 써서 각진 모서리에서도 선이 끊기지 않는다.
- ShadowCaster(스포트 그림자 포함), DepthOnly, DepthNormals(SSAO용) 패스 포함.
- 적용 범위: `Assets/Art/Casino/Materials`(TMP 네온 글자 제외)와 `Assets/Art/Dice/Materials` 전부. 금·크롬은 하이라이트와 림을 키우고, 벨벳·펠트는 천 느낌 림을 주고, 발광체·바닥·벽·천장은 외곽선을 끈다(`tooncvt.cs`, `toontune.cs`, `outline2.cs`). 원래 URP Lit 값은 머티리얼에 남아 있어 셰이더만 되돌리면 복구된다.

**모서리 라운딩** (`bake_casino2.cs`)
- UModelerX 원본은 그대로 두고, 굽는 단계에서 box와 cylinder를 둥근 모서리 메시로 다시 만든다. box는 6면 격자를 안쪽 상자에 클램프한 뒤 반지름 r만큼 밀어내는 방식(모서리·꼭짓점이 균일한 반지름), cylinder는 위아래 테두리에 1/4 원호를 넣은 회전체다. 노멀이 둥근 면을 따라 이어지므로 셰이딩도 매끄럽다.
- 반지름: box는 가장 얇은 변의 1/4을 3mm~3cm로, cylinder는 min(반지름, 높이)의 1/4을 2mm~2cm로 제한한다. LinearArray로 복제된 부품(슬롯머신, 의자, 병 받침 등)도 복제본마다 처리한다.
- 그대로 둔 것: 바닥·천장·벽·징두리 판벽(다른 면과 맞닿는 방 껍데기), 텍스처가 있는 점수표, 8mm보다 얇은 금선 인레이·룰렛 격자. 구·토러스·원뿔·기어 등은 원래 형태 그대로다.
- 결과: 상자 61개, 원기둥 96개를 라운딩, 합친 메시 정점 약 139k.
- **다이스 트레이**도 같은 방식으로 다시 구웠다(`tray_round.cs`, 게임 단위 = 미터×28로 반지름을 맞춤). 충돌은 별도 BoxCollider라 물리는 바뀌지 않는다. 주사위 메시(D4~D20)에는 외곽선용 UV3만 추가했다.

**작업 중 발견한 것**
- `execute_code`에서 머티리얼에 `Undo.RecordObject`를 걸고 바꾸면, 이후 다른 호출 때 변경이 디스크에 남지 않고 Lit으로 되돌아간 적이 있다. 머티리얼 변환 스크립트에서는 Undo를 쓰지 않고 `SetDirty` + `SaveAssets`만 쓴다.
- 씬의 모든 TextMeshPro를 훑어 문구를 바꾸면 연출용 주사위의 숫자 TMP(Num1~6)까지 바뀐다. 네온 이름(`NS_Text`, `NeonSign_Text`)만 골라서 바꾼다(`neon_text_azael.cs`).

## 프랍별 프리팹 분리 + 크랩스 위치 수정 + 본편 주사위 툰 (3차 수정)

2차까지는 머티리얼별로 모든 프랍을 한 메시로 합쳤기 때문에(예: 금색 부품 전부가 `Casino_Tray_Gold` 하나), 프랍 하나만 옮기거나 다시 쓸 수 없었다. 이번에는 프랍마다 프리팹을 만들었다(`bake_props.cs`).

**구조**
- 각 프랍은 메시 하나 + 머티리얼별 서브메시로 되어 있다. 피벗은 프랍 바닥 중심(펜던트 램프·샹들리에는 천장 고정점)이고 단위는 미터다. 라운딩과 UV3 외곽선 노멀은 2차와 같은 규칙을 쓴다.
- `Casino_Environment` → `Casino`(위치 10.1,-22.01,0, 스케일 28) → `Room` / `GameTables` / `Slots` / `Bar` / `YachtArea` / `Decor` 아래에 프랍 인스턴스를 배치했다. 원본 UModelerX 렌더러 236개는 모두 어떤 프랍에 들어가며, 빠진 것이 없는지 굽는 스크립트가 직접 검사한다.
- 반복되는 프랍은 한 번만 굽고 여러 번 배치한다. 같은 프리팹 하나를 쓰는 경우는 기둥 ×4, 샹들리에 ×3, 크롬 의자 ×7(룰렛 3 + 블랙잭 4), 바 의자 ×5, 슬롯머신 ×10, 슬롯 의자 ×10이다. 슬롯머신은 LinearArray로 복제된 원본을 x 범위로 잘라 첫 대만 쓰고, 화면은 `Screen` 자식 렌더러로 분리했다. 화면 머티리얼 A/B/C는 인스턴스 오버라이드로 세 대마다 반복한다.
- 프랍 목록: RoomShell, Pillar, Chandelier, NeonSign(네온 TMP 글자 포함), RouletteTable, BlackjackTable, CrapsTable, Stool, BarStool, Bar(선반·병 포함), SlotMachine, SlotStool, Stanchions, YachtTable, Armchair(게임 마스터 의자), PendantLamp, DiceCup, ScorePad(연필 포함), ChipStacks.
- 고유 프랍 정점 합계는 약 82k다(인스턴스를 포함한 장면 전체는 2차와 같은 수준이다). 예전의 머티리얼별 합친 메시 25개는 아무 데서도 참조하지 않는 것을 확인한 뒤 삭제했다.

**크랩스 테이블 위치**
- 원래 위치 (4.6, 7.0), 회전 -25°에서는 캐비닛이 Pillar_3 (4.5, 6.8)을 관통하고 있었다(`09_craps_pillar_overlap_before`). 기둥과 다른 프랍이 겹치는지 원본 렌더러를 전부 검사했는데, 겹친 것은 이 테이블 하나뿐이었다.
- 오른쪽 벽 앞, Pillar_1과 Pillar_3 사이의 빈 공간 (6.5, 4.4), 회전 -75°로 옮겼다. 기둥 받침까지 1m 이상, 벽 징두리까지 약 0.4m 떨어져 있다(`10_craps_moved_after`). 원본 씬의 `Craps` 그룹 Transform을 고쳤으므로 다시 구워도 유지된다. `gen_bg.py`의 `group "Craps" @4.6,0,7.0 rot=0,-25,0`은 옛 값이니, 원본을 DSL로 다시 만들 때는 `@6.5,0,4.4 rot=0,-75,0`을 쓴다.

**본편 주사위 툰 전환**
- `Assets/Prefab/`의 `WhiteMaterial`(EmptyDice), `BlackMaterial`(BlackEmptyDice), `D8Indigo`(D8Dice)를 `DieDiceDie/Toon`으로 바꿨다(`tooncvt_prefab_dice.cs`). 값은 `Dice_*` 머티리얼과 같다(하이라이트 0.22, 외곽선 2px). 흰 주사위는 그늘색을 조금 밝게 줬다.
- EmptyDice 메시(`Dice_d6_LP`)는 서드파티 FBX 안에 있어 UV3를 넣을 수 없다. 그래서 UV3를 넣은 복사본 `Assets/Art/Dice/Meshes/Dice_d6_Outline.asset`을 만들어 EmptyDice·BlackEmptyDice의 MeshFilter를 바꿨다. 충돌은 BoxCollider라 영향이 없다. `D8Octahedron.asset`에는 UV3를 직접 추가했고, MeshCollider는 같은 메시를 그대로 쓴다(`dice_prefab_outline.cs`).
- 외곽선이 끊기지 않는 것은 임시로 폭 8px 초록 외곽선을 줘서 확인했다. 확인한 뒤 원래 값으로 되돌렸다.

**작업 중 발견한 것**
- MCP `execute_code`는 `AssetDatabase.DeleteAsset` 패턴을 막는다. 참조 검사는 `AssetDatabase.GetDependencies`로 하고, 파일 삭제는 `git rm` 뒤 `refresh_unity`로 했다.
- 비활성 오브젝트의 `Renderer.bounds`는 비어 있다. 기둥 위치처럼 원본(비활성) 좌표가 필요하면 Transform이나 메시 로컬 bounds를 써야 한다.

## 다이스 트레이 보관 홈 5개 (4차 수정, 모델링만)

설계: `docs/superpowers/specs/2026-12-03-dice-tray-hold-slots-design.md`. 나중에 지금의 보관 슬롯(`DiceFixSlot`, 트레이 오른쪽 검은 큐브 5개)을 대체할 자리다.

- `DiceTray_Casino` 북쪽 벽 바깥(+z)에 홈 띠를 붙였다(선택안 A). 굴림 영역 12×8과 벽 콜라이더는 그대로이고, 렌더 메시만 z 방향으로 8.98 → 11.38로 늘었다.
- 홈 5개: 안쪽 1.9×1.9, 깊이 0.5, 바닥 펠트, 둥근 모서리 금 테두리(quadstrip closed). 중심 x = -4.4, -2.2, 0, 2.2, 4.4, z = 5.55 (트레이 로컬). 띠 윗면 y=0.7은 벽(1.22)보다 낮은 단이다. 뒤쪽 모서리에 짧은 금 기둥과 구슬 장식, 바닥 둘레에 금 트림.
- 크기 근거: 가장 큰 주사위는 게임용 D8(`D8Dice`, 1.28)이고 45° 돌아가면 약 1.81이다. D4·EmptyDice·D8Dice·D12·D20을 45°로 돌려 넣어 확인했다. 가장 빠듯한 D8Dice가 바운딩 박스 기준으로 한 변당 0.04 남고, 정렬된 상태에서는 약 0.3 남는다(`13_hold_slots_fit_all_dice`).
- 만든 방법: DiceWorkshop 씬의 `DiceTray_Source/HoldSlots`에 UModelerX로 추가(`gen_slots.py` → DSL)하고 `tray_round.cs`로 같은 메시 에셋에 다시 구웠다. 프리팹과 GUID는 그대로다.
- 아직 안 한 것: 홈에 콜라이더와 슬롯 Transform 배치, 보관 로직 교체, Game 씬 적용. `Presentation Camera`처럼 낮은 시점에서는 홈 띠가 트레이 뒤 벽에 가려 거의 안 보인다(`14_hold_slots_presentation`). 위에서 내려다보는 Game 카메라에서는 잘 보인다.

## 남은 결정 / 다음 단계

- **Game 씬 적용은 하지 않았다.** 지금 Game 카메라는 높이 8에서 수직으로 내려다봐서 화면을 트레이가 거의 채우고, 카지노는 오른쪽 테이블 펠트 일부만 보인다(`05_game_camera_topdown`). 배경이 보이게 하려면 카메라를 기울이거나(예: `Presentation Camera`와 비슷한 3/4 시점), 롤 연출 때만 카메라를 바꾸는 방식이 필요하다. 카메라를 바꾸면 UI 배치와 주사위 클릭 판정에도 영향이 있으니 결정 후 진행한다.
- Game 씬에 넣을 때 조명이 겹친다: Game 씬의 Directional Light와 스카이박스를 끄거나 줄여야 실내 분위기가 난다.
