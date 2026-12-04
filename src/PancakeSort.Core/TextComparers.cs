using System.Globalization;

namespace PancakeSort.Core;

/// <summary>Comparadores de texto listos para usar con <see cref="PancakeSorter"/>.</summary>
public static class TextComparers
{
    /// <summary>Orden alfabético en español de México: respeta acentos y la ñ.</summary>
    public static StringComparer Spanish { get; } = StringComparer.Create(new CultureInfo("es-MX"), ignoreCase: false);

    /// <summary>Orden alfabético en español sin distinguir mayúsculas de minúsculas.</summary>
    public static StringComparer SpanishIgnoreCase { get; } = StringComparer.Create(new CultureInfo("es-MX"), ignoreCase: true);

    /// <summary>Orden por código Unicode: el más rápido, útil en el benchmark.</summary>
    public static StringComparer Ordinal => StringComparer.Ordinal;
}
