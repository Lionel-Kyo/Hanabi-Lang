using HanabiLangLib.Interprets;
using HanabiLangLib.Interprets.Exceptions;
using HanabiLangLib.Interprets.ScriptTypes;
using HanabiLangLib.Lexers;
using HanabiLangLib.Parses;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Threading.Tasks;

namespace HanabiLangTest
{
    public static class TestCases
    {
        private static string GetExceptionMsg(Exception ex)
        {
            StringBuilder result = new StringBuilder();
            for (Exception? exception = ex; exception != null; exception = exception.InnerException)
            {
                result.Append(exception.Message);
                result.Append(", ");
            }
            if (result.Length > 2)
                result.Remove(result.Length - 2, 2);
            return result.ToString();
        }

        public static void Run()
        {
            var methods = typeof(TestCases).GetMethods(BindingFlags.Public | BindingFlags.Static).Where(method => method.Name != "Run").ToArray();
            int passed = 0;
            foreach (var method in methods)
            {
                Console.Write($"{method.Name}: ");
                try
                {
                    method.Invoke(null, null);
                    Console.WriteLine("Passed");
                    passed++;
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"Failed: {GetExceptionMsg(ex)}");
                }
            }

            Console.WriteLine($"\nPassed Test: {passed}/{methods.Length}\n");
        }

        private static void CheckEquals(ScriptValue a, ScriptValue b)
        {
            if (ScriptBool.AsCSharp(ScriptValue.NotEquals(a, b).TryObject))
                throw new SystemException($"{a} != {b}");
        }

        private static void CheckNotEquals(ScriptValue a, ScriptValue b)
        {
            if (ScriptBool.AsCSharp(ScriptValue.Equals(a, b).TryObject))
                throw new SystemException($"{a} == {b}");
        }

        private static Dictionary<string, ScriptValue> Interpret(string code, out Interpreter interpreter, params string[] values)
        {
            // var _tokens = Lexer.Tokenize(code.Split(new string[] { "\r\n", "\n" }, StringSplitOptions.None));
            var tokens = new Lexer(code).Tokenize();
            var parser = new Parser(tokens);
            var ast = parser.Parse();

            interpreter = new Interpreter(ast: ast, existedScope: null, predefinedScope: null, path: "", isMain: true);
            interpreter.Interpret(false, false);
            Dictionary<string, ScriptValue> result = new Dictionary<string, ScriptValue>();
            foreach (var value in values)
            {
                if (!interpreter.CurrentScope.Variables.TryGetValue(value, out ScriptVariable? variable))
                    throw new KeyNotFoundException(value);
                result[value] = variable.Value;
            }
            return result;
        }

        public static void StringTest()
        {
            string sourceCode = @"
let a = null;

const result1 = $""{(a == null ? ""Hi"" : 1234)}""
const result2 = @$""{(a == null ? ""Hi"" : 1234)}""
a = true;
const result3 = $""{(a == null ? ""Hi"" : 1234)}""
const result4 = $@""{(a == null ? ""Hi"" : 1234)}""
const result5 = @""{a == null ? """" : 1234}""
";
            var values = Interpret(sourceCode, out _, "result1", "result2", "result3", "result4", "result5");
            bool? a = null;
            CheckEquals(values["result1"], new ScriptValue($"{(a == null ? "Hi" : 1234)}"));
            CheckEquals(values["result2"], new ScriptValue(@$"{(a == null ? "Hi" : 1234)}"));
            a = true;
            CheckEquals(values["result3"], new ScriptValue($"{(a == null ? "Hi" : 1234)}"));
            CheckEquals(values["result4"], new ScriptValue($@"{(a == null ? "Hi" : 1234)}"));
            CheckEquals(values["result5"], new ScriptValue(@"{a == null ? "" : 1234}"));
        }

        public static void TryCatch1()
        {
            string sourceCode = @"
let value1 = null;
let value2 = null;
let value3 = null;
const list: List = [1, 2, 3];
            
try {
    value1 = list[3];
} catch {
    value2 = ""Passed"";
} finally {
    value3 = ""End"";
}
";
            var values = Interpret(sourceCode, out _, "value1", "value2", "value3");
            CheckEquals(values["value1"], new ScriptValue());
            CheckEquals(values["value2"], new ScriptValue("Passed"));
            CheckEquals(values["value3"], new ScriptValue("End"));
        }

        public static void TryCatch2()
        {
            string sourceCode = @"
class MyException1 : Exception {
    fn __INIT__(this) {
        super(""My Message1"");
    }
}

class MyException2 : Exception {
    fn __INIT__(this) {
        super(""My Message2"");
    }
}

let ex1 = null;
let ex2 = null;

try {
    throw MyException2();
} catch (e: MyException1 | MyException2) {
    ex1 = e;
} catch e: MyException2 {
    ex2 = e;
}
";

            var values = Interpret(sourceCode, out var interpreter, "ex1", "ex2");
            CheckEquals(new ScriptValue(values["ex1"].TryObject.ClassType), interpreter.CurrentScope.Variables["MyException2"].Value);
            CheckEquals(values["ex2"], new ScriptValue());
        }

        public static void ArrowFnTest()
        {
            string sourceCode = @"
const Test = () => {
	const lists = [""good"", 3.14, """", 123, ""string"", 0.002, ""testing""]
	let count = 0
	let hasBreak = false
	for item in lists {
		count = count + 1
		if item == ""testing"" {
            hasBreak = true
			break
		}
        hasBreak = !hasBreak
	}
	if hasBreak {
		return ""Has Break""
	} else {
		return ""No Break""
	}
};

const Add = (a, b) => {
    return a + b;
};

const CallArg = (arg) => {
    return arg();
};

const result1 = Test();
const result2 = ((((()=>()=>()=>()=>""Hello, World""))))()()()();
const result3 = CallArg(() => Add(1, 2),);
";

            var values = Interpret(sourceCode, out var interpreter, "result1", "result2", "result3");
            CheckEquals(values["result1"], new ScriptValue("Has Break"));
            CheckEquals(values["result2"], new ScriptValue("Hello, World"));
            CheckEquals(values["result3"], new ScriptValue(3));
        }

        public static void BubbleSortTest()
        {
            string sourceCode = @"
fn bubbleSort(list, compareFn = (x, y) => x > y) {
    for i in range(list.Length) {
        for j in range(list.Length - i - 1) {
            if compareFn(list[j], list[j + 1]) {
                list[j], list[j + 1] = list[j + 1], list[j]
            }
        }
    }
}

const list1 = [8, 7, 9, 4, 5, 2, 1, 0, 3, 5, 1, 2];
bubbleSort(list1);
const list2 = [8, 7, 9, 4, 5, 2, 1, 0, 3, 5, 1, 2];
bubbleSort(list2, (x, y) => x < y);
";

            var verify = (new int[] { 8, 7, 9, 4, 5, 2, 1, 0, 3, 5, 1, 2 }).Select(i => new ScriptValue(i));
            var values = Interpret(sourceCode, out var interpreter, "list1", "list2");
            CheckEquals(values["list1"], new ScriptValue(verify.OrderBy(i => (long)i.TryObject.BuildInObject).ToList()));
            CheckEquals(values["list2"], new ScriptValue(verify.OrderByDescending(i => (long)i.TryObject.BuildInObject).ToList()));
        }

        public static void MergeSortTest()
        {
            string sourceCode = @"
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
            j += 1;
        } else {
            result.Add(left[i]);
            i += 1;
        }
    }
    while i < left.Length {
        result.Add(left[i]);
        i += 1;
    }
    while j < right.Length {
        result.Add(right[j]);
        j += 1;
    }
    return result;
}


const list1 = mergeSort([8, 7, 9, 4, 5, 2, 1, 0, 3, 5, 1, 2]);
const list2 = mergeSort([8, 7, 9, 4, 5, 2, 1, 0, 3, 5, 1, 2], (x, y) => x < y);
";

            var verify = (new int[] { 8, 7, 9, 4, 5, 2, 1, 0, 3, 5, 1, 2 }).Select(i => new ScriptValue(i));
            var values = Interpret(sourceCode, out var interpreter, "list1", "list2");
            CheckEquals(values["list1"], new ScriptValue(verify.OrderBy(i => (long)i.TryObject.BuildInObject).ToList()));
            CheckEquals(values["list2"], new ScriptValue(verify.OrderByDescending(i => (long)i.TryObject.BuildInObject).ToList()));
        }

        public static void FactorialTest()
        {
            string sourceCode = @"
fn factorial(x) {
    if x == 0 {
        return 1;
    } else {
        return x * factorial(x - 1);
    }
}

const result = factorial(12);
";

            var values = Interpret(sourceCode, out var interpreter, "result");
            CheckEquals(values["result"], new ScriptValue(479001600));
        }

        public static void ClassTest1()
        {
            string sourceCode = @"
class TestClass {
	let value = null;

	fn __INIT__(this, value) {
		this.value = value;
	}

	fn ToStr(this) {
		return ""I'm testing: "" + this.value;
	}
}

const test = TestClass(3.14);
const result1 = str(test);
const result2 = test.ToStr();
";

            var values = Interpret(sourceCode, out var interpreter, "result1", "result2");
            CheckEquals(values["result1"], new ScriptValue($"I'm testing: 3.14"));
            CheckEquals(values["result2"], new ScriptValue($"I'm testing: 3.14"));
        }

        public static void ClassTest2()
        {
            string sourceCode = @"
class Super1 {
	fn ToStr(this) => ""Super1"";
}

class Super2 { 
	fn ToStr(this) => ""Super2"";
}

class Super3 { }

class Middle1: Super1 {
	fn ToStr(this) => super.ToStr() + "" Middle1"";
}

class Middle2: Super2 {
	fn ToStr(this) => super.ToStr() + "" Middle2"";
}

class Middle3: Super3 {
	fn ToStr(this) => ""Middle3"";

	fn GetText(this) => this.Name + "" is Middle3"";
}

class TestClass: Middle1, Middle3, Middle2 {
	let Name: str { get; private set; }
	fn __INIT__(this, name: str) {
		this.Name = name;
	}

	fn GetText(this) {
		return super.GetText();
	}
}
const result1 = TestClass(""Hello"").GetText();
const result2 = TestClass(""Hello"").ToStr();
";

            var values = Interpret(sourceCode, out var interpreter, "result1", "result2");
            CheckEquals(values["result1"], new ScriptValue("Hello is Middle3"));
            CheckEquals(values["result2"], new ScriptValue("Super1 Middle1"));
        }

        public static void ClassTest3()
        {
            string sourceCode = @"
class Test1 {
    let a = 3.14; 
    let b = str(this.a); 
    fn GetA(this) {
        return () => () => this.a; 
    }
}

const a = Test1().GetA;
const b = a();
const result1 = a()()();
const result2 = b()();
";

            var values = Interpret(sourceCode, out var interpreter, "result1", "result2");
            CheckEquals(values["result1"], new ScriptValue(3.14));
            CheckEquals(values["result2"], new ScriptValue(3.14));
        }

        public static void ClassTest4()
        {
            string sourceCode = @"
class Super1 {
    fn A(this) => ""Super1""; 
}

class Middle1 : Super1 {
    fn A(this) => super.A() + "" "" + ""Middle1""; 
}

class Test1 : Middle1 {
    fn A(this) => super.A() + "" "" + ""Test1""; 
    fn B(this) => () => () => () => () => super.A();
}

const a = Test1().A;
const b = Test1().B;
const result1 = a();
const result2 = b()()()()();
";

            var values = Interpret(sourceCode, out var interpreter, "result1", "result2");
            CheckEquals(values["result1"], new ScriptValue("Super1 Middle1 Test1"));
            CheckEquals(values["result2"], new ScriptValue("Super1 Middle1"));
        }

        public static void ClassTest5()
        {
            string sourceCode = @"
class Super1 {
    fn A(this) => ""Super1""; 
}

class Middle1 : Super1 {
    fn A(this) => super.A() + "" "" + ""Middle1""; 
}

class Test1 : Middle1 { 
    let a = () => super.A;
}

class Test2 : Middle1 { 
    let b = () => super;
}

const a = Test1().a;
const b = Test2().b;
const result1 = a()();
const result2 = b().A();
";

            var values = Interpret(sourceCode, out var interpreter, "result1", "result2");
            CheckEquals(values["result1"], new ScriptValue("Super1 Middle1"));
            CheckEquals(values["result2"], new ScriptValue("Super1 Middle1"));
        }

        public static void ClassTest6()
        {
            string sourceCode = @"
class Test1 { 
    public let A { get; set; }
    public let B { get; private set; }
    public let C { private get; set; }
    private let D { get; set; }

    static fn A() {
        return ""A"";
    }

    public fn SetB(this, value) => this.B = value;
    public fn GetC(this) => this.C;
    public fn GetD(this) => this.D;
    public fn SetD(this, value) => this.D = value;
}
const a = Test1.A;
const result1 = a();
const test1 = Test1();

test1.A = 1234;
const result2 = test1.A;
test1.SetB(""Hello, World"");
const result3 = test1.B;
test1.C = 3.14;
const result4 = test1.GetC();
test1.SetD(0.1);
const result5 = test1.GetD();
";

            var values = Interpret(sourceCode, out var interpreter, "result1", "result2", "result3", "result4", "result5");
            CheckEquals(values["result1"], new ScriptValue("A"));
            CheckEquals(values["result2"], new ScriptValue(1234));
            CheckEquals(values["result3"], new ScriptValue("Hello, World"));
            CheckEquals(values["result4"], new ScriptValue(3.14));
            CheckEquals(values["result5"], new ScriptValue(0.1));
        }

        public static void ClassTest7()
        {
            string sourceCode = @"
class Test {
    fn Test(this) { }
    const a = () => ""Hello a""
    let b = () => ""Hello b""
    const c => () => ""Hello c""
    let d => () => ""Hello d""
}

const result1 = catch(Test.a())
const result2 = catch(Test.b())
const result3 = catch(Test.c())
const result4 = catch(Test.d())
const test = Test()
const result5 = catch(test.a())
const result6 = catch(test.b())
const result7 = catch(test.c())
const result8 = catch(test.d())
";

            var values = Interpret(sourceCode, out var interpreter, "result1", "result2", "result3", "result4", "result5", "result6", "result7", "result8");
            CheckEquals(values["result1"], new ScriptValue()); // No Error
            CheckNotEquals(values["result2"], new ScriptValue()); // Error
            CheckEquals(values["result3"], new ScriptValue()); // No Error
            CheckNotEquals(values["result4"], new ScriptValue()); // Error
            CheckEquals(values["result5"], new ScriptValue()); // No Error
            CheckEquals(values["result6"], new ScriptValue()); // No Error
            CheckEquals(values["result7"], new ScriptValue()); // No Error
            CheckEquals(values["result8"], new ScriptValue()); // No Error
        }

        public static void ForloopTest()
        {
            string sourceCode = @"
fn ForLoop(a) {
    const list = [];
	for i in range(2) {
		for item in a {
            list.Add(item * i);
			fn WhileLoop(start, end) {
				while start < end {
					list.Add([start, end]);
					start = start + 1;
				}
			}
			WhileLoop(0, 2);
		}
	}
    return list;
}

const result = str(ForLoop(""Hello, World!""));
";
            
            var values = Interpret(sourceCode, out var interpreter, "result");
            CheckEquals(values["result"], new ScriptValue(@"["""", [0, 2], [1, 2], """", [0, 2], [1, 2], """", [0, 2], [1, 2], """", [0, 2], [1, 2], """", [0, 2], [1, 2], """", [0, 2], [1, 2], """", [0, 2], [1, 2], """", [0, 2], [1, 2], """", [0, 2], [1, 2], """", [0, 2], [1, 2], """", [0, 2], [1, 2], """", [0, 2], [1, 2], """", [0, 2], [1, 2], ""H"", [0, 2], [1, 2], ""e"", [0, 2], [1, 2], ""l"", [0, 2], [1, 2], ""l"", [0, 2], [1, 2], ""o"", [0, 2], [1, 2], "","", [0, 2], [1, 2], "" "", [0, 2], [1, 2], ""W"", [0, 2], [1, 2], ""o"", [0, 2], [1, 2], ""r"", [0, 2], [1, 2], ""l"", [0, 2], [1, 2], ""d"", [0, 2], [1, 2], ""!"", [0, 2], [1, 2]]"));
        }

        public static void FnCallArgsWithName()
        {
            string sourceCode = @"
let result1 = null;
let result2 = null;
let result3 = null;
let result4 = null;
fn Test(a, b, c, d) {
    result1 = d;
    result2 = c;
    result3 = b;
    result4 = a;
}

Test(12, d:34, b:56, c:78)
";
            var values = Interpret(sourceCode, out var interpreter, "result1", "result2", "result3", "result4");
            CheckEquals(values["result1"], new ScriptValue(34));
            CheckEquals(values["result2"], new ScriptValue(78));
            CheckEquals(values["result3"], new ScriptValue(56));
            CheckEquals(values["result4"], new ScriptValue(12));
        }

        public static void JsonTest()
        {
            string sourceCode = @"
import ""Type""
import ""Json5"" as Json
import ""decimal""

class Test {
    public let t1 { get; set; }
    public let t2: decimal { get; set; }
    public let t3 { get; set; }
}

class A {
    public let a { get; set; }
    public let b { get; set; }
    public let c { get; set; }
    public let d: Test { get; set; }
}

let a = A();
a.a = ""Hello"";
a.b = 658654383;

let result1 = Json.Serialize(a);

let j2 = ""{ \""a\"": \""Hello world\"", \""b\"": 3.14, \""c\"": 12345,  \""d\"": { \""t1\"": \""Test1\"", \""t2\"": 12345, \""t3\"": 3.14 } }""

let b = Json.Deserialize(j2, Type(A));
let result2 = Json.Serialize(b.d);
let result3 = Json.Serialize(b);
";
            var values = Interpret(sourceCode, out var interpreter, "result1", "result2", "result3");
            CheckEquals(values["result1"], new ScriptValue("{\"a\": \"Hello\",\"b\": 658654383,\"c\": null,\"d\": null}"));
            CheckEquals(values["result2"], new ScriptValue("{\"t1\": \"Test1\",\"t2\": 12345.0,\"t3\": 3.14}"));
            CheckEquals(values["result3"], new ScriptValue("{\"a\": \"Hello world\",\"b\": 3.14,\"c\": 12345,\"d\": {\"t1\": \"Test1\",\"t2\": 12345.0,\"t3\": 3.14}}"));
        }

        public static void DictTest()
        {
            string sourceCode = @"
const a = {
    ""Test"": 12345
};

let result1 = a.GetValue(""Test"");
";
            var values = Interpret(sourceCode, out var interpreter, "result1");
            CheckEquals(values["result1"], new ScriptValue(12345));
        }


        public static void IterableTest()
        {
            string sourceCode = @"
import ""Iterable""

class Test: Iterable {
    private let values = null;
    public let __ITER__ => TestIterator.Create(this.values);

    public fn __INIT__(this, values: Iterable) {
        this.values = values;
    }

    private class TestIterator {
        private let values = null;
        private let index = -1;

        public fn __INIT__(this, values) {
            this.values = values;
        }

        private fn GetCurrent(this) {
            return this.values[this.index];
        }

        private fn MoveNext(this) {
            if this.index + 1 >= this.values.Length {
                return false;
            }
            this.index++;
            return true;
        }

        private fn Reset(this) {
            this.index = -1;
        }

        public static fn Create(values) {
            let result = TestIterator(values);
            return Iterable.Iterator(result.GetCurrent, result.MoveNext, result.Reset);
        }
    }
}

const test = Test([*range(10, 20)]);
const result1 = test.ToList();
const a = test.__ITER__;
const result2 = test.__ITER__.ToList();
";
            var values = Interpret(sourceCode, out var interpreter, "result1", "result2");
            var result = Enumerable.Range(10, 10).Select(i => new ScriptValue(i)).ToList();
            CheckEquals(values["result1"], new ScriptValue(result));
            CheckEquals(values["result2"], new ScriptValue(result));
        }

        public static void IteratorTest2()
        {
            string sourceCode = @"
const result1 = range(25, 50).Select((value, index) => *[value, index]).Where((value, index) => index >= 10).Select((value, index) => $""{index}: {value}"").ToList();
const result2 = range(25, 50).__ITER__.Select((value, index) => *[value, index]).Where((value, index) => index >= 10).Select((value, index) => $""{index}: {value}"").ToList();
";
            var values = Interpret(sourceCode, out var interpreter, "result1", "result2");
            var result = Enumerable.Range(25, 25).Select((value, index) => Tuple.Create(value, index)).Where(vi => vi.Item2 >= 10).Select(vi => new ScriptValue($"{vi.Item2}: {vi.Item1}")).ToList();
            CheckEquals(values["result1"], new ScriptValue(result));
            CheckEquals(values["result2"], new ScriptValue(result));
        }

        public static void OperaterTest1()
        {
            string sourceCode = @"
const step = 1;
const x = 0;
const stop = 0;
const result1 = (step < 0 && x <= stop) || (step > 0 && x >= stop);
const result2 = step < 0 && x <= stop || step > 0 && x >= stop;
";
            var values = Interpret(sourceCode, out var interpreter, "result1", "result2");
            CheckEquals(values["result1"], new ScriptValue(true));
            CheckEquals(values["result2"], new ScriptValue(true));
        }

        public static void OperaterTest2()
        {
            string sourceCode = @"
let a = range(10).ToList();
const result1 = a?.Where(x => x > 5)?.ToList() ?? [];
a = null;
const result2 = a?.Where(x => x > 5)?.ToList() ?? [];
";
            var values = Interpret(sourceCode, out var interpreter, "result1", "result2");
            CheckEquals(values["result1"], new ScriptValue(Enumerable.Range(6, 4).Select(i => new ScriptValue(i)).ToList()));
            CheckEquals(values["result2"], new ScriptValue(new List<ScriptValue>()));
        }

        public static void CatchExpressionTest()
        {
            string sourceCode = @"
const d = { ""A"": 1234, ""B"": [1, 2, 3, 4, 5] }
const result1, result1Err = catch(d[""A""])
const result2, result2Err = catch(d[12345])
const result3a, result3b, result3c, result3d, result3e, result3Err = catch(d[""B""])
const result4a, result4b, result4c, result4Err = catch(d[""B""])
const result5a, result5b, result5c, result5d, result5e, result5f, result5Err = catch(d[""B""])
";
            var values = Interpret(sourceCode, out var interpreter, "result1", "result1Err", "result2", "result2Err",
                "result3a", "result3b", "result3c", "result3d", "result3e", "result3Err",
                "result4a", "result4b", "result4c", "result4Err",
                "result5a", "result5b", "result5c", "result5d", "result5e", "result5f", "result5Err");
            CheckEquals(values["result1"], new ScriptValue(1234));
            CheckEquals(values["result1Err"], new ScriptValue());
            CheckEquals(values["result2"], new ScriptValue());
            CheckNotEquals(values["result2Err"], new ScriptValue());
            CheckEquals(values["result3a"], new ScriptValue(1));
            CheckEquals(values["result3b"], new ScriptValue(2));
            CheckEquals(values["result3c"], new ScriptValue(3));
            CheckEquals(values["result3d"], new ScriptValue(4));
            CheckEquals(values["result3e"], new ScriptValue(5));
            CheckEquals(values["result3Err"], new ScriptValue());
            CheckEquals(values["result4a"], new ScriptValue());
            CheckEquals(values["result4b"], new ScriptValue());
            CheckEquals(values["result4c"], new ScriptValue());
            CheckNotEquals(values["result4Err"], new ScriptValue());
            CheckEquals(values["result5a"], new ScriptValue());
            CheckEquals(values["result5b"], new ScriptValue());
            CheckEquals(values["result5c"], new ScriptValue());
            CheckEquals(values["result5d"], new ScriptValue());
            CheckEquals(values["result5e"], new ScriptValue());
            CheckEquals(values["result5f"], new ScriptValue());
            CheckNotEquals(values["result5Err"], new ScriptValue());
        }

        public static void SlicerTest1()
        {
            string sourceCode = @"
const result1 = ""Hello, World""[2:8:2]
const result2 = ""Hello, World""[2::-1]
const result3 = ""Hello, World""[::-1]
const result4 = ""Hello, World""[2:7:2]
const result5 = ""Hello, World""[-1:-9:-1]
const result6 = ""Hello, World""[:]
const result7 = ""Hello, World""[-1:-8:-2]
const result8 = ""Hello, World""[-2:-1]
const result9 = ""Hello, World""[0:9:3]
const result10 = ""Hello, World""[9:3]
const result11 = ""Hello, World""[2:6:-1]
const result12 = catch(""Hello, World""[1:5:0])
const result13 = ""Hello, World""[0:1]
const result14 = ""Hello, World""[2:2]
";
            var values = Interpret(sourceCode, out var interpreter, "result1", "result2", "result3", "result4", "result5", "result6",
                "result7", "result8", "result9", "result10", "result11", "result12", "result13", "result14");
            CheckEquals(values["result1"], new ScriptValue("lo "));
            CheckEquals(values["result2"], new ScriptValue("leH"));
            CheckEquals(values["result3"], new ScriptValue("dlroW ,olleH"));
            CheckEquals(values["result4"], new ScriptValue("lo "));
            CheckEquals(values["result5"], new ScriptValue("dlroW ,o"));
            CheckEquals(values["result6"], new ScriptValue("Hello, World"));
            CheckEquals(values["result7"], new ScriptValue("drW,"));
            CheckEquals(values["result8"], new ScriptValue("l"));
            CheckEquals(values["result9"], new ScriptValue("Hl "));
            CheckEquals(values["result10"], new ScriptValue(""));
            CheckEquals(values["result11"], new ScriptValue(""));
            CheckNotEquals(values["result12"], new ScriptValue());
            CheckEquals(values["result13"], new ScriptValue("H"));
            CheckEquals(values["result14"], new ScriptValue(""));
        }

        public static void BoolBitwiseTest()
        {
            string sourceCode = @"
const r1 = true | false;
const r2 = false | false;
const r3 = true ^ true;
const r4 = true ^ false;
const r5 = true & false;
const r6 = true & true;
";
            var values = Interpret(sourceCode, out _, "r1", "r2", "r3", "r4", "r5", "r6");
            CheckEquals(values["r1"], new ScriptValue(true));
            CheckEquals(values["r2"], new ScriptValue(false));
            CheckEquals(values["r3"], new ScriptValue(false));
            CheckEquals(values["r4"], new ScriptValue(true));
            CheckEquals(values["r5"], new ScriptValue(false));
            CheckEquals(values["r6"], new ScriptValue(true));
        }

        public static void IncrementDecrementAliasingTest()
        {
            string sourceCode = @"
let a = 1;
let b = a;
const c = a++;
const d = ++b;
const e = a--;
const f = --b;

const x = 10;
const constErr = catch(x++);
";
            var values = Interpret(sourceCode, out _, "a", "b", "c", "d", "e", "f", "constErr");
            CheckEquals(values["a"], new ScriptValue(1));
            CheckEquals(values["b"], new ScriptValue(1));
            CheckEquals(values["c"], new ScriptValue(1));
            CheckEquals(values["d"], new ScriptValue(2));
            CheckEquals(values["e"], new ScriptValue(2));
            CheckEquals(values["f"], new ScriptValue(1));
            CheckNotEquals(values["constErr"], new ScriptValue());
        }

        public static void ObjectReferenceEqualityTest()
        {
            string sourceCode = @"
class Box {
    fn __INIT__(this) { }
    fn IsSame(this, other) => this == other;
}
const b1 = Box();
const b2 = b1;
const b3 = Box();
const r1 = b1 == b2;
const r2 = b1 == b3;
const r3 = b1.IsSame(b2);
const r4 = b1.IsSame(b3);
const r5 = b1 is b2;
const r6 = b1 is not b3;
";
            var values = Interpret(sourceCode, out _, "r1", "r2", "r3", "r4", "r5", "r6");
            CheckEquals(values["r1"], new ScriptValue(true));
            CheckEquals(values["r2"], new ScriptValue(false));
            CheckEquals(values["r3"], new ScriptValue(true));
            CheckEquals(values["r4"], new ScriptValue(false));
            CheckEquals(values["r5"], new ScriptValue(true));
            CheckEquals(values["r6"], new ScriptValue(true));
        }

        public static void MatchTest()
        {
            string sourceCode = @"
class Point {
    public let X = null;
    public let Y = null;
    fn __INIT__(this, x, y) {
        this.X = x;
        this.Y = y;
    }
}

enum Color {
    Red,
    Green
}

fn describe(val) {
    match val {
        case 0 {
            return ""zero"";
        }
        case 1 | 2 {
            return ""one or two"";
        }
        case Color.Red {
            return ""red"";
        }
        case [a, *rest] if a > 10 {
            return $""big:{a}:{rest.Length}"";
        }
        case [x, y] as pair {
            return $""pair:{pair[0]},{y}"";
        }
        case { ""kind"": ""user"", name: n, **extra } {
            return $""user:{n}:{extra.Length}"";
        }
        case Point(0, 0) {
            return ""origin"";
        }
        case Point(X: x, Y: 0) {
            return $""x-axis:{x}"";
        }
        case Point(x, y) {
            return $""point:{x},{y}"";
        }
        case int(n) if n < 0 {
            return $""neg:{n}"";
        }
        case _ {
            return ""other"";
        }
    }
}

const r1 = describe(0);
const r2 = describe(2);
const r3 = describe(Color.Red);
const r4 = describe([20, 1, 2, 3]);
const r5 = describe([4, 5]);
const r6 = describe({ kind: ""user"", name: ""Alice"", role: ""admin"" });
const r7 = describe(Point(0, 0));
const r8 = describe(Point(7, 0));
const r9 = describe(Point(3, 4));
const r10 = describe(-9);
const r11 = describe(""anything"");
";
            var values = Interpret(sourceCode, out _, "r1", "r2", "r3", "r4", "r5", "r6", "r7", "r8", "r9", "r10", "r11");
            CheckEquals(values["r1"], new ScriptValue("zero"));
            CheckEquals(values["r2"], new ScriptValue("one or two"));
            CheckEquals(values["r3"], new ScriptValue("red"));
            CheckEquals(values["r4"], new ScriptValue("big:20:3"));
            CheckEquals(values["r5"], new ScriptValue("pair:4,5"));
            CheckEquals(values["r6"], new ScriptValue("user:Alice:1"));
            CheckEquals(values["r7"], new ScriptValue("origin"));
            CheckEquals(values["r8"], new ScriptValue("x-axis:7"));
            CheckEquals(values["r9"], new ScriptValue("point:3,4"));
            CheckEquals(values["r10"], new ScriptValue("neg:-9"));
            CheckEquals(values["r11"], new ScriptValue("other"));
        }

        public static void DictTempObjectTest()
        {
            string sourceCode = @"
let obj = {
    name: ""Hanabi"",
    count: 10,
    add: (a, b) => a + b
};
const r1 = obj.name;
obj.count += 5;
const r2 = obj.count;
obj.extra = ""ok"";
const r3 = obj[""extra""];
const r4 = obj.add(3, 4);
const r5 = obj.Length;
const r6 = obj.ContainsKey(""name"");
const empty = null;
const r7 = empty?.name;
";
            var values = Interpret(sourceCode, out _, "r1", "r2", "r3", "r4", "r5", "r6", "r7");
            CheckEquals(values["r1"], new ScriptValue("Hanabi"));
            CheckEquals(values["r2"], new ScriptValue(15));
            CheckEquals(values["r3"], new ScriptValue("ok"));
            CheckEquals(values["r4"], new ScriptValue(7));
            CheckEquals(values["r5"], new ScriptValue(4));
            CheckEquals(values["r6"], new ScriptValue(true));
            CheckEquals(values["r7"], ScriptValue.Null);
        }

        public static void ExceptionTypesTest()
        {
            string sourceCode = @"
let r1 = """";
try {
    let d = { a: 1 };
    let x = d.missing;
} catch (e: KeyNotFoundException) {
    r1 = e.Name;
}

let r2 = """";
try {
    let list = [1, 2];
    let x = list[10];
} catch (e: IndexOutOfRangeException) {
    r2 = e.Name;
}

let r2b = """";
try {
    let bad = List(-1);
} catch (e: ArgumentOutOfRangeException) {
    r2b = e.Name;
}

let r3 = """";
try {
    let n = int(""not_a_number"");
} catch (e: FormatException) {
    r3 = e.Name;
}

let r4 = """";
try {
    let x = 10 % 0;
} catch (e: DivideByZeroException) {
    r4 = e.Name;
}

let r5 = """";
try {
    let x = 1 - ""a"";
} catch (e: TypeException) {
    r5 = e.Name;
}

const _, catchErr = catch(int(""bad""));
const r6 = catchErr.Name;
";
            var values = Interpret(sourceCode, out _, "r1", "r2", "r2b", "r3", "r4", "r5", "r6");
            CheckEquals(values["r1"], new ScriptValue("KeyNotFoundException"));
            CheckEquals(values["r2"], new ScriptValue("IndexOutOfRangeException"));
            CheckEquals(values["r2b"], new ScriptValue("ArgumentOutOfRangeException"));
            CheckEquals(values["r3"], new ScriptValue("FormatException"));
            CheckEquals(values["r4"], new ScriptValue("DivideByZeroException"));
            CheckEquals(values["r5"], new ScriptValue("TypeException"));
            CheckEquals(values["r6"], new ScriptValue("FormatException"));
        }

        public static void IterableLinqTest()
        {
            string sourceCode = @"
const nums = [1, 2, 3, 4, 5];
const r1 = nums.Aggregate((a, b) => a + b);
const r2 = nums.Aggregate(10, (a, b) => a + b, acc => acc * 2);
const r3 = nums.Any();
const r4 = [].Any();
const r5 = [2, 3].Prepend(1).Append(4).ToList();
const r6 = nums.Count(x => x % 2 == 1);
const r7 = [].DefaultIfEmpty(99).First();
const r8 = nums.ElementAtOrDefault(10);
const r9 = nums.First(x => x > 3);
const r10 = nums.FirstOrDefault(x => x > 100);
const r11 = nums.Last(x => x < 4);
const r12 = nums.Single(x => x == 3);
const r13 = nums.Max(x => -x);
const r14 = nums.Min(x => -x);
const r15 = nums.TakeWhile(x => x < 4).ToList();
const r16 = nums.SkipWhile(x => x < 4).ToList();
const r17 = nums.Where((x, i) => i % 2 == 0).ToList();

const pairs = [[1, 20], [2, 10], [1, 10]];
const sorted = pairs.OrderBy(p => p[0]).ThenByDescending(p => p[1]).ToList();
const r18 = sorted[0][1];

const groups = [1, 2, 3, 4].GroupBy(x => x % 2).ToList();
const r19 = groups.Length;
const r20 = groups[0].Key;

const left = [{ id: 1, name: ""A"" }, { id: 2, name: ""B"" }];
const right = [{ id: 1, score: 100 }, { id: 2, score: 200 }];
const joined = left.Join(right, l => l.id, r => r.id, (l, r) => $""{l.name}:{r.score}"").ToList();
const r21 = joined[1];

const dict = left.ToDict(x => x.id);
const r22 = dict[2].name;
";
            var values = Interpret(sourceCode, out _, "r1", "r2", "r3", "r4", "r5", "r6", "r7", "r8", "r9", "r10", "r11", "r12", "r13", "r14", "r15", "r16", "r17", "r18", "r19", "r20", "r21", "r22");
            CheckEquals(values["r1"], new ScriptValue(15));
            CheckEquals(values["r2"], new ScriptValue(50));
            CheckEquals(values["r3"], new ScriptValue(true));
            CheckEquals(values["r4"], new ScriptValue(false));
            CheckEquals(values["r5"], new ScriptValue(new List<ScriptValue> { new ScriptValue(1), new ScriptValue(2), new ScriptValue(3), new ScriptValue(4) }));
            CheckEquals(values["r6"], new ScriptValue(3));
            CheckEquals(values["r7"], new ScriptValue(99));
            CheckEquals(values["r8"], ScriptValue.Null);
            CheckEquals(values["r9"], new ScriptValue(4));
            CheckEquals(values["r10"], ScriptValue.Null);
            CheckEquals(values["r11"], new ScriptValue(3));
            CheckEquals(values["r12"], new ScriptValue(3));
            CheckEquals(values["r13"], new ScriptValue(-1));
            CheckEquals(values["r14"], new ScriptValue(-5));
            CheckEquals(values["r15"], new ScriptValue(new List<ScriptValue> { new ScriptValue(1), new ScriptValue(2), new ScriptValue(3) }));
            CheckEquals(values["r16"], new ScriptValue(new List<ScriptValue> { new ScriptValue(4), new ScriptValue(5) }));
            CheckEquals(values["r17"], new ScriptValue(new List<ScriptValue> { new ScriptValue(1), new ScriptValue(3), new ScriptValue(5) }));
            CheckEquals(values["r18"], new ScriptValue(20));
            CheckEquals(values["r19"], new ScriptValue(2));
            CheckEquals(values["r20"], new ScriptValue(1));
            CheckEquals(values["r21"], new ScriptValue("B:200"));
            CheckEquals(values["r22"], new ScriptValue("B"));
        }

        public static void NullAndTypeEqualityTest()
        {
            string sourceCode = @"
const r1 = 1 == int;
const r2 = 1 != int;
const r3 = 1.5 == str;
const r4 = ""hi"" == 123;
const r5 = true == 1;
const r6 = null == int;
const r7 = null != int;
const r8 = null == null;
";
            var values = Interpret(sourceCode, out _, "r1", "r2", "r3", "r4", "r5", "r6", "r7", "r8");
            CheckEquals(values["r1"], new ScriptValue(false));
            CheckEquals(values["r2"], new ScriptValue(true));
            CheckEquals(values["r3"], new ScriptValue(false));
            CheckEquals(values["r4"], new ScriptValue(false));
            CheckEquals(values["r5"], new ScriptValue(false));
            CheckEquals(values["r6"], new ScriptValue(false));
            CheckEquals(values["r7"], new ScriptValue(true));
            CheckEquals(values["r8"], new ScriptValue(true));
        }

        public static void EnumTest()
        {
            string sourceCode = @"
enum Color {
    Red,
    Green = 10,
    Blue
}
const r1 = Color.Red.Value;
const r2 = Color.Green.Value;
const r3 = Color.Blue.Value;
const r4 = Color.Red == Color.Red;
const r5 = Color.Red != Color.Green;
";
            var values = Interpret(sourceCode, out _, "r1", "r2", "r3", "r4", "r5");
            CheckEquals(values["r1"], new ScriptValue(0));
            CheckEquals(values["r2"], new ScriptValue(10));
            CheckEquals(values["r3"], new ScriptValue(1));
            CheckEquals(values["r4"], new ScriptValue(true));
            CheckEquals(values["r5"], new ScriptValue(true));
        }

        public static void BitwiseAndCompoundOpsTest()
        {
            string sourceCode = @"
let x = 10;
x += 5;
x -= 3;
x *= 2;
x /= 4;
x %= 5;
const r1 = x;
const r2 = (5 & 3) + (5 | 3) + (5 ^ 3) + (1 << 4) + (16 >> 2);
const r3 = 2 ** 10;
const r4 = -7 % 3;
const r5 = ~0;
";
            var values = Interpret(sourceCode, out _, "r1", "r2", "r3", "r4", "r5");
            CheckEquals(values["r1"], new ScriptValue(1.0));
            CheckEquals(values["r2"], new ScriptValue(1 + 7 + 6 + 16 + 4));
            CheckEquals(values["r3"], new ScriptValue(1024.0));
            CheckEquals(values["r4"], new ScriptValue(2));
            CheckEquals(values["r5"], new ScriptValue(-1));
        }

        public static void OperatorPriorityTest()
        {
            string sourceCode = @"
import 'Type'

// 1. Power (**), unary minus, multiplicative, additive, and shifts (<<, >>)
// 2 ** 3 ** 2 = 512; -2 ** 3 -> -(2 ** 3) = -8
const p_power_right = 2 ** 3 ** 2;
const p_mul_add = 2 + 3 * 4 ** 2 % 5 - 1;             // 3 * 16 = 48; 48 % 5 = 3; 2 + 3 - 1 = 4
const p_shift_add = 1 + 2 << 3 + 1;                 // (1 + 2) << (3 + 1) = 3 << 4 = 48
const p_rshift_chain = 64 >> 2 >> 1;                // (64 >> 2) >> 1 = 16 >> 1 = 8
const p_shift_mix = 32 >> 2 << 1 + 1;               // (32 >> 2) << (1 + 1) = 8 << 2 = 32
const p_neg_power = -2 ** 3;                        // -(2 ** 3) = -8
const p_neg_power_even = -2 ** 2;                   // -(2 ** 2) = -4
const p_power_neg_exp = 2 ** -1;                    // 2 ** (-1) = 0.5
const p_ternary_chain = false ? 1 : true ? 2 : 3;   // 2
const p_shift_cmp = (1 << 3) > 4 == true;             // 8 > 4 (true) == true -> true

// 2. Bitwise (~, &, ^, |) vs shifts, comparisons (>=, <=, <, >, ==, !=), and logical (&&, ||)
// Precedence: shift > relational/equality > & > ^ > | > && > ||
const p_bitwise = ~0 & 15 ^ 6 | 1;                  // (~0 = -1) -> (-1 & 15 = 15) -> (15 ^ 6 = 9) -> (9 | 1 = 9)
const p_bit_vs_cmp = (6 & 3) == 2 | (5 & 1) == 1;   // 2 == 2 (true) | 1 == 1 (true) -> true
const p_cmp_ge_chain = 5 >= 5 && 6 >= 5 && 4 >= 5 == false && 5 >= 5 != false; // true
const p_logic_prec = true || false && false;        // true || (false && false) -> true
const p_cmp_logic = 10 > 5 && 3 <= 3 || 2 != 2 && 1 < 0; // (true && true) || (false && false) -> true

// 3. Identity (is / is not) with comparison, logical, and ternary
const val = 42;
const p_is_op = Type(val).Value == int && !(Type(val).Value is str) && (Type(val).Value is not null);
const p_ternary_prec = 10 > 5 ? 2 + 3 * 4 : 100;    // 14
const p_ternary_assign_base = 0;
let t = p_ternary_assign_base;
t += 5 >= 5 ? 2 * 3 : 10;                           // 0 + 6 = 6
const p_ternary_compound = t;

// 4. Null-handling (??, ?., ?[], ?()) + short-circuiting
let sideEffects = 0;
fn bump(delta) {
    sideEffects += delta;
    return delta;
}

const obj = {
    nested: { count: 7 },
    items: [10, 20, 30],
    greet: x => x * 2
};
const obj2 = {
    nested: { count: 7 },
    items: [10, 20, 30],
    greet: x => x * 2,
    value: 0,
    flag: false
};
const nilObj = null;
const zeroObj = { count: 0, label: '' };

// Null-conditional chaining on object, index, and call
const p_null_cond_hit = obj?.nested?.count + obj?.items?[1] + obj?.greet?(3); // 7 + 20 + 6 = 33
const p_null_cond_miss = nilObj?.nested?.count ?? nilObj?.items?[0] ?? nilObj?.greet?(bump(100)) ?? 99;
const p_after_null_miss = sideEffects; // 0 (nilObj?.greet?() short-circuited)

// Non-null falsey values (0, '') should not trigger ?? fallback
const p_zero_not_null = zeroObj?.count ?? 42;      // 0
const p_empty_not_null = zeroObj?.label ?? 'fallback'; // ''

// ! binds tighter than ?? without parentheses: (!obj2?.flag) ?? false -> (!false) ?? false -> true
const p_bang_null_coal = !obj2?.flag ?? false;

// Null-coalescing with logical and ternary
const p_null_coal = nilObj?.value ?? (false && bump(50) ? 1 : 2 + 3 * 2); // 8
const p_after_short_circuit = sideEffects; // still 0

// 5. Prefix/Postfix ++, -- and compound assignments (+=, -=, *=, /=, %=)
let n = 5;
const p_post_inc = n++;        // returns 5, n becomes 6
const p_pre_inc = ++n;         // n becomes 7, returns 7
const p_post_dec = n--;        // returns 7, n becomes 6
const p_pre_dec = --n;         // n becomes 5, returns 5

n += 2 * 3;                    // n = 5 + 6 = 11
n -= 1 + 2;                    // n = 11 - 3 = 8
n *= 1 + 2;                    // n = 8 * 3 = 24
n /= 2 + 2;                    // n = 24 / 4 = 6
n %= 2 + 2;                    // n = 6 % 4 = 2
const p_final_n = n;
";

            var values = Interpret(
                sourceCode,
                out _,
                "p_power_right",
                "p_mul_add",
                "p_shift_add",
                "p_rshift_chain",
                "p_shift_mix",
                "p_neg_power",
                "p_neg_power_even",
                "p_power_neg_exp",
                "p_ternary_chain",
                "p_shift_cmp",
                "p_bitwise",
                "p_bit_vs_cmp",
                "p_cmp_ge_chain",
                "p_logic_prec",
                "p_cmp_logic",
                "p_is_op",
                "p_ternary_prec",
                "p_ternary_compound",
                "p_null_cond_hit",
                "p_null_cond_miss",
                "p_after_null_miss",
                "p_zero_not_null",
                "p_empty_not_null",
                "p_bang_null_coal",
                "p_null_coal",
                "p_after_short_circuit",
                "p_post_inc",
                "p_pre_inc",
                "p_post_dec",
                "p_pre_dec",
                "p_final_n"
            );

            CheckEquals(values["p_power_right"], new ScriptValue(512.0));
            CheckEquals(values["p_mul_add"], new ScriptValue(4.0));
            CheckEquals(values["p_shift_add"], new ScriptValue(48));
            CheckEquals(values["p_rshift_chain"], new ScriptValue(8));
            CheckEquals(values["p_shift_mix"], new ScriptValue(32));
            CheckEquals(values["p_neg_power"], new ScriptValue(-8.0));
            CheckEquals(values["p_neg_power_even"], new ScriptValue(-4.0));
            CheckEquals(values["p_power_neg_exp"], new ScriptValue(0.5));
            CheckEquals(values["p_ternary_chain"], new ScriptValue(2));
            CheckEquals(values["p_shift_cmp"], new ScriptValue(true));

            CheckEquals(values["p_bitwise"], new ScriptValue(9));
            CheckEquals(values["p_bit_vs_cmp"], new ScriptValue(true));
            CheckEquals(values["p_cmp_ge_chain"], new ScriptValue(true));
            CheckEquals(values["p_logic_prec"], new ScriptValue(true));
            CheckEquals(values["p_cmp_logic"], new ScriptValue(true));

            CheckEquals(values["p_is_op"], new ScriptValue(true));
            CheckEquals(values["p_ternary_prec"], new ScriptValue(14));
            CheckEquals(values["p_ternary_compound"], new ScriptValue(6));

            CheckEquals(values["p_null_cond_hit"], new ScriptValue(33));
            CheckEquals(values["p_null_cond_miss"], new ScriptValue(99));
            CheckEquals(values["p_after_null_miss"], new ScriptValue(0));
            CheckEquals(values["p_zero_not_null"], new ScriptValue(0));
            CheckEquals(values["p_empty_not_null"], new ScriptValue(""));
            CheckEquals(values["p_bang_null_coal"], new ScriptValue(true));
            CheckEquals(values["p_null_coal"], new ScriptValue(8));
            CheckEquals(values["p_after_short_circuit"], new ScriptValue(0));

            CheckEquals(values["p_post_inc"], new ScriptValue(5));
            CheckEquals(values["p_pre_inc"], new ScriptValue(7));
            CheckEquals(values["p_post_dec"], new ScriptValue(7));
            CheckEquals(values["p_pre_dec"], new ScriptValue(5));
            CheckEquals(values["p_final_n"], new ScriptValue(2.0));
        }

        public static void OverloadAndMultiReturnTest()
        {
            string sourceCode = @"
fn describe(v: int) => 'int:' + v;
fn describe(v: str) => 'str:' + v;
fn describe(v, prefix = 'any') => prefix + ':' + v;

fn pair(a, b) {
    return a + 1, b + 2;
}

const r1 = describe(42);
const r2 = describe('ok');
const r3 = describe(true);
const p1, p2 = pair(10, 20);
const merged = [*[1, 2], *[3, 4]];
";
            var values = Interpret(sourceCode, out _, "r1", "r2", "r3", "p1", "p2", "merged");
            CheckEquals(values["r1"], new ScriptValue("int:42"));
            CheckEquals(values["r2"], new ScriptValue("str:ok"));
            CheckEquals(values["r3"], new ScriptValue("any:true"));
            CheckEquals(values["p1"], new ScriptValue(11));
            CheckEquals(values["p2"], new ScriptValue(22));
            CheckEquals(values["merged"], new ScriptValue(new List<ScriptValue> { new ScriptValue(1), new ScriptValue(2), new ScriptValue(3), new ScriptValue(4) }));
        }

        private static void AssertErrorHasLineAndReason(string code, int expectedLine, string expectedReasonSubstring)
        {
            try
            {
                var tokens = new Lexer(code).Tokenize();
                var parser = new Parser(tokens);
                var ast = parser.Parse();
                var interpreter = new Interpreter(ast: ast, existedScope: null, predefinedScope: null, path: "", isMain: true);
                interpreter.Interpret(true, false);
                throw new SystemException($"Expected error on line {expectedLine} but succeeded");
            }
            catch (Exception ex)
            {
                string msg = Interpreter.ExceptionToString(ex);
                if (!msg.Contains($"Line: {expectedLine}") && !msg.Contains($"line {expectedLine}"))
                    throw new SystemException($"Expected line {expectedLine} in error message, got:\n{msg}");
                if (!msg.Contains(expectedReasonSubstring))
                    throw new SystemException($"Expected '{expectedReasonSubstring}' in error message, got:\n{msg}");
            }
        }

        public static void ErrorLineAndReasonTest()
        {
            // Runtime undefined variable on line 3
            AssertErrorHasLineAndReason("let a = 1;\nlet b = 2;\nlet c = unknownVar;", 3, "unknownVar is not defined");

            // Runtime const reassignment on line 2
            AssertErrorHasLineAndReason("const x = 5;\nx = 10;", 2, "cannot be written");

            // Runtime error inside function on line 3
            AssertErrorHasLineAndReason("fn boom() {\n    let list = [1];\n    return list[5];\n}\nboom();", 3, "Line: 3");

            // Runtime error inside if-return on line 4
            AssertErrorHasLineAndReason("fn boom2() {\n    let list = [1];\n    if true {\n        return list[5];\n    }\n}\nboom2();", 4, "Line: 4");

            // Runtime uncaught throw on line 2
            AssertErrorHasLineAndReason("let a = 1;\nthrow Exception(\"custom failure\");", 2, "custom failure");

            // Runtime invalid while condition on line 2
            AssertErrorHasLineAndReason("let x = 1;\nwhile x {\n    break;\n}", 2, "Cannot compare");

            // Parse error on line 2
            AssertErrorHasLineAndReason("let a = 1;\nlet = 2;", 2, "Line: 2");

            // Lexer error on line 2
            AssertErrorHasLineAndReason("let a = 1;\nlet b = \"unterminated;", 2, "line 2");
        }

        public static void PerformanceBenchmarkTest()
        {
            string sourceCode = @"
fn fib(n) {
    if n <= 1 {
        return n;
    }
    return fib(n - 1) + fib(n - 2);
}

let sum = 0;
for i in range(1000) {
    sum += i;
}

const fibResult = fib(20);
";
            var sw = System.Diagnostics.Stopwatch.StartNew();
            var values = Interpret(sourceCode, out _, "sum", "fibResult");
            sw.Stop();
            CheckEquals(values["sum"], new ScriptValue(499500));
            CheckEquals(values["fibResult"], new ScriptValue(6765));
            if (sw.ElapsedMilliseconds > 5000)
                throw new SystemException($"PerformanceBenchmarkTest too slow: {sw.ElapsedMilliseconds}ms");
        }

        public static void OtherPlusStringTest()
        {
            string sourceCode = @"
class Box {
    fn ToStr(this) => ""Box()"";
}
const r1 = 1 + ""a"";
const r2 = 3.5 + ""x"";
const r3 = true + ""!"";
const r4 = null + ""_end"";
const r5 = [1, 2] + ""_list"";
const r6 = Box() + ""_box"";
";
            var values = Interpret(sourceCode, out _, "r1", "r2", "r3", "r4", "r5", "r6");
            CheckEquals(values["r1"], new ScriptValue("1a"));
            CheckEquals(values["r2"], new ScriptValue("3.5x"));
            CheckEquals(values["r3"], new ScriptValue("true!"));
            CheckEquals(values["r4"], new ScriptValue("null_end"));
            CheckEquals(values["r5"], new ScriptValue("[1, 2]_list"));
            CheckEquals(values["r6"], new ScriptValue("Box()_box"));
        }

        public static void EasyFunctionAndClassApiTest()
        {
            ScriptClass? vecClass = null;
            vecClass = ScriptClass.CreateClass("Vec2")
                .AddConstructor(args =>
                {
                    args[0].TryObject.BuildInObject = Tuple.Create(
                        ScriptInt.AsCSharp(args[1].TryObject),
                        ScriptInt.AsCSharp(args[2].TryObject));
                    return ScriptValue.Null;
                }, "x", "y")
                .AddProperty("X", o => new ScriptValue(((Tuple<long, long>)o.BuildInObject).Item1))
                .AddProperty("Y", o => new ScriptValue(((Tuple<long, long>)o.BuildInObject).Item2))
                .AddMethod("Sum", new Func<ScriptObject, long>(o =>
                {
                    var t = (Tuple<long, long>)o.BuildInObject;
                    return t.Item1 + t.Item2;
                }))
                .AddStaticMethod("Zero", () => new ScriptValue(new ScriptObject(vecClass, Tuple.Create(0L, 0L))))
                .AddOperator("+", args =>
                {
                    var a = (Tuple<long, long>)args[0].TryObject.BuildInObject;
                    var b = (Tuple<long, long>)args[1].TryObject.BuildInObject;
                    var obj = args[0].TryObject.ClassType.Create();
                    obj.BuildInObject = Tuple.Create(a.Item1 + b.Item1, a.Item2 + b.Item2);
                    return new ScriptValue(obj);
                }, "other");

            string code = @"
const v1 = Vec2(3, 4);
const v2 = Vec2(1, 2);
const v3 = v1 + v2;
const r1 = v3.X;
const r2 = v3.Y;
const r3 = v3.Sum();
const r4 = AddNums(10, 20);
const r5 = AppName;
";
            var tokens = new Lexer(code).Tokenize();
            var ast = new Parser(tokens).Parse();
            var interpreter = new Interpreter(ast, null, null, "", true)
                .RegisterClass(vecClass)
                .RegisterFunction("AddNums", new Func<long, long, long>((a, b) => a + b))
                .RegisterVariable("AppName", "Hanabi", isConstant: true);

            interpreter.Interpret(true, false);
            CheckEquals(interpreter.CurrentScope.Variables["r1"].Value, new ScriptValue(4));
            CheckEquals(interpreter.CurrentScope.Variables["r2"].Value, new ScriptValue(6));
            CheckEquals(interpreter.CurrentScope.Variables["r3"].Value, new ScriptValue(10));
            CheckEquals(interpreter.CurrentScope.Variables["r4"].Value, new ScriptValue(30));
            CheckEquals(interpreter.CurrentScope.Variables["r5"].Value, new ScriptValue("Hanabi"));
        }

        public static void DateTimeAndTimeSpanTest()
        {
            string sourceCode = @"
import ""DateTime""
import ""TimeSpan""

const dt1 = DateTime(2026, 12, 13, 10, 30, 0);
const dt2 = dt1.AddDays(2);
const diff = dt2 - dt1;
const r1 = diff.TotalHours;
const ts = TimeSpan.FromMinutes(90);
const dt3 = dt1 + ts;
const r2 = dt3.Hour;
const r3 = dt3.Minute;
const r4 = DateTime.IsLeapYear(2024);
const r5 = DateTime.DaysInMonth(2024, 2);
const r6 = dt2 > dt1;
const r7 = dt1.TimeOfDay.TotalMinutes;
";
            var values = Interpret(sourceCode, out _, "r1", "r2", "r3", "r4", "r5", "r6", "r7");
            CheckEquals(values["r1"], new ScriptValue(48.0));
            CheckEquals(values["r2"], new ScriptValue(12));
            CheckEquals(values["r3"], new ScriptValue(0));
            CheckEquals(values["r4"], new ScriptValue(true));
            CheckEquals(values["r5"], new ScriptValue(29));
            CheckEquals(values["r6"], new ScriptValue(true));
            CheckEquals(values["r7"], new ScriptValue(630.0));
        }

        public static void MultilineEnumConsoleTest()
        {
            string[] incompleteLines = new[]
            {
                "enum Color {",
                "enum Color {\n    Red",
                "enum Color {\n    Red,",
                "enum Color {\n    Red,\n    Green = 5"
            };
            foreach (var snippet in incompleteLines)
            {
                var tokens = new Lexer(snippet).Tokenize();
                var parser = new Parser(tokens);
                try
                {
                    parser.Parse();
                    throw new SystemException($"Expected ParseFormatNotCompleteException for: {snippet}");
                }
                catch (ParseFormatNotCompleteException) { }
            }

            string complete = "enum Color {\n    Red,\n    Green = 5\n}\nconst c1 = Color.Red.Value;\nconst c2 = Color.Green.Value;";
            var values = Interpret(complete, out _, "c1", "c2");
            CheckEquals(values["c1"], new ScriptValue(0));
            CheckEquals(values["c2"], new ScriptValue(5));
        }

        public static void AsyncAwaitTest()
        {
            string sourceCode = @"
async fn compute(x) {
    await Task.Delay(5);
    return x * 2;
}

const doubleAsync = async (x) => {
    const v = await compute(x);
    return v + 1;
};

const oneLineAsync = async x => x + 10;

class Worker {
    public async fn Work(this, n) {
        await Task.Delay(5);
        return n * 3;
    }
}

const t1 = compute(5);
const t2 = doubleAsync(5);
const t3 = oneLineAsync(5);
const w = Worker();
const t4 = w.Work(4);
const t5 = Task.Run(() => 99);
const all = await Task.WhenAll([t1, t2, t3, t4, t5]);

let caughtErr = """";
async fn failAsync() {
    await Task.Delay(1);
    throw InvalidOperationException(""async boom"");
}
try {
    await failAsync();
} catch (e: InvalidOperationException) {
    caughtErr = e.Message;
}
";
            var values = Interpret(sourceCode, out _, "all", "caughtErr");
            CheckEquals(values["all"], new ScriptValue(new List<ScriptValue>
            {
                new ScriptValue(10),
                new ScriptValue(11),
                new ScriptValue(15),
                new ScriptValue(12),
                new ScriptValue(99)
            }));
            CheckEquals(values["caughtErr"], new ScriptValue("async boom"));
        }

        public static void ReferenceVsValueEqualityTest()
        {
            string sourceCode = @"
const l1 = [1, 2, 3];
const l2 = [1, 2, 3];
const l3 = l1;

const r1 = l1 == l2;
const r2 = l1 != l2;
const r3 = l1 is l2;
const r4 = l1 is not l2;
const r5 = l1 is l3;

const d1 = { a: 1, b: 2 };
const d2 = { b: 2, a: 1 };
const d3 = d1;

const r6 = d1 == d2;
const r7 = d1 != d2;
const r8 = d1 is d2;
const r9 = d1 is not d2;
const r10 = d1 is d3;

const big1 = 100000;
const big2 = 100000;
const r11 = big1 == big2;
const r12 = big1 is big2;
const r13 = big1 is not big2;
const r14 = null is null;
";
            var values = Interpret(sourceCode, out _, "r1", "r2", "r3", "r4", "r5", "r6", "r7", "r8", "r9", "r10", "r11", "r12", "r13", "r14");
            CheckEquals(values["r1"], new ScriptValue(true));
            CheckEquals(values["r2"], new ScriptValue(false));
            CheckEquals(values["r3"], new ScriptValue(false));
            CheckEquals(values["r4"], new ScriptValue(true));
            CheckEquals(values["r5"], new ScriptValue(true));
            CheckEquals(values["r6"], new ScriptValue(true));
            CheckEquals(values["r7"], new ScriptValue(false));
            CheckEquals(values["r8"], new ScriptValue(false));
            CheckEquals(values["r9"], new ScriptValue(true));
            CheckEquals(values["r10"], new ScriptValue(true));
            CheckEquals(values["r11"], new ScriptValue(true));
            CheckEquals(values["r12"], new ScriptValue(false));
            CheckEquals(values["r13"], new ScriptValue(true));
            CheckEquals(values["r14"], new ScriptValue(true));
        }

        public static void StandaloneAsyncLambdaTest()
        {
            string sourceCode = @"
async () => 42;
async x => x + 1;
const r1 = await (async () => 42)();
const r2 = await (async x => x * 3)(7);
const r3 = await Task.Run(async () => await (async () => 99)());
";
            var values = Interpret(sourceCode, out _, "r1", "r2", "r3");
            CheckEquals(values["r1"], new ScriptValue(42));
            CheckEquals(values["r2"], new ScriptValue(21));
            CheckEquals(values["r3"], new ScriptValue(99));
        }

        public static void EnumOptimizedTest()
        {
            string sourceCode = @"
enum Color {
    Red,
    Green = 10,
    Blue
}
const r1 = Color.Red.Name;
const r2 = Color.GetNames();
const r3 = Color.GetValues().Length;
const r4 = Color.FromName(""Green"").Value;
const r5 = Color.FromValue(10).Name;
";
            var values = Interpret(sourceCode, out _, "r1", "r2", "r3", "r4", "r5");
            CheckEquals(values["r1"], new ScriptValue("Red"));
            CheckEquals(values["r2"], new ScriptValue(new List<ScriptValue> { new ScriptValue("Red"), new ScriptValue("Green"), new ScriptValue("Blue") }));
            CheckEquals(values["r3"], new ScriptValue(3));
            CheckEquals(values["r4"], new ScriptValue(10));
            CheckEquals(values["r5"], new ScriptValue("Green"));
        }

        public static void FileAndPathTest()
        {
            string tempDir = System.IO.Path.GetTempPath();
            string scriptPath = System.IO.Path.Combine(tempDir, "hanabi_test_script.hnb").Replace("\\", "/");
            string sourceCode = @"
import ""File""
import ""Path""

const sp = Path.ScriptPath;
const sd = Path.ScriptDirectory;
const tempFile = Path.Combine(sd, ""hanabi_io_test.txt"");
let syncRead = """";
let asyncRead = """";
let existsAfterDelete = true;

try {
    File.WriteAllText(tempFile, ""hello sync"");
    syncRead = File.ReadAllText(tempFile);
    await File.WriteAllTextAsync(tempFile, ""hello async"");
    asyncRead = await File.ReadAllTextAsync(tempFile);
} finally {
    if File.Exists(tempFile) {
        File.Delete(tempFile);
    }
    existsAfterDelete = File.Exists(tempFile);
}
";
            var tokens = new Lexer(sourceCode).Tokenize();
            var ast = new Parser(tokens).Parse();
            var interpreter = new Interpreter(ast, null, null, scriptPath, true);
            interpreter.Interpret(true, false);

            CheckEquals(interpreter.CurrentScope.Variables["sp"].Value, new ScriptValue(scriptPath));
            CheckEquals(interpreter.CurrentScope.Variables["syncRead"].Value, new ScriptValue("hello sync"));
            CheckEquals(interpreter.CurrentScope.Variables["asyncRead"].Value, new ScriptValue("hello async"));
            CheckEquals(interpreter.CurrentScope.Variables["existsAfterDelete"].Value, new ScriptValue(false));
        }

        public static void MathTest()
        {
            string sourceCode = @"
import ""Math""

const r1 = Math.Abs(-42);
const r2 = Math.Sqrt(81);
const r3 = Math.Pow(2, 10);
const r4 = Math.Max(3, 9);
const r5 = Math.Min(3, 9);
const r6 = Math.Clamp(15, 0, 10);
const r7 = Math.Round(3.14159, 2);
const r8 = Math.Floor(3.9);
const r9 = Math.Ceiling(3.1);
const r10 = Math.PI > 3.14;
";
            var values = Interpret(sourceCode, out _, "r1", "r2", "r3", "r4", "r5", "r6", "r7", "r8", "r9", "r10");
            CheckEquals(values["r1"], new ScriptValue(42));
            CheckEquals(values["r2"], new ScriptValue(9.0));
            CheckEquals(values["r3"], new ScriptValue(1024.0));
            CheckEquals(values["r4"], new ScriptValue(9));
            CheckEquals(values["r5"], new ScriptValue(3));
            CheckEquals(values["r6"], new ScriptValue(10.0));
            CheckEquals(values["r7"], new ScriptValue(3.14));
            CheckEquals(values["r8"], new ScriptValue(3.0));
            CheckEquals(values["r9"], new ScriptValue(4.0));
            CheckEquals(values["r10"], new ScriptValue(true));
        }

        public static void ThreadAndThreadSafetyTest()
        {
            string sourceCode = @"
import ""Thread""

const sharedList = [];
const sharedDict = {};
const threads = [];

for t in range(4) {
    const tid = t;
    const th = Thread(() => {
        for i in range(100) {
            sharedList.Add(tid * 100 + i);
            sharedDict[$""{tid}_{i}""] = i;
        }
    });
    threads.Add(th);
    th.Start();
}

for th in threads {
    th.Join();
}

            const r1 = sharedList.Length;
            const r2 = sharedDict.Length;
            ";
                        var values = Interpret(sourceCode, out _, "r1", "r2");
                        CheckEquals(values["r1"], new ScriptValue(400));
                        CheckEquals(values["r2"], new ScriptValue(400));
                    }

        public static void RawAndInterpolatedRawStringTest()
        {
            string sourceCode = @"
const s1 = """"""hello ""world"" """""";
const s2 = '''single ''raw'' ''';
const s3 = """"""""contains """""" inside"""""""";
const s4 = """"""
    line1
        line2
    line3
    """""";
const x = 42;
const s5 = $""""""val={x}"""""";
const s6 = $$""""""json={ ""v"": {{x}} }"""""";
const s7 = $$$'''
    {
        ""a"": {{{x}}},
        ""b"": {literal}
    }
    ''';
";
            var values = Interpret(sourceCode, out _, "s1", "s2", "s3", "s4", "s5", "s6", "s7");
            CheckEquals(values["s1"], new ScriptValue("hello \"world\" "));
            CheckEquals(values["s2"], new ScriptValue("single ''raw'' "));
            CheckEquals(values["s3"], new ScriptValue("contains \"\"\" inside"));
            string expectedS4 = $"line1{Environment.NewLine}    line2{Environment.NewLine}line3";
            CheckEquals(values["s4"], new ScriptValue(expectedS4));
            CheckEquals(values["s5"], new ScriptValue("val=42"));
            CheckEquals(values["s6"], new ScriptValue("json={ \"v\": 42 }"));
            string expectedS7 = $"{{{Environment.NewLine}    \"a\": 42,{Environment.NewLine}    \"b\": {{literal}}{Environment.NewLine}}}";
            CheckEquals(values["s7"], new ScriptValue(expectedS7));
        }

        public static void CsLibTest()
        {
            string sourceCode = @"
import ""CsLib""

const StringBuilder = CsLib.LoadType(""System.Text.StringBuilder"");
const sb = StringBuilder();
sb.Append(""Hello "");
sb.Append(""CsLib"");
const r1 = sb.ToString();

const TestNs = CsLib.Import(""Testing.Test"");
const r2 = TestNs.FnArg1((a, b) => a + b);

const _, directImportErr = catch(0);
";
            var values = Interpret(sourceCode, out _, "r1", "r2");
            CheckEquals(values["r1"], new ScriptValue("Hello CsLib"));
            CheckEquals(values["r2"], new ScriptValue(3));

            AssertErrorHasLineAndReason("import \"System.Random\";", 1, "not a valid import");
        }

        public static void FlexibleCallbackAndIterableTest()
        {
            var fn0 = ScriptFns.Create("f0", _ => new ScriptValue(10));
            var fn1 = ScriptFns.Create("f1", args => new ScriptValue(ScriptInt.AsCSharp(args[0].TryObject) * 2), "x");
            if (!fn0.CanCall(0) || fn0.CanCall(1))
                throw new SystemException("CanCall failed for fn0");
            if (fn1.CanCall(0) || !fn1.CanCall(1))
                throw new SystemException("CanCall failed for fn1");
            CheckEquals(fn0.CallFlexible(new ScriptValue(5)), new ScriptValue(10));
            CheckEquals(fn1.CallFlexible(new ScriptValue(5)), new ScriptValue(10));

            string sourceCode = @"
const nums = [10, 20, 30];
const r1 = nums.Select(() => 1).ToList();
const r2 = nums.Select(x => x + 1).ToList();
const r3 = nums.Select((x, i) => x + i).ToList();
const r4 = nums.Where(() => true).ToList();
const r5 = nums.Where(x => x > 15).ToList();
const r6 = nums.Where((x, i) => i != 1).ToList();
const r7 = nums.SelectMany((x, i) => [x, i].__ITER__).ToList();
";
            var values = Interpret(sourceCode, out _, "r1", "r2", "r3", "r4", "r5", "r6", "r7");
            CheckEquals(values["r1"], new ScriptValue(new List<ScriptValue> { new ScriptValue(1), new ScriptValue(1), new ScriptValue(1) }));
            CheckEquals(values["r2"], new ScriptValue(new List<ScriptValue> { new ScriptValue(11), new ScriptValue(21), new ScriptValue(31) }));
            CheckEquals(values["r3"], new ScriptValue(new List<ScriptValue> { new ScriptValue(10), new ScriptValue(21), new ScriptValue(32) }));
            CheckEquals(values["r4"], new ScriptValue(new List<ScriptValue> { new ScriptValue(10), new ScriptValue(20), new ScriptValue(30) }));
            CheckEquals(values["r5"], new ScriptValue(new List<ScriptValue> { new ScriptValue(20), new ScriptValue(30) }));
            CheckEquals(values["r6"], new ScriptValue(new List<ScriptValue> { new ScriptValue(10), new ScriptValue(30) }));
            CheckEquals(values["r7"], new ScriptValue(new List<ScriptValue> { new ScriptValue(10), new ScriptValue(0), new ScriptValue(20), new ScriptValue(1), new ScriptValue(30), new ScriptValue(2) }));
        }

        public static void FnEventTest()
        {
            string sourceCode = @"
import ""FnEvent""
let ev = FnEvent();
let log = [];
const h1 = x => log.Add(x + 1);
const h2 = x => log.Add(x * 10);

ev += h1;
ev += h2;
const c1 = ev.Count;
const has1 = ev.Contains(h1);
ev.Invoke(5);

ev -= h1;
const c2 = ev.Count;
const has1After = ev.Contains(h1);
ev.Invoke(3);

ev.Clear();
const c3 = ev.Count;
";
            var values = Interpret(sourceCode, out _, "log", "c1", "has1", "c2", "has1After", "c3");
            CheckEquals(values["c1"], new ScriptValue(2));
            CheckEquals(values["has1"], new ScriptValue(true));
            CheckEquals(values["c2"], new ScriptValue(1));
            CheckEquals(values["has1After"], new ScriptValue(false));
            CheckEquals(values["c3"], new ScriptValue(0));
            CheckEquals(values["log"], new ScriptValue(new List<ScriptValue> { new ScriptValue(6), new ScriptValue(50), new ScriptValue(30) }));
        }

        public static void MigratedTypesNewMethodsTest()
        {
            string sourceCode = @"
import ""decimal""
const sEmpty = str.Empty;
const sNullEmpty1 = str.IsNullOrEmpty("""");
const sNullEmpty2 = str.IsNullOrEmpty(""a"");
const sWs = str.IsNullOrWhiteSpace(""   "");
const sConcat = str.Concat(""a"", 1, true);
const sInsert = ""helo"".Insert(2, ""l"");
const sLastIdx = ""abcabc"".LastIndexOf(""b"");

const iParse = int.Parse(""123"");
const iTry1 = int.TryParse(""456"");
const iTry2 = int.TryParse(""bad"");
const iFmt = (42).ToStr(""D4"");

const fParse = float.Parse(""3.5"");
const fNan = float.IsNaN(float.NaN);
const fInf = float.IsInfinity(float.PositiveInfinity);

const dParse = decimal.Parse(""12.34"");
const dZero = decimal.Zero;

const bParse = bool.Parse(""True"");
const bTry = bool.TryParse(""false"");
const bStr = bool.TrueString;
";
            var values = Interpret(sourceCode, out _,
                "sEmpty", "sNullEmpty1", "sNullEmpty2", "sWs", "sConcat", "sInsert", "sLastIdx",
                "iParse", "iTry1", "iTry2", "iFmt",
                "fParse", "fNan", "fInf",
                "dParse", "dZero",
                "bParse", "bTry", "bStr");
            CheckEquals(values["sEmpty"], new ScriptValue(""));
            CheckEquals(values["sNullEmpty1"], new ScriptValue(true));
            CheckEquals(values["sNullEmpty2"], new ScriptValue(false));
            CheckEquals(values["sWs"], new ScriptValue(true));
            CheckEquals(values["sConcat"], new ScriptValue("a1true"));
            CheckEquals(values["sInsert"], new ScriptValue("hello"));
            CheckEquals(values["sLastIdx"], new ScriptValue(4));
            CheckEquals(values["iParse"], new ScriptValue(123));
            CheckEquals(values["iTry1"], new ScriptValue(456));
            CheckEquals(values["iTry2"], ScriptValue.Null);
            CheckEquals(values["iFmt"], new ScriptValue("0042"));
            CheckEquals(values["fParse"], new ScriptValue(3.5));
            CheckEquals(values["fNan"], new ScriptValue(true));
            CheckEquals(values["fInf"], new ScriptValue(true));
            CheckEquals(values["dParse"], new ScriptValue(12.34m));
            CheckEquals(values["dZero"], new ScriptValue(0m));
            CheckEquals(values["bParse"], new ScriptValue(true));
            CheckEquals(values["bTry"], new ScriptValue(false));
            CheckEquals(values["bStr"], new ScriptValue("True"));
        }

        public static void DirectoryAndStopwatchTest()
        {
            string tempDir = System.IO.Path.GetTempPath().Replace("\\", "/");
            string sourceCode = @"
import ""Directory""
import ""Stopwatch""
import ""Path""
import ""File""
import ""Thread""

const sw = Stopwatch.StartNew();
Thread.Sleep(20);
sw.Stop();
const runningAfterStop = sw.IsRunning;
const elapsedMs = sw.ElapsedMilliseconds;
const elapsedTs = sw.Elapsed.TotalMilliseconds;
sw.Reset();
const resetMs = sw.ElapsedMilliseconds;
sw.Restart();
sw.Stop();

const baseDir = Path.Combine(""TEMP_DIR"", ""hanabi_dir_test"");
if Directory.Exists(baseDir) {
    Directory.Delete(baseDir, true);
}
Directory.CreateDirectory(baseDir);
const existsCreated = Directory.Exists(baseDir);
const subDir = Path.Combine(baseDir, ""sub"");
Directory.CreateDirectory(subDir);
const fileA = Path.Combine(baseDir, ""a.txt"");
File.WriteAllText(fileA, ""hi"");
const files = Directory.GetFiles(baseDir);
const dirs = Directory.GetDirectories(baseDir);
const curDir = Directory.GetCurrentDirectory();
Directory.Delete(baseDir, true);
const existsAfterDel = Directory.Exists(baseDir);
".Replace("TEMP_DIR", tempDir);
            var values = Interpret(sourceCode, out _,
                "runningAfterStop", "elapsedMs", "elapsedTs", "resetMs",
                "existsCreated", "files", "dirs", "curDir", "existsAfterDel");
            CheckEquals(values["runningAfterStop"], new ScriptValue(false));
            if (ScriptInt.AsCSharp(values["elapsedMs"].TryObject) < 10)
                throw new SystemException("Stopwatch ElapsedMilliseconds too small");
            if (ScriptFloat.AsCSharp(values["elapsedTs"].TryObject) < 10.0)
                throw new SystemException("Stopwatch Elapsed.TotalMilliseconds too small");
            CheckEquals(values["resetMs"], new ScriptValue(0));
            CheckEquals(values["existsCreated"], new ScriptValue(true));
            CheckEquals(new ScriptValue(ScriptList.AsCSharp(values["files"].TryObject).Count), new ScriptValue(1));
            CheckEquals(new ScriptValue(ScriptList.AsCSharp(values["dirs"].TryObject).Count), new ScriptValue(1));
            if (string.IsNullOrEmpty(ScriptStr.AsCSharp(values["curDir"].TryObject)))
                throw new SystemException("GetCurrentDirectory returned empty");
            CheckEquals(values["existsAfterDel"], new ScriptValue(false));
        }

        public static void AccessibilityTest()
        {
            string sourceCode = @"
class Base {
    public let pubVal = 1;
    protected let protVal = 2;
    private let privVal = 3;

    public static let PubStatic = 10;
    protected static let ProtStatic = 20;
    private static let PrivStatic = 30;

    public let PubProp {
        get => 100;
        private set => {};
    }

    public fn GetPrivFromBase(this) => this.privVal;
    protected fn ProtMethod(this) => 200;
    private fn PrivMethod(this) => 300;
    public fn CallPrivMethod(this) => this.PrivMethod();
    public static fn GetPrivStaticFromBase() => Base.PrivStatic;
}

class Derived : Base {
    public fn ReadProtectedViaThis(this) => this.protVal;
    public fn ReadProtectedMethodViaSuper(this) => super.ProtMethod();
    public fn ReadProtectedFromOtherBase(this, b) => b.protVal;
    public fn ReadProtectedStatic(this) => Base.ProtStatic;
}

const b = Base();
const d = Derived();

const r1 = b.pubVal;
const r2 = d.GetPrivFromBase();
const r3 = d.CallPrivMethod();
const r4 = d.ReadProtectedViaThis();
const r5 = d.ReadProtectedMethodViaSuper();
const r6 = d.ReadProtectedFromOtherBase(b);
const r7 = d.ReadProtectedStatic();
const r8 = Base.GetPrivStaticFromBase();
const r9 = b.PubProp;

const _1, errProtField = catch(b.protVal);
const _2, errPrivField = catch(b.privVal);
const _3, errProtMethod = catch(b.ProtMethod());
const _4, errPrivMethod = catch(b.PrivMethod());
const _5, errProtStatic = catch(Base.ProtStatic);
const _6, errPrivStatic = catch(Base.PrivStatic);
const _7, errDerivedPrivStatic = catch(Derived.PrivStatic);
const _8, errPrivSetter = catch(b.PubProp = 999);
";
            var values = Interpret(sourceCode, out _,
                "r1", "r2", "r3", "r4", "r5", "r6", "r7", "r8", "r9",
                "errProtField", "errPrivField", "errProtMethod", "errPrivMethod",
                "errProtStatic", "errPrivStatic", "errDerivedPrivStatic", "errPrivSetter");
            CheckEquals(values["r1"], new ScriptValue(1));
            CheckEquals(values["r2"], new ScriptValue(3));
            CheckEquals(values["r3"], new ScriptValue(300));
            CheckEquals(values["r4"], new ScriptValue(2));
            CheckEquals(values["r5"], new ScriptValue(200));
            CheckEquals(values["r6"], new ScriptValue(2));
            CheckEquals(values["r7"], new ScriptValue(20));
            CheckEquals(values["r8"], new ScriptValue(30));
            CheckEquals(values["r9"], new ScriptValue(100));

            foreach (var errName in new[] { "errProtField", "errPrivField", "errProtMethod", "errPrivMethod", "errProtStatic", "errPrivStatic", "errDerivedPrivStatic", "errPrivSetter" })
            {
                if (values[errName].IsNull)
                    throw new SystemException($"Expected {errName} to fail accessibility check");
            }
        }
    }
}

