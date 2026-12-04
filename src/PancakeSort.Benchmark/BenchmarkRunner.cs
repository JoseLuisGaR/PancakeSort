using System.Diagnostics;
using System.Globalization;
using System.Text;
using PancakeSort.Core;

namespace PancakeSort.Benchmark;

/// <summary>Una fila de resultados del benchmark.</summary>
internal sealed record BenchmarkResult(
    DataKind Kind,
    DataScenario Scenario,
    SortDirection Direction,
    int N,
    int Repetitions,
    double MedianMs,
    long MedianTicks,
    long Comparisons,
    long Flips,
    long Swaps,
    bool Valid,
    double ArraySortMs)
{
    public long TheoreticalComparisons => (long)N * (N - 1) / 2;
    public long MaxFlips => N < 2 ? 0 : 2L * N - 3;

    /// <summary>Nanosegundos por n²: si el algoritmo es Θ(n²), este valor tiende a una constante.</summary>
    public double NanosPerNSquared => N == 0 ? 0 : MedianMs * 1_000_000.0 / ((double)N * N);
}

internal sealed class BenchmarkRunner(BenchmarkOptions options)
{
    private readonly List<BenchmarkResult> _results = [];

    public IReadOnlyList<BenchmarkResult> Results => _results;

    public void Run()
    {
        Warmup();

        foreach (var direction in options.Directions)
        {
            foreach (var kind in options.Types)
            {
                Console.WriteLine();
                ConsoleTable.WriteTitle($"Tipo: {Names.Kind(kind)} · Orden {Names.Direction(direction)}");
                ConsoleTable.WriteHeader();

                foreach (var scenario in options.Scenarios)
                {
                    foreach (int n in options.Sizes)
                    {
                        var result = RunCase(kind, scenario, direction, n, options.RepetitionsFor(n));
                        _results.Add(result);
                        ConsoleTable.WriteRow(result);
                    }

                    ConsoleTable.WriteSeparator();
                }
            }
        }
    }

    public BenchmarkResult RunCase(DataKind kind, DataScenario scenario, SortDirection direction, int n, int reps)
    {
        // Semilla distinta por caso, pero reproducible entre ejecuciones y equipos
        // (HashCode.Combine no sirve aquí: .NET lo aleatoriza en cada proceso).
        int seed = unchecked(options.Seed * 1_000_003 + (int)kind * 10_007 + (int)scenario * 101 + n);
        var rng = new Random(seed);

        return kind switch
        {
            DataKind.Int32 => Measure(kind, scenario, direction, DataGenerator.Ints(n, scenario, rng), Comparer<int>.Default.Compare, reps),
            DataKind.Double => Measure(kind, scenario, direction, DataGenerator.Doubles(n, scenario, rng), Comparer<double>.Default.Compare, reps),
            DataKind.Decimal => Measure(kind, scenario, direction, DataGenerator.Decimals(n, scenario, rng), Comparer<decimal>.Default.Compare, reps),
            DataKind.Char => Measure(kind, scenario, direction, DataGenerator.Chars(n, scenario, rng), Comparer<char>.Default.Compare, reps),
            DataKind.String => Measure(kind, scenario, direction, DataGenerator.Strings(n, scenario, rng, TextComparers.Ordinal), TextComparers.Ordinal.Compare, reps),
            _ => throw new ArgumentOutOfRangeException(nameof(kind))
        };
    }

    private static BenchmarkResult Measure<T>(
        DataKind kind, DataScenario scenario, SortDirection direction, T[] original, Comparison<T> comparison, int reps)
    {
        var times = new double[reps];
        var ticks = new long[reps];
        var referenceTimes = new double[reps];
        SortMetrics? last = null;
        T[]? lastSorted = null;

        Comparison<T> referenceComparison = direction == SortDirection.Ascending ? comparison : (a, b) => comparison(b, a);

        for (int r = 0; r < reps; r++)
        {
            var data = (T[])original.Clone();
            GC.Collect();
            GC.WaitForPendingFinalizers();

            last = PancakeSorter.Sort(data, comparison, direction);
            times[r] = last.ElapsedMilliseconds;
            ticks[r] = last.ElapsedTicks;
            lastSorted = data;

            // Referencia de comparación (permitida por la especificación): Array.Sort sobre los mismos datos.
            var reference = (T[])original.Clone();
            var sw = Stopwatch.StartNew();
            Array.Sort(reference, referenceComparison);
            sw.Stop();
            referenceTimes[r] = sw.Elapsed.TotalMilliseconds;
        }

        bool valid = SortValidator.MatchesReference(original, lastSorted!, comparison, direction);

        return new BenchmarkResult(
            kind, scenario, direction, original.Length, reps,
            Median(times), Median(ticks),
            last!.Comparisons, last.Flips, last.Swaps,
            valid, Median(referenceTimes));
    }

    private void Warmup()
    {
        Console.Write("Calentando el JIT… ");
        foreach (var kind in options.Types)
        {
            foreach (var direction in options.Directions)
            {
                RunCase(kind, DataScenario.Random, direction, 500, 1);
            }
        }

        Console.WriteLine("listo.");
    }

    public void WriteCsv(string path)
    {
        var inv = CultureInfo.InvariantCulture;
        var sb = new StringBuilder();
        sb.AppendLine("tipo,escenario,orden,n,repeticiones,tiempo_ms_mediana,ticks_mediana,stopwatch_frecuencia,comparaciones,comparaciones_teoricas,volteos,max_volteos_2n_3,intercambios,ns_por_n2,valido,array_sort_ms");
        foreach (var r in _results)
        {
            sb.AppendLine(string.Join(",",
                r.Kind, r.Scenario, r.Direction, r.N.ToString(inv), r.Repetitions.ToString(inv),
                r.MedianMs.ToString("0.####", inv), r.MedianTicks.ToString(inv), Stopwatch.Frequency.ToString(inv),
                r.Comparisons.ToString(inv), r.TheoreticalComparisons.ToString(inv),
                r.Flips.ToString(inv), r.MaxFlips.ToString(inv), r.Swaps.ToString(inv),
                r.NanosPerNSquared.ToString("0.####", inv), r.Valid ? "si" : "no",
                r.ArraySortMs.ToString("0.####", inv)));
        }

        File.WriteAllText(path, sb.ToString(), new UTF8Encoding(encoderShouldEmitUTF8Identifier: true));
    }

    /// <summary>
    /// Compara el crecimiento real del tiempo con el que predice Θ(n²) entre tamaños consecutivos.
    /// </summary>
    public void WriteGrowthAnalysis()
    {
        Console.WriteLine();
        ConsoleTable.WriteTitle("Teoría vs. práctica: crecimiento del tiempo entre tamaños");
        Console.WriteLine($"{"Tipo",-8} {"Escenario",-14} {"Orden",-5} {"n₁ → n₂",-20} {"× n",6} {"× esperado n²",14} {"× tiempo real",14} {"× comparaciones",16}");

        foreach (var group in _results.GroupBy(r => (r.Kind, r.Scenario, r.Direction)))
        {
            var ordered = group.OrderBy(r => r.N).ToList(); // LINQ solo para el informe, no para ordenar datos
            for (int i = 1; i < ordered.Count; i++)
            {
                var a = ordered[i - 1];
                var b = ordered[i];
                if (a.MedianMs < 0.05) continue; // tiempos demasiado pequeños para compararse con sentido

                double nFactor = (double)b.N / a.N;
                Console.WriteLine(
                    $"{Names.Kind(b.Kind),-8} {Names.Scenario(b.Scenario),-14} {Names.DirectionShort(b.Direction),-5} " +
                    $"{$"{a.N:N0} → {b.N:N0}",-20} {nFactor,6:0.#} {nFactor * nFactor,14:N0} {b.MedianMs / a.MedianMs,14:N1} " +
                    $"{(double)b.Comparisons / Math.Max(1, a.Comparisons),16:N1}");
            }
        }

        Console.WriteLine();
        Console.WriteLine("Lectura: si al multiplicar n por 10 el tiempo se multiplica por ≈ 100, el comportamiento es cuadrático, Θ(n²).");
        Console.WriteLine("Las comparaciones siempre valen n(n−1)/2 (no dependen del escenario); los volteos e intercambios sí.");
    }

    private static double Median(double[] values)
    {
        var copy = (double[])values.Clone();
        PancakeSorter.Sort(copy); // usamos nuestro propio algoritmo, también aquí
        int mid = copy.Length / 2;
        return copy.Length % 2 == 1 ? copy[mid] : (copy[mid - 1] + copy[mid]) / 2;
    }

    private static long Median(long[] values)
    {
        var copy = (long[])values.Clone();
        PancakeSorter.Sort(copy);
        return copy[copy.Length / 2];
    }
}
