using HanabiLangLib.Interprets;
using HanabiLangLib.Lexers;
using HanabiLangLib.Parses;
using System;
using System.Collections.Generic;
using System.Diagnostics;

namespace HanabiLangTest
{
    public static class Benchmark
    {
        private static void RunBench(string name, string code, string? expectedVar = null, object? expectedValue = null)
        {
            var swParse = Stopwatch.StartNew();
            var tokens = new NewLexer(code).Tokenize();
            var ast = new Parser(tokens).Parse();
            swParse.Stop();

            var interpreter = new Interpreter(ast: ast, existedScope: null, predefinedScope: null, path: "", isMain: true);
            var swExec = Stopwatch.StartNew();
            interpreter.Interpret(true, false);
            swExec.Stop();

            if (expectedVar != null && expectedValue != null)
            {
                var actual = interpreter.CurrentScope.Variables[expectedVar].Value.TryObject?.BuildInObject;
                if (!Equals(actual, expectedValue))
                    throw new SystemException($"Benchmark '{name}' verification failed: expected {expectedValue}, got {actual}");
            }

            Console.WriteLine($"  {name,-32} | Parse: {swParse.Elapsed.TotalMilliseconds,7:F2} ms | Exec: {swExec.Elapsed.TotalMilliseconds,8:F2} ms");
        }

        public static void Run()
        {
            Console.WriteLine("=== Hanabi-Lang Benchmarks ===");

            RunBench("Fibonacci(25)", @"
fn fib(n) {
    if n <= 1 {
        return n;
    }
    return fib(n - 1) + fib(n - 2);
}
const result = fib(25);
", "result", 75025L);

            RunBench("Sieve of Eratosthenes (5000)", @"
fn countPrimes(n) {
    const isPrime = List(n + 1);
    for i in range(n + 1) {
        isPrime[i] = true;
    }
    isPrime[0] = false;
    isPrime[1] = false;
    let p = 2;
    while p * p <= n {
        if isPrime[p] {
            let multiple = p * p;
            while multiple <= n {
                isPrime[multiple] = false;
                multiple += p;
            }
        }
        p++;
    }
    let count = 0;
    for i in range(2, n + 1) {
        if isPrime[i] {
            count++;
        }
    }
    return count;
}
const result = countPrimes(5000);
", "result", 669L);

            RunBench("MergeSort (400 elements)", @"
fn mergeSort(list, compareFn = (x, y) => x > y) {
    if list.Length <= 1 {
        return list;
    }
    let mid = int(list.Length / 2);
    let left = mergeSort(list[:mid], compareFn);
    let right = mergeSort(list[mid:], compareFn);
    return merge(left, right, compareFn);
}

fn merge(left, right, compareFn) {
    let result = [];
    let i = 0;
    let j = 0;
    while i < left.Length && j < right.Length {
        if compareFn(left[i], right[j]) {
            result.Add(right[j]);
            j++;
        } else {
            result.Add(left[i]);
            i++;
        }
    }
    while i < left.Length {
        result.Add(left[i]);
        i++;
    }
    while j < right.Length {
        result.Add(right[j]);
        j++;
    }
    return result;
}

const data = [];
for i in range(400) {
    data.Add((i * 37 + 13) % 400);
}
const sorted = mergeSort(data);
const result = sorted[0] + sorted[399];
", "result", 399L);

            RunBench("Matrix Multiply (20x20)", @"
const size = 20;
const a = [];
const b = [];
for i in range(size) {
    const rowA = [];
    const rowB = [];
    for j in range(size) {
        rowA.Add((i + j) % 7 + 1);
        rowB.Add((i * 3 + j) % 5 + 1);
    }
    a.Add(rowA);
    b.Add(rowB);
}

let checksum = 0;
for i in range(size) {
    for j in range(size) {
        let sum = 0;
        for k in range(size) {
            sum += a[i][k] * b[k][j];
        }
        checksum += sum;
    }
}
", "checksum", 96120L);

            RunBench("OOP + Match + Dict (1000x)", @"
class Event {
    public let Kind = null;
    public let X = null;
    public let Y = null;
    fn __INIT__(this, kind, x, y) {
        this.Kind = kind;
        this.X = x;
        this.Y = y;
    }
}

fn evalEvent(ev) {
    match ev {
        case Event(""move"", x, y) if x == y {
            return x * 2;
        }
        case Event(""move"", x, y) {
            return x + y;
        }
        case Event(Kind: ""click"", X: x) {
            return x * 10;
        }
        case _ {
            return 0;
        }
    }
}

let total = 0;
for i in range(1000) {
    let kind = i % 3 == 0 ? ""click"" : ""move"";
    let ev = Event(kind, i % 10, (i + 2) % 10);
    total += evalEvent(ev);
}
", "total", 21026L);

            RunBench("Iterable Pipeline (5000)", @"
const filtered = range(5000)
    .Where(x => x % 2 == 0)
    .Select(x => x * 3 + 1)
    .Where(x => x % 5 == 0)
    .ToList();
const result = filtered.Length;
", "result", 500L);

            RunBench("Catch Expression (2000x)", @"
const d = { a: 10 };
let sum = 0;
for i in range(2000) {
    if i % 2 == 0 {
        let v, err = catch(d.a);
        sum += v;
    } else {
        let v = catch(d.missing, 1);
        sum += v;
    }
}
", "sum", 11000L);

            Console.WriteLine();
        }
    }
}
