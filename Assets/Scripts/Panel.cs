using System;
using System.Collections.Generic;
using UnityEngine;

public class Panel : LayerSelect
{
    private const float SwingSettledSpeed = 10f; // degrees per second
    private const float SettledSpeed = 0.1f;     // world units per second
    private const float ColliderInset = 0.01f;
    private const float MaxColliderInset = 0.07f;
    private const float PinClearance = 0.02f;    // gap before a let-through screw blocks the panel again

    // Mounted panels draw at layer * 10 and seated screws one above; a loose panel jumps past
    // both, leaving room for its pivot screw (shaft and head) right above it.
    private const int LooseOrderStart = 100;
    private const int LooseOrderStep = 4;
    private static int nextLooseOrder = LooseOrderStart;
    private static readonly List<Collider2D> overlaps = new List<Collider2D>();

    private Sprite shape;
    private Rigidbody2D body;
    private SpriteRenderer surface;
    private PolygonCollider2D outline;
    private HingeJoint2D hinge;
    private Texture2D plateHoleMask;
    private InputDetector sounds;
    private int screwsRemaining;
    private float colliderInset = ColliderInset;
    private bool falling;
    private bool leftView;
    private int screwLayerMask;
    private Vector2[] holes;   // screw holes cut into the art, in the surface's local space
    private float holeRadius;
    // Screws under the panel (its pivot, any it covers); they must not shove it.
    private readonly List<Collider2D> ignoredPins = new List<Collider2D>();

    /// <summary>Raised when the panel is destroyed (fallen into the kill zone, or the level unloads).</summary>
    internal event Action<Panel> Removed;

    internal bool IsMounted => body.bodyType == RigidbodyType2D.Kinematic;
    internal Collider2D Collider => outline;
    private int DrawOrder => surface.sortingOrder;

    /// <summary>Loose and still swinging or falling; one resting on a screw counts as still.</summary>
    internal bool IsMoving =>
        !IsMounted &&
        (body.linearVelocity.sqrMagnitude > SettledSpeed * SettledSpeed ||
         Mathf.Abs(body.angularVelocity) > SwingSettledSpeed);

    /// <summary>Restarts the loose draw order for a new level.</summary>
    internal static void ResetDrawOrder() => nextLooseOrder = LooseOrderStart;

    internal void Mount(Sprite sprite, Vector2[] screwOffsets, int screwLayer, Material cutoutMaterial, float holeRadius,
        InputDetector inputDetector)
    {
        shape = sprite;
        surface = GetComponentInChildren<SpriteRenderer>();
        surface.sprite = shape;
        surface.maskInteraction = SpriteMaskInteraction.None;
        surface.gameObject.AddComponent<PanelImpactSound>().Initialize(inputDetector);
        sounds = inputDetector;

        body = surface.GetComponent<Rigidbody2D>();
        body.bodyType = RigidbodyType2D.Kinematic;
        body.gravityScale = 2f;
        body.linearDamping = 1.5f;
        body.angularDamping = 3f;
        body.interpolation = RigidbodyInterpolation2D.Interpolate;
        body.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
        screwsRemaining = screwOffsets.Length;
        holes = screwOffsets;
        this.holeRadius = holeRadius;

        if (cutoutMaterial != null)
            plateHoleMask = PlateHoleMask.Apply(surface, cutoutMaterial, screwOffsets, holeRadius);

        outline = surface.gameObject.AddComponent<PolygonCollider2D>();
        screwLayerMask = 1 << screwLayer;
        int collisionLayers = (1 << ((int)layer + 10)) | screwLayerMask;
        outline.includeLayers = collisionLayers;
        outline.excludeLayers = ~collisionLayers;
        outline.layerOverridePriority = 1;
        outline.pathCount = shape.GetPhysicsShapeCount();
        SetColliderPaths();
    }

    /// <summary>Pulls the collider in a little further; false once it is at the limit.</summary>
    internal bool IncreaseColliderInset()
    {
        if (colliderInset >= MaxColliderInset)
            return false;

        colliderInset = Mathf.Min(colliderInset + 0.01f, MaxColliderInset);
        SetColliderPaths();
        return true;
    }

    private void SetColliderPaths()
    {
        var points = new List<Vector2>();
        for (int i = 0; i < outline.pathCount; i++)
        {
            shape.GetPhysicsShape(i, points);
            outline.SetPath(i, Inset(points, colliderInset));
        }
    }

    // Pulls a closed outline inward along its corner bisectors, so touching neighbours start
    // apart and a hanging panel is not shoved off its screw by an overlap baked into the art.
    private static List<Vector2> Inset(List<Vector2> points, float distance)
    {
        int count = points.Count;
        if (count < 3)
            return points;

        float area = 0f;
        for (int i = 0; i < count; i++)
            area += points[i].x * points[(i + 1) % count].y - points[(i + 1) % count].x * points[i].y;
        float inward = area > 0f ? 1f : -1f; // counter-clockwise: the inside is on the left

        var result = new List<Vector2>(count);
        for (int i = 0; i < count; i++)
        {
            Vector2 previous = points[(i + count - 1) % count], current = points[i], next = points[(i + 1) % count];
            Vector2 n1 = Left((current - previous).normalized) * inward;
            Vector2 n2 = Left((next - current).normalized) * inward;
            Vector2 bisector = (n1 + n2).normalized;
            result.Add(current + bisector * (distance / Mathf.Max(Vector2.Dot(bisector, n1), 0.5f)));
        }
        return result;
    }

    private static Vector2 Left(Vector2 v) => new Vector2(-v.y, v.x);

    /// <summary>
    /// Whether the plate hides this point. The collider has no holes, but the art is cut open at
    /// each screw hole, so a point seen through one of them, wherever the panel has moved, is open.
    /// </summary>
    internal bool CoversSocket(Vector2 worldPosition)
    {
        // The bounds test is cheap and rejects most panels before the polygon test.
        Bounds bounds = surface.bounds;
        if (worldPosition.x < bounds.min.x || worldPosition.x > bounds.max.x ||
            worldPosition.y < bounds.min.y || worldPosition.y > bounds.max.y ||
            !outline.OverlapPoint(worldPosition))
            return false;

        Vector2 local = surface.transform.InverseTransformPoint(worldPosition);
        foreach (Vector2 hole in holes)
        {
            if ((local - hole).sqrMagnitude < holeRadius * holeRadius)
                return false;
        }
        return true;
    }

    /// <summary>Whether one of the panel's screw holes lies over this point, near enough to take a screw.</summary>
    internal bool HasHoleAt(Vector2 worldPosition)
    {
        Vector2 local = surface.transform.InverseTransformPoint(worldPosition);
        foreach (Vector2 hole in holes)
        {
            if ((local - hole).sqrMagnitude < holeRadius * holeRadius * 0.1f)
                return true;
        }
        return false;
    }

    /// <summary>
    /// After a screw moves: a loose panel it was seated under lets it through, so the pin cannot
    /// shove it; any other panel catches on it again. Transforms must be synced first.
    /// </summary>
    internal void UpdatePinContact(Collider2D pin)
    {
        if (!IsMounted && Covers(pin))
            LetThrough(pin);
        else if (ignoredPins.Remove(pin))
            Physics2D.IgnoreCollision(outline, pin, false);
    }

    /// <summary>Returns true if the screw now holds this panel; a loose panel can't be pinned again.</summary>
    internal bool AddPin()
    {
        if (!IsMounted)
            return false;

        screwsRemaining++;
        return true;
    }

    /// <summary>Returns true when this left the panel hanging on a single screw.</summary>
    internal bool RemovePin()
    {
        if (falling || --screwsRemaining > 1)
            return false;
        if (screwsRemaining == 1)
            return IsMounted;

        Release();
        return false;
    }

    /// <summary>Lets the panel swing freely around its last screw, drawn in front of the board.</summary>
    internal void HangFrom(Vector2 pivot)
    {
        if (!IsMounted)
            return;

        Free(); // lets the pivot through, which also draws it in front
        hinge = body.gameObject.AddComponent<HingeJoint2D>();
        hinge.autoConfigureConnectedAnchor = false;
        hinge.anchor = body.transform.InverseTransformPoint(pivot);
        hinge.connectedAnchor = pivot;
        body.angularVelocity = body.worldCenterOfMass.x < pivot.x ? 6f : -6f;
    }

    private void Release()
    {
        falling = true;
        if (hinge != null)
            Destroy(hinge);
        hinge = null;

        Free();
        body.gravityScale = 2.4f;
        body.linearDamping = 1f;
        body.angularDamping = 1.5f;
        body.linearVelocity += Vector2.right * 0.4f;
        float direction = transform.GetSiblingIndex() % 2 == 0 ? 1f : -1f;
        body.angularVelocity = direction * Mathf.Clamp(body.angularVelocity * direction + 18f, 10f, 25f);
    }

    // A loose panel catches on screws and on the other panels, mounted or loose, so it hangs or
    // lands on them until they are cleared. Screws it already covers (its own pivot, any seated
    // under it) are let through. It draws in front of the mounted panels, the seated screws
    // and every panel loosened before it.
    private void Free()
    {
        body.bodyType = RigidbodyType2D.Dynamic;
        if (nextLooseOrder > short.MaxValue - 1000)
            nextLooseOrder = LooseOrderStart;
        nextLooseOrder += LooseOrderStep;
        surface.sortingOrder = nextLooseOrder;

        // After the order changes, so let-through screws draw above it.
        Physics2D.SyncTransforms();
        var filter = new ContactFilter2D { useTriggers = false };
        filter.SetLayerMask(screwLayerMask);
        outline.Overlap(filter, overlaps);
        foreach (var pin in overlaps)
        {
            if (Covers(pin))
                LetThrough(pin);
        }
    }

    // Only a screw under the panel (its centre inside the outline, like the pivot) is let through.
    // One that just grazes the edge stays solid and nudges the panel clear, so no edge rests on a head.
    private bool Covers(Collider2D pin) => outline.OverlapPoint(pin.transform.position);

    // A screw the panel lets through sits in a hole in front of it, so it also draws in front:
    // behind the panel it would show only through a cut-out that no longer lines up with it.
    private void LetThrough(Collider2D pin)
    {
        if (!ignoredPins.Contains(pin))
        {
            Physics2D.IgnoreCollision(outline, pin, true);
            ignoredPins.Add(pin);
        }
        pin.GetComponent<ScrewBody>()?.RaiseAbove(DrawOrder);
    }

    // A let-through screw is only let through while the panel still overlaps it. Once the panel
    // swings or slides clear, the screw blocks it again, so it cannot pass back through on the next swing.
    // Its pivot screw sits inside the outline (the collider has no holes) and stays let through.
    private void FixedUpdate()
    {
        if (ignoredPins.Count == 0 || IsMounted)
            return;

        for (int i = ignoredPins.Count - 1; i >= 0; i--)
        {
            Collider2D pin = ignoredPins[i];
            if (pin != null && outline.Distance(pin).distance <= PinClearance)
                continue;

            if (pin != null)
                Physics2D.IgnoreCollision(outline, pin, false);
            ignoredPins.RemoveAt(i);
        }
    }

    // The drop ding plays as a falling panel leaves the bottom of the view.
    private void Update()
    {
        if (!falling || leftView || sounds == null)
            return;

        Camera view = Camera.main;
        if (surface.bounds.max.y < view.transform.position.y - view.orthographicSize)
        {
            leftView = true;
            sounds.PlayPanelDrop();
        }
    }

    /// <summary>Draws a screw this loose panel lets through in front of it.</summary>
    internal void DrawLetThroughPin(ScrewBody screw)
    {
        if (!IsMounted && ignoredPins.Contains(screw.Pin))
            screw.RaiseAbove(DrawOrder);
    }

    private void OnDestroy()
    {
        Removed?.Invoke(this);
        if (plateHoleMask != null)
            Destroy(plateHoleMask);
    }
}
