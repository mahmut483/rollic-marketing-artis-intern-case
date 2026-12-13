using System;
using ScrewJam.Marketing;
using UnityEngine;

public sealed class LevelLoader : MonoBehaviour
{
    private enum Outcome { Playing, Won, Lost }

    [SerializeField] private LevelPool pool;
    [SerializeField] private Camera boardCamera;
    private float defaultOrthoSize;
    [SerializeField, Min(0)] private int startingLevel;
    [Header("Result")]
    [Tooltip("Seconds the board must sit idle with no move left before the lose popup opens.")]
    [SerializeField, Min(0f)] private float stuckDelay = 0.6f;
    [Tooltip("Pause after the last panel leaves the view before the win popup opens.")]
    [SerializeField, Min(0f)] private float winPause = 0.35f;

    private Transform levelRoot;
    private SpriteRenderer backdrop;
    private int activeLevel;
    private LevelSelectionMenu levelMenu;
    private LevelResultScreen results;
    private InputDetector inputDetector;
    private Material plateCutout;
    private Outcome outcome;
    private float outcomeTimer;

    internal ScrewPuzzle Puzzle { get; private set; }
    internal int ActiveLevel => activeLevel;
    internal bool IsMenuOpen => levelMenu != null && levelMenu.IsOpen;
    internal bool IsInputBlocked => IsMenuOpen || InputLocked || outcome != Outcome.Playing;

    /// <summary>Set by a playable: no level menu or level skipping, no result popups, no hand cursor.</summary>
    internal bool PlayableMode { get; set; }
    /// <summary>Stops board clicks, e.g. under a playable's end card.</summary>
    internal bool InputLocked { get; set; }
    internal int StartingLevel { get => startingLevel; set => startingLevel = value; }
    /// <summary>Raised after every load, a restart included; Puzzle is the new board.</summary>
    internal event Action LevelLoaded;
    /// <summary>The level ended: true when every plate fell, false when no move is left.</summary>
    internal event Action<bool> Finished;

    private void Start()
    {
        inputDetector = FindAnyObjectByType<InputDetector>();
        if (!LoadLevel(startingLevel))
        {
            Debug.LogError($"Cannot load level {startingLevel}. Check the Level Loader and Level Pool.", this);
            return;
        }

        if (pool.Config != null)
            pool.Config.Changed += ApplyConfig;
        ApplyConfig();

        levelMenu = new LevelSelectionMenu(this, pool);
        results = new LevelResultScreen(gameObject.scene, pool.OutOfMovesIcon,
            () => LoadLevel((activeLevel + 1) % pool.Count),
            () => LoadLevel(activeLevel));
    }

    private void Update()
    {
        if (levelMenu == null)
            return;

        if (!IsMenuOpen)
        {
            Puzzle?.Tick();
            UpdateOutcome();
        }

        if (PlayableMode)
        {
            if (Input.GetKeyDown(KeyCode.R))
                LoadLevel(activeLevel);
        }
        else if (Input.GetKeyDown(KeyCode.L))
        {
            if (levelMenu.IsOpen)
                levelMenu.Close();
            else
                levelMenu.Open(activeLevel);
        }
        else if (levelMenu.IsOpen && Input.GetKeyDown(KeyCode.Escape))
            levelMenu.Close();
        else if (!levelMenu.IsOpen && Input.GetKeyDown(KeyCode.R))
            LoadLevel(activeLevel); // restart the current level
        else if (!levelMenu.IsOpen && pool.Count > 1 && Input.GetKeyDown(KeyCode.Tab))
            LoadLevel((activeLevel + 1) % pool.Count);
    }

    private void UpdateOutcome()
    {
        if (outcome != Outcome.Playing || Puzzle == null)
            return;

        if (Puzzle.IsSolved)
        {
            outcomeTimer += Time.deltaTime;
            if (outcomeTimer >= winPause)
            {
                outcome = Outcome.Won;
                Finished?.Invoke(true);
                if (!PlayableMode && (Config == null || Config.showWinPopup))
                    results.ShowWin(activeLevel + 1);
            }
            return;
        }

        // With the lose popup off, being stuck changes nothing: the game just goes on.
        // A playable always hears about it; it shows its own end card.
        bool reportStuck = PlayableMode || Config == null || Config.showLosePopup;
        if (Puzzle.IsSettled && !Puzzle.HasMoves() && reportStuck)
        {
            outcomeTimer += Time.deltaTime;
            if (outcomeTimer >= stuckDelay)
            {
                outcome = Outcome.Lost;
                Finished?.Invoke(false);
                if (!PlayableMode)
                    results.ShowLose();
            }
        }
        else
            outcomeTimer = 0f;
    }

    private void OnDestroy()
    {
        if (pool != null && pool.Config != null)
            pool.Config.Changed -= ApplyConfig;
        levelMenu?.Dispose();
        results?.Dispose();
    }

    public bool LoadLevel(int index)
    {
        if (pool == null || boardCamera == null || index < 0 || index >= pool.Count)
            return false;

        var level = pool.GetLevel(index);
        if (level == null || level.board == null || level.panels == null || pool.PanelPrefab == null ||
            pool.ScrewPrefab == null || pool.ScrewSocket == null)
            return false;

        foreach (var panel in level.panels)
        {
            if (panel == null || panel.sprite == null || panel.screwOffsets == null || panel.screwOffsets.Length == 0)
                return false;
        }

        if (plateCutout == null)
            plateCutout = Resources.Load<Material>("PlateCutout");

        if (levelRoot != null)
        {
            levelRoot.gameObject.SetActive(false);
            Destroy(levelRoot.gameObject);
        }

        levelRoot = CreateGroup(level.name, transform);
        if (defaultOrthoSize <= 0f)
            defaultOrthoSize = boardCamera.orthographicSize;
        boardCamera.orthographicSize = defaultOrthoSize / (level.zoom > 0f ? level.zoom : 1f);
        backdrop = pool.Backdrop != null ? CreateSprite("Backdrop", pool.Backdrop, -120) : null;

        var board = CreateSprite("Board", level.board, -100);
        if (level.boardMaterial != null)
            board.sharedMaterial = level.boardMaterial;
        FitBackdrop();

        Puzzle = new ScrewPuzzle(pool.ScrewSocket,
            inputDetector != null ? inputDetector.PlayLiftSound : null,
            inputDetector != null ? inputDetector.PlaySeatSound : null);
        Transform holes = CreateGroup("Holes", levelRoot);
        foreach (Vector2 position in level.parkingSockets)
            Puzzle.AddSocket(holes, position);

        Panel.ResetDrawOrder();
        Transform panels = CreateGroup("Panels", levelRoot);
        Transform screws = CreateGroup("Screws", levelRoot);
        float largestPanel = 0f;
        foreach (var placement in level.panels)
        {
            SpawnPanel(placement, panels, screws, holes);
            largestPanel = Mathf.Max(largestPanel, placement.sprite.bounds.size.magnitude);
        }
        ResolvePanelOverlaps(panels);
        KillZone.Create(levelRoot, boardCamera, largestPanel);

        ApplyConfig();
        activeLevel = index;
        outcome = Outcome.Playing;
        outcomeTimer = 0f;
        results?.Hide();
        LevelLoaded?.Invoke();
        return true;
    }

    private GameConfig Config => pool != null ? pool.Config : null;

    // Background, screw color and hand cursor; called on load and whenever the config is edited.
    private void ApplyConfig()
    {
        if (Config == null || boardCamera == null || levelRoot == null)
            return;

        boardCamera.backgroundColor = Config.backgroundColor;
        if (backdrop != null)
        {
            backdrop.enabled = Config.useBackdropImage;
            backdrop.color = Config.backdropTint;
        }
        foreach (var screw in levelRoot.GetComponentsInChildren<Screw>(true))
        foreach (var sprite in screw.GetComponentsInChildren<SpriteRenderer>(true))
            ScrewTint.Apply(sprite, Config.screwColor);
        // A playable runs on a touch screen: its hint hand replaces the cursor (H still shows it).
        MarketingHandView.Shown = Config.showMarketingHand && !PlayableMode;
    }

    private void LateUpdate()
    {
        FitBackdrop();
    }

    private void FitBackdrop()
    {
        if (backdrop == null)
            return;

        Vector3 cameraCenter = boardCamera.transform.position;
        Vector3 spriteSize = backdrop.sprite.bounds.size;
        float height = boardCamera.orthographicSize * 2.02f;
        backdrop.transform.position = new Vector3(cameraCenter.x, cameraCenter.y, levelRoot.position.z);
        backdrop.transform.localScale = new Vector3(height * boardCamera.aspect / spriteSize.x, height / spriteSize.y, 1f);
    }

    private SpriteRenderer CreateSprite(string name, Sprite sprite, int order)
    {
        var renderer = CreateGroup(name, levelRoot).gameObject.AddComponent<SpriteRenderer>();
        renderer.sprite = sprite;
        renderer.sortingOrder = order;
        return renderer;
    }

    private void SpawnPanel(LevelPool.PanelPlacement placement, Transform panels, Transform screwGroup, Transform holes)
    {
        Panel panel = Instantiate(pool.PanelPrefab, panels);
        panel.name = placement.name;
        panel.transform.localPosition = placement.position;
        panel.transform.localScale = Vector3.one;

        int screwLayer = (int)pool.ScrewPrefab.layer + 10;
        float holeRadius = pool.ScrewSocket.bounds.extents.x * ScrewPuzzle.HoleScale * (5f / 6f);
        panel.Mount(placement.sprite, placement.screwOffsets, screwLayer, plateCutout, holeRadius, inputDetector);
        Puzzle.AddPanel(panel);
        for (int i = 0; i < placement.screwOffsets.Length; i++)
        {
            Vector2 position = placement.position + placement.screwOffsets[i];
            Screw screw = Instantiate(pool.ScrewPrefab, screwGroup);
            screw.name = $"{placement.name} Screw {i + 1}";
            screw.transform.localPosition = position;
            Puzzle.AddSocket(holes, position, panel, screw.GetComponentInChildren<ScrewBody>());
        }
    }

    private static void ResolvePanelOverlaps(Transform panelGroup)
    {
        var panels = panelGroup.GetComponentsInChildren<Panel>();
        Physics2D.SyncTransforms();
        for (int i = 0; i < panels.Length; i++)
        for (int j = i + 1; j < panels.Length; j++)
        {
            var first = panels[i];
            var second = panels[j];
            if (first.Collider.gameObject.layer != second.Collider.gameObject.layer)
                continue;

            while (Physics2D.Distance(first.Collider, second.Collider).distance < -0.005f)
            {
                bool firstAdjusted = first.IncreaseColliderInset();
                bool secondAdjusted = second.IncreaseColliderInset();
                if (!firstAdjusted && !secondAdjusted)
                    break;
            }
        }
    }

    private static Transform CreateGroup(string name, Transform parent)
    {
        Transform group = new GameObject(name).transform;
        group.SetParent(parent, false);
        return group;
    }
}
