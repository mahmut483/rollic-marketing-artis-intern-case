using UnityEngine;

[RequireComponent(typeof(AudioSource))]
public class InputDetector : MonoBehaviour
{
    private Camera mainCamera;
    private LevelLoader levelLoader;
    private AudioSource audioSource;
    private AudioClip screwPickup;
    private AudioClip screwSeat;
    private AudioClip panelImpact;
    private AudioClip panelDrop;
    private AudioClip panelContact;
    private float lastPanelImpactTime = float.NegativeInfinity;

    private void Start()
    {
        mainCamera = Camera.main;
        levelLoader = FindAnyObjectByType<LevelLoader>();
        audioSource = GetComponent<AudioSource>();
        screwPickup = Resources.Load<AudioClip>("ScrewSfx/ScrewPickup");
        screwSeat = Resources.Load<AudioClip>("ScrewSfx/ScrewSeat");
        panelImpact = Resources.Load<AudioClip>("ScrewSfx/PanelImpact");
        panelDrop = Resources.Load<AudioClip>("ScrewSfx/PanelDrop"); // the second-to-last ding of drop.mp3
        panelContact = Resources.Load<AudioClip>("ScrewSfx/PanelContact"); // contact.mp3 without its lead-in silence

        var hand = Resources.Load<GameObject>("Marketing/MarketingHandCanvas");
        if (hand != null)
            Instantiate(hand);
    }

    private void Update()
    {
        if (levelLoader != null && !levelLoader.IsInputBlocked && Input.GetMouseButtonDown(0))
            levelLoader.Puzzle?.Click(mainCamera.ScreenToWorldPoint(Input.mousePosition));
    }

    internal void PlayLiftSound() => PlaySound(screwPickup);

    internal void PlaySeatSound() => PlaySound(screwSeat);

    internal void PlayPanelDrop() => PlaySound(panelDrop);

    /// <summary>A loose panel hit something: contact.mp3 against another panel, the knock against a screw.</summary>
    internal void PlayPanelImpact(float speed, bool hitPanel)
    {
        AudioClip clip = hitPanel ? panelContact : panelImpact;
        if (clip == null || speed < 0.25f || Time.time - lastPanelImpactTime < 0.12f)
            return;

        lastPanelImpactTime = Time.time;
        float volume = Mathf.Lerp(0.3f, 1f, Mathf.InverseLerp(0.25f, 3f, speed));
        audioSource.PlayOneShot(clip, volume);
    }

    private void PlaySound(AudioClip clip)
    {
        if (clip != null)
            audioSource.PlayOneShot(clip);
    }
}
