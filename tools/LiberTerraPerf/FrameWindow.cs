namespace LiberTerraPerf;

// One reusable millisecond histogram. No allocation or sorting per frame.
internal sealed class FrameWindow
{
    private readonly int[] buckets = new int[1001];
    private int frames, slow, gaps;
    private double totalMs, peakMs;

    public bool Add(double ms)
    {
        // Long gaps may be loads or focus changes. Report them separately.
        if (ms > 1000)
        {
            gaps++;
            return false;
        }
        if (ms <= 0) return false;
        frames++;
        buckets[(int)Math.Ceiling(ms)]++;
        if (ms > 50) slow++;
        peakMs = Math.Max(peakMs, ms);
        totalMs += ms;
        return totalMs >= 10000;
    }

    private int Percentile(int percent)
    {
        var remaining = (int)Math.Ceiling(frames * percent / 100.0);
        for (var i = 0; i < buckets.Length; i++)
        {
            remaining -= buckets[i];
            if (remaining <= 0) return i;
        }
        return buckets.Length - 1;
    }

    public double Fps => totalMs > 0 ? frames * 1000 / totalMs : 0;
    public int Gaps => gaps;

    public string Summary() => frames == 0 ? "Waiting for frames" : FormattableString.Invariant(
        $"{Fps:F1} FPS, p95={Percentile(95)}ms, p99={Percentile(99)}ms, peak={peakMs:F1}ms, over50ms={slow}, gapsOver1s={gaps}");

    public void Reset()
    {
        frames = slow = gaps = 0;
        totalMs = peakMs = 0;
        Array.Clear(buckets);
    }
}
