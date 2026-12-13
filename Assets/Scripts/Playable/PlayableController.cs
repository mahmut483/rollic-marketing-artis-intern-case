using System.Collections;
using System.Linq;
using UnityEngine;

/// <summary>
/// Runs the screw puzzle as a playable ad: a hint hand, a Play Now button, and the moments that end
/// the playable with an end card and send the player to the store (see PlayableConfig).
/// </summary>
// Before InputDetector, so the tap that ends the playable is not also read as a tap on the end card.
[DefaultExecutionOrder(-100)]
public sealed class PlayableController : MonoBehaviour
{
    private enum Ending { KeyPanel, MoveLimit, KeyPanelDrop, GoalDropped, Won, Lost }

    [SerializeField] private PlayableConfig config;
    [SerializeField] private LevelLoader loader;
    [SerializeField] private Camera boardCamera;

    private PlayableUI ui;
    private ScrewPuzzle puzzle;
    private Panel keyPanel;
    private int moves;
    private bool ended;
    private float idleTime;
    private int pathStep;
    private int dropped;
    private int plateCount;
    private readonly System.Collections.Generic.HashSet<string> dropGoal = new System.Collections.Generic.HashSet<string>();

    internal Panel KeyPanel => keyPanel;
    internal int Moves => moves;
    internal bool Ended => ended;

    private void Awake()
    {
        if (loader == null)
            loader = FindAnyObjectByType<LevelLoader>();
        if (boardCamera == null)
            boardCamera = Camera.main;
        if (config == null || loader == null || boardCamera == null)
        {
            Debug.LogError("The Playable Controller needs a Playable Config, a Level Loader and a camera.", this);
            enabled = false;
            return;
        }

        loader.PlayableMode = true;
        loader.StartingLevel = config.levelIndex;
        loader.LevelLoaded += OnLevelLoaded;
        loader.Finished += OnFinished;
        ui = new PlayableUI(gameObject.scene, config, OpenStore);
    }

    private void OnDestroy()
    {
        if (loader != null)
        {
            loader.LevelLoaded -= OnLevelLoaded;
            loader.Finished -= OnFinished;
        }
        Unsubscribe();
        ui?.Dispose();
        Time.timeScale = 1f;
    }

    private void Unsubscribe()
    {
        if (puzzle == null)
            return;
        puzzle.ScrewLifted -= OnScrewLifted;
        puzzle.MoveCommitted -= OnMoveCommitted;
        puzzle.PanelRemoved -= OnPanelRemoved;
    }

    // Also on a restart (R), which starts the playable over.
    private void OnLevelLoaded()
    {
        StopAllCoroutines();
        Time.timeScale = 1f;
        ended = false;
        moves = 0;
        pathStep = 0;
        dropped = 0;
        loader.InputLocked = false;
        ui.ShowPlaying();

        // The old board's plates are destroyed after this, which must not count as drops.
        Unsubscribe();
        puzzle = loader.Puzzle;
        puzzle.ScrewLifted += OnScrewLifted;
        puzzle.MoveCommitted += OnMoveCommitted;
        puzzle.PanelRemoved += OnPanelRemoved;
        keyPanel = FindKeyPanel();
        plateCount = puzzle.Panels.Count;
        ui.SetCounter(dropped, plateCount, false);
        dropGoal.Clear();
        foreach (var name in config.redirectWhenDropped)
        {
            if (!string.IsNullOrEmpty(name) && puzzle.Panels.Any(panel => panel.name == name))
                dropGoal.Add(name);
            else if (!string.IsNullOrEmpty(name))
                Debug.LogWarning($"The level has no plate named \"{name}\" to drop.", this);
        }
        idleTime = config.hintAtStart ? config.idleHintSeconds : 0f;
    }

    private void Update()
    {
        if (puzzle == null)
            return;

        bool tapped = Input.GetMouseButtonDown(0);
        if (ended)
        {
            if (tapped && ui.EndCardShown)
                OpenStore(); // the whole end card is the install button
            return;
        }

        if (tapped)
        {
            idleTime = 0f;
            ui.HideHint();
            return;
        }

        idleTime += Time.unscaledDeltaTime;
        if (idleTime >= config.idleHintSeconds && TryGetHintTarget(out Vector2 target))
            ui.ShowHint(boardCamera.WorldToScreenPoint(target));
        else
            ui.HideHint();
    }

    private void OnScrewLifted(Panel panel, int pinsLeft)
    {
        if (config.redirectBeforeKeyPanel && panel != null && panel == keyPanel && pinsLeft == 1)
            End(Ending.KeyPanel, true);
    }

    private void OnMoveCommitted(Vector2 from, Vector2 to)
    {
        moves++;
        // Any screw of a scripted move counts, wherever it went; a different screw leaves the script.
        if (OnPath && Near(from, config.hintPath[pathStep].from))
            pathStep++;
        else
            pathStep = int.MaxValue;

        if (config.redirectAfterMoves > 0 && moves >= config.redirectAfterMoves)
            End(Ending.MoveLimit, true);
    }

    private void OnPanelRemoved(Panel panel)
    {
        dropped++;
        ui.SetCounter(dropped, plateCount, true);
        if (config.redirectAfterDrops > 0 && dropped >= config.redirectAfterDrops)
        {
            End(Ending.GoalDropped, false);
            return;
        }
        if (config.redirectOnKeyPanelDrop && panel == keyPanel)
            End(Ending.KeyPanelDrop, false);
        else if (dropGoal.Remove(panel.name) && dropGoal.Count == 0)
            End(Ending.GoalDropped, false);
    }

    private void OnFinished(bool won)
    {
        if (won ? config.redirectOnWin : config.redirectOnFail)
            End(won ? Ending.Won : Ending.Lost, false);
    }

    private void End(Ending ending, bool fromTap)
    {
        if (ended)
            return;

        ended = true;
        loader.InputLocked = true;
        ui.HideHint();
        if (fromTap && config.storeOnTriggerTap)
            OpenStore();
        StartCoroutine(ShowEndCard(ending));
    }

    private IEnumerator ShowEndCard(Ending ending)
    {
        yield return new WaitForSecondsRealtime(config.endCardDelay);

        // Cut mid-move, the board holds still under the card: the screw in the air, the plate still hanging.
        if (ending == Ending.KeyPanel || ending == Ending.MoveLimit)
            Time.timeScale = 0f;
        StoreRedirect.GameEnded();
        if (ending == Ending.Lost)
            ui.ShowEndCard(config.failTitle, config.failSubtitle, boardCamera);
        else
            ui.ShowEndCard(config.endCardTitle, config.endCardSubtitle, boardCamera);
    }

    private bool OnPath => config.hintPath != null && pathStep < config.hintPath.Length;

    private bool TryGetHintTarget(out Vector2 target)
    {
        target = default;
        if (puzzle.IsBusy)
            return false;

        if (OnPath)
        {
            var step = config.hintPath[pathStep];
            if (puzzle.HoldingScrew(out Vector2 held))
            {
                if (Near(held, step.from) && puzzle.IsFreeHole(step.to))
                {
                    target = step.to;
                    return true;
                }
            }
            else if (puzzle.HasScrewAt(step.from))
            {
                target = step.from;
                return true;
            }
        }

        return puzzle.TryGetHint(out target);
    }

    private static bool Near(Vector2 a, Vector2 b) => (a - b).sqrMagnitude < 0.3f * 0.3f;

    private void OpenStore() => StoreRedirect.Open(config);

    private Panel FindKeyPanel()
    {
        Panel largest = null;
        float largestArea = 0f;
        foreach (var panel in puzzle.Panels)
        {
            if (!string.IsNullOrEmpty(config.keyPanelName))
            {
                if (panel.name == config.keyPanelName)
                    return panel;
                continue;
            }

            Vector3 size = panel.Collider.bounds.size;
            if (size.x * size.y > largestArea)
            {
                largestArea = size.x * size.y;
                largest = panel;
            }
        }

        if (largest == null && !string.IsNullOrEmpty(config.keyPanelName))
            Debug.LogWarning($"The level has no plate named \"{config.keyPanelName}\"; the playable has no key plate.", this);
        return largest;
    }
}
