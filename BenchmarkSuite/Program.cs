using BenchmarkDotNet.Configs;
using BenchmarkDotNet.Exporters;
using BenchmarkDotNet.Exporters.Csv;
using BenchmarkDotNet.Loggers;
using BenchmarkDotNet.Running;

namespace BenchmarkSuite1
{
    internal class Program
    {
        private sealed class BenchmarkConfig : ManualConfig
        {
            public BenchmarkConfig()
            {
                AddLogger(ConsoleLogger.Default);
                AddExporter(MarkdownExporter.GitHub);
                AddExporter(CsvExporter.Default);
            }
        }

        static void Main(string[] args)
        {
            var _ = BenchmarkRunner.Run(typeof(Program).Assembly, new BenchmarkConfig());
        }
    }
}
