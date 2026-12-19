using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace HanabiLangLib.Interprets.ScriptTypes
{
    public class ScriptInt : ScriptClass
    {
        private const long CACHE_MIN = -128;
        private const long CACHE_MAX = 1024;
        private readonly ScriptObject[] cachedInts;

        public ScriptInt() :
            base("int", isStatic: false)
        {
            this.cachedInts = new ScriptObject[CACHE_MAX - CACHE_MIN + 1];
            for (long i = CACHE_MIN; i <= CACHE_MAX; i++)
                this.cachedInts[i - CACHE_MIN] = new ScriptObject(this, i);

            this.AddConstructor(new List<FnParameter> { new FnParameter("value") }, args =>
            {
                ScriptObject _this = args[0].TryObject;
                ScriptObject value = args[1].TryObject;
                if (value == null)
                    throw new ArgumentException("Cannot convert null to int");
                if (value.ClassType is ScriptInt)
                    _this.BuildInObject = AsCSharp(value);
                else if (value.ClassType is ScriptDecimal)
                    _this.BuildInObject = (long)ScriptDecimal.AsCSharp(value);
                else if (value.ClassType is ScriptFloat)
                    _this.BuildInObject = (long)ScriptFloat.AsCSharp(value);
                else if (value.ClassType is ScriptStr)
                    _this.BuildInObject = long.Parse(ScriptStr.AsCSharp(value), CultureInfo.InvariantCulture);
                else if (value.ClassType is ScriptBool)
                    _this.BuildInObject = ScriptBool.AsCSharp(value) ? 1L : 0L;
                else
                    throw new ArgumentException($"{value.ClassType.Name} cannot convert to int");
                return ScriptValue.Null;
            });

            this.AddStaticProperty("MinValue", () => new ScriptValue(long.MinValue))
                .AddStaticProperty("MaxValue", () => new ScriptValue(long.MaxValue));

            this.AddStaticMethod("Parse", new Func<string, long>(s => long.Parse(s, CultureInfo.InvariantCulture)))
                .AddStaticMethod("TryParse", new List<FnParameter> { new FnParameter("value", BasicTypes.Str) }, args =>
                {
                    return long.TryParse(ScriptStr.AsCSharp(args[0].TryObject), NumberStyles.Integer, CultureInfo.InvariantCulture, out long res)
                        ? new ScriptValue(res)
                        : ScriptValue.Null;
                });

            this.AddMethod("CompareTo", args =>
            {
                long _this = AsCSharp(args[0].TryObject);
                ScriptObject value = args[1].TryObject;
                if (value == null)
                    return new ScriptValue(1);
                if (value.ClassType is ScriptInt)
                    return new ScriptValue(_this.CompareTo(AsCSharp(value)));
                if (value.ClassType is ScriptDecimal)
                    return new ScriptValue(_this.CompareTo(ScriptDecimal.AsCSharp(value)));
                if (value.ClassType is ScriptFloat)
                    return new ScriptValue(_this.CompareTo(ScriptFloat.AsCSharp(value)));
                return new ScriptValue(0);
            }, "value")
            .AddMethod(TO_STR, args => new ScriptValue(BasicTypes.Str.Create(AsCSharp(args[0].TryObject).ToString(CultureInfo.InvariantCulture))))
            .AddMethod(TO_STR, new List<FnParameter> { new FnParameter("format", BasicTypes.Str) }, args =>
            {
                long v = AsCSharp(args[0].TryObject);
                string fmt = ScriptStr.AsCSharp(args[1].TryObject);
                return new ScriptValue(BasicTypes.Str.Create(string.IsNullOrEmpty(fmt) ? v.ToString(CultureInfo.InvariantCulture) : v.ToString(fmt, CultureInfo.InvariantCulture)));
            });

            InitializeOperators();
        }

        private void InitializeOperators()
        {
            this.AddOperator("~", args => new ScriptValue(BasicTypes.Int.Create(~AsCSharp(args[0].TryObject))))
                .AddOperator("&", args =>
                {
                    ScriptObject _this = args[0].TryObject;
                    ScriptObject _other = args[1].TryObject;
                    if (_other != null && _other.IsTypeOrSubOf(BasicTypes.Int))
                        return new ScriptValue(BasicTypes.Int.Create(AsCSharp(_this) & AsCSharp(_other)));
                    throw new Exceptions.ScriptTypeMismatchException($"{_this} & {_other} is not defined");
                }, "other")
                .AddOperator("|", args =>
                {
                    ScriptObject _this = args[0].TryObject;
                    ScriptObject _other = args[1].TryObject;
                    if (_other != null && _other.IsTypeOrSubOf(BasicTypes.Int))
                        return new ScriptValue(BasicTypes.Int.Create(AsCSharp(_this) | AsCSharp(_other)));
                    throw new Exceptions.ScriptTypeMismatchException($"{_this} | {_other} is not defined");
                }, "other")
                .AddOperator("^", args =>
                {
                    ScriptObject _this = args[0].TryObject;
                    ScriptObject _other = args[1].TryObject;
                    if (_other != null && _other.IsTypeOrSubOf(BasicTypes.Int))
                        return new ScriptValue(BasicTypes.Int.Create(AsCSharp(_this) ^ AsCSharp(_other)));
                    throw new Exceptions.ScriptTypeMismatchException($"{_this} ^ {_other} is not defined");
                }, "other")
                .AddOperator("<<", args =>
                {
                    ScriptObject _this = args[0].TryObject;
                    ScriptObject _other = args[1].TryObject;
                    if (_other != null && _other.IsTypeOrSubOf(BasicTypes.Int))
                        return new ScriptValue(BasicTypes.Int.Create(AsCSharp(_this) << ValidateToInt32(AsCSharp(_other))));
                    throw new Exceptions.ScriptTypeMismatchException($"{_this} << {_other} is not defined");
                }, "other")
                .AddOperator(">>", args =>
                {
                    ScriptObject _this = args[0].TryObject;
                    ScriptObject _other = args[1].TryObject;
                    if (_other != null && _other.IsTypeOrSubOf(BasicTypes.Int))
                        return new ScriptValue(BasicTypes.Int.Create(AsCSharp(_this) >> ValidateToInt32(AsCSharp(_other))));
                    throw new Exceptions.ScriptTypeMismatchException($"{_this} >> {_other} is not defined");
                }, "other")
                .AddOperator(OPEARTOR_POSITIVE, args => args[0])
                .AddOperator(OPEARTOR_NEGATIVE, args => new ScriptValue(BasicTypes.Int.Create(-AsCSharp(args[0].TryObject))))
                .AddOperator(OPEARTOR_PRE_INCREMENT, args =>
                {
                    ScriptObject _this = args[0].TryObject;
                    _this.BuildInObject = AsCSharp(_this) + 1;
                    return new ScriptValue(BasicTypes.Int.Create(AsCSharp(_this)));
                })
                .AddOperator(OPEARTOR_PRE_DECREMENT, args =>
                {
                    ScriptObject _this = args[0].TryObject;
                    _this.BuildInObject = AsCSharp(_this) - 1;
                    return new ScriptValue(BasicTypes.Int.Create(AsCSharp(_this)));
                })
                .AddOperator(OPEARTOR_POST_INCREMENT, args =>
                {
                    ScriptObject _this = args[0].TryObject;
                    var original = AsCSharp(_this);
                    _this.BuildInObject = original + 1;
                    return new ScriptValue(BasicTypes.Int.Create(original));
                })
                .AddOperator(OPEARTOR_POST_DECREMENT, args =>
                {
                    ScriptObject _this = args[0].TryObject;
                    var original = AsCSharp(_this);
                    _this.BuildInObject = original - 1;
                    return new ScriptValue(BasicTypes.Int.Create(original));
                })
                .AddOperator("+", args =>
                {
                    ScriptObject _this = args[0].TryObject;
                    ScriptObject _other = args[1].TryObject;
                    if (_other != null)
                    {
                        if (_other.IsTypeOrSubOf(BasicTypes.Int))
                            return new ScriptValue(BasicTypes.Int.Create(AsCSharp(_this) + AsCSharp(_other)));
                        if (_other.IsTypeOrSubOf(BasicTypes.Float))
                            return new ScriptValue(BasicTypes.Float.Create(AsCSharp(_this) + ScriptFloat.AsCSharp(_other)));
                        if (_other.IsTypeOrSubOf(BasicTypes.Decimal))
                            return new ScriptValue(BasicTypes.Decimal.Create(AsCSharp(_this) + ScriptDecimal.AsCSharp(_other)));
                    }
                    throw new Exceptions.ScriptTypeMismatchException($"{_this} + {_other} is not defined");
                }, "other")
                .AddOperator("-", args =>
                {
                    ScriptObject _this = args[0].TryObject;
                    ScriptObject _other = args[1].TryObject;
                    if (_other != null)
                    {
                        if (_other.IsTypeOrSubOf(BasicTypes.Int))
                            return new ScriptValue(BasicTypes.Int.Create(AsCSharp(_this) - AsCSharp(_other)));
                        if (_other.IsTypeOrSubOf(BasicTypes.Float))
                            return new ScriptValue(BasicTypes.Float.Create(AsCSharp(_this) - ScriptFloat.AsCSharp(_other)));
                        if (_other.IsTypeOrSubOf(BasicTypes.Decimal))
                            return new ScriptValue(BasicTypes.Decimal.Create(AsCSharp(_this) - ScriptDecimal.AsCSharp(_other)));
                    }
                    throw new Exceptions.ScriptTypeMismatchException($"{_this} - {_other} is not defined");
                }, "other")
                .AddOperator("*", args =>
                {
                    ScriptObject _this = args[0].TryObject;
                    ScriptObject _other = args[1].TryObject;
                    if (_other != null)
                    {
                        if (_other.IsTypeOrSubOf(BasicTypes.Int))
                            return new ScriptValue(BasicTypes.Int.Create(AsCSharp(_this) * AsCSharp(_other)));
                        if (_other.IsTypeOrSubOf(BasicTypes.Float))
                            return new ScriptValue(BasicTypes.Float.Create(AsCSharp(_this) * ScriptFloat.AsCSharp(_other)));
                        if (_other.IsTypeOrSubOf(BasicTypes.Decimal))
                            return new ScriptValue(BasicTypes.Decimal.Create(AsCSharp(_this) * ScriptDecimal.AsCSharp(_other)));
                    }
                    throw new Exceptions.ScriptTypeMismatchException($"{_this} * {_other} is not defined");
                }, "other")
                .AddOperator("/", args =>
                {
                    ScriptObject _this = args[0].TryObject;
                    ScriptObject _other = args[1].TryObject;
                    if (_other != null)
                    {
                        if (_other.IsTypeOrSubOf(BasicTypes.Int))
                            return new ScriptValue(BasicTypes.Float.Create((double)AsCSharp(_this) / AsCSharp(_other)));
                        if (_other.IsTypeOrSubOf(BasicTypes.Float))
                            return new ScriptValue(BasicTypes.Float.Create(AsCSharp(_this) / ScriptFloat.AsCSharp(_other)));
                        if (_other.IsTypeOrSubOf(BasicTypes.Decimal))
                            return new ScriptValue(BasicTypes.Decimal.Create(AsCSharp(_this) / ScriptDecimal.AsCSharp(_other)));
                    }
                    throw new Exceptions.ScriptTypeMismatchException($"{_this} / {_other} is not defined");
                }, "other")
                .AddOperator("%", args =>
                {
                    ScriptObject _this = args[0].TryObject;
                    ScriptObject _other = args[1].TryObject;
                    if (_other != null)
                    {
                        if (_other.IsTypeOrSubOf(BasicTypes.Int))
                            return new ScriptValue(BasicTypes.Int.Create(Modulo(AsCSharp(_this), AsCSharp(_other))));
                        if (_other.IsTypeOrSubOf(BasicTypes.Float))
                            return new ScriptValue(BasicTypes.Float.Create(Modulo((double)AsCSharp(_this), ScriptFloat.AsCSharp(_other))));
                        if (_other.IsTypeOrSubOf(BasicTypes.Decimal))
                            return new ScriptValue(BasicTypes.Decimal.Create(Modulo((decimal)AsCSharp(_this), ScriptDecimal.AsCSharp(_other))));
                    }
                    throw new Exceptions.ScriptTypeMismatchException($"{_this} % {_other} is not defined");
                }, "other")
                .AddOperator("**", args =>
                {
                    ScriptObject _this = args[0].TryObject;
                    ScriptObject _other = args[1].TryObject;
                    if (_other != null)
                    {
                        if (_other.IsTypeOrSubOf(BasicTypes.Int))
                            return new ScriptValue(BasicTypes.Float.Create(Math.Pow(AsCSharp(_this), AsCSharp(_other))));
                        if (_other.IsTypeOrSubOf(BasicTypes.Float))
                            return new ScriptValue(BasicTypes.Float.Create(Math.Pow(AsCSharp(_this), ScriptFloat.AsCSharp(_other))));
                        if (_other.IsTypeOrSubOf(BasicTypes.Decimal))
                            return new ScriptValue(BasicTypes.Decimal.Create(Math.Pow(AsCSharp(_this), (double)ScriptDecimal.AsCSharp(_other))));
                    }
                    throw new Exceptions.ScriptTypeMismatchException($"{_this} ** {_other} is not defined");
                }, "other")
                .AddOperator("<", args =>
                {
                    ScriptObject _this = args[0].TryObject;
                    ScriptObject _other = args[1].TryObject;
                    if (_other != null)
                    {
                        if (_other.IsTypeOrSubOf(BasicTypes.Int))
                            return new ScriptValue(BasicTypes.Bool.Create(AsCSharp(_this) < AsCSharp(_other)));
                        if (_other.IsTypeOrSubOf(BasicTypes.Float))
                            return new ScriptValue(BasicTypes.Bool.Create(AsCSharp(_this) < ScriptFloat.AsCSharp(_other)));
                        if (_other.IsTypeOrSubOf(BasicTypes.Decimal))
                            return new ScriptValue(BasicTypes.Bool.Create(AsCSharp(_this) < ScriptDecimal.AsCSharp(_other)));
                    }
                    throw new Exceptions.ScriptTypeMismatchException($"{_this} < {_other} is not defined");
                }, "other")
                .AddOperator("<=", args =>
                {
                    ScriptObject _this = args[0].TryObject;
                    ScriptObject _other = args[1].TryObject;
                    if (_other != null)
                    {
                        if (_other.IsTypeOrSubOf(BasicTypes.Int))
                            return new ScriptValue(BasicTypes.Bool.Create(AsCSharp(_this) <= AsCSharp(_other)));
                        if (_other.IsTypeOrSubOf(BasicTypes.Float))
                            return new ScriptValue(BasicTypes.Bool.Create(AsCSharp(_this) <= ScriptFloat.AsCSharp(_other)));
                        if (_other.IsTypeOrSubOf(BasicTypes.Decimal))
                            return new ScriptValue(BasicTypes.Bool.Create(AsCSharp(_this) <= ScriptDecimal.AsCSharp(_other)));
                    }
                    throw new Exceptions.ScriptTypeMismatchException($"{_this} <= {_other} is not defined");
                }, "other")
                .AddOperator(">", args =>
                {
                    ScriptObject _this = args[0].TryObject;
                    ScriptObject _other = args[1].TryObject;
                    if (_other != null)
                    {
                        if (_other.IsTypeOrSubOf(BasicTypes.Int))
                            return new ScriptValue(BasicTypes.Bool.Create(AsCSharp(_this) > AsCSharp(_other)));
                        if (_other.IsTypeOrSubOf(BasicTypes.Float))
                            return new ScriptValue(BasicTypes.Bool.Create(AsCSharp(_this) > ScriptFloat.AsCSharp(_other)));
                        if (_other.IsTypeOrSubOf(BasicTypes.Decimal))
                            return new ScriptValue(BasicTypes.Bool.Create(AsCSharp(_this) > ScriptDecimal.AsCSharp(_other)));
                    }
                    throw new Exceptions.ScriptTypeMismatchException($"{_this} > {_other} is not defined");
                }, "other")
                .AddOperator(">=", args =>
                {
                    ScriptObject _this = args[0].TryObject;
                    ScriptObject _other = args[1].TryObject;
                    if (_other != null)
                    {
                        if (_other.IsTypeOrSubOf(BasicTypes.Int))
                            return new ScriptValue(BasicTypes.Bool.Create(AsCSharp(_this) >= AsCSharp(_other)));
                        if (_other.IsTypeOrSubOf(BasicTypes.Float))
                            return new ScriptValue(BasicTypes.Bool.Create(AsCSharp(_this) >= ScriptFloat.AsCSharp(_other)));
                        if (_other.IsTypeOrSubOf(BasicTypes.Decimal))
                            return new ScriptValue(BasicTypes.Bool.Create(AsCSharp(_this) >= ScriptDecimal.AsCSharp(_other)));
                    }
                    throw new Exceptions.ScriptTypeMismatchException($"{_this} >= {_other} is not defined");
                }, "other")
                .AddOperator("==", args =>
                {
                    ScriptObject _other = args[1].TryObject;
                    if (_other != null && _other.IsTypeOrSubOf(BasicTypes.Int))
                        return new ScriptValue(AsCSharp(args[0].TryObject) == AsCSharp(_other));
                    return new ScriptValue(false);
                }, "other")
                .AddOperator("!=", args =>
                {
                    ScriptObject _other = args[1].TryObject;
                    if (_other != null && _other.IsTypeOrSubOf(BasicTypes.Int))
                        return new ScriptValue(AsCSharp(args[0].TryObject) != AsCSharp(_other));
                    return new ScriptValue(true);
                }, "other");
        }

        public override ScriptObject Create() => new ScriptObject(this, (long)0);
        public ScriptObject Create(long value)
        {
            if (value >= CACHE_MIN && value <= CACHE_MAX)
                return this.cachedInts[value - CACHE_MIN];
            return new ScriptObject(this, value);
        }
        public ScriptObject Create(byte value) => this.Create((long)value);
        public ScriptObject Create(short value) => this.Create((long)value);
        public ScriptObject Create(int value) => this.Create((long)value);
        public ScriptObject Create(sbyte value) => this.Create((long)value);
        public ScriptObject Create(ushort value) => this.Create((long)value);
        public ScriptObject Create(uint value) => this.Create((long)value);
        public ScriptObject Create(string value) => this.Create(long.Parse(value, CultureInfo.InvariantCulture));
        public ScriptObject Create(StringBuilder value) => this.Create(long.Parse(value.ToString(), CultureInfo.InvariantCulture));

        public static long Modulo(long k, long n) => ((k %= n) < 0) ? k + n : k;
        public static double Modulo(double k, double n) => ((k %= n) < 0) ? k + n : k;
        public static decimal Modulo(decimal k, decimal n) => ((k %= n) < 0) ? k + n : k;

        public static ulong ValidateToUInt64(long i)
        {
            if (i < 0) throw new ArgumentOutOfRangeException($"{i} < 0");
            return (ulong)i;
        }
        public static int ValidateToInt32(long i)
        {
            if (i < int.MinValue || i > int.MaxValue) throw new ArgumentOutOfRangeException($"Value {i} out of Int32 range");
            return (int)i;
        }
        public static uint ValidateToUInt32(long i)
        {
            if (i < uint.MinValue || i > uint.MaxValue) throw new ArgumentOutOfRangeException($"Value {i} out of UInt32 range");
            return (uint)i;
        }
        public static short ValidateToInt16(long i)
        {
            if (i < short.MinValue || i > short.MaxValue) throw new ArgumentOutOfRangeException($"Value {i} out of Int16 range");
            return (short)i;
        }
        public static ushort ValidateToUInt16(long i)
        {
            if (i < ushort.MinValue || i > ushort.MaxValue) throw new ArgumentOutOfRangeException($"Value {i} out of UInt16 range");
            return (ushort)i;
        }
        public static byte ValidateToInt8(long i)
        {
            if (i < byte.MinValue || i > byte.MaxValue) throw new ArgumentOutOfRangeException($"Value {i} out of Byte range");
            return (byte)i;
        }
        public static sbyte ValidateToUInt8(long i)
        {
            if (i < sbyte.MinValue || i > sbyte.MaxValue) throw new ArgumentOutOfRangeException($"Value {i} out of SByte range");
            return (sbyte)i;
        }

        public static long AsCSharp(ScriptObject _this) => (long)_this.BuildInObject;
    }
}
