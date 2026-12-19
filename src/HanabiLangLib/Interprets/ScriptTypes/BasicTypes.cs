using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using HanabiLangLib.Interprets.Exceptions;
using HanabiLangLib.Interprets.ScriptTypes;

namespace HanabiLangLib.Interprets.ScriptTypes
{
    public static class BasicTypes
    {
        public static readonly ScriptObjectClass ObjectClass = new ScriptObjectClass();
        public static readonly ScriptNull Null = new ScriptNull();
        public static readonly ScriptObject NullValue = Null.Create();
        public static readonly ScriptTypeClass TypeClass = new ScriptTypeClass();
        public static readonly SciptFunctionClass FunctionClass = new SciptFunctionClass();
        public static readonly ScriptIterable Iterable = new ScriptIterable();
        public static readonly ScriptGrouping Grouping = new ScriptGrouping();
        public static readonly ScriptUnzipable Unzipable = new ScriptUnzipable();
        public static readonly ScriptInt Int = new ScriptInt();
        public static readonly ScriptFloat Float = new ScriptFloat();
        public static readonly ScriptDecimal Decimal = new ScriptDecimal();
        public static readonly ScriptBool Bool = new ScriptBool();
        public static readonly ScriptStr Str = new ScriptStr();
        public static readonly ScriptList List = new ScriptList();
        public static readonly ScriptDict Dict = new ScriptDict();
        public static readonly ScriptKeyValuePair KeyValuePair = new ScriptKeyValuePair();
        public static readonly ScriptRange Range = new ScriptRange();
        public static readonly ScriptSlice Slice = new ScriptSlice();
        public static readonly ScriptException Exception = new ScriptException();
        public static readonly ScriptException ArgumentException = new ScriptException("ArgumentException", Exception);
        public static readonly ScriptException ArgumentOutOfRangeException = new ScriptException("ArgumentOutOfRangeException", ArgumentException);
        public static readonly ScriptException DivideByZeroException = new ScriptException("DivideByZeroException", Exception);
        public static readonly ScriptException FormatException = new ScriptException("FormatException", Exception);
        public static readonly ScriptException IndexOutOfRangeException = new ScriptException("IndexOutOfRangeException", Exception);
        public static readonly ScriptException InvalidOperationException = new ScriptException("InvalidOperationException", Exception);
        public static readonly ScriptException KeyNotFoundException = new ScriptException("KeyNotFoundException", Exception);
        public static readonly ScriptException NotImplementedException = new ScriptException("NotImplementedException", Exception);
        public static readonly ScriptException NullReferenceException = new ScriptException("NullReferenceException", Exception);
        public static readonly ScriptException TypeException = new ScriptException("TypeException", Exception);
        public static readonly ScriptException RuntimeException = new ScriptException("RuntimeException", Exception);
        public static readonly ScriptException IOException = new ScriptException("IOException", Exception);
        public static readonly ScriptException FileNotFoundException = new ScriptException("FileNotFoundException", IOException);

        public static ScriptObject CreateExceptionObject(Exception ex)
        {
            if (ex is HanibiException hex)
                return hex.ExceptionObject;
            if (ex is System.IO.FileNotFoundException)
                return FileNotFoundException.Create(ex);
            if (ex is System.IO.IOException)
                return IOException.Create(ex);
            if (ex is ArgumentOutOfRangeException)
                return ArgumentOutOfRangeException.Create(ex);
            if (ex is ArgumentException)
                return ArgumentException.Create(ex);
            if (ex is DivideByZeroException)
                return DivideByZeroException.Create(ex);
            if (ex is FormatException)
                return FormatException.Create(ex);
            if (ex is IndexOutOfRangeException)
                return IndexOutOfRangeException.Create(ex);
            if (ex is KeyNotFoundException)
                return KeyNotFoundException.Create(ex);
            if (ex is InvalidOperationException)
                return InvalidOperationException.Create(ex);
            if (ex is NotImplementedException)
                return NotImplementedException.Create(ex);
            if (ex is NullReferenceException)
                return NullReferenceException.Create(ex);
            if (ex is ScriptTypeMismatchException || ex is InvalidCastException)
                return TypeException.Create(ex);
            if (ex is SystemException)
                return RuntimeException.Create(ex);
            return Exception.Create(ex);
        }
        public static readonly ScriptCatchedExpression CatchedExpression = new ScriptCatchedExpression();
        public static readonly ScriptEnum Enum = new ScriptEnum();
        public static readonly ScriptFnEvent FnEvent = new ScriptFnEvent();
        public static readonly ScriptJson5 Json5 = new ScriptJson5();
        public static readonly ScriptTimeSpan TimeSpan = new ScriptTimeSpan();
        public static readonly ScriptDateTime DateTime = new ScriptDateTime();
        public static readonly ScriptTask Task = new ScriptTask();
        public static readonly ScriptFile File = new ScriptFile();
        public static readonly ScriptPath Path = new ScriptPath();
        public static readonly ScriptMath Math = new ScriptMath();
        public static readonly ScriptThread Thread = new ScriptThread();
        public static readonly ScriptCsLib CsLib = new ScriptCsLib();
        public static readonly ScriptDirectory Directory = new ScriptDirectory();
        public static readonly ScriptStopwatch Stopwatch = new ScriptStopwatch();
    }
}
