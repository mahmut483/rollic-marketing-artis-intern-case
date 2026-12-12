using System.Collections.Generic;
using DG.Tweening;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// The press feel shared by every button: the button shrinks a little and its background art goes
/// slightly darker while the finger is down. Both the amounts and the things they apply to are
/// serialized, so a button that needs to behave differently can be changed on its own inspector.
/// <para>
/// Brought over from the project this art was authored in, <b>keeping its original GUID</b>. That is the
/// whole reason the thirty-four components on the shipped buttons still resolve: they were authored against
/// this script, and a new GUID would have meant re-picking every scaled node and darkened graphic by hand.
/// </para>
/// <para>
/// Left in the global namespace for the same reason as <c>UIGradient</c>, which it reaches into: the
/// prefabs already name it, and a namespace is one more thing that has to agree.
/// </para>
/// </summary>
[DisallowMultipleComponent]
public class ButtonPressEffect : MonoBehaviour, IPointerDownHandler, IPointerUpHandler
{
    [Header("Scale")]
    /// <summary>What shrinks. Usually the node holding the button's Bg, so the frame stays put.</summary>
    public List<Transform> scaled = new List<Transform>();

    /// <summary>How far the button shrinks while held. X and Y are separate so a wide button can
    /// squash differently from a square one.</summary>
    public Vector2 pressedScale = new Vector2(0.95f, 0.95f);

    [Header("Darken")]
    /// <summary>The graphics that tint down. Filled in with the button's inner node when the
    /// component is added.</summary>
    public List<Graphic> darkened = new List<Graphic>();

    /// <summary>How much of the original colour survives the press. 1 is no change.</summary>
    [Range(0f, 1f)] public float pressedBrightness = 0.9f;

    [Header("Timing")]
    /// <summary>Kept short - this is a press, not an animation.</summary>
    public float duration = 0.06f;

    private Vector3[] restScale;
    private Color[] restColor;

    /// <summary>
    /// A gradient writes its own colour into every vertex and keeps only the alpha from the graphic,
    /// so tinting the graphic alone does nothing. Where a graphic has one, its two colours are
    /// darkened instead.
    /// </summary>
    private UIGradient[] gradients;

    private Color[] restTop, restBottom;

    private bool held;

    /// <summary>
    /// Start rather than Awake, and that matters here: <c>UiThemeRoot</c> paints the theme onto these
    /// graphics in its own Awake, and the order between two Awakes is undefined. Caching first would record
    /// the colour the prefab was saved with, and releasing a press would then repaint the button to it -
    /// visibly wrong on any button the theme recolours. Start runs after every Awake, so by then the colours
    /// are the ones on screen.
    /// </summary>
    private void Start()
    {
        restScale = new Vector3[scaled.Count];
        for (int i = 0; i < scaled.Count; i++)
            if (scaled[i]) restScale[i] = scaled[i].localScale;

        restColor = new Color[darkened.Count];
        gradients = new UIGradient[darkened.Count];
        restTop = new Color[darkened.Count];
        restBottom = new Color[darkened.Count];

        for (int i = 0; i < darkened.Count; i++)
        {
            if (!darkened[i]) continue;

            restColor[i] = darkened[i].color;
            gradients[i] = darkened[i].GetComponent<UIGradient>();

            if (!gradients[i]) continue;

            restTop[i] = gradients[i].TopColor;
            restBottom[i] = gradients[i].BottomColor;
        }
    }

    public void OnPointerDown(PointerEventData _) => Press(true, duration);

    public void OnPointerUp(PointerEventData _) => Press(false, duration);

    /// <summary>A button hidden mid-press would otherwise come back pressed.</summary>
    private void OnDisable()
    {
        if (held) Press(false, 0f);
    }

    private void Press(bool down, float time)
    {
        if (held == down && time > 0f) return;
        held = down;

        // The popups run on unscaled time and some of them pause the game, so the press has to as
        // well or it would freeze half way.
        for (int i = 0; i < scaled.Count; i++)
        {
            if (!scaled[i]) continue;

            scaled[i].DOKill();
            Vector3 to = down
                ? new Vector3(restScale[i].x * pressedScale.x, restScale[i].y * pressedScale.y,
                              restScale[i].z)
                : restScale[i];

            if (time <= 0f) scaled[i].localScale = to;
            else scaled[i].DOScale(to, time).SetUpdate(true);
        }

        for (int i = 0; i < darkened.Count; i++)
        {
            if (!darkened[i]) continue;

            if (gradients[i]) Tint(gradients[i], i, down, time);
            else Tint(darkened[i], i, down, time);
        }
    }

    private void Tint(Graphic g, int i, bool down, float time)
    {
        g.DOKill();
        Color to = down ? Dim(restColor[i]) : restColor[i];

        if (time <= 0f) g.color = to;
        else g.DOColor(to, time).SetUpdate(true);
    }

    private void Tint(UIGradient gradient, int i, bool down, float time)
    {
        Color top = down ? Dim(restTop[i]) : restTop[i];
        Color bottom = down ? Dim(restBottom[i]) : restBottom[i];

        DOTween.Kill(gradient);

        if (time <= 0f)
        {
            gradient.TopColor = top;
            gradient.BottomColor = bottom;
            return;
        }

        DOTween.To(() => gradient.TopColor, _c => gradient.TopColor = _c, top, time)
               .SetTarget(gradient).SetUpdate(true);
        DOTween.To(() => gradient.BottomColor, _c => gradient.BottomColor = _c, bottom, time)
               .SetTarget(gradient).SetUpdate(true);
    }

    /// <summary>Darkens a colour without touching how see-through it is.</summary>
    private Color Dim(Color c)
    {
        return new Color(c.r * pressedBrightness, c.g * pressedBrightness, c.b * pressedBrightness,
                         c.a);
    }

    /// <summary>Picks sensible targets the moment the component is dropped on a button.</summary>
    private void Reset()
    {
        Transform inner = Inner(transform);
        scaled = new List<Transform> { inner };
        darkened = new List<Graphic>(inner.GetComponentsInChildren<Graphic>(true));
    }

    /// <summary>
    /// The part of a button that reacts to a press: the node holding its Bg. That node carries the
    /// background layers and the icon or label, and leaves the frame and drop shadow outside, which
    /// is why the whole thing can be scaled without the border moving with it. Falls back to the
    /// button itself for anything built differently.
    /// </summary>
    public static Transform Inner(Transform button)
    {
        foreach (Transform t in button.GetComponentsInChildren<Transform>(true))
            if ((t.name == "Bg" || t.name == "BG") && t.parent) return t.parent;

        return button;
    }
}
