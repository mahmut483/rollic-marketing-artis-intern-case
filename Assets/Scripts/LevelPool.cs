using System;
using UnityEngine;

[CreateAssetMenu(fileName = "LevelPool", menuName = "Screw Puzzle/Level Pool")]
public sealed class LevelPool : ScriptableObject
{
    [Serializable]
    public sealed class PanelPlacement
    {
        public string name;
        public Sprite sprite;
        public Vector2 position;
        [Tooltip("Screw positions relative to the center of this panel.")]
        public Vector2[] screwOffsets;
    }

    [Serializable]
    public sealed class Level
    {
        public string name;
        public Sprite board;
        public Material boardMaterial;
        public PanelPlacement[] panels;
        [Tooltip("Initially empty holes in level-local coordinates.")]
        public Vector2[] parkingSockets = Array.Empty<Vector2>();
        [Tooltip("Camera zoom for this level; 1 keeps the scene's view, 2 shows half as much.")]
        public float zoom = 1f;
    }

    [Tooltip("Background, screw color, hand cursor and result popup settings.")]
    [SerializeField] private GameConfig config;
    [SerializeField] private Sprite backdrop;
    [SerializeField] private Panel panelPrefab;
    [SerializeField] private Screw screwPrefab;
    [SerializeField] private Sprite screwSocket;
    [Tooltip("Icon in the lose popup; the arc-drop art shows a clock.")]
    [SerializeField] private Sprite outOfMovesIcon;
    [SerializeField] private Level[] levels;

    public GameConfig Config => config;
    public Sprite Backdrop => backdrop;
    public Panel PanelPrefab => panelPrefab;
    public Screw ScrewPrefab => screwPrefab;
    public Sprite ScrewSocket => screwSocket;
    public Sprite OutOfMovesIcon => outOfMovesIcon;
    public int Count => levels?.Length ?? 0;

    public Level GetLevel(int index) => levels[index];
}
