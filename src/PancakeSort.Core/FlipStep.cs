namespace PancakeSort.Core;

/// <summary>Motivo de un volteo dentro de una ronda.</summary>
public enum FlipReason
{
    /// <summary>flip(m): sube el elemento elegido a la cima (índice 0).</summary>
    BringToTop,

    /// <summary>flip(size − 1): baja la cima a su posición final.</summary>
    SendToPlace
}

/// <summary>
/// Fotografía del arreglo justo después de un volteo. Sirve para animar o registrar el proceso.
/// </summary>
/// <param name="Number">Número de volteo (1, 2, 3…).</param>
/// <param name="RoundSize">Tamaño de la zona sin ordenar en esa ronda.</param>
/// <param name="K">Índice del volteo: se invirtió arr[0..K].</param>
/// <param name="Reason">Si el volteo subió el elemento a la cima o lo bajó a su lugar.</param>
/// <param name="Snapshot">Copia del arreglo después del volteo.</param>
/// <param name="SortedFrom">Índice donde empieza la zona ya ordenada después del volteo.</param>
public sealed record FlipStep<T>(int Number, int RoundSize, int K, FlipReason Reason, T[] Snapshot, int SortedFrom);
