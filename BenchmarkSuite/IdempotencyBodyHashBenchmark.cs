using BenchmarkDotNet.Attributes;
using System;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Threading.Tasks;
using Microsoft.VSDiagnostics;

namespace WebApi.Benchmarks;
[SimpleJob]
[CPUUsageDiagnoser]
public class IdempotencyBodyHashBenchmark
{
    private byte[] _largeBody = null!;
    private byte[] _smallBody = null!;
    private const int MaxBodyHashBytes = 65_536; // 64 KB cap (proposed fix)
    [GlobalSetup]
    public void Setup()
    {
        // 1 MB body — typical worst-case for a JSON-heavy POST today (no cap)
        _largeBody = Encoding.UTF8.GetBytes(new string ('x', 1024 * 1024));
        // 1 KB body — typical small JSON payload
        _smallBody = Encoding.UTF8.GetBytes(new string ('x', 1024));
    }

    // ── Baseline (current) ────────────────────────────────────────────────
    [Benchmark(Baseline = true)]
    public async Task<string> LargeBody_ReadFull()
    {
        using var stream = new MemoryStream(_largeBody);
        using var reader = new StreamReader(stream, Encoding.UTF8, leaveOpen: false);
        var body = await reader.ReadToEndAsync();
        return Convert.ToBase64String(SHA256.HashData(Encoding.UTF8.GetBytes(body)));
    }

    [Benchmark]
    public async Task<string> SmallBody_ReadFull()
    {
        using var stream = new MemoryStream(_smallBody);
        using var reader = new StreamReader(stream, Encoding.UTF8, leaveOpen: false);
        var body = await reader.ReadToEndAsync();
        return Convert.ToBase64String(SHA256.HashData(Encoding.UTF8.GetBytes(body)));
    }

    // ── Proposed fix: read only up to MaxBodyHashBytes ────────────────────
    [Benchmark]
    public async Task<string> LargeBody_Capped()
    {
        using var stream = new MemoryStream(_largeBody);
        var buffer = new byte[MaxBodyHashBytes];
        var bytesRead = await stream.ReadAsync(buffer.AsMemory(0, MaxBodyHashBytes));
        return Convert.ToBase64String(SHA256.HashData(buffer.AsSpan(0, bytesRead)));
    }

    [Benchmark]
    public async Task<string> SmallBody_Capped()
    {
        using var stream = new MemoryStream(_smallBody);
        var buffer = new byte[MaxBodyHashBytes];
        var bytesRead = await stream.ReadAsync(buffer.AsMemory(0, MaxBodyHashBytes));
        return Convert.ToBase64String(SHA256.HashData(buffer.AsSpan(0, bytesRead)));
    }
}