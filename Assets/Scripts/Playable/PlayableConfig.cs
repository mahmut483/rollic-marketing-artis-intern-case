using System;
using UnityEngine;

/// <summary>What the playable ad plays and when it sends the player to the store.</summary>
[CreateAssetMenu(fileName = "PlayableConfig", menuName = "Screw Puzzle/Playable Config")]
public sealed class PlayableConfig : ScriptableObject
{
    [Header("Store")]
    public string androidStoreUrl = "https://play.google.com/store/apps/details?id=com.example.screwpuzzle";
    public string iosStoreUrl = "https://apps.apple.com/app/id0000000000";
    [Tooltip("Off: in the Editor a redirect is only logged, so testing does not open the browser.")]
    public bool openStoreInEditor;

    [Header("Level")]
    [Tooltip("Index in the Level Pool: 0 Character, 1 Poop, 2 Trump, 3 Muscle, 4 Crown.")]
    [Min(0)] public int levelIndex = 1;
    [Tooltip("The plate the playable builds up to. Empty: the largest plate.")]
    public string keyPanelName = "";

    [Header("Store triggers")]
    [Tooltip("When the player lifts the last screw holding the key plate: one move before it falls.")]
    public bool redirectBeforeKeyPanel = true;
    [Tooltip("When the key plate has fallen out of view.")]
    public bool redirectOnKeyPanelDrop;
    [Tooltip("When this many plates have fallen out of view, any plates. 0: off.")]
    [Min(0)] public int redirectAfterDrops = 3;
    [Tooltip("When every plate named here has fallen out of view (e.g. a crown's band). Empty: off.")]
    public string[] redirectWhenDropped = Array.Empty<string>();
    [Tooltip("At this many moves (a move is a screw sent to another hole). 0: no limit.")]
    [Min(0)] public int redirectAfterMoves = 8;
    [Tooltip("When no move is left: the end card instead of the lose popup.")]
    public bool redirectOnFail = true;
    [Tooltip("When every plate has fallen.")]
    public bool redirectOnWin = true;
    [Tooltip("The tap that sets off a trigger opens the store at once. Off: only a tap on the end card does.")]
    public bool storeOnTriggerTap = true;
    [Tooltip("Real seconds between a trigger and the end card; the board then freezes under it.")]
    [Min(0f)] public float endCardDelay = 0.35f;

    [Serializable]
    public struct HintStep
    {
        [Tooltip("World position of the hole the screw comes from.")]
        public Vector2 from;
        [Tooltip("World position of the hole it goes to.")]
        public Vector2 to;
    }

    [Header("Hint hand")]
    [Tooltip("The moves the hand shows, in order. Once the player strays from them, it finds moves itself.")]
    public HintStep[] hintPath = Array.Empty<HintStep>();
    [Tooltip("Show the hand on the first screw as soon as the level opens.")]
    public bool hintAtStart = true;
    [Tooltip("Seconds without a tap before the hand shows the next move.")]
    [Min(0.5f)] public float idleHintSeconds = 4f;

    [Header("Counter")]
    [Tooltip("The fallen plates out of all of them, at the top of the screen.")]
    public bool showCounter = true;

    [Header("Texts")]
    public bool showCtaButton = true;
    public string ctaLabel = "PLAY NOW";
    public string endCardTitle = "Almost there!";
    public string endCardSubtitle = "Finish it in the game!";
    public string failTitle = "So close!";
    public string failSubtitle = "Try again in the game!";
    public string endCardButton = "PLAY NOW";
}
