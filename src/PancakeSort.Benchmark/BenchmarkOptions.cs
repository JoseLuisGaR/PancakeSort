using PancakeSort.Core;

namespace PancakeSort.Benchmark;

/// <summary>Opciones de línea de comandos del benchmark.</summary>
internal sealed class BenchmarkOptions
{
    public int[] Sizes { get; private set; } = [100, 1_000, 10_000, 50_000];
    public DataKind[] Types { get; private set; } = [DataKind.Int32, DataKind.Double, DataKind.Char, DataKind.String];
    public DataScenario[] Scenarios { get; private set; } = [DataScenario.Random, DataScenario.Sorted, DataScenario.Reversed, DataScenario.NearlySorted];
    public SortDirection[] Directions { get; private set; } = [SortDirection.Ascending];
    public int? Repetitions { get; private set; }
    public string CsvPath { get; private set; } = "resultados_benchmark.csv";
    public int Seed { get; private set; } = 2026;
    public bool SelfTest { get; private set; }
    public bool ShowHelp { get; private set; }

    public const string Help = """
        PancakeSort.Benchmark — pruebas de estrés de Pancake Sort (.NET 10)

        Uso: dotnet run -c Release -- [opciones]

          --sizes 100,1000,10000     Tamaños de muestra (por defecto 100,1000,10000,50000)
          --full                     Agrega 100000 a los tamaños (tarda varios minutos)
          --quick                    Solo 100,1000,5000 (para una demo rápida)
          --types int,double,decimal,char,string
          --scenarios random,sorted,reversed,nearly
          --order asc|desc|both      Sentido del ordenamiento (por defecto asc)
          --reps N                   Repeticiones por caso (por defecto: 7 si n≤1000, 3 si n≤10000, 1 si más)
          --seed N                   Semilla de los datos (por defecto 2026, resultados reproducibles)
          --csv archivo.csv          Dónde guardar los resultados (por defecto resultados_benchmark.csv)
          --selftest                 Ejecuta las pruebas de corrección y termina
          --help                     Muestra esta ayuda
        """;

    public int RepetitionsFor(int n) => Repetitions ?? (n <= 1_000 ? 7 : n <= 10_000 ? 3 : 1);

    public static BenchmarkOptions Parse(string[] args)
    {
        var o = new BenchmarkOptions();
        for (int i = 0; i < args.Length; i++)
        {
            string arg = args[i].ToLowerInvariant();
            string Next() => i + 1 < args.Length ? args[++i] : throw new ArgumentException($"Falta el valor de {arg}");

            switch (arg)
            {
                case "--sizes":
                    o.Sizes = Next().Split(',', StringSplitOptions.RemoveEmptyEntries)
                        .Select(s => int.Parse(s.Replace("_", ""))).ToArray();
                    break;
                case "--full":
                    o.Sizes = [100, 1_000, 10_000, 50_000, 100_000];
                    break;
                case "--quick":
                    o.Sizes = [100, 1_000, 5_000];
                    break;
                case "--types":
                    o.Types = Next().Split(',', StringSplitOptions.RemoveEmptyEntries).Select(ParseKind).ToArray();
                    break;
                case "--scenarios":
                    o.Scenarios = Next().Split(',', StringSplitOptions.RemoveEmptyEntries).Select(ParseScenario).ToArray();
                    break;
                case "--order":
                    o.Directions = Next().ToLowerInvariant() switch
                    {
                        "asc" => [SortDirection.Ascending],
                        "desc" => [SortDirection.Descending],
                        "both" => [SortDirection.Ascending, SortDirection.Descending],
                        var v => throw new ArgumentException($"Orden desconocido: {v}")
                    };
                    break;
                case "--reps":
                    o.Repetitions = int.Parse(Next());
                    break;
                case "--seed":
                    o.Seed = int.Parse(Next());
                    break;
                case "--csv":
                    o.CsvPath = Next();
                    break;
                case "--selftest":
                    o.SelfTest = true;
                    break;
                case "--help":
                case "-h":
                case "/?":
                    o.ShowHelp = true;
                    break;
                default:
                    throw new ArgumentException($"Opción desconocida: {args[i]}");
            }
        }

        return o;
    }

    private static DataKind ParseKind(string s) => s.Trim().ToLowerInvariant() switch
    {
        "int" or "int32" => DataKind.Int32,
        "double" => DataKind.Double,
        "decimal" => DataKind.Decimal,
        "char" => DataKind.Char,
        "string" => DataKind.String,
        _ => throw new ArgumentException($"Tipo desconocido: {s}")
    };

    private static DataScenario ParseScenario(string s) => s.Trim().ToLowerInvariant() switch
    {
        "random" or "aleatorio" => DataScenario.Random,
        "sorted" or "ordenado" => DataScenario.Sorted,
        "reversed" or "invertido" => DataScenario.Reversed,
        "nearly" or "casi" => DataScenario.NearlySorted,
        _ => throw new ArgumentException($"Escenario desconocido: {s}")
    };
}
