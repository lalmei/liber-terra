namespace LiberTerraPerf;

// Position and angles stay in memory. Only the comparison and any warnings go to the log.
internal readonly record struct View(double X, double Y, double Z, float Yaw, float Pitch, int Dimension, int Width, int Height)
{
    internal bool Matches(View other) =>
        Dimension == other.Dimension && Width == other.Width && Height == other.Height
        && Math.Abs(X - other.X) < 0.5 && Math.Abs(Y - other.Y) < 0.5 && Math.Abs(Z - other.Z) < 0.5
        && Math.Abs(Math.IEEERemainder(Yaw - other.Yaw, Math.Tau)) < 0.05
        && Math.Abs(Pitch - other.Pitch) < 0.05;
}

internal sealed class Comparison(bool originalVisibility, View start)
{
    private double visibleFps;
    private int visibleBooks;
    private bool interrupted;

    public bool OriginalVisibility { get; } = originalVisibility;
    public bool VisiblePhase => visibleFps == 0;
    public bool ViewChanged { get; private set; }

    public void Observe(View view) => ViewChanged |= !start.Matches(view);

    // A null result requests the hidden sample. The caller restores the initial state on completion.
    public string? FinishSample(FrameWindow sample, int books)
    {
        interrupted |= sample.Gaps > 0;
        if (VisiblePhase)
        {
            visibleFps = sample.Fps;
            visibleBooks = books;
            return null;
        }

        var delta = sample.Fps - visibleFps;
        var report = FormattableString.Invariant(
            $"Books on {visibleFps:F1} FPS, off {sample.Fps:F1} FPS. Change when hidden {delta:+0.0;-0.0;0.0} FPS ({delta / visibleFps:+0.0%;-0.0%;0.0%}).");
        if (ViewChanged) report += " View or resolution changed.";
        if (books < 0 || visibleBooks < 0) report += " Book count unavailable.";
        else if (books != visibleBooks) report += " Nearby book count changed.";
        else if (books == 0) report += " No nearby books detected.";
        if (interrupted) report += " Gaps over one second excluded.";
        return report;
    }
}
