using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class Settings : MonoBehaviour
{
    public static Settings Instance;


    // [Header("Screw Settings")]
    public float screwUnscrewOffsetY = 1f;
    public float screwUnscrewDuration = 0.1f;
    [HideInInspector]public float screwMoveDuration = 0.2f;
    // public float screwRotateSpeed = 10f;
    // public AnimationCurve screwMoveCurve; 
    // public AnimationCurve screwUnscrewCurve;



    [Header("Background Color")]
    public Color backgroundColor = Color.white;


    [Header("Screw SFX")]
    public AudioClip unscrewSFX;
    

    private void Awake()
    {
        Instance = this;
    }
    private void OnValidate()
    {
        UpdateCameraBackgroundColor();
    }
    private void UpdateCameraBackgroundColor()
    {
        Camera.main.backgroundColor = backgroundColor;
    }
}
