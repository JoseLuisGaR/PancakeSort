using System.Globalization;

namespace PancakeSort.Core;

/// <summary>
/// Convierte texto (escrito a mano o leído de un archivo .txt/.csv) en arreglos tipados.
/// Números: separados por comas, punto y coma, espacios o saltos de línea; el decimal se escribe con punto.
/// Caracteres: cada carácter que no sea separador es un elemento ("hola" → h, o, l, a).
/// Palabras: separadas por comas, punto y coma o saltos de línea; si no hay ninguno, por espacios.
/// </summary>
public static class ValueParser
{
    private static readonly char[] NumberSeparators = [',', ';', ' ', '\t', '\r', '\n'];
    private static readonly char[] WordSeparators = [',', ';', '\t', '\r', '\n'];

    public static Array Parse(DataKind kind, string text)
    {
        ArgumentNullException.ThrowIfNull(text);
        return kind switch
        {
            DataKind.Int32 => ParseNumbers(text, s => int.Parse(s, NumberStyles.Integer, CultureInfo.InvariantCulture)),
            DataKind.Double => ParseNumbers(text, s => double.Parse(s, NumberStyles.Float, CultureInfo.InvariantCulture)),
            DataKind.Decimal => ParseNumbers(text, s => decimal.Parse(s, NumberStyles.Number, CultureInfo.InvariantCulture)),
            DataKind.Char => ParseChars(text),
            DataKind.String => ParseWords(text),
            _ => throw new ArgumentOutOfRangeException(nameof(kind))
        };
    }

    private static T[] ParseNumbers<T>(string text, Func<string, T> parse)
    {
        var tokens = text.Split(NumberSeparators, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        var result = new T[tokens.Length];
        for (int i = 0; i < tokens.Length; i++)
        {
            try
            {
                result[i] = parse(tokens[i]);
            }
            catch (Exception ex) when (ex is FormatException or OverflowException)
            {
                throw new FormatException($"El valor «{tokens[i]}» (posición {i + 1}) no es un número válido. Usa punto para los decimales.", ex);
            }
        }

        return result;
    }

    private static char[] ParseChars(string text)
    {
        var list = new List<char>(text.Length);
        foreach (char c in text)
        {
            if (!char.IsWhiteSpace(c) && c != ',' && c != ';') list.Add(c);
        }

        return list.ToArray();
    }

    private static string[] ParseWords(string text)
    {
        bool hasExplicitSeparators = text.IndexOfAny(WordSeparators) >= 0;
        return hasExplicitSeparators
            ? text.Split(WordSeparators, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            : text.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries);
    }
}
