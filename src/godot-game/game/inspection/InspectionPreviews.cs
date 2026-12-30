using System;

namespace KingdomZombies.Inspection;

/// <summary>Owns the shell, the focus input and the current preview of the hub and retires them together.</summary>
internal sealed class InspectionPreviews : IDisposable
{
    /// <summary>Closes every preview and detaches the shell when the hub leaves the tree.</summary>
    public void Dispose()
    {
        Release();
        Shell?.Detach();
    }

    internal InspectionShell? Shell { get; set; }

    internal InspectionInput? Input { get; set; }

    internal RigPreview? Character { get; set; }

    internal WorldPreview? World { get; set; }

    internal FightPreview? Fight { get; set; }

    internal AudioPreview? Audio { get; set; }

    internal DataTextPreview? Data { get; set; }

    internal ResourceView? Resource { get; set; }

    internal void Retire()
    {
        Release();
        Shell?.Retire();
    }

    internal void Tick(double delta)
    {
        Shell?.Tick(delta: delta);
        Character?.Tick(delta: delta);
        Fight?.Tick(delta: delta);
        Audio?.Tick(delta: delta);
        Data?.Tick(delta: delta);
        Resource?.Tick(delta: delta);
        Input?.ReconcileFocus();
    }

    private void Release()
    {
        Resource?.Close();
        Resource = null;
        Data?.Close();
        Data = null;
        Audio?.Close();
        Audio = null;
        World?.Close();
        World = null;
        Fight?.Dispose();
        Fight = null;
        Character?.Detach();
        Character = null;
    }
}
