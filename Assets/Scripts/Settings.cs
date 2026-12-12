using UnityEngine;

public class Settings : MonoBehaviour
{
    private static Settings instance;

    // Found on demand: with domain reload disabled in Enter Play Mode Options, a recompile
    // clears the static while Awake is not run again.
    public static Settings Instance => instance != null ? instance : instance = FindAnyObjectByType<Settings>();

    public float screwUnscrewOffsetY = 1f;
    [Tooltip("Additional height when a screw is lifted above the board.")]
    public float screwLiftExtra = 0.20f;
    public float screwUnscrewDuration = 0.1f;

    internal float ScrewLiftHeight => screwUnscrewOffsetY + screwLiftExtra;

    private void Awake()
    {
        instance = this;
    }
}
