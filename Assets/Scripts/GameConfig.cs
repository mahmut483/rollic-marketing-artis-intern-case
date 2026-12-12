using System;
using UnityEngine;

/// <summary>Game-wide look and flow settings. Changes apply at once, also in Play mode.</summary>
[CreateAssetMenu(fileName = "GameConfig", menuName = "Screw Puzzle/Game Config")]
public sealed class GameConfig : ScriptableObject
{
    [Header("Background")]
    [Tooltip("On: the gradient backdrop image, tinted by Backdrop Tint. Off: a plain Background Color.")]
    public bool useBackdropImage = true;
    [Tooltip("Multiplies the backdrop image; white keeps it as drawn.")]
    public Color backdropTint = Color.white;
    [Tooltip("The plain color shown when the backdrop image is off.")]
    public Color backgroundColor = new Color32(49, 41, 110, 255);

    [Header("Screws")]
    [Tooltip("Recolors the screw heads, keeping their light and shade. The default is the original turquoise.")]
    public Color screwColor = ScrewTint.OriginalColor;

    [Header("Marketing")]
    [Tooltip("Show the hand cursor (H still toggles it while playing).")]
    public bool showMarketingHand = true;

    [Header("Result")]
    [Tooltip("Open the win popup when every plate has fallen.")]
    public bool showWinPopup = true;
    [Tooltip("Open the lose popup when no move is left. Off: the game just goes on.")]
    public bool showLosePopup = true;

    /// <summary>Raised when a value is edited in the inspector.</summary>
    public event Action Changed;

    private void OnValidate() => Changed?.Invoke();
}
