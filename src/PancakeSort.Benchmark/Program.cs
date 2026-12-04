using System.Diagnostics;
using System.Text;
using PancakeSort.Benchmark;

Console.OutputEncoding = Encoding.UTF8;

BenchmarkOptions options;
try
{
    options = BenchmarkOptions.Parse(args);
}
catch (Exception ex) when (ex is ArgumentException or FormatException)
{
    Console.Error.WriteLine(ex.Message);
    Console.WriteLine(BenchmarkOptions.Help);
    return 2;
}

if (options.ShowHelp)
{
    Console.WriteLine(BenchmarkOptions.Help);
    return 0;
}

if (options.SelfTest)
{
    return SelfTest.Run();
}

Console.WriteLine("╔══════════════════════════════════════════════════════════════╗");
Console.WriteLine("║        PANCAKE SORT · Benchmark en C# (.NET 10)              ║");
Console.WriteLine("╚══════════════════════════════════════════════════════════════╝");
Console.WriteLine($"Runtime: {Environment.Version} · {Environment.OSVersion} · {Environment.ProcessorCount} núcleos");
Console.WriteLine($"Stopwatch: alta resolución = {Stopwatch.IsHighResolution}, frecuencia = {Stopwatch.Frequency:N0} ticks/s");
#if DEBUG
Console.ForegroundColor = ConsoleColor.Yellow;
Console.WriteLine("Aviso: compilado en Debug. Para medir tiempos reales usa: dotnet run -c Release");
Console.ResetColor();
#endif
Console.WriteLine($"Tamaños: {string.Join(", ", options.Sizes.Select(s => s.ToString("N0")))} · Semilla: {options.Seed}");
Console.WriteLine("Tiempo = mediana de las repeticiones. ns/n² ≈ constante ⇒ comportamiento cuadrático.");

var total = Stopwatch.StartNew();
var runner = new BenchmarkRunner(options);
runner.Run();
runner.WriteGrowthAnalysis();
runner.WriteCsv(options.CsvPath);
total.Stop();

Console.WriteLine();
Console.WriteLine($"Resultados guardados en: {Path.GetFullPath(options.CsvPath)}");
Console.WriteLine($"Duración total: {total.Elapsed:mm\\:ss}");
bool allValid = runner.Results.All(r => r.Valid);
Console.ForegroundColor = allValid ? ConsoleColor.Green : ConsoleColor.Red;
Console.WriteLine(allValid
    ? "Todas las salidas coinciden con la referencia (Array.Sort usado solo para validar)."
    : "¡Atención! Hay resultados que no coinciden con la referencia.");
Console.ResetColor();
return allValid ? 0 : 1;
