using System.Diagnostics;

namespace PancakeSort.Core;

/// <summary>
/// Implementación propia (desde cero) de Pancake Sort.
/// La única operación que mueve datos es <see cref="Flip{T}(T[], int)"/>: invertir el prefijo arr[0..k].
/// </summary>
/// <remarks>
/// En cada ronda se busca el "mejor" elemento de la zona sin ordenar arr[0..size−1]
/// (el máximo en orden ascendente, el mínimo en orden descendente), se sube a la cima
/// con flip(m) y se baja a su lugar definitivo con flip(size − 1).
/// Tiempo: Θ(n²) comparaciones; como máximo 2n − 3 volteos. Memoria extra: O(1).
/// No es estable. Es iterativo e in-place.
/// </remarks>
public static class PancakeSorter
{
    /// <summary>
    /// Ordena cualquier tipo que implemente <see cref="IComparable{T}"/> (int, double, decimal, char, string…).
    /// </summary>
    public static SortMetrics Sort<T>(T[] items, SortDirection direction = SortDirection.Ascending)
        where T : IComparable<T>
        => Sort(items, Comparer<T>.Default.Compare, direction);

    /// <summary>
    /// Ordena usando un delegado <see cref="Comparison{T}"/> (por ejemplo, para comparar texto
    /// con una cultura concreta o sin distinguir mayúsculas).
    /// </summary>
    /// <param name="items">Arreglo a ordenar; se modifica en el lugar.</param>
    /// <param name="comparison">Regla de comparación en sentido ascendente.</param>
    /// <param name="direction">Ascendente o descendente.</param>
    /// <param name="checkSortedFirst">
    /// Si es <c>true</c>, antes de empezar comprueba con n − 1 comparaciones si ya está ordenado
    /// y, en ese caso, termina. Convierte el mejor caso en O(n).
    /// </param>
    /// <param name="onFlip">
    /// Callback opcional que recibe una copia del arreglo tras cada volteo.
    /// El cronómetro se pausa mientras se ejecuta, para no contaminar la medición.
    /// </param>
    public static SortMetrics Sort<T>(
        T[] items,
        Comparison<T> comparison,
        SortDirection direction = SortDirection.Ascending,
        bool checkSortedFirst = false,
        Action<FlipStep<T>>? onFlip = null)
    {
        ArgumentNullException.ThrowIfNull(items);
        ArgumentNullException.ThrowIfNull(comparison);

        var metrics = new SortMetrics(items.Length);
        bool ascending = direction == SortDirection.Ascending;
        var stopwatch = Stopwatch.StartNew();

        if (checkSortedFirst && IsAlreadySorted(items, comparison, ascending, metrics))
        {
            stopwatch.Stop();
            Finish(metrics, stopwatch);
            return metrics;
        }

        int stepNumber = 0;

        // size = tamaño de la zona sin ordenar arr[0..size−1].
        for (int size = items.Length; size > 1; size--)
        {
            // 1. Buscar el índice del elemento que debe quedar al fondo de la zona.
            int target = 0;
            for (int i = 1; i < size; i++)
            {
                metrics.Comparisons++;
                int c = comparison(items[i], items[target]);
                // Ascendente: buscamos el máximo. Descendente: el mínimo.
                // Con ">=" nos quedamos con la ÚLTIMA aparición del máximo: si hay valores
                // repetidos y uno ya está al fondo de la zona, la ronda no voltea nada.
                if (ascending ? c >= 0 : c <= 0)
                {
                    target = i;
                }
            }

            // Ya está en su posición final: esta ronda no voltea nada.
            if (target == size - 1)
            {
                continue;
            }

            // 2. Subirlo a la cima, si no está ya ahí.
            if (target != 0)
            {
                FlipCounted(items, target, metrics);
                Report(onFlip, stopwatch, ++stepNumber, size, target, FlipReason.BringToTop, items, size);
            }

            // 3. Bajarlo de la cima a su lugar definitivo.
            FlipCounted(items, size - 1, metrics);
            Report(onFlip, stopwatch, ++stepNumber, size, size - 1, FlipReason.SendToPlace, items, size - 1);
        }

        stopwatch.Stop();
        Finish(metrics, stopwatch);
        return metrics;
    }

    /// <summary>
    /// Invierte el prefijo arr[0..k] en el lugar, con dos punteros que se cruzan.
    /// </summary>
    public static void Flip<T>(T[] items, int k)
    {
        ArgumentNullException.ThrowIfNull(items);
        ArgumentOutOfRangeException.ThrowIfNegative(k);
        ArgumentOutOfRangeException.ThrowIfGreaterThanOrEqual(k, items.Length);

        int i = 0, j = k;
        while (i < j)
        {
            (items[i], items[j]) = (items[j], items[i]);
            i++;
            j--;
        }
    }

    private static void FlipCounted<T>(T[] items, int k, SortMetrics metrics)
    {
        metrics.Flips++;
        int i = 0, j = k;
        while (i < j)
        {
            (items[i], items[j]) = (items[j], items[i]);
            metrics.Swaps++;
            i++;
            j--;
        }
    }

    private static bool IsAlreadySorted<T>(T[] items, Comparison<T> comparison, bool ascending, SortMetrics metrics)
    {
        for (int i = 1; i < items.Length; i++)
        {
            metrics.Comparisons++;
            int c = comparison(items[i - 1], items[i]);
            if (ascending ? c > 0 : c < 0)
            {
                return false;
            }
        }

        return true;
    }

    private static void Report<T>(
        Action<FlipStep<T>>? onFlip, Stopwatch stopwatch, int number, int size, int k,
        FlipReason reason, T[] items, int sortedFrom)
    {
        if (onFlip is null)
        {
            return;
        }

        stopwatch.Stop();
        onFlip(new FlipStep<T>(number, size, k, reason, (T[])items.Clone(), sortedFrom));
        stopwatch.Start();
    }

    private static void Finish(SortMetrics metrics, Stopwatch stopwatch)
    {
        metrics.ElapsedTicks = stopwatch.ElapsedTicks;
        metrics.Elapsed = stopwatch.Elapsed;
    }
}
