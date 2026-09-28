using VRCMetrics.Collectors.System;

namespace VRCMetrics.Tests.Collectors.System.Fakes;

internal sealed class FakeCpuUsageSource(Func<CpuUsageSnapshot> read) : ICpuUsageSource, IDisposable
{
    public bool Disposed { get; private set; }

    public CpuUsageSnapshot Read() => read();

    public void Dispose() => Disposed = true;
}

internal sealed class FakeMemoryUsageSource(Func<MemoryUsageSnapshot> read) : IMemoryUsageSource, IDisposable
{
    public bool Disposed { get; private set; }

    public MemoryUsageSnapshot Read() => read();

    public void Dispose() => Disposed = true;
}

internal sealed class FakeDiskUsageSource(Func<IReadOnlyList<DiskUsageSnapshot>> read) : IDiskUsageSource, IDisposable
{
    public bool Disposed { get; private set; }

    public IReadOnlyList<DiskUsageSnapshot> Read() => read();

    public void Dispose() => Disposed = true;
}

internal sealed class FakeNetworkUsageSource(Func<IReadOnlyList<NetworkUsageSnapshot>> read) : INetworkUsageSource, IDisposable
{
    public bool Disposed { get; private set; }

    public IReadOnlyList<NetworkUsageSnapshot> Read() => read();

    public void Dispose() => Disposed = true;
}
