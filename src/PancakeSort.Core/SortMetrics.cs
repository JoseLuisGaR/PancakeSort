using System.Diagnostics;

namespace PancakeSort.Core;

/// <summary>
/// Métricas exactas de una ejecución de Pancake Sort.
/// </summary>
public sealed class SortMetrics
{
    public SortMetrics(int n) => N = n;

    /// <summary>Tamaño del arreglo ordenado.</summary>
    public int N { get; }

    /// <summary>Comparaciones entre elementos (llamadas al comparador).</summary>
    public long Comparisons { get; internal set; }

    /// <summary>Volteos de prefijo realizados (llamadas a Flip).</summary>
    public long Flips { get; internal set; }

    /// <summary>Intercambios de dos elementos hechos dentro de los volteos.</summary>
    public long Swaps { get; internal set; }

    /// <summary>Escrituras en el arreglo (cada intercambio escribe dos posiciones).</summary>
    public long ElementWrites => Swaps * 2;

    /// <summary>Ticks del <see cref="Stopwatch"/> (dependen de <see cref="Stopwatch.Frequency"/>).</summary>
    public long ElapsedTicks { get; internal set; }

    /// <summary>Tiempo transcurrido medido con <see cref="Stopwatch"/>.</summary>
    public TimeSpan Elapsed { get; internal set; }

    /// <summary>Tiempo en milisegundos con decimales.</summary>
    public double ElapsedMilliseconds => Elapsed.TotalMilliseconds;

    /// <summary>Comparaciones que predice la teoría para la versión básica: n(n−1)/2.</summary>
    public long TheoreticalComparisons => (long)N * (N - 1) / 2;

    /// <summary>Máximo de volteos del algoritmo simple: 2n − 3 (0 si n &lt; 2).</summary>
    public long MaxFlips => N < 2 ? 0 : 2L * N - 3;

    /// <summary>Frecuencia del cronómetro, útil para convertir ticks a tiempo.</summary>
    public static long TicksPerSecond => Stopwatch.Frequency;

    public override string ToString() =>
        $"n={N}, comparaciones={Comparisons:N0}, volteos={Flips:N0}, intercambios={Swaps:N0}, tiempo={ElapsedMilliseconds:N3} ms ({ElapsedTicks:N0} ticks)";
}
