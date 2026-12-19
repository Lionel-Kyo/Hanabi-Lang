using System;
using System.Collections.Generic;

namespace HanabiLangLib.Interprets.ScriptTypes
{
    public class ScriptMath : ScriptClass
    {
        private static double ToDouble(ScriptValue v)
        {
            var obj = v.TryObject;
            if (obj == null)
                throw new Exceptions.ScriptTypeMismatchException($"Expected numeric value, got {v}");
            if (obj.ClassType == BasicTypes.Int)
                return ScriptInt.AsCSharp(obj);
            if (obj.ClassType == BasicTypes.Float)
                return ScriptFloat.AsCSharp(obj);
            if (obj.ClassType == BasicTypes.Decimal)
                return (double)ScriptDecimal.AsCSharp(obj);
            throw new Exceptions.ScriptTypeMismatchException($"Expected numeric value, got {obj.ClassType.Name}");
        }

        public ScriptMath() : base("Math", isStatic: true)
        {
            this.AddStaticProperty("PI", () => new ScriptValue(Math.PI))
                .AddStaticProperty("E", () => new ScriptValue(Math.E))
                .AddStaticProperty("Tau", () => new ScriptValue(Math.PI * 2.0));

            this.AddStaticMethod("Abs", args =>
                {
                    var obj = args[0].TryObject;
                    if (obj?.ClassType == BasicTypes.Int)
                        return new ScriptValue(Math.Abs(ScriptInt.AsCSharp(obj)));
                    return new ScriptValue(Math.Abs(ToDouble(args[0])));
                }, "value")
                .AddStaticMethod("Acos", args => new ScriptValue(Math.Acos(ToDouble(args[0]))), "d")
                .AddStaticMethod("Asin", args => new ScriptValue(Math.Asin(ToDouble(args[0]))), "d")
                .AddStaticMethod("Atan", args => new ScriptValue(Math.Atan(ToDouble(args[0]))), "d")
                .AddStaticMethod("Atan2", args => new ScriptValue(Math.Atan2(ToDouble(args[0]), ToDouble(args[1]))), "y", "x")
                .AddStaticMethod("Ceiling", args => new ScriptValue(Math.Ceiling(ToDouble(args[0]))), "d")
                .AddStaticMethod("Cos", args => new ScriptValue(Math.Cos(ToDouble(args[0]))), "d")
                .AddStaticMethod("Cosh", args => new ScriptValue(Math.Cosh(ToDouble(args[0]))), "d")
                .AddStaticMethod("Exp", args => new ScriptValue(Math.Exp(ToDouble(args[0]))), "d")
                .AddStaticMethod("Floor", args => new ScriptValue(Math.Floor(ToDouble(args[0]))), "d")
                .AddStaticMethod("Log", args => new ScriptValue(Math.Log(ToDouble(args[0]))), "d")
                .AddStaticMethod("Log", args => new ScriptValue(Math.Log(ToDouble(args[0]), ToDouble(args[1]))), "a", "newBase")
                .AddStaticMethod("Log10", args => new ScriptValue(Math.Log10(ToDouble(args[0]))), "d")
                .AddStaticMethod("Max", args =>
                {
                    var o1 = args[0].TryObject; var o2 = args[1].TryObject;
                    if (o1?.ClassType == BasicTypes.Int && o2?.ClassType == BasicTypes.Int)
                        return new ScriptValue(Math.Max(ScriptInt.AsCSharp(o1), ScriptInt.AsCSharp(o2)));
                    return new ScriptValue(Math.Max(ToDouble(args[0]), ToDouble(args[1])));
                }, "val1", "val2")
                .AddStaticMethod("Min", args =>
                {
                    var o1 = args[0].TryObject; var o2 = args[1].TryObject;
                    if (o1?.ClassType == BasicTypes.Int && o2?.ClassType == BasicTypes.Int)
                        return new ScriptValue(Math.Min(ScriptInt.AsCSharp(o1), ScriptInt.AsCSharp(o2)));
                    return new ScriptValue(Math.Min(ToDouble(args[0]), ToDouble(args[1])));
                }, "val1", "val2")
                .AddStaticMethod("Pow", args => new ScriptValue(Math.Pow(ToDouble(args[0]), ToDouble(args[1]))), "x", "y")
                .AddStaticMethod("Round", new List<FnParameter>
                {
                    new FnParameter("value"),
                    new FnParameter("digits", BasicTypes.Int, new ScriptValue(0))
                }, args => new ScriptValue(Math.Round(ToDouble(args[0]), ScriptInt.ValidateToInt32(ScriptInt.AsCSharp(args[1].TryObject)))))
                .AddStaticMethod("Sign", args => new ScriptValue((long)Math.Sign(ToDouble(args[0]))), "value")
                .AddStaticMethod("Sin", args => new ScriptValue(Math.Sin(ToDouble(args[0]))), "a")
                .AddStaticMethod("Sinh", args => new ScriptValue(Math.Sinh(ToDouble(args[0]))), "value")
                .AddStaticMethod("Sqrt", args => new ScriptValue(Math.Sqrt(ToDouble(args[0]))), "d")
                .AddStaticMethod("Tan", args => new ScriptValue(Math.Tan(ToDouble(args[0]))), "a")
                .AddStaticMethod("Tanh", args => new ScriptValue(Math.Tanh(ToDouble(args[0]))), "value")
                .AddStaticMethod("Truncate", args => new ScriptValue(Math.Truncate(ToDouble(args[0]))), "d")
                .AddStaticMethod("Clamp", args =>
                {
                    double val = ToDouble(args[0]);
                    double min = ToDouble(args[1]);
                    double max = ToDouble(args[2]);
                    if (min > max)
                        throw new ArgumentException("min cannot be greater than max");
                    if (val < min) return new ScriptValue(min);
                    if (val > max) return new ScriptValue(max);
                    return new ScriptValue(val);
                }, "value", "min", "max");
        }
    }
}
