using System.Collections;
using DieDiceDie.Dialogue;
using DieDiceDie.Rolls;
using GameLogic.Enum;
using GameLogic.Manager;
using UnityEngine;

namespace DieDiceDie.PlayLoop
{
    /// <summary>
    /// Runs the play loop between screens: game start → intro beat → duel → (scorecards held) → after-duel beat →
    /// shop → after-shop beat → next duel; a lost, forfeited or cleared run ends in the run end effect and the
    /// result screen (<see cref="RunResultPanel"/>), whose "start new run" button starts the next run without a beat.
    /// <see cref="GameManager"/> only announces that a step ended (<see cref="GameManager.GameStarted"/>,
    /// <see cref="GameManager.RoundCompleted"/>, <see cref="GameManager.ShopFinished"/>); <see cref="PlayLoopFlow"/>
    /// says what comes next, and this component plays the Null dialogue beat (through <see cref="DialogueStage"/>)
    /// or the run end, and starts the next step.
    /// The run's first beat is the opening: the title's view stays, Null snaps and the spotlights come on, the
    /// camera glides to the dialogue pose; after the dialogue the view cuts to the duel as in every beat.
    /// </summary>
    public sealed class PlayLoopDirector : MonoBehaviour
    {
        [SerializeField] DialogueStage stage;
        [Tooltip("Seconds both scorecards stay open after a duel ends (scaled time: the settings pause stops it).")]
        [SerializeField, Min(0)] float resultHoldSeconds = 1.5f;
        [Tooltip("Seconds the screen darkens at the end of a run before the result screen (scaled time).")]
        [SerializeField, Min(0)] float runEndFadeSeconds = 1f;
        [Header("Opening (start button to Null's first line)")]
        [SerializeField] StageSpotlights spotlights;
        [Tooltip("Seconds the dark title view stays after start is pressed, before the finger snap (scaled time).")]
        [SerializeField, Min(0)] float openingDarkSeconds = 0.45f;
        [Tooltip("Seconds the lit view holds before the camera moves to the dialogue pose.")]
        [SerializeField, Min(0)] float openingLitSeconds = 0.6f;
        [Tooltip("Seconds the camera takes from the title pose to the dialogue pose.")]
        [SerializeField, Min(0)] float openingGlideSeconds = 0.9f;

        GameManager _game;
        RunResultPanel _resultPanel;
        int _consecutiveInterrupts;
        // True from an event until its next step starts. The run end keeps it set while the result screen waits
        // for "start new run", so events raised meanwhile are ignored; it is cleared right before the new run.
        bool _busy;

        void OnEnable()
        {
            // The GameManager may not have run Awake yet when this object is enabled first.
            _game = GameManager.Instance != null ? GameManager.Instance : FindAnyObjectByType<GameManager>();
            if (_game == null)
            {
                Debug.LogError("[PlayLoopDirector] No GameManager in the scene.", this);
                return;
            }

            _game.GameStarted += OnGameStarted;
            _game.RoundCompleted += OnRoundCompleted;
            _game.ShopFinished += OnShopFinished;
        }

        void OnDisable()
        {
            if (_game != null)
            {
                _game.GameStarted -= OnGameStarted;
                _game.RoundCompleted -= OnRoundCompleted;
                _game.ShopFinished -= OnShopFinished;
            }

            StopAllCoroutines();
            if (stage != null)
                stage.Exit();
            if (_resultPanel != null)
                _resultPanel.Hide();
            _busy = false;
        }

        void OnGameStarted(bool tutorial) =>
            Handle(tutorial ? LoopEvent.TutorialStart : LoopEvent.GameStart, afterDuel: false);

        void OnRoundCompleted() => Handle(DuelEvent(_game), afterDuel: true);

        void OnShopFinished() => Handle(LoopEvent.ShopFinished, afterDuel: false);

        void Handle(LoopEvent e, bool afterDuel)
        {
            if (_busy)
            {
                Debug.LogWarning($"[PlayLoopDirector] Ignored {e}: the previous step is still running.", this);
                return;
            }

            LoopStep step = PlayLoopFlow.Next(e, _consecutiveInterrupts);
            if (e == LoopEvent.DuelInterrupted)
                _consecutiveInterrupts++;
            else if (afterDuel)
                _consecutiveInterrupts = 0;

            _busy = true;
            StartCoroutine(Run(e, step, afterDuel));
        }

        IEnumerator Run(LoopEvent e, LoopStep step, bool afterDuel)
        {
            bool opening = e == LoopEvent.GameStart || e == LoopEvent.TutorialStart;
            if (afterDuel)
            {
                // Scaled time, so the settings pause (time scale 0) holds the scorecards too.
                if (resultHoldSeconds > 0f)
                    yield return new WaitForSeconds(resultHoldSeconds);
                _game.CloseScorecards();
            }

            if (step.Beat != DialogueTransition.None)
            {
                _game.EnterDialoguePhase();
                // After a duel, the finished duel's number and attempt: a win has already reset the attempt to 1.
                int duel = afterDuel ? _game.LastDuelNumber : _game.CurrentDuel;
                int attempt = afterDuel ? _game.LastDuelAttempt : _game.CurrentAttempt;
                var context = new DialogueContext(step.Beat, ResultOf(e), duel, attempt,
                    _game.TotalPoint, _game.OpponentTotal, afterDuel && _game.LastDuelForfeit);
                string id = DialogueSelector.Choose(context, GameMasterDialogue.HasEvent);
                _game.LogDialogue(new DialogueLogEntry(
                    new LogContext(_game.RunSeed, _game.RollCondition, duel, attempt, 0),
                    TransitionName(step.Beat), DialogueSelector.Candidates(context), id));

                if (id == null)
                {
                    Debug.LogWarning($"[PlayLoopDirector] No dialogue for the {TransitionName(step.Beat)} beat; skipping it.", this);
                }
                else
                {
                    bool done = false;
                    if (stage != null)
                        stage.Enter(keepTitlePose: opening);
                    if (opening)
                        yield return Opening();
                    if (GameMasterDialogue.TryPlay(id, () => done = true))
                        yield return new WaitUntil(() => done);
                    else
                        Debug.LogWarning($"[PlayLoopDirector] Could not show dialogue '{id}'; skipping the beat.", this);
                    if (stage != null)
                        stage.Exit();
                }
            }

            // A run that started without its opening beat (no dialogue line) still plays under the lights.
            if (opening && spotlights != null && !spotlights.IsLit)
                spotlights.TurnOn();

            if (step.RunEndEffect)
            {
                yield return RunEnd(e);
                // The player pressed "start new run" on the result screen.
                e = LoopEvent.NewRunChosen;
                step = PlayLoopFlow.Next(e, _consecutiveInterrupts);
            }

            // Free before moving on: the next step can end at once (an interrupted duel) and raise a new event.
            _busy = false;
            GoTo(e, step);
        }

        /// <summary>
        /// The opening beat before Null's first line (the stage already shows the title's view): a dark moment,
        /// the finger snap with the spotlights, a lit moment, then the camera glides to the dialogue pose.
        /// </summary>
        IEnumerator Opening()
        {
            if (openingDarkSeconds > 0f)
                yield return new WaitForSeconds(openingDarkSeconds);
            SnapLightsOn();
            if (openingLitSeconds > 0f)
                yield return new WaitForSeconds(openingLitSeconds);
            if (stage != null)
                yield return stage.GlideHome(openingGlideSeconds);
        }

        void SnapLightsOn()
        {
            if (spotlights == null || spotlights.IsLit)
                return;
            spotlights.TurnOn();
            AudioClip snap = CommonSounds.GetClip(SfxType.FINGER_SNAP);
            if (snap != null)
                SoundManager.Instance.PlaySfx(snap);
        }

        /// <summary>
        /// Run end after a loss, forfeit or cleared run (the scorecards are already closed): the screen darkens,
        /// the values and Null's line are taken, and the result screen waits for "start new run".
        /// </summary>
        IEnumerator RunEnd(LoopEvent e)
        {
            DuelResult result = ResultOf(e);
            bool cleared = result == DuelResult.Clear;

            // Chosen and logged first, so dialogue.csv has the run_end row even without a result screen. The game
            // still holds the ended run until StartNewRun; a cleared run's attempt was already reset by the win.
            var context = new DialogueContext(DialogueTransition.RunEnd, result, _game.LastDuelNumber,
                _game.LastDuelAttempt, _game.TotalPoint, _game.OpponentTotal, _game.LastDuelForfeit);
            string id = DialogueSelector.Choose(context, GameMasterDialogue.HasEvent);
            _game.LogDialogue(new DialogueLogEntry(
                new LogContext(_game.RunSeed, _game.RollCondition, _game.LastDuelNumber, _game.LastDuelAttempt, 0),
                TransitionName(DialogueTransition.RunEnd), DialogueSelector.Candidates(context), id));
            if (id == null)
                Debug.LogWarning("[PlayLoopDirector] No dialogue for the run_end result screen; Null's line stays empty.", this);

            if (_resultPanel == null)
                _resultPanel = RunResultPanel.Create();
            if (_resultPanel == null)
            {
                Debug.LogError("[PlayLoopDirector] No UI Canvas for the run result screen; starting a new run.", this);
                yield break;
            }

            yield return _resultPanel.FadeIn(cleared, runEndFadeSeconds);
            var summary = new RunResultSummary(cleared, _game.LastDuelNumber, _game.DuelCount, _game.TotalPoint,
                _game.OpponentTotal, _game.TotalGamePoint, id);

            bool chosen = false;
            _resultPanel.Show(summary, () => chosen = true);
            yield return new WaitUntil(() => chosen);
            _resultPanel.Hide();
            // Shift can toggle the (hidden) scorecards while the result screen is open; start the run with them shut.
            _game.CloseScorecards();
        }

        void GoTo(LoopEvent e, LoopStep step)
        {
            switch (step.Next)
            {
                case LoopDestination.Duel:
                    if (e == LoopEvent.ShopFinished)
                        _game.StartNextDuel();
                    else
                        _game.BeginFirstDuel(false);
                    break;
                case LoopDestination.Practice:
                    _game.BeginFirstDuel(true);
                    break;
                case LoopDestination.Shop:
                    _game.EnterShop();
                    break;
                case LoopDestination.Rematch:
                    _game.StartRematch();
                    break;
                case LoopDestination.NewRunDuel:
                    _game.StartNewRun();
                    break;
                case LoopDestination.Halt:
                    // A second interrupted duel in a row would only fail again; stay here instead of looping.
                    Debug.LogError($"[PlayLoopDirector] Halted after {e}: two duels in a row were interrupted.", this);
                    break;
                default:
                    Debug.LogError($"[PlayLoopDirector] No step for {e} -> {step.Next}.", this);
                    break;
            }
        }

        static LoopEvent DuelEvent(GameManager game)
        {
            switch (game.Outcome)
            {
                case GameManager.DuelOutcome.Win:
                    return game.RunCleared ? LoopEvent.DuelWonRunCleared : LoopEvent.DuelWon;
                case GameManager.DuelOutcome.Tie:
                    return LoopEvent.DuelTied;
                case GameManager.DuelOutcome.Loss:
                    return game.LastDuelForfeit ? LoopEvent.DuelForfeited : LoopEvent.DuelLost;
                default:
                    return LoopEvent.DuelInterrupted;
            }
        }

        static DuelResult ResultOf(LoopEvent e)
        {
            switch (e)
            {
                case LoopEvent.DuelWon: return DuelResult.Win;
                case LoopEvent.DuelWonRunCleared: return DuelResult.Clear;
                case LoopEvent.DuelTied: return DuelResult.Tie;
                case LoopEvent.DuelLost:
                case LoopEvent.DuelForfeited: return DuelResult.Loss;
                default: return DuelResult.None;
            }
        }

        /// <summary>The dialogue.csv <c>transition</c> value.</summary>
        static string TransitionName(DialogueTransition t)
        {
            switch (t)
            {
                case DialogueTransition.Intro: return "intro";
                case DialogueTransition.AfterDuel: return "after_duel";
                case DialogueTransition.AfterShop: return "after_shop";
                case DialogueTransition.RunEnd: return "run_end";
                default: return string.Empty;
            }
        }
    }
}
