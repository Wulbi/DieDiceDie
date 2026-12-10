# DieDiceDie

## Step 1 — Physics dice roll (current)

Scene: `Assets/Scenes/Game.unity`

Hierarchy (`Game.unity`):

```
GameManager
DiceTray                    ← position (0, 0, 0.5) — same as Legacy YachtDice
├── DiceRoot                ← spawned dice parent
├── TrayBounds              ← physics floor + walls (edit in Inspector)
│   ├── Floor
│   └── Wall_North / South / East / West
└── DiceTable               ← visual table (collider disabled)
```

- **GameManager** (`SingletonBehaviour<GameManager>`): `templateDice[]` (DieStaging 참조), `DiceTray` reference
- **PlayerDiceLoadout** (`Dice/`): 플레이어 주사위의 유일한 데이터(종류·면 값, 추가/교체/면 수정, `Changed`, `Snapshot`/`Restore`). GameManager가 하나를 갖고 런 시작 스냅샷으로 되돌리며, 시뮬레이터 `PlayerLoadout.Dice`도 같은 모델. `PlayerDiceViews`가 이 데이터로 DieStaging 템플릿을 만든다(템플릿에서 데이터를 읽지 않음)
- **Space**: DieStaging 템플릿을 복제해 트레이에 올리고 굴림
- **DiceTray**: `DieStaging` 템플릿 유지, `SpawnDiceFromTemplates()`로 `DiceRoot`에 복제본 생성
- **DiceTray**: creates tray walls at runtime (`TrayBounds`), keeps dice inside
- **Die**: `Rigidbody` + `Collider`, dice collide with each other and walls

Assign `Prefabs/Yacht/YachtDie` (or any die mesh prefab) on GameManager.

## Legacy Yacht Dice

Previous full UI/rules prototype lives under `Assets/Scripts/Legacy/` and scene `YachtDice.unity`.
