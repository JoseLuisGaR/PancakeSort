namespace PancakeSort.Core;

/// <summary>Tipos de dato que la aplicación sabe generar, cargar y ordenar.</summary>
public enum DataKind
{
    Int32,
    Double,
    Decimal,
    Char,
    String
}

/// <summary>Escenario (forma) del conjunto de datos de entrada.</summary>
public enum DataScenario
{
    Random,
    Sorted,
    Reversed,
    NearlySorted
}

/// <summary>
/// Genera conjuntos de datos de prueba sin usar ningún método de ordenamiento de .NET:
/// los datos "ordenados" se construyen ya en orden (secuencias crecientes).
/// </summary>
public static class DataGenerator
{
    private static readonly string[] SpanishWords =
    [
        "manzana", "perro", "casa", "árbol", "zapato", "luna", "sol", "mesa", "silla", "gato",
        "nube", "río", "montaña", "libro", "lápiz", "ventana", "puerta", "camino", "ciudad", "playa",
        "fuego", "agua", "tierra", "viento", "flor", "jardín", "pan", "leche", "queso", "uva",
        "naranja", "limón", "pera", "fresa", "mango", "piña", "coco", "melón", "sandía", "kiwi",
        "computadora", "teclado", "ratón", "pantalla", "algoritmo", "arreglo", "pila", "cola", "grafo", "nodo",
        "tortita", "espátula", "volteo", "índice", "memoria", "proceso", "dato", "clave", "valor", "lista",
        "escuela", "maestro", "alumno", "examen", "tarea", "proyecto", "video", "código", "clase", "objeto"
    ];

    public static int[] Ints(int n, DataScenario scenario, Random rng)
    {
        var data = new int[n];
        if (scenario == DataScenario.Random)
        {
            for (int i = 0; i < n; i++) data[i] = rng.Next(-1_000_000, 1_000_001);
            return data;
        }

        int value = rng.Next(-1000, 1);
        for (int i = 0; i < n; i++)
        {
            data[i] = value;
            value += rng.Next(0, 10); // creciente (puede repetir valores)
        }

        return Shape(data, scenario, rng);
    }

    public static double[] Doubles(int n, DataScenario scenario, Random rng)
    {
        var data = new double[n];
        if (scenario == DataScenario.Random)
        {
            for (int i = 0; i < n; i++) data[i] = Math.Round(rng.NextDouble() * 2000 - 1000, 2);
            return data;
        }

        double value = -500;
        for (int i = 0; i < n; i++)
        {
            data[i] = Math.Round(value, 2); // redondear es monótono: sigue creciente
            value += rng.NextDouble() * 10;
        }

        return Shape(data, scenario, rng);
    }

    public static decimal[] Decimals(int n, DataScenario scenario, Random rng)
    {
        var source = Doubles(n, scenario, rng);
        var data = new decimal[n];
        for (int i = 0; i < n; i++) data[i] = (decimal)source[i];
        return data;
    }

    public static char[] Chars(int n, DataScenario scenario, Random rng)
    {
        var data = new char[n];
        if (scenario == DataScenario.Random)
        {
            for (int i = 0; i < n; i++) data[i] = (char)('a' + rng.Next(26));
            return data;
        }

        for (int i = 0; i < n; i++) data[i] = (char)('a' + (int)((long)i * 26 / Math.Max(n, 1)));
        return Shape(data, scenario, rng);
    }

    /// <summary>
    /// Palabras. Para n pequeños (≤ 200) usa palabras reales en español; para n grandes,
    /// palabras sintéticas de letras minúsculas.
    /// </summary>
    /// <param name="comparer">
    /// Regla con la que se dejarán en orden las palabras reales (por defecto, español es-MX).
    /// Debe ser la misma que se use después para ordenar, o "ordenado" no lo sería para ella.
    /// </param>
    public static string[] Strings(int n, DataScenario scenario, Random rng, StringComparer? comparer = null)
    {
        if (n <= 200)
        {
            var words = new string[n];
            for (int i = 0; i < n; i++) words[i] = SpanishWords[rng.Next(SpanishWords.Length)];
            if (scenario == DataScenario.Random) return words;

            // Para n pequeño basta con nuestro propio algoritmo para dejarlas en orden.
            PancakeSorter.Sort(words, (comparer ?? TextComparers.Spanish).Compare);
            return Shape(words, scenario, rng);
        }

        var data = new string[n];
        if (scenario == DataScenario.Random)
        {
            for (int i = 0; i < n; i++) data[i] = RandomWord(rng);
            return data;
        }

        // Números crecientes codificados en base 26 con ancho fijo: el orden alfabético
        // coincide con el orden numérico, así que salen ordenadas por construcción.
        long value = rng.Next(0, 1000);
        for (int i = 0; i < n; i++)
        {
            data[i] = Base26(value, 6);
            value += rng.Next(1, 2500);
        }

        return Shape(data, scenario, rng);
    }

    /// <summary>Genera datos de cualquier tipo como arreglo de objetos (útil para la UI).</summary>
    public static Array Generate(DataKind kind, int n, DataScenario scenario, int? seed = null)
    {
        var rng = seed is null ? new Random() : new Random(seed.Value);
        return kind switch
        {
            DataKind.Int32 => Ints(n, scenario, rng),
            DataKind.Double => Doubles(n, scenario, rng),
            DataKind.Decimal => Decimals(n, scenario, rng),
            DataKind.Char => Chars(n, scenario, rng),
            DataKind.String => Strings(n, scenario, rng),
            _ => throw new ArgumentOutOfRangeException(nameof(kind))
        };
    }

    /// <summary>Invierte el arreglo completo sin usar Array.Reverse (es un flip(n − 1)).</summary>
    public static void ReverseInPlace<T>(T[] data)
    {
        if (data.Length > 1) PancakeSorter.Flip(data, data.Length - 1);
    }

    private static T[] Shape<T>(T[] ascending, DataScenario scenario, Random rng)
    {
        switch (scenario)
        {
            case DataScenario.Sorted:
                break;
            case DataScenario.Reversed:
                ReverseInPlace(ascending);
                break;
            case DataScenario.NearlySorted:
                // Ordenado, pero con ~5 % de pares intercambiados al azar (al menos uno).
                int swaps = Math.Max(1, ascending.Length / 20);
                for (int s = 0; s < swaps && ascending.Length > 1; s++)
                {
                    int a = rng.Next(ascending.Length);
                    int b = rng.Next(ascending.Length);
                    (ascending[a], ascending[b]) = (ascending[b], ascending[a]);
                }

                break;
        }

        return ascending;
    }

    private static string RandomWord(Random rng)
    {
        int length = rng.Next(3, 9);
        Span<char> chars = stackalloc char[length];
        for (int i = 0; i < length; i++) chars[i] = (char)('a' + rng.Next(26));
        return new string(chars);
    }

    private static string Base26(long value, int width)
    {
        Span<char> chars = stackalloc char[width];
        for (int i = width - 1; i >= 0; i--)
        {
            chars[i] = (char)('a' + (int)(value % 26));
            value /= 26;
        }

        return new string(chars);
    }
}
