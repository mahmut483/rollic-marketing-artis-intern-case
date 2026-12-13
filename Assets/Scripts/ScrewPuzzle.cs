using System;
using System.Collections.Generic;
using UnityEngine;

internal sealed class ScrewPuzzle
{
    private sealed class Socket
    {
        public readonly SpriteRenderer Renderer;
        public readonly Panel Panel;
        public ScrewBody Screw;
        // Whether the screw here still counts as one of Panel's pins.
        public bool Pinned;

        public Socket(SpriteRenderer renderer, Panel panel, ScrewBody screw)
        {
            Renderer = renderer;
            Panel = panel;
            Screw = screw;
            Pinned = panel != null && screw != null;
        }
    }

    internal const float HoleScale = 1.24f;
    private const float ClickRadius = 0.27f;
    private const int CoveredSampleCount = 6;
    private const float VisibleOpening = 100f / 120f;
    private static readonly Vector2[] HoleSamples =
    {
        Vector2.zero, Vector2.up, Vector2.down, Vector2.left, Vector2.right,
        new Vector2(0.707f, 0.707f), new Vector2(-0.707f, 0.707f),
        new Vector2(0.707f, -0.707f), new Vector2(-0.707f, -0.707f)
    };
    private static readonly Color AvailableColor = new Color(0.65f, 1.35f, 1.1f);
    private static readonly List<Collider2D> hits = new List<Collider2D>();
    private readonly List<Socket> sockets = new List<Socket>();
    private readonly List<Panel> panels = new List<Panel>();
    private readonly Sprite socketSprite;
    private readonly Action playLiftSound;
    private readonly Action playSeatSound;
    private Socket origin;   // where the lifted screw came from
    private Socket target;   // the hole it hovers over, waiting for it to clear
    private bool screwInTransit;
    private float nextFallbackTime;

    /// <summary>A screw was picked up: the mounted panel it pins (null if it pins none) and that panel's pins, this one included.</summary>
    internal event Action<Panel, int> ScrewLifted;
    /// <summary>The player sent a lifted screw to another hole: from where, to where.</summary>
    internal event Action<Vector2, Vector2> MoveCommitted;
    internal event Action<Panel> PanelRemoved;
    internal IReadOnlyList<Panel> Panels => panels;

    public ScrewPuzzle(Sprite socketSprite, Action playLiftSound = null, Action playSeatSound = null)
    {
        this.socketSprite = socketSprite;
        this.playLiftSound = playLiftSound;
        this.playSeatSound = playSeatSound;
    }

    public void AddPanel(Panel panel)
    {
        panels.Add(panel);
        panel.Removed += removed =>
        {
            panels.Remove(removed);
            PanelRemoved?.Invoke(removed);
        };
    }

    public void AddSocket(Transform parent, Vector2 position, Panel panel = null, ScrewBody screw = null)
    {
        var renderer = new GameObject("Screw Hole").AddComponent<SpriteRenderer>();
        renderer.transform.SetParent(parent, false);
        renderer.transform.localPosition = new Vector3(position.x, position.y, -0.02f);
        renderer.transform.localScale = Vector3.one * HoleScale;
        renderer.sortingOrder = 0;
        renderer.sprite = socketSprite;
        sockets.Add(new Socket(renderer, panel, screw));
    }

    public bool Click(Vector2 worldPosition)
    {
        if (screwInTransit)
            return false;

        Socket socket = FindSocket(worldPosition);
        if (origin == null)
        {
            if (socket == null || socket.Screw == null || !socket.Screw.Lift())
                return false;

            origin = socket;
            playLiftSound?.Invoke();
            HighlightDestinations();
            Panel held = socket.Pinned ? socket.Panel : null;
            ScrewLifted?.Invoke(held, held != null ? PinsLeft(held) : 0);
            return true;
        }
        else if (socket != null && socket != target && CanSeat(socket))
        {
            Socket from = origin;
            bool moved = socket != origin;
            if (moved)
                Unpin(origin);

            MoveTo(socket);
            if (moved)
            {
                HighlightDestinations();
                MoveCommitted?.Invoke(from.Renderer.transform.position, socket.Renderer.transform.position);
                return true;
            }
        }
        else
        {
            // A failed move (a blocked or taken hole, or no hole at all) sends the screw back home.
            if (!CanSeat(origin))
                return false;

            MoveTo(origin);
        }

        HighlightDestinations();
        return true;
    }

    /// <summary>Every panel has fallen into the kill zone; one resting on a screw still has to be freed.</summary>
    public bool IsSolved => panels.Count == 0;

    /// <summary>No screw is in hand and no panel is still swinging or falling into view.</summary>
    public bool IsSettled => origin == null && !screwInTransit && !panels.Exists(panel => panel.IsMoving);

    /// <summary>
    /// Whether any screw has an open hole to go to. A screw holding nothing still counts: a loose
    /// panel may be resting on it, or on the panel it holds. Which holes are open does not depend on the screw being
    /// moved, so this is one pass over each list, not a pair loop.
    /// </summary>
    public bool HasMoves()
    {
        if (origin != null || screwInTransit)
            return true;

        return sockets.Exists(socket => socket.Screw != null) &&
               sockets.Exists(socket => socket.Screw == null && !IsCovered(socket));
    }

    /// <summary>A screw is on its way somewhere, or waiting above a hole: no tap would do anything now.</summary>
    internal bool IsBusy => screwInTransit || target != null;

    internal bool HoldingScrew(out Vector2 from)
    {
        from = origin != null ? (Vector2)origin.Renderer.transform.position : default;
        return origin != null;
    }

    internal bool HasScrewAt(Vector2 position) => FindSocket(position)?.Screw != null;

    /// <summary>Whether the hole at this position would take a screw now (the lifted one, if any).</summary>
    internal bool IsFreeHole(Vector2 position)
    {
        Socket socket = FindSocket(position);
        if (socket == null || socket.Screw != null)
            return false;
        return origin != null ? CanSeat(socket) : !IsCovered(socket);
    }

    /// <summary>
    /// Where a hint should tap next, when no move is scripted. Loose plates rest on the plates under them,
    /// so the board clears from the bottom: with no screw in hand, an open screw of the lowest plate, the one
    /// closest to falling first. With one: a free hole no loose plate lies on, a board hole before a plate's
    /// own (which would pin that plate again).
    /// </summary>
    internal bool TryGetHint(out Vector2 position)
    {
        position = default;
        if (IsBusy)
            return false;

        Socket best = null;
        float bestScore = float.MaxValue;
        foreach (var socket in sockets)
        {
            float score;
            if (origin == null)
            {
                if (socket.Screw == null || !socket.Pinned || IsCovered(socket))
                    continue;
                score = socket.Panel.Collider.bounds.min.y + 0.5f * PinsLeft(socket.Panel);
            }
            else
            {
                if (socket.Screw != null || socket == origin || !CanSeat(socket))
                    continue;
                score = socket.Panel != null && socket.Panel.IsMounted ? 1f : 0f;
                if (UnderLoosePanel(socket))
                    score += 2f;
            }

            if (score < bestScore)
            {
                bestScore = score;
                best = socket;
            }
        }

        if (best == null)
            return false;
        position = best.Renderer.transform.position;
        return true;
    }

    // A screw set in a hole a loose plate lies on, even through the plate's own hole, holds that plate up.
    private bool UnderLoosePanel(Socket socket)
    {
        var filter = new ContactFilter2D { useTriggers = false };
        Physics2D.OverlapCircle(socket.Renderer.transform.position, socket.Renderer.bounds.extents.x, filter, hits);
        foreach (var hit in hits)
        {
            Panel panel = panels.Find(candidate => candidate.Collider == hit);
            if (panel != null && !panel.IsMounted)
                return true;
        }
        return false;
    }

    private int PinsLeft(Panel panel)
    {
        int count = 0;
        foreach (var socket in sockets)
        {
            if (socket.Panel == panel && socket.Pinned)
                count++;
        }
        return count;
    }

    /// <summary>Per frame: seats a waiting screw once its hole is clear and refreshes the hints.</summary>
    public void Tick()
    {
        if (target != null && !screwInTransit && !TrySeat() && Time.time >= nextFallbackTime)
        {
            nextFallbackTime = Time.time + 0.5f;
            if (CanSeat(origin))
                MoveTo(origin);
        }
        // Holes open and close only as panels move; clicks and seating refresh the hints themselves.
        if (origin != null && panels.Exists(panel => panel.IsMoving))
            HighlightDestinations();
    }

    private void MoveTo(Socket socket)
    {
        target = null;
        screwInTransit = true;
        origin.Screw.ReservePinAt(socket.Renderer.transform.position);
        // Loose panels catch on the screw where it goes, unless it lands under one of them.
        // Put back in its own hole it keeps whatever contact it had.
        if (socket != origin)
        {
            Physics2D.SyncTransforms();
            foreach (var panel in panels)
                panel.UpdatePinContact(origin.Screw.Pin);
        }
        origin.Screw.GlideAbove(socket.Renderer.transform.position, () =>
        {
            screwInTransit = false;
            target = socket;
            if (!TrySeat())
                WaitForClearance(socket);
        });
    }

    private void WaitForClearance(Socket socket)
    {
        target = socket;
        screwInTransit = false;
        nextFallbackTime = Time.time + 0.75f;
        origin.Screw.Hover();
    }

    // A panel may have swung over the chosen hole; the screw then waits above it rather than giving up.
    private bool TrySeat()
    {
        if (!CanSeat(target))
            return false;

        Socket destination = target;
        target = null;
        screwInTransit = true;
        origin.Screw.SinkInto(destination.Renderer.transform.position,
            PlaySeatSound,
            () => CanSeat(destination),
            () => FinishSeat(destination),
            () => WaitForClearance(destination));
        return true;
    }

    private bool CanSeat(Socket socket)
    {
        if (socket.Screw != null && socket != origin)
            return false;

        if (origin.Screw.PinIsAt(socket.Renderer.transform.position))
            return true;

        // A visibly open hole takes a screw. A panel whose edge overlaps the pin lets that screw
        // through (now if it is loose, when it comes loose if it is mounted), so it is never shoved.
        return !IsCovered(socket);
    }

    private void FinishSeat(Socket destination)
    {
        destination.Screw = origin.Screw;
        if (destination != origin)
            origin.Screw = null;
        if (!destination.Pinned && destination.Panel != null)
            destination.Pinned = destination.Panel.AddPin();

        // Seated, the screw drops back to its board order, then in front of every loose panel
        // that lets it through (the one it hangs, any it was set down under).
        destination.Screw.RestoreDrawOrder();
        foreach (var panel in panels)
            panel.DrawLetThroughPin(destination.Screw);

        origin = null;
        screwInTransit = false;
        HighlightDestinations();
    }

    private void PlaySeatSound()
    {
        if (origin != null && origin.Screw.gameObject.activeInHierarchy)
            playSeatSound?.Invoke();
    }

    private void Unpin(Socket socket)
    {
        if (!socket.Pinned)
            return;

        socket.Pinned = false;
        if (socket.Panel.RemovePin())
            HangOnLastScrew(socket.Panel);
    }

    private void HangOnLastScrew(Panel panel)
    {
        foreach (var socket in sockets)
        {
            if (socket.Panel != panel || !socket.Pinned)
                continue;

            panel.HangFrom(socket.Renderer.transform.position);
            return;
        }
    }

    private Socket FindSocket(Vector2 worldPosition)
    {
        Socket selected = null;
        float closest = ClickRadius * ClickRadius;
        foreach (var socket in sockets)
        {
            float distance = ((Vector2)socket.Renderer.transform.position - worldPosition).sqrMagnitude;
            if (distance > closest)
                continue;

            closest = distance;
            selected = socket;
        }

        return selected;
    }

    private bool IsCovered(Socket socket)
    {
        Vector2 center = socket.Renderer.transform.position;
        // The socket art fills 100 of its 120 pixels: that disc is the opening the player sees.
        if (BlockedByLoosePanel(center, socket.Renderer.bounds.extents.x * VisibleOpening))
            return true;

        // A mounted panel hides the hole only if it covers most of the opening.
        float sampleRadius = socket.Renderer.bounds.extents.x * 0.65f;
        int covered = 0;
        for (int i = 0; i < HoleSamples.Length; i++)
        {
            Vector2 sample = center + HoleSamples[i] * sampleRadius;
            if (IsCoveredByPanel(socket, sample) && ++covered >= CoveredSampleCount)
                return true;
            if (covered + HoleSamples.Length - i - 1 < CoveredSampleCount)
                return false;
        }

        return false;
    }

    private bool IsCoveredByPanel(Socket socket, Vector2 position)
    {
        foreach (var panel in panels)
        {
            if (panel.IsMounted && panel != socket.Panel && panel.CoversSocket(position))
                return true;
        }
        return false;
    }

    // A loose panel over any part of the visible opening blocks the hole, unless one of the panel's
    // own holes lines up with it. One that only comes near it leaves it open; a screw seated there
    // then nudges the panel clear (see Panel.Covers).
    private bool BlockedByLoosePanel(Vector2 center, float radius)
    {
        var filter = new ContactFilter2D { useTriggers = false };
        Physics2D.OverlapCircle(center, radius, filter, hits);
        foreach (var hit in hits)
        {
            Panel panel = panels.Find(candidate => candidate.Collider == hit);
            if (panel != null && !panel.IsMounted && !panel.HasHoleAt(center))
                return true;
        }
        return false;
    }

    private void HighlightDestinations()
    {
        foreach (var socket in sockets)
        {
            bool available = origin != null && socket.Screw == null && CanSeat(socket);
            socket.Renderer.color = available ? AvailableColor : Color.white;
        }
    }
}
