using System;
using DG.Tweening;
using UnityEngine;

[RequireComponent(typeof(CircleCollider2D))]
public class ScrewBody : MonoBehaviour
{
    [SerializeField] private Transform visual;
    [SerializeField] private Transform head;
    [SerializeField] private SpriteRenderer shaft;

    // A screw in hand draws over everything on the board, loose panels included.
    private const int CarriedOrder = 30000;
    // The seat click starts this much before the head lands, so its attack lines up with the landing.
    private const float SeatSoundLead = 0.03f;

    private CircleCollider2D pin;
    private SpriteRenderer[] sprites;
    private int[] restingOrders;
    private int drawnAbove = int.MinValue; // the order DrawAbove last used; MinValue when resting
    private Sequence motion;
    private Vector3 restingPosition;
    private Quaternion restingHeadRotation;
    private Vector3 shaftScale;
    private bool lifted;

    internal Collider2D Pin => pin;

    internal bool PinIsAt(Vector2 position)
    {
        return pin.enabled && ((Vector2)transform.parent.position - position).sqrMagnitude < 0.0001f;
    }

    internal void ReservePinAt(Vector3 position)
    {
        Vector3 visualPosition = visual.position;
        Transform root = transform.parent;
        root.position = new Vector3(position.x, position.y, root.position.z);
        visual.position = visualPosition;
    }

    private void Awake()
    {
        pin = GetComponent<CircleCollider2D>();
        if (head == null)
            head = visual;

        restingPosition = visual.localPosition;
        restingHeadRotation = head.localRotation;
        if (shaft != null)
        {
            shaftScale = shaft.transform.localScale;
            shaft.enabled = false;
        }
    }

    internal bool Lift()
    {
        if (lifted)
            return false;

        lifted = true;
        DrawAbove(CarriedOrder);
        var settings = Settings.Instance;
        float duration = settings.screwUnscrewDuration;
        float startY = visual.position.y;
        float targetY = startY + settings.ScrewLiftHeight;

        // The pin remains seated and supports falling panels until a destination is chosen.
        motion = DOTween.Sequence().SetLink(transform.parent.gameObject);
        motion.Append(visual.DOMoveY(startY - 0.025f, 0.055f).SetEase(Ease.OutQuad));
        if (shaft != null)
        {
            shaft.transform.localScale = new Vector3(shaftScale.x, 0.04f, shaftScale.z);
            motion.AppendCallback(() => shaft.enabled = true);
        }
        motion.Append(visual.DOMoveY(targetY, duration).SetEase(Ease.OutQuad));
        motion.Join(head.DOLocalRotate(restingHeadRotation.eulerAngles + Vector3.forward * 360f,
            duration, RotateMode.FastBeyond360).SetEase(Ease.Linear));
        if (shaft != null)
        {
            motion.Join(shaft.transform.DOScaleY(shaftScale.y, duration).SetEase(Ease.OutQuad));
        }
        return true;
    }

    /// <summary>Flies the lifted screw to hover above a hole.</summary>
    internal void GlideAbove(Vector3 socketPosition, Action onArrived)
    {
        motion?.Kill();
        Vector3 start = visual.position;
        Vector3 target = RestingAt(socketPosition) + Vector3.up * Settings.Instance.ScrewLiftHeight;
        float distance = Vector2.Distance(start, target);
        float duration = Mathf.Clamp(0.22f + distance * 0.05f, 0.22f, 0.55f);
        float arcHeight = Mathf.Min(0.48f, distance * 0.28f);
        float startingShaftScale = shaft != null ? shaft.transform.localScale.y : 0f;
        if (shaft != null)
            shaft.enabled = true;

        motion = DOTween.Sequence().SetLink(transform.parent.gameObject);
        motion.Append(DOVirtual.Float(0f, 1f, duration, progress =>
        {
            visual.position = Vector3.LerpUnclamped(start, target, progress) +
                Vector3.up * (Mathf.Sin(progress * Mathf.PI) * arcHeight);
            if (shaft != null)
            {
                float scale = Mathf.Lerp(startingShaftScale, shaftScale.y, Mathf.InverseLerp(0f, 0.30f, progress));
                shaft.transform.localScale = new Vector3(shaftScale.x, scale, shaftScale.z);
            }
        }).SetEase(Ease.InOutSine));
        motion.OnComplete(() =>
        {
            motion = null;
            onArrived();
        });
    }

    /// <summary>Bobs gently in place while the hole below is blocked.</summary>
    internal void Hover()
    {
        motion?.Kill();
        motion = DOTween.Sequence().SetLink(transform.parent.gameObject);
        motion.Append(visual.DOMoveY(visual.position.y + 0.06f, 0.32f).SetEase(Ease.InOutSine));
        motion.SetLoops(-1, LoopType.Yoyo);
    }

    /// <summary>Drops into the hole below, screwing in clockwise as the shaft disappears.</summary>
    /// <param name="onTouchDown">Called just as the head reaches the hole, before the little settle bounce.</param>
    internal void SinkInto(Vector3 socketPosition, Action onTouchDown, Func<bool> canSeat, Action onSeated, Action onBlocked)
    {
        motion?.Kill();
        Vector3 start = visual.position;
        Vector3 target = RestingAt(socketPosition);
        float startingShaftScale = shaft != null ? shaft.transform.localScale.y : 0f;
        Vector3 spin = restingHeadRotation.eulerAngles;
        float duration = Mathf.Max(0.2f, Settings.Instance.screwUnscrewDuration * 1.6f);

        motion = DOTween.Sequence().SetLink(transform.parent.gameObject);
        motion.Append(DOVirtual.Float(0f, 1f, duration, progress =>
        {
            visual.position = Vector3.Lerp(start, target, progress);
            head.localEulerAngles = spin - Vector3.forward * (360f * progress);
            if (shaft != null)
                shaft.transform.localScale = new Vector3(shaftScale.x, startingShaftScale * (1f - progress), shaftScale.z);
        }).SetEase(Ease.InQuad));
        motion.InsertCallback(Mathf.Max(0f, duration - SeatSoundLead), () => onTouchDown());
        motion.Append(visual.DOMoveY(target.y - 0.025f, 0.12f).SetEase(Ease.InOutSine));
        motion.Append(visual.DOMoveY(target.y, 0.16f).SetEase(Ease.OutSine));
        motion.OnComplete(() =>
        {
            motion = null;
            if (!canSeat())
            {
                GlideAbove(socketPosition, onBlocked);
                return;
            }
            Seat(socketPosition);
            onSeated();
        });
    }

    /// <summary>Draws the shaft and head just above the given sorting order.</summary>
    internal void DrawAbove(int order)
    {
        if (sprites == null)
        {
            // Cached on first use: LayerSelect assigns the seated order in its Start, after Awake.
            sprites = transform.parent.GetComponentsInChildren<SpriteRenderer>(true);
            restingOrders = new int[sprites.Length];
            for (int i = 0; i < sprites.Length; i++)
                restingOrders[i] = sprites[i].sortingOrder;
        }

        drawnAbove = order;
        for (int i = 0; i < sprites.Length; i++)
            sprites[i].sortingOrder = order + (sprites[i] == shaft ? 1 : 2);
    }

    /// <summary>Like DrawAbove, but never lowers the screw, and leaves a screw in hand on top.</summary>
    internal void RaiseAbove(int order)
    {
        if (!lifted && order > drawnAbove)
            DrawAbove(order);
    }

    internal void RestoreDrawOrder()
    {
        drawnAbove = int.MinValue;
        if (sprites == null)
            return;

        for (int i = 0; i < sprites.Length; i++)
            sprites[i].sortingOrder = restingOrders[i];
    }

    private Vector3 RestingAt(Vector3 socketPosition)
    {
        Vector3 displacement = socketPosition - transform.parent.position;
        displacement.z = 0f;
        return transform.TransformPoint(restingPosition) + displacement;
    }

    private void Seat(Vector3 position)
    {
        motion?.Kill();
        Transform root = transform.parent;
        root.position = new Vector3(position.x, position.y, root.position.z);
        visual.localPosition = restingPosition;
        head.localRotation = restingHeadRotation;
        if (shaft != null)
            shaft.enabled = false;
        pin.enabled = true;
        lifted = false;
    }

}
