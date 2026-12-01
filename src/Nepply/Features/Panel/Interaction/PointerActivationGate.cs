namespace Nepply.Services;

/// <summary>Automatic edge opening only; explicit tray/hotkey actions remain available.</summary>
internal sealed class PointerActivationGate
{
    internal const int SharedEdgeGraceMs = 280;
    private readonly EdgeActivationGate _edge = new();
    private nint _foreground;
    private uint _processId;
    private bool _needsInterior = true;
    private bool _approachedEdge;
    private long? _overshootUntilMs;

    internal void Disarm()
    {
        _needsInterior = true;
        _approachedEdge = false;
        _overshootUntilMs = null;
        _edge.Disarm();
    }

    internal bool Update(PointerContext? context, bool insideMonitor, bool onEdge,
        bool inReleaseZone, bool blocked, long nowMs, int dwellMs, bool besideEdge = false, bool sharedEdgeOvershoot = false)
    {
        if (context is not { CursorVisible: true } sample || sample.Foreground == 0 || sample.ProcessId == 0)
        {
            Disarm();
            return false;
        }
        if (_foreground != sample.Foreground || _processId != sample.ProcessId)
        {
            _foreground = sample.Foreground;
            _processId = sample.ProcessId;
            Disarm();
        }
        if (blocked)
        {
            Disarm();
            return false;
        }
        if (!insideMonitor && !besideEdge)
        {
            // Keep edge eligibility briefly when a pointer armed inside this monitor slips <= 10 DIP
            // across a shared multi-monitor seam, while still blocking cross-ins from another monitor.
            if (sharedEdgeOvershoot && !_needsInterior && _approachedEdge && _overshootUntilMs is { } deadline && nowMs <= deadline)
            {
                _edge.Update(false, true, false, nowMs, dwellMs);
                return false;
            }
            Disarm();
            return false;
        }
        // The taskbar corner belongs to this display, so coming back along the edge may open the panel.
        if (!insideMonitor)
        {
            _needsInterior = false;
            _edge.Update(false, false, false, nowMs, dwellMs);
            return false;
        }
        // Another display cannot arm this panel; a restored cursor at the edge cannot either.
        if (!inReleaseZone)
        {
            _needsInterior = false;
            _approachedEdge = false;
            _overshootUntilMs = null;
        }
        if (_needsInterior) return false;
        if (inReleaseZone)
        {
            _approachedEdge = true;
            _overshootUntilMs = nowMs + SharedEdgeGraceMs;
        }
        return _edge.Update(onEdge, inReleaseZone, false, nowMs, dwellMs);
    }

    internal static bool CanCommit(PointerContext previous, PointerContext? current, bool onEdge) =>
        current is { CursorVisible: true } sample && onEdge &&
        sample.Foreground == previous.Foreground && sample.ProcessId == previous.ProcessId;

    internal static bool ShouldYield(PointerContext? context, uint ownProcessId, bool protectedInteraction) =>
        !protectedInteraction && context is { CursorVisible: false } sample &&
        sample.Foreground != 0 && sample.ProcessId != 0 && sample.ProcessId != ownProcessId;
}
