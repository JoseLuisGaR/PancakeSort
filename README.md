# Pancake Sort · Análisis y benchmarking en C# (.NET 10)

Proyecto final de **Estructura de Datos** · Ingeniería en Informática · TecNM Campus Monclova.
Algoritmo asignado: **Pancake Sort** (ordenamiento por volteo de prefijos).

## Estructura de la solución

```
PancakeSort.sln
├── src/
│   ├── PancakeSort.Core/        Biblioteca de clases compartida (net10.0)
│   │   ├── PancakeSorter.cs     ← el algoritmo, implementado desde cero
│   │   ├── SortMetrics.cs       ← contadores y tiempo (Stopwatch)
│   │   ├── SortDirection.cs     ← Ascendente / Descendente
│   │   ├── FlipStep.cs          ← fotografía de cada volteo (para animar)
│   │   ├── DataGenerator.cs     ← datos aleatorios, ordenados, invertidos, casi ordenados
│   │   ├── ValueParser.cs       ← lee números, letras y palabras desde texto/archivo
│   │   ├── TextComparers.cs     ← comparadores de texto (español es-MX, ordinal)
│   │   ├── SortValidator.cs     ← validación contra Array.Sort (solo referencia)
│   │   └── SortSession.cs       ← puente genérico ↔ interfaz gráfica
│   ├── PancakeSort.Benchmark/   Aplicación de consola (net10.0)
│   └── PancakeSort.WinForms/    Aplicación de escritorio Windows Forms (net10.0-windows)
├── datos/                       Archivos de ejemplo para cargar en la app
├── GUION_VIDEO.md               Guion del video con tiempos por sección
└── resultados/                  Resultados de referencia del benchmark (.txt y .csv)
```

## Requisitos

- **.NET 10 SDK**
- Visual Studio 2026 o Visual Studio 2022 (17.14 o posterior) con la carga de trabajo “Desarrollo de escritorio de .NET”,
  o solo la CLI de .NET.
- La app de Windows Forms necesita Windows. La biblioteca y el benchmark de consola corren en Windows, Linux y macOS.

## Cómo ejecutar

```bash
# Compilar todo
dotnet build -c Release

# Pruebas de corrección (permutaciones exhaustivas, todos los tipos, ambos sentidos)
dotnet run -c Release --project src/PancakeSort.Benchmark -- --selftest

# Benchmark completo por defecto (100, 1 000, 10 000 y 50 000 elementos; ~1 min)
dotnet run -c Release --project src/PancakeSort.Benchmark

# Variantes útiles
dotnet run -c Release --project src/PancakeSort.Benchmark -- --quick               # demo rápida
dotnet run -c Release --project src/PancakeSort.Benchmark -- --full                # agrega 100 000
dotnet run -c Release --project src/PancakeSort.Benchmark -- --order both          # asc y desc
dotnet run -c Release --project src/PancakeSort.Benchmark -- --types int,string --scenarios random,reversed
dotnet run -c Release --project src/PancakeSort.Benchmark -- --help

# Aplicación de escritorio (en Windows)
dotnet run -c Release --project src/PancakeSort.WinForms
```

> Mide siempre en **Release**: en Debug los tiempos son varias veces mayores.

## Cumplimiento de la especificación

| Requisito | Dónde se cumple |
|---|---|
| Solución .NET 10 con biblioteca compartida + 2 ejecutables | `PancakeSort.Core`, `PancakeSort.Benchmark`, `PancakeSort.WinForms` |
| Implementación propia, sin `Array.Sort`, `List<T>.Sort` ni `OrderBy` para ordenar | `PancakeSorter.cs`. `Array.Sort` aparece solo en `SortValidator` y como columna de referencia del benchmark |
| Genérico: `IComparable<T>` y `Comparison<T>` | `PancakeSorter.Sort<T>(T[], SortDirection)` y `Sort<T>(T[], Comparison<T>, …)` |
| int, double/decimal, char, string | Los cinco tipos en la app y en el benchmark (`--types`) |
| Ascendente y descendente | `SortDirection` (en la búsqueda se elige el máximo o el mínimo) |
| Contadores exactos de comparaciones e intercambios + Stopwatch | `SortMetrics`: `Comparisons`, `Flips`, `Swaps`, `ElementWrites`, `ElapsedTicks`, `Elapsed` |
| Consola: volúmenes masivos y métricas | Tablas por tipo y escenario, mediana de repeticiones, análisis de crecimiento y CSV |
| WinForms: generar/cargar datos, original vs. ordenado, tiempo y operaciones | Panel de datos, dos listas, panel de métricas, animación de la pila de tortitas paso a paso |

## Cómo se logra la genericidad

```csharp
// 1) Cualquier T que sepa compararse consigo mismo (int, double, decimal, char, string…)
public static SortMetrics Sort<T>(T[] items, SortDirection direction = SortDirection.Ascending)
    where T : IComparable<T>
    => Sort(items, Comparer<T>.Default.Compare, direction);

// 2) Cualquier regla de comparación, p. ej. texto en español sin distinguir mayúsculas
public static SortMetrics Sort<T>(T[] items, Comparison<T> comparison,
    SortDirection direction = SortDirection.Ascending, bool checkSortedFirst = false,
    Action<FlipStep<T>>? onFlip = null)
```

El algoritmo solo llama a `comparison(a, b)`, así que no sabe ni le importa si `T` es un número, una letra o una palabra.

**Dirección:** en orden ascendente cada ronda busca el **máximo** y lo manda al fondo de la zona sin ordenar; en descendente busca el **mínimo**.
Es una sola línea: `if (ascending ? c >= 0 : c <= 0) target = i;`

**Detalle de implementación:** se usa `>=` (y no `>`) para quedarse con la **última** aparición del máximo.
Así, si hay valores repetidos y uno ya está al fondo de la zona, esa ronda no voltea nada (por ejemplo, `[7, 7, 7, 7]` se resuelve con 0 volteos).

## Qué mide cada métrica

| Métrica | Significado | Valor teórico |
|---|---|---|
| Comparaciones | Llamadas al comparador | Siempre n(n−1)/2 (versión básica) |
| Volteos | Llamadas a `Flip` | 0 (mejor caso) … 2n − 3 (peor caso) |
| Intercambios | Pares intercambiados dentro de los volteos | 0 … del orden de n² |
| Escrituras | 2 × intercambios | — |
| Ticks / ms | `Stopwatch.ElapsedTicks` y `Stopwatch.Elapsed` | Θ(n²) |

El cronómetro se pausa mientras la app registra los pasos para la animación, así que registrar pasos no infla el tiempo.

## Resultados de referencia

En `resultados/` hay una corrida del benchmark (Linux, .NET 10.0.15, 2 núcleos). Los **conteos** de comparaciones, volteos e intercambios
son deterministas con la semilla 2026 y saldrán **idénticos** en tu equipo; los **tiempos** dependerán de tu procesador.
Vuelve a correr el benchmark en tu PC para el video.

Resumen (int, ascendente, tiempos en ms):

| n | Aleatorio | Ordenado | Invertido | Comparaciones | Volteos (aleatorio) | Array.Sort (ref.) |
|---:|---:|---:|---:|---:|---:|---:|
| 1 000 | 1.25 | 1.16 | 1.17 | 499 500 | 1 984 | 0.055 |
| 10 000 | 119.3 | 131.5 | 126.6 | 49 995 000 | 19 980 | 0.74 |
| 50 000 | 3 007 | 3 377 | 3 019 | 1 249 975 000 | 99 975 | 3.46 |
| 100 000 | 11 810 | 13 728 | 13 200 | 4 999 950 000 | 199 971 | 14.1 |

Al pasar de 1 000 a 10 000 elementos (×10), el tiempo crece ×96: lo esperado para Θ(n²) es ×100.
Las comparaciones coinciden con n(n−1)/2 en todos los casos, y los intercambios del caso aleatorio
(940 482 127 con n = 50 000) coinciden con la estimación teórica 3n²/8 = 937 500 000.

## Archivos de ejemplo (`datos/`)

- `ejemplo_presentacion.txt` → `[3, 1, 5, 2, 4]` (6 volteos, el ejemplo de la presentación)
- `peor_caso_n5.txt` → `[2, 4, 1, 5, 3]` (7 volteos = 2n − 3)
- `enteros.txt`, `decimales.csv` (decimales con punto), `letras.txt`, `palabras.txt` (acentos y ñ)
