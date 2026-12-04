using PancakeSort.Core;

namespace PancakeSort.Benchmark;

internal static class Names
{
    public static string Kind(DataKind kind) => kind switch
    {
        DataKind.Int32 => "int",
        DataKind.Double => "double",
        DataKind.Decimal => "decimal",
        DataKind.Char => "char",
        DataKind.String => "string",
        _ => kind.ToString()
    };

    public static string Scenario(DataScenario scenario) => scenario switch
    {
        DataScenario.Random => "Aleatorio",
        DataScenario.Sorted => "Ordenado",
        DataScenario.Reversed => "Invertido",
        DataScenario.NearlySorted => "Casi ordenado",
        _ => scenario.ToString()
    };

    public static string Direction(SortDirection direction) =>
        direction == SortDirection.Ascending ? "ascendente" : "descendente";

    public static string DirectionShort(SortDirection direction) =>
        direction == SortDirection.Ascending ? "asc" : "desc";
}

/// <summary>Impresión de tablas en consola, con colores para resaltar.</summary>
internal static class ConsoleTable
{
    private const string RowFormat = "{0,-14} {1,8} {2,12} {3,14} {4,16} {5,16} {6,9} {7,8} {8,16} {9,9} {10,3} {11,12}";

    public static void WriteTitle(string title)
    {
        var previous = Console.ForegroundColor;
        Console.ForegroundColor = ConsoleColor.Yellow;
        Console.WriteLine($"== {title} ==");
        Console.ForegroundColor = previous;
    }

    public static void WriteHeader()
    {
        var previous = Console.ForegroundColor;
        Console.ForegroundColor = ConsoleColor.Cyan;
        Console.WriteLine(RowFormat,
            "Escenario", "n", "Tiempo ms", "Ticks", "Comparaciones", "n(n−1)/2", "Volteos", "2n−3", "Intercambios", "ns/n²", "OK", "Array.Sort");
        Console.ForegroundColor = previous;
        WriteSeparator();
    }

    public static void WriteSeparator() => Console.WriteLine(new string('─', 151));

    public static void WriteRow(BenchmarkResult r)
    {
        var previous = Console.ForegroundColor;
        if (!r.Valid) Console.ForegroundColor = ConsoleColor.Red;

        Console.WriteLine(RowFormat,
            Names.Scenario(r.Scenario),
            r.N.ToString("N0"),
            r.MedianMs.ToString("N3"),
            r.MedianTicks.ToString("N0"),
            r.Comparisons.ToString("N0"),
            r.TheoreticalComparisons.ToString("N0"),
            r.Flips.ToString("N0"),
            r.MaxFlips.ToString("N0"),
            r.Swaps.ToString("N0"),
            r.NanosPerNSquared.ToString("N3"),
            r.Valid ? "✓" : "✗",
            r.ArraySortMs.ToString("N3"));

        Console.ForegroundColor = previous;
    }
}
