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
[MemoryDiagnoser]
public class IdempotencyBodyHashBenchmark
{
    private byte[] _body = null!;
    private const int MaxBodyHashBytes = 65_536;

    [Params(1_024, 65_536, 262_144, 1_048_576)]
    public int BodySizeBytes { get; set; }

    [GlobalSetup]
    public void Setup()
    {
        _body = Encoding.UTF8.GetBytes(new string('x', BodySizeBytes));
    }

    [Benchmark(Baseline = true)]
    public async Task<string> ReadFull()
    {
        using var stream = new MemoryStream(_body);
        using var reader = new StreamReader(stream, Encoding.UTF8, leaveOpen: false);
        var body = await reader.ReadToEndAsync();
        return Convert.ToBase64String(SHA256.HashData(Encoding.UTF8.GetBytes(body)));
    }

    [Benchmark]
    public async Task<string> Capped()
    {
        using var stream = new MemoryStream(_body);
        var buffer = new byte[MaxBodyHashBytes];
        var bytesRead = await stream.ReadAsync(buffer.AsMemory(0, MaxBodyHashBytes));
        return Convert.ToBase64String(SHA256.HashData(buffer.AsSpan(0, bytesRead)));
    }
}