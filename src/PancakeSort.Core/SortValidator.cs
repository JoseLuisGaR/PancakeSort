namespace PancakeSort.Core;

/// <summary>
/// Verificaciones de resultado. Aquí sí se usa Array.Sort, pero solo como referencia de validación,
/// tal como permite la especificación; el ordenamiento principal siempre lo hace <see cref="PancakeSorter"/>.
/// </summary>
public static class SortValidator
{
    /// <summary>Comprueba que cada par vecino respeta el sentido pedido.</summary>
    public static bool IsSorted<T>(T[] items, Comparison<T> comparison, SortDirection direction)
    {
        for (int i = 1; i < items.Length; i++)
        {
            int c = comparison(items[i - 1], items[i]);
            if (direction == SortDirection.Ascending ? c > 0 : c < 0) return false;
        }

        return true;
    }

    /// <summary>
    /// Compara el resultado de Pancake Sort con el de Array.Sort (referencia) sobre la entrada original.
    /// </summary>
    public static bool MatchesReference<T>(T[] original, T[] sortedByPancake, Comparison<T> comparison, SortDirection direction)
    {
        if (original.Length != sortedByPancake.Length) return false;

        var reference = (T[])original.Clone();
        Comparison<T> effective = direction == SortDirection.Ascending
            ? comparison
            : (a, b) => comparison(b, a);
        Array.Sort(reference, effective); // solo validación

        for (int i = 0; i < reference.Length; i++)
        {
            if (comparison(reference[i], sortedByPancake[i]) != 0) return false;
        }

        return true;
    }
}
