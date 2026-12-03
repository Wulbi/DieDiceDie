# Special Yacht Categories Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Let the pencil shop swap Choice / 4 of a Kind / Full House / Small & Large Straight / Yacht onto the player's scorecard (3 weighted random offers per shop visit) and play the duel to the end.

**Architecture:** Scoring stays in `YachtScoreRules`. A new pure class `CategoryOfferDrawer` draws offers from a weight table; `GameManager` draws once per shop entry from a new run-seeded stream and validates swaps against those offers. `GameMasterTurnPlanner` gets a per-category keep rule so Null can reroll toward any category.

**Tech Stack:** Unity 6000.3.10f1, C#, NUnit EditMode tests (`Assets/Tests/Editor`, asmdef `DieDiceDie.Score.Tests`).

**Spec:** `docs/superpowers/specs/2026-12-04-special-yacht-categories-design.md`

## Global Constraints
- Scores: numbers = sum of that face; Choice, 4 of a Kind, Full House = sum of all 5 dice; Small Straight 15; Large Straight 30; Yacht 50. A Yacht (5 same) also counts as Full House.
- Default offer weights: ONES..SIXES 10 each, CHOICE 6, SSTRAIGHT 4, FOURKIND 3, FULLHOUSE 3, LSTRAIGHT 2, YACHT 1. 3 distinct offers per visit.
- Existing random streams (`_profileRandom`, `_opponentRollRandom`, `_playerRollRandom`) keep their derivation order; the shop stream is derived after them.
- Do not change the look of `PencilShopPanel` (another session is redesigning it); only its candidate data source.
- Test run: `"C:/Program Files/Unity/Hub/Editor/6000.3.10f1/Editor/Unity.exe" -batchmode -projectPath <worktree> -runTests -testPlatform EditMode -testResults <scratch>/results.xml -logFile <scratch>/log.txt` (no `-quit`). Baseline 117 passing.
- Commit messages in English ending with `Co-Authored-By: Claude Opus 5.5 <noreply@anthropic.com>`. Never commit Packages/, ProjectSettings/, .claude/, Assets/_Recovery*.

## Review Focus
- Weight table with fewer than 3 positive-weight categories → drawer returns as many as it can, never loops forever or duplicates.
- Swap request for a category not in this visit's offers (stale UI) → rejected.
- Swapping a slot to the category it already holds → rejected (offer still usable for another slot).
- Null keep rule on a hand that already satisfies its category (full house, large straight) → no reroll wasted.
- A Yacht hand scored in FULLHOUSE / FOURKIND / CHOICE / matching number → all valid non-zero.

---

### Task 1: Full House accepts Yacht + tests for all 12 categories

**Files:**
- Modify: `Assets/Scripts/UI/Container/YachtScoreRules.cs` (`HasFullHouse`)
- Create: `Assets/Tests/Editor/YachtScoreRulesTests.cs`

- [ ] **Step 1: Write tests** (`[TestCase]` per row; helper `Score(cat, params int[] dice)` asserts `TryCalculate` true):
  - ONES [1,1,2,3,1] = 3; SIXES [6,6,6,2,1] = 18; CHOICE [1,2,3,4,6] = 16
  - FOURKIND [3,3,3,3,5] = 17; [3,3,3,5,5] = 0; [4,4,4,4,4] = 20
  - FULLHOUSE [2,2,5,5,5] = 19; [2,2,5,5,6] = 0; **[4,4,4,4,4] = 20**
  - SSTRAIGHT [1,2,3,4,6] = 15; [3,4,5,6,6] = 15; [1,2,3,5,6] = 0
  - LSTRAIGHT [1,2,3,4,5] = 30; [2,3,4,5,6] = 30; [1,2,3,4,6] = 0
  - YACHT [6,6,6,6,6] = 50; [6,6,6,6,5] = 0
  - Full-hand categories with 4 dice → `TryCalculate` false; NONE → false.
- [ ] **Step 2:** Run tests; expect only the FULLHOUSE-yacht case to fail.
- [ ] **Step 3:** In `HasFullHouse`, return true when `GetMaxSameCount(dice) >= 5`.
- [ ] **Step 4:** Run tests; all pass.
- [ ] **Step 5:** Commit `feat: count a Yacht as a Full House and test all categories`.

### Task 2: CategoryOfferDrawer

**Files:**
- Create: `Assets/Scripts/Score/CategoryOfferDrawer.cs` (namespace `DieDiceDie.Score`)
- Create: `Assets/Tests/Editor/CategoryOfferDrawerTests.cs`

**Interfaces (produces):**
```csharp
[Serializable] public struct CategoryOfferWeight { public YachtPointEnum category; [Min(0)] public int weight; }
public static class CategoryOfferDrawer {
    public const int DefaultOfferCount = 3;
    public static CategoryOfferWeight[] CreateDefaultWeights();
    // playerCategories: hook for future strategy-based adjustment; unused now.
    public static List<YachtPointEnum> Draw(IReadOnlyList<CategoryOfferWeight> weights,
        IReadOnlyList<YachtPointEnum> playerCategories, int count, System.Random random);
}
```
Weighted sampling without replacement; skips NONE, non-defined enums, weight ≤ 0; duplicate entries for one category are summed.

- [ ] **Step 1: Write tests**
  - `CreateDefaultWeights` matches the Global Constraints table exactly (12 entries).
  - `Draw` with defaults returns 3 distinct, non-NONE categories.
  - Same seed → same list.
  - Only 2 positive weights, count 3 → returns those 2.
  - Weight-0 category never drawn (1000 seeds).
  - Frequency: over 20000 draws of count 1 with defaults, ONES ≈ 10/58 and YACHT ≈ 1/58 within ±1.5 percentage points.
- [ ] **Step 2:** Run; fails (type missing).
- [ ] **Step 3:** Implement.
- [ ] **Step 4:** Run; pass.
- [ ] **Step 5:** Commit `feat: add weighted category offer drawer`.

### Task 3: Shop wiring (GameManager, catalog, pencil shop)

**Files:**
- Modify: `Assets/Scripts/Managers/GameManager.cs`
- Modify: `Assets/Resources/YachtPointPanelCatalog.asset` (add keys 6..11 → same prefab guid `e65e96c4b40db4b40b09472691f694d0`, fileID `5652389876737193519`; `m_keys` hex becomes `000000000100000002000000030000000400000005000000060000000700000008000000090000000a0000000b000000`)
- Modify: `Assets/Scripts/UI/Panel/PencilShopPanel.cs` (`RebuildCandidateButtons` loop source only)
- Modify: `Assets/Scripts/UI/Container/YachtScoreRules.cs` (remove `IsContainerCategory` if unused; rename `ContainerCategories` → keep as default number list used by `GameMasterScoreProfile`)
- Test: `Assets/Tests/Editor/UIResourceTests.cs` (add catalog test)

**Interfaces:**
- Consumes: `CategoryOfferDrawer.Draw`, `CreateDefaultWeights`.
- Produces: `public IReadOnlyList<YachtPointEnum> GameManager.PencilOffers`; `TryReplaceYachtPointType(int, YachtPointEnum)` now requires `newType ∈ PencilOffers`.

- [ ] **Step 1: Test** `YachtPointPanelCatalog_HasPanelForEveryCategory`: `Resources.Load<YachtPointPanelCatalog>("YachtPointPanelCatalog")` returns a prefab for every enum value except NONE.
- [ ] **Step 2:** Run; fails for CHOICE.
- [ ] **Step 3:** Edit the asset; run; pass.
- [ ] **Step 4:** GameManager: `[SerializeField] CategoryOfferWeight[] pencilOfferWeights = CategoryOfferDrawer.CreateDefaultWeights();`, `System.Random _shopRandom` derived in `ResetGameProgress` after `_playerRollRandom`, `readonly List<YachtPointEnum> _pencilOffers`. On Shop entry (`ContinueFromRoundResult` Win branch) refill `_pencilOffers` via `Draw(..., _activeYachtPointTypes, DefaultOfferCount, _shopRandom)`; clear it in `ResetGameProgress`. `TryReplaceYachtPointType` replaces the `IsContainerCategory` check with `_pencilOffers.Contains(newType)`.
- [ ] **Step 5:** PencilShopPanel iterates `GameManager.Instance.PencilOffers` instead of `ContainerCategories`.
- [ ] **Step 6:** Run full EditMode suite; all pass.
- [ ] **Step 7:** Commit `feat: offer three weighted categories in the pencil shop`.

### Task 4: Null keep rule for every category

**Files:**
- Modify: `Assets/Scripts/Score/GameMasterTurnPlanner.cs`
- Test: `Assets/Tests/Editor/GameMasterTurnPlannerTests.cs`

**Interfaces (produces):** `public static bool[] ChooseKeep(YachtPointEnum category, IReadOnlyList<int> values)`; `PlanFaces` rerolls every die where keep is false and stops when all are kept.

Rules: number = dice equal to that face; CHOICE = value ≥ 4; FOURKIND / YACHT = all dice of the most common face (tie → higher face); FULLHOUSE = up to 3 of the most common face and up to 2 of the next (count desc, face desc); SSTRAIGHT windows {1-4, 2-5, 3-6}, LSTRAIGHT {1-5, 2-6}: pick the window containing the most distinct faces (tie → higher window), keep one die per present face.

- [ ] **Step 1: Tests**
  - ONES [1,3,1,6,2] → keep [T,F,T,F,F]
  - CHOICE [1,4,6,3,5] → [F,T,T,F,T]
  - FOURKIND [2,5,5,2,5] → [F,T,T,F,T]
  - FULLHOUSE [3,3,3,3,6] → [T,T,T,F,T]; [2,2,5,5,5] → all T
  - SSTRAIGHT [1,2,2,4,6] → keeps one 1, one 2, the 4 (window 1-4, 3 faces; ties with 2-5? {2,4}=2 → 1-4 wins); [3,4,5,6,1] → all of 3,4,5,6 kept, 1 dropped
  - LSTRAIGHT [1,2,3,4,5] → all T
  - Existing planner tests still pass (number-category behaviour unchanged).
- [ ] **Step 2:** Run; fails.
- [ ] **Step 3:** Implement `ChooseKeep`; replace the `keepValue` switch in `PlanFaces`.
- [ ] **Step 4:** Run full suite; pass.
- [ ] **Step 5:** Commit `feat: let Null reroll toward any Yacht category`.

### Task 5: Play-through and screenshots

- [ ] Open the worktree project in Unity (or ask the user), win duel 1, in the pencil shop swap a slot to a special category, play duel 2 to the end scoring that slot.
- [ ] Save `docs/thesis-screenshots/categories/01_pencil_offers.png`, `02_scorecard_special.png`, `03_special_scored.png`, `04_duel_end.png`.
- [ ] Commit `docs: add category swap screenshots`.
