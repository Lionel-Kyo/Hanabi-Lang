# Hanabi-Lang

A dynamically typed, object-oriented scripting language with a C# interpreter.

- **File extension:** `.hnb`
- **Library compatibility:** `HanabiLangLib` targets `netstandard2.0` (compatible with **.NET Framework 4.8** and **.NET 8+**).
- **CLI & Test Runner:** `HanabiLang` and `HanabiLangTest` target `.NET 8.0`.

---

## Building & Running

### Run the Test Suite
```bash
dotnet run --project src/HanabiLangTest/HanabiLangTest.csproj -c Release
```

### Run the REPL or a Script File
```bash
# Start interactive REPL
dotnet run --project src/HanabiLang/HanabiLang.csproj -c Release

# Execute a .hnb script file
dotnet run --project src/HanabiLang/HanabiLang.csproj -c Release -- path/to/script.hnb
```

---

## Types

### Primitive Types
- `int` (64-bit signed integer; supports `0x`, `0o`, `0b` literals and `_` separators)
- `float` (64-bit IEEE 754 floating-point)
- `decimal` (high-precision decimal via `import "decimal"`)
- `bool` (`true` / `false`)
- `str` (UTF-16 string; supports `@"..."` verbatim, `$"..."` interpolated, `@$"..."` verbatim interpolated, `"""..."""` / `'''...'''` raw strings with 3+ quotes, and `$"""..."""` / `$$"""..."""` interpolated raw strings)
- `null`

### Collection & Built-in Types
- `List` (e.g. `[1, 2, 3]`)
- `Dict` (e.g. `{ "a": 1, "b": 2 }` or `{ a: 1, b: 2 }`)
- `range(stop)` / `range(start, stop, step)`
- `slice` (via `arr[start:stop:step]`)
- `Iterable` & `Grouping`
- `Exception` and subclasses (`ArgumentException`, `ArgumentOutOfRangeException`, `DivideByZeroException`, `FormatException`, `IndexOutOfRangeException`, `InvalidOperationException`, `KeyNotFoundException`, `NotImplementedException`, `NullReferenceException`, `TypeException`, `RuntimeException`)

---

## Variables

### Mutable (`let` / `var`)
```hnb
let text = "Hello World";
let value = 12345;
let values = [1, 2, 3, 4, 5];
let obj = {
    name: "Hanabi",
    count: 10,
    greet: (who) => $"Hello, {who}"
};
obj.count += 5;
obj.extra = "ok";
println(obj.name, obj["extra"], obj.greet("World"));

// With type annotations (including union types)
let name: str = "Hanabi";
let count: int | float = 10;
```

### Immutable (`const`)
```hnb
// Note: elements inside a const List or Dict remain mutable,
// while the variable binding itself cannot be reassigned.
const pi = 3.14;
const greeting: str = "Hello";
```

### Multiple Assignment & Unpacking
```hnb
let a, b = 1, 2;
a, b = b, a;
const merged = [*[1, 2], *[3, 4]]; // [1, 2, 3, 4]
```

---

## Functions

Every function returns `null` by default if no `return` statement is executed.

```hnb
// Normal function
fn Add(left, right) {
    return left + right;
}

// Type-annotated & overloaded functions
fn Add(left: int, right: int) => left + right;
fn Add(left: str, right: str) => left + right;

// Default arguments & named arguments
fn Greet(name, prefix = "Hello") => $"{prefix}, {name}!";
Greet(name: "World");

// Variadic parameters (*args) & multiple return values
fn Pair(a, b) {
    return a + 1, b + 2;
}
let x, y = Pair(10, 20);

// Async functions & lambdas
async fn FetchValue(x) {
    await Task.Delay(10);
    return x * 2;
}
const addAsync = async (a, b) => (await FetchValue(a)) + b;
const results = await Task.WhenAll([FetchValue(3), addAsync(4, 1)]);
```

---

## Control Flow

```hnb
// If / Else
if x > 0 {
    println("positive");
} else if x == 0 {
    println("zero");
} else {
    println("negative");
}

// Loops
for i in range(5) {
    println(i);
}

let n = 0;
while n < 3 {
    n++;
}

// Pattern Matching
match value {
    case 0 {
        println("zero");
    }
    case 1 | 2 {
        println("one or two");
    }
    case [head, *rest] if head > 10 {
        println($"head={head}, rest={rest}");
    }
    case [x, y] as pair {
        println($"pair={pair}");
    }
    case { kind: "user", name: n, **extra } {
        println($"user {n}, extra={extra}");
    }
    case Point(X: x, Y: 0) {
        println($"on x-axis at {x}");
    }
    case int(n) {
        println($"int: {n}");
    }
    case _ {
        println("wildcard");
    }
}
```

---

## Operators

- **Arithmetic:** `+`, `-`, `*`, `/`, `%`, `**` (power), `++`, `--`, `+=`, `-=`, `*=`, `/=`, `%=`
- **Bitwise & Shift:** `&`, `|`, `^`, `~`, `<<`, `>>`
- **Comparison & Identity:** `==`, `!=` (value equality), `is`, `is not` (reference identity), `<`, `<=`, `>`, `>=`
- **Logical:** `&&`, `||`, `!` (with short-circuit evaluation)
- **Null-handling:** `??` (null-coalescing), `?.`, `?()`, `?[]` (null-conditional)
- **Ternary:** `cond ? a : b`
- **Slicing:** `text[start:stop:step]` (supports negative indices and reverse step)

---

## Classes, Inheritance & Enums

```hnb
class Animal {
    public let Name: str { get; private set; }

    fn __INIT__(this, name: str) {
        this.Name = name;
    }

    fn Speak(this) => "...";
}

class Dog : Animal {
    fn __INIT__(this, name: str) {
        super(name);
    }

    fn Speak(this) => $"{this.Name} says Woof!";
}

enum Color {
    Red,
    Green = 10,
    Blue
}
```

---

## Error Handling & Catch Expressions

All lexer, parser, and runtime errors report both the **line number** and **reason**.

### `try / catch / finally`
```hnb
try {
    throw KeyNotFoundException("Missing key");
} catch (e: KeyNotFoundException) {
    println($"{e.Name}: {e.Message}");
} catch (e: Exception) {
    println(e.Message);
} finally {
    println("Cleanup");
}
```

### `catch(...)` Expression
```hnb
// Unpack result and error (last variable receives Exception or null)
let a, error = catch(3.14 * 3.14); // a: 9.8596, error: null
let b, err = catch(null + null);   // b: null, err: Exception

// Capture only the error
let errOnly = catch(int("bad"));

// Provide a fallback default value on error
let parsed = catch(int("Test"), 0); // 0
```

---

## Imports & LINQ-Style Iterables

```hnb
import "Json5" as Json
import "Type"

// Built-in LINQ-style iterable methods
const items = range(25, 50)
    .Where(x => x >= 35)
    .Select((val, idx) => $"{idx}: {val}")
    .ToList();

// Import C# types & assemblies via CsLib
import "CsLib"
const StringBuilder = CsLib.LoadType("System.Text.StringBuilder");
const sb = StringBuilder();
sb.Append("Hello from C#!");

// GroupBy, Join, Aggregate, OrderBy/ThenBy, TakeWhile/SkipWhile, etc.
const groups = [1, 2, 3, 4].GroupBy(x => x % 2).ToList();
const total = [1, 2, 3, 4].Aggregate((a, b) => a + b);

// DateTime & TimeSpan
import "DateTime"
import "TimeSpan"
const now = DateTime.Now;
const tomorrow = now + TimeSpan.FromDays(1);
const diff = tomorrow - now; // TimeSpan (24 hours)

// File, Directory, Path, Math, Thread, Stopwatch & FnEvent
import "File"
import "Directory"
import "Path"
import "Math"
import "Thread"
import "Stopwatch"
import "FnEvent"

const sw = Stopwatch.StartNew();
const dir = Path.ScriptDirectory;
if !Directory.Exists(dir) {
    Directory.CreateDirectory(dir);
}
const filePath = Path.Combine(dir, "example.txt");
await File.WriteAllTextAsync(filePath, $"PI = {Math.PI}");
const content = await File.ReadAllTextAsync(filePath);
sw.Stop();
print($"Elapsed: {sw.ElapsedMilliseconds}ms");

let onDone = FnEvent();
onDone += msg => print(msg);
onDone.Invoke("Completed");

const th = Thread(() => Thread.Sleep(10));
th.Start();
th.Join();
```

---

## Embedding in C#

```csharp
var vecClass = ScriptClass.CreateClass("Vec2")
    .AddConstructor(args => { ...; return ScriptValue.Null; }, "x", "y")
    .AddProperty("X", o => ...)
    .AddMethod("Length", new Func<ScriptObject, double>(o => ...))
    .AddOperator("+", args => ..., "other");

var interpreter = new Interpreter(ast, null, null, "", true)
    .RegisterClass(vecClass)
    .RegisterFunction("AddNums", new Func<long, long, long>((a, b) => a + b))
    .RegisterVariable("AppName", "Hanabi", isConstant: true);
```
