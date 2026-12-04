using System.Globalization;

namespace PancakeSort.Core;

/// <summary>Un paso listo para mostrarse en pantalla (texto ya formateado).</summary>
/// <param name="Number">Número de volteo.</param>
/// <param name="Description">Texto como «Ronda s=5 · flip(2): subir a la cima».</param>
/// <param name="Values">Valores del arreglo después del volteo, como texto.</param>
/// <param name="Ranks">Posición de cada valor en el orden final ascendente (0 = el menor); sirve para dibujar tortitas.</param>
/// <param name="K">Índice del volteo: se invirtió [0..K].</param>
/// <param name="SortedFrom">Desde qué índice el arreglo ya está en su lugar definitivo.</param>
public sealed record StepView(int Number, string Description, string[] Values, int[] Ranks, int K, int SortedFrom);

/// <summary>Resultado de ordenar dentro de una sesión.</summary>
public sealed record SessionResult(string[] SortedValues, SortMetrics Metrics, bool IsValid, IReadOnlyList<StepView> Steps, int[] InitialRanks);

/// <summary>
/// Contrato no genérico para que la interfaz gráfica trabaje igual con int, double, decimal, char y string.
/// </summary>
public interface ISortSession
{
    DataKind Kind { get; }
    int Count { get; }
    string[] OriginalValues { get; }

    /// <summary>Ordena una copia de los datos originales (los originales no cambian).</summary>
    /// <param name="direction">Sentido del ordenamiento.</param>
    /// <param name="recordSteps">Registrar cada volteo (solo se aplica si n ≤ <paramref name="maxStepsElements"/>).</param>
    /// <param name="maxStepsElements">Límite de elementos para registrar pasos.</param>
    SessionResult Run(SortDirection direction, bool recordSteps, int maxStepsElements = 60);
}

/// <summary>Sesión genérica: guarda los datos originales y sabe compararlos y mostrarlos.</summary>
public sealed class SortSession<T> : ISortSession
{
    private readonly T[] _original;
    private readonly Comparison<T> _comparison;
    private readonly Func<T, string> _format;

    public SortSession(DataKind kind, T[] data, Comparison<T> comparison, Func<T, string> format)
    {
        Kind = kind;
        _original = (T[])data.Clone();
        _comparison = comparison;
        _format = format;
        OriginalValues = Format(_original);
    }

    public DataKind Kind { get; }
    public int Count => _original.Length;
    public string[] OriginalValues { get; }

    public SessionResult Run(SortDirection direction, bool recordSteps, int maxStepsElements = 60)
    {
        var working = (T[])_original.Clone();
        var steps = new List<StepView>();
        bool record = recordSteps && working.Length <= maxStepsElements;

        Action<FlipStep<T>>? onFlip = null;
        if (record)
        {
            onFlip = step =>
            {
                string what = step.Reason == FlipReason.BringToTop ? "subir a la cima" : "bajar a su lugar";
                steps.Add(new StepView(
                    step.Number,
                    $"Ronda s={step.RoundSize} · flip({step.K}): {what}",
                    Format(step.Snapshot),
                    Ranks(step.Snapshot),
                    step.K,
                    step.SortedFrom));
            };
        }

        var metrics = PancakeSorter.Sort(working, _comparison, direction, checkSortedFirst: false, onFlip);
        bool valid = SortValidator.MatchesReference(_original, working, _comparison, direction);
        int[] initialRanks = record ? Ranks(_original) : [];
        return new SessionResult(Format(working), metrics, valid, steps, initialRanks);
    }

    private string[] Format(T[] values)
    {
        var text = new string[values.Length];
        for (int i = 0; i < values.Length; i++) text[i] = _format(values[i]);
        return text;
    }

    // Rango = cuántos elementos del original son estrictamente menores (O(n²), solo para n pequeños).
    private int[] Ranks(T[] values)
    {
        var ranks = new int[values.Length];
        for (int i = 0; i < values.Length; i++)
        {
            int smaller = 0;
            foreach (var other in _original)
            {
                if (_comparison(other, values[i]) < 0) smaller++;
            }

            ranks[i] = smaller;
        }

        return ranks;
    }
}

/// <summary>Crea sesiones del tipo correcto a partir de datos generados o de texto.</summary>
public static class SortSessionFactory
{
    public static ISortSession Generate(DataKind kind, int count, DataScenario scenario, bool ignoreCase = false, int? seed = null)
        => FromArray(kind, DataGenerator.Generate(kind, count, scenario, seed), ignoreCase);

    public static ISortSession FromText(DataKind kind, string text, bool ignoreCase = false)
        => FromArray(kind, ValueParser.Parse(kind, text), ignoreCase);

    public static ISortSession FromArray(DataKind kind, Array data, bool ignoreCase = false)
    {
        var inv = CultureInfo.InvariantCulture;
        return kind switch
        {
            DataKind.Int32 => new SortSession<int>(kind, (int[])data, Comparer<int>.Default.Compare, v => v.ToString(inv)),
            DataKind.Double => new SortSession<double>(kind, (double[])data, Comparer<double>.Default.Compare, v => v.ToString("0.######", inv)),
            DataKind.Decimal => new SortSession<decimal>(kind, (decimal[])data, Comparer<decimal>.Default.Compare, v => v.ToString("0.######", inv)),
            DataKind.Char => new SortSession<char>(kind, (char[])data, Comparer<char>.Default.Compare, v => v.ToString()),
            DataKind.String => new SortSession<string>(
                kind,
                (string[])data,
                (ignoreCase ? TextComparers.SpanishIgnoreCase : TextComparers.Spanish).Compare,
                v => v),
            _ => throw new ArgumentOutOfRangeException(nameof(kind))
        };
    }
}
