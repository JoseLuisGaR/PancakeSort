using PancakeSort.Core;

namespace PancakeSort.Benchmark;

/// <summary>
/// Pruebas de corrección: permutaciones exhaustivas, todos los tipos, ambos sentidos
/// y los ejemplos usados en la presentación.
/// </summary>
internal static class SelfTest
{
    private static int _passed;
    private static int _failed;

    public static int Run()
    {
        Console.WriteLine("Pruebas de corrección de Pancake Sort");
        Console.WriteLine(new string('─', 60));

        ExhaustivePermutations();
        AllTypesBothDirections();
        PresentationExamples();
        EarlyExit();
        Parser();
        EdgeCases();

        Console.WriteLine(new string('─', 60));
        Console.ForegroundColor = _failed == 0 ? ConsoleColor.Green : ConsoleColor.Red;
        Console.WriteLine($"Resultado: {_passed} pruebas correctas, {_failed} fallidas.");
        Console.ResetColor();
        return _failed == 0 ? 0 : 1;
    }

    private static void Check(bool condition, string name)
    {
        if (condition)
        {
            _passed++;
        }
        else
        {
            _failed++;
            Console.ForegroundColor = ConsoleColor.Red;
            Console.WriteLine($"  ✗ {name}");
            Console.ResetColor();
        }
    }

    private static void Section(string name) => Console.WriteLine($"• {name}");

    private static void ExhaustivePermutations()
    {
        Section("Todas las permutaciones de 1 a 8 elementos (asc y desc)");
        for (int n = 1; n <= 8; n++)
        {
            int count = 0, worst = 0;
            bool allOk = true;
            foreach (var perm in Permutations(n))
            {
                foreach (var dir in new[] { SortDirection.Ascending, SortDirection.Descending })
                {
                    var data = (int[])perm.Clone();
                    var m = PancakeSorter.Sort(data, dir);
                    bool ok = SortValidator.IsSorted(data, Comparer<int>.Default.Compare, dir)
                              && m.Flips <= m.MaxFlips
                              && m.Comparisons == m.TheoreticalComparisons;
                    allOk &= ok;
                    if (dir == SortDirection.Ascending) worst = (int)Math.Max(worst, m.Flips);
                }

                count++;
            }

            Check(allOk, $"permutaciones n={n}");
            Check(n < 2 || worst == 2 * n - 3, $"el peor caso de n={n} alcanza exactamente 2n−3");
            Console.WriteLine($"    n={n}: {count:N0} permutaciones, peor caso = {worst} volteos (2n−3 = {Math.Max(0, 2 * n - 3)})");
        }
    }

    private static void AllTypesBothDirections()
    {
        Section("int, double, decimal, char y string con datos aleatorios (asc y desc)");
        var rng = new Random(7);
        for (int trial = 0; trial < 200; trial++)
        {
            int n = rng.Next(0, 120);
            var scenario = (DataScenario)rng.Next(4);
            foreach (var dir in new[] { SortDirection.Ascending, SortDirection.Descending })
            {
                Check(Verify(DataGenerator.Ints(n, scenario, rng), Comparer<int>.Default.Compare, dir), $"int n={n} {scenario} {dir}");
                Check(Verify(DataGenerator.Doubles(n, scenario, rng), Comparer<double>.Default.Compare, dir), $"double n={n} {scenario} {dir}");
                Check(Verify(DataGenerator.Decimals(n, scenario, rng), Comparer<decimal>.Default.Compare, dir), $"decimal n={n} {scenario} {dir}");
                Check(Verify(DataGenerator.Chars(n, scenario, rng), Comparer<char>.Default.Compare, dir), $"char n={n} {scenario} {dir}");
                Check(Verify(DataGenerator.Strings(n, scenario, rng), TextComparers.Spanish.Compare, dir), $"string n={n} {scenario} {dir}");
            }
        }

        Check(Verify(DataGenerator.Strings(5000, DataScenario.Sorted, rng), TextComparers.Ordinal.Compare, SortDirection.Ascending),
            "palabras sintéticas ordenadas por construcción");
        var generated = DataGenerator.Strings(5000, DataScenario.Sorted, rng);
        Check(SortValidator.IsSorted(generated, TextComparers.Ordinal.Compare, SortDirection.Ascending), "el generador de palabras ordenadas ya entrega orden");
    }

    private static void PresentationExamples()
    {
        Section("Ejemplos de la presentación");
        Expect([3, 1, 5, 2, 4], flips: 6, comparisons: 10);
        Expect([2, 4, 1, 5, 3], flips: 7, comparisons: 10);
        Expect([5, 4, 3, 2, 1], flips: 1, comparisons: 10);
        Expect([1, 2, 3, 4, 5], flips: 0, comparisons: 10);
        Expect([1, 2, 3, 5, 4], flips: 4, comparisons: 10);
        Expect([4, 1, 3, 2], flips: 3, comparisons: 6);

        var words = new[] { "pera", "Árbol", "ñandú", "manzana", "nube" };
        PancakeSorter.Sort(words, TextComparers.Spanish.Compare);
        Check(string.Join(",", words) == "Árbol,manzana,nube,ñandú,pera", "orden alfabético en español (acentos y ñ)");

        var letters = new[] { 'q', 'a', 'z', 'm' };
        PancakeSorter.Sort(letters, SortDirection.Descending);
        Check(new string(letters) == "zqma", "char descendente Z → A");
    }

    private static void Expect(int[] input, int flips, int comparisons)
    {
        var data = (int[])input.Clone();
        var m = PancakeSorter.Sort(data);
        bool ok = m.Flips == flips && m.Comparisons == comparisons
                  && SortValidator.IsSorted(data, Comparer<int>.Default.Compare, SortDirection.Ascending);
        Check(ok, $"[{string.Join(", ", input)}] → {flips} volteos, {comparisons} comparaciones (obtenido {m.Flips} y {m.Comparisons})");
        Console.WriteLine($"    [{string.Join(", ", input)}]: {m.Flips} volteos, {m.Comparisons} comparaciones, {m.Swaps} intercambios");
    }

    private static void EarlyExit()
    {
        Section("Mejora opcional: comprobar si ya está ordenado (mejor caso O(n))");
        var sorted = DataGenerator.Ints(1000, DataScenario.Sorted, new Random(1));
        var m = PancakeSorter.Sort(sorted, Comparer<int>.Default.Compare, SortDirection.Ascending, checkSortedFirst: true);
        Check(m.Comparisons == 999 && m.Flips == 0, "arreglo ordenado: n − 1 comparaciones y 0 volteos");
        Console.WriteLine($"    n=1000 ordenado: {m.Comparisons} comparaciones con la mejora (sin ella: {m.TheoreticalComparisons:N0})");
    }

    private static void Parser()
    {
        Section("Lectura de datos desde texto");
        Check(((int[])ValueParser.Parse(DataKind.Int32, "5, 3;9\n-1  2")).SequenceEqual([5, 3, 9, -1, 2]), "enteros con separadores mixtos");
        Check(((double[])ValueParser.Parse(DataKind.Double, "3.5 -0.25, 10")).SequenceEqual([3.5, -0.25, 10]), "decimales con punto");
        Check(new string((char[])ValueParser.Parse(DataKind.Char, "hola, mundo")) == "holamundo", "caracteres");
        Check(((string[])ValueParser.Parse(DataKind.String, "perro gato casa")).Length == 3, "palabras separadas por espacios");
        Check(((string[])ValueParser.Parse(DataKind.String, "buenos días, hola")).Length == 2, "frases separadas por comas");

        bool threw = false;
        try { ValueParser.Parse(DataKind.Int32, "1, dos, 3"); } catch (FormatException) { threw = true; }
        Check(threw, "un valor inválido produce un mensaje de error claro");
    }

    private static void EdgeCases()
    {
        Section("Casos límite");
        var empty = Array.Empty<int>();
        var m0 = PancakeSorter.Sort(empty);
        Check(m0.Comparisons == 0 && m0.Flips == 0, "arreglo vacío");
        var one = new[] { 42 };
        var m1 = PancakeSorter.Sort(one);
        Check(m1.Flips == 0 && one[0] == 42, "un solo elemento");
        var same = new[] { 7, 7, 7, 7 };
        var m2 = PancakeSorter.Sort(same);
        Check(m2.Flips == 0, "todos iguales: no voltea nada");
        var flip = new[] { 1, 2, 3, 4, 5 };
        PancakeSorter.Flip(flip, 2);
        Check(flip.SequenceEqual([3, 2, 1, 4, 5]), "Flip(arr, 2) invierte solo el prefijo [0..2]");
    }

    private static bool Verify<T>(T[] data, Comparison<T> comparison, SortDirection direction)
    {
        var original = (T[])data.Clone();
        var m = PancakeSorter.Sort(data, comparison, direction);
        return SortValidator.MatchesReference(original, data, comparison, direction)
               && m.Flips <= m.MaxFlips
               && m.Comparisons == m.TheoreticalComparisons;
    }

    private static IEnumerable<int[]> Permutations(int n)
    {
        var a = new int[n];
        for (int i = 0; i < n; i++) a[i] = i + 1;
        return Permute(a, 0);
    }

    private static IEnumerable<int[]> Permute(int[] a, int start)
    {
        if (start == a.Length)
        {
            yield return (int[])a.Clone();
            yield break;
        }

        for (int i = start; i < a.Length; i++)
        {
            (a[start], a[i]) = (a[i], a[start]);
            foreach (var p in Permute(a, start + 1)) yield return p;
            (a[start], a[i]) = (a[i], a[start]);
        }
    }
}
