using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace HanabiLangLib.Interprets.ScriptTypes
{
    public class ScriptFloat : ScriptClass
    {
        public ScriptFloat() :
            base("float", isStatic: false)
        {
            this.AddConstructor(new List<FnParameter> { new FnParameter("value") }, args =>
            {
                ScriptObject _this = args[0].TryObject;
                ScriptObject value = args[1].TryObject;
                if (value == null)
                    throw new ArgumentException("Cannot convert null to float");
                if (value.ClassType is ScriptInt)
                    _this.BuildInObject = (double)ScriptInt.AsCSharp(value);
                else if (value.ClassType is ScriptDecimal)
                    _this.BuildInObject = (double)ScriptDecimal.AsCSharp(value);
                else if (value.ClassType is ScriptFloat)
                    _this.BuildInObject = AsCSharp(value);
                else if (value.ClassType is ScriptStr)
                    _this.BuildInObject = double.Parse(ScriptStr.AsCSharp(value), CultureInfo.InvariantCulture);
                else
                    throw new ArgumentException($"{value.ClassType.Name} cannot convert to float");
                return ScriptValue.Null;
            });

            this.AddStaticProperty("MinValue", () => new ScriptValue(double.MinValue))
                .AddStaticProperty("MaxValue", () => new ScriptValue(double.MaxValue))
                .AddStaticProperty("NaN", () => new ScriptValue(double.NaN))
                .AddStaticProperty("PositiveInfinity", () => new ScriptValue(double.PositiveInfinity))
                .AddStaticProperty("NegativeInfinity", () => new ScriptValue(double.NegativeInfinity))
                .AddStaticProperty("Epsilon", () => new ScriptValue(double.Epsilon));

            this.AddStaticMethod("Parse", new Func<string, double>(s => double.Parse(s, CultureInfo.InvariantCulture)))
                .AddStaticMethod("TryParse", new List<FnParameter> { new FnParameter("value", BasicTypes.Str) }, args =>
                {
                    return double.TryParse(ScriptStr.AsCSharp(args[0].TryObject), NumberStyles.Float | NumberStyles.AllowThousands, CultureInfo.InvariantCulture, out double res)
                        ? new ScriptValue(res)
                        : ScriptValue.Null;
                })
                .AddStaticMethod("IsNaN", new Func<double, bool>(double.IsNaN))
                .AddStaticMethod("IsInfinity", new Func<double, bool>(double.IsInfinity))
                .AddStaticMethod("IsPositiveInfinity", new Func<double, bool>(double.IsPositiveInfinity))
                .AddStaticMethod("IsNegativeInfinity", new Func<double, bool>(double.IsNegativeInfinity));

            this.AddMethod("CompareTo", args =>
            {
                double _this = AsCSharp(args[0].TryObject);
                ScriptObject value = args[1].TryObject;
                if (value == null) return new ScriptValue(1);
                if (value.ClassType is ScriptInt)
                    return new ScriptValue(_this.CompareTo((double)ScriptInt.AsCSharp(value)));
                if (value.ClassType is ScriptDecimal)
                    return new ScriptValue(_this.CompareTo((double)ScriptDecimal.AsCSharp(value)));
                if (value.ClassType is ScriptFloat)
                    return new ScriptValue(_this.CompareTo(AsCSharp(value)));
                return new ScriptValue(0);
            }, "value")
            .AddMethod(TO_STR, args => new ScriptValue(BasicTypes.Str.Create(AsCSharp(args[0].TryObject).ToString(CultureInfo.InvariantCulture))))
            .AddMethod(TO_STR, new List<FnParameter> { new FnParameter("format", BasicTypes.Str) }, args =>
            {
                double v = AsCSharp(args[0].TryObject);
                string fmt = ScriptStr.AsCSharp(args[1].TryObject);
                return new ScriptValue(BasicTypes.Str.Create(string.IsNullOrEmpty(fmt) ? v.ToString(CultureInfo.InvariantCulture) : v.ToString(fmt, CultureInfo.InvariantCulture)));
            });

            InitializeOperators();
        }

        private void InitializeOperators()
        {
            this.AddOperator(OPEARTOR_POSITIVE, args => args[0])
                .AddOperator(OPEARTOR_NEGATIVE, args => new ScriptValue(BasicTypes.Float.Create(-AsCSharp(args[0].TryObject))))
                .AddOperator(OPEARTOR_PRE_INCREMENT, args =>
                {
                    ScriptObject _this = args[0].TryObject;
                    _this.BuildInObject = AsCSharp(_this) + 1;
                    return new ScriptValue(BasicTypes.Float.Create(AsCSharp(_this)));
                })
                .AddOperator(OPEARTOR_PRE_DECREMENT, args =>
                {
                    ScriptObject _this = args[0].TryObject;
                    _this.BuildInObject = AsCSharp(_this) - 1;
                    return new ScriptValue(BasicTypes.Float.Create(AsCSharp(_this)));
                })
                .AddOperator(OPEARTOR_POST_INCREMENT, args =>
                {
                    ScriptObject _this = args[0].TryObject;
                    var original = AsCSharp(_this);
                    _this.BuildInObject = original + 1;
                    return new ScriptValue(BasicTypes.Float.Create(original));
                })
                .AddOperator(OPEARTOR_POST_DECREMENT, args =>
                {
                    ScriptObject _this = args[0].TryObject;
                    var original = AsCSharp(_this);
                    _this.BuildInObject = original - 1;
                    return new ScriptValue(BasicTypes.Float.Create(original));
                })
                .AddOperator("+", args =>
                {
                    ScriptObject _this = args[0].TryObject;
                    ScriptObject _other = args[1].TryObject;
                    if (_other != null)
                    {
                        if (_other.IsTypeOrSubOf(BasicTypes.Int))
                            return new ScriptValue(BasicTypes.Float.Create(AsCSharp(_this) + ScriptInt.AsCSharp(_other)));
                        if (_other.IsTypeOrSubOf(BasicTypes.Float))
                            return new ScriptValue(BasicTypes.Float.Create(AsCSharp(_this) + AsCSharp(_other)));
                        if (_other.IsTypeOrSubOf(BasicTypes.Decimal))
                            return new ScriptValue(BasicTypes.Decimal.Create(AsCSharp(_this) + (double)ScriptDecimal.AsCSharp(_other)));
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
                            return new ScriptValue(BasicTypes.Float.Create(AsCSharp(_this) - ScriptInt.AsCSharp(_other)));
                        if (_other.IsTypeOrSubOf(BasicTypes.Float))
                            return new ScriptValue(BasicTypes.Float.Create(AsCSharp(_this) - AsCSharp(_other)));
                        if (_other.IsTypeOrSubOf(BasicTypes.Decimal))
                            return new ScriptValue(BasicTypes.Decimal.Create(AsCSharp(_this) - (double)ScriptDecimal.AsCSharp(_other)));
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
                            return new ScriptValue(BasicTypes.Float.Create(AsCSharp(_this) * ScriptInt.AsCSharp(_other)));
                        if (_other.IsTypeOrSubOf(BasicTypes.Float))
                            return new ScriptValue(BasicTypes.Float.Create(AsCSharp(_this) * AsCSharp(_other)));
                        if (_other.IsTypeOrSubOf(BasicTypes.Decimal))
                            return new ScriptValue(BasicTypes.Decimal.Create(AsCSharp(_this) * (double)ScriptDecimal.AsCSharp(_other)));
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
                            return new ScriptValue(BasicTypes.Float.Create(AsCSharp(_this) / ScriptInt.AsCSharp(_other)));
                        if (_other.IsTypeOrSubOf(BasicTypes.Float))
                            return new ScriptValue(BasicTypes.Float.Create(AsCSharp(_this) / AsCSharp(_other)));
                        if (_other.IsTypeOrSubOf(BasicTypes.Decimal))
                            return new ScriptValue(BasicTypes.Decimal.Create(AsCSharp(_this) / (double)ScriptDecimal.AsCSharp(_other)));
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
                            return new ScriptValue(BasicTypes.Float.Create(ScriptInt.Modulo(AsCSharp(_this), ScriptInt.AsCSharp(_other))));
                        if (_other.IsTypeOrSubOf(BasicTypes.Float))
                            return new ScriptValue(BasicTypes.Float.Create(ScriptInt.Modulo(AsCSharp(_this), AsCSharp(_other))));
                        if (_other.IsTypeOrSubOf(BasicTypes.Decimal))
                            return new ScriptValue(BasicTypes.Decimal.Create(ScriptInt.Modulo((decimal)AsCSharp(_this), ScriptDecimal.AsCSharp(_other))));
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
                            return new ScriptValue(BasicTypes.Float.Create(Math.Pow(AsCSharp(_this), ScriptInt.AsCSharp(_other))));
                        if (_other.IsTypeOrSubOf(BasicTypes.Float))
                            return new ScriptValue(BasicTypes.Float.Create(Math.Pow(AsCSharp(_this), AsCSharp(_other))));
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
                            return new ScriptValue(BasicTypes.Bool.Create(AsCSharp(_this) < ScriptInt.AsCSharp(_other)));
                        if (_other.IsTypeOrSubOf(BasicTypes.Float))
                            return new ScriptValue(BasicTypes.Bool.Create(AsCSharp(_this) < AsCSharp(_other)));
                        if (_other.IsTypeOrSubOf(BasicTypes.Decimal))
                            return new ScriptValue(BasicTypes.Bool.Create(AsCSharp(_this) < (double)ScriptDecimal.AsCSharp(_other)));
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
                            return new ScriptValue(BasicTypes.Bool.Create(AsCSharp(_this) <= ScriptInt.AsCSharp(_other)));
                        if (_other.IsTypeOrSubOf(BasicTypes.Float))
                            return new ScriptValue(BasicTypes.Bool.Create(AsCSharp(_this) <= AsCSharp(_other)));
                        if (_other.IsTypeOrSubOf(BasicTypes.Decimal))
                            return new ScriptValue(BasicTypes.Bool.Create(AsCSharp(_this) <= (double)ScriptDecimal.AsCSharp(_other)));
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
                            return new ScriptValue(BasicTypes.Bool.Create(AsCSharp(_this) > ScriptInt.AsCSharp(_other)));
                        if (_other.IsTypeOrSubOf(BasicTypes.Float))
                            return new ScriptValue(BasicTypes.Bool.Create(AsCSharp(_this) > AsCSharp(_other)));
                        if (_other.IsTypeOrSubOf(BasicTypes.Decimal))
                            return new ScriptValue(BasicTypes.Bool.Create(AsCSharp(_this) > (double)ScriptDecimal.AsCSharp(_other)));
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
                            return new ScriptValue(BasicTypes.Bool.Create(AsCSharp(_this) >= ScriptInt.AsCSharp(_other)));
                        if (_other.IsTypeOrSubOf(BasicTypes.Float))
                            return new ScriptValue(BasicTypes.Bool.Create(AsCSharp(_this) >= AsCSharp(_other)));
                        if (_other.IsTypeOrSubOf(BasicTypes.Decimal))
                            return new ScriptValue(BasicTypes.Bool.Create(AsCSharp(_this) >= (double)ScriptDecimal.AsCSharp(_other)));
                    }
                    throw new Exceptions.ScriptTypeMismatchException($"{_this} >= {_other} is not defined");
                }, "other")
                .AddOperator("==", args =>
                {
                    ScriptObject _other = args[1].TryObject;
                    if (_other != null && _other.IsTypeOrSubOf(BasicTypes.Float))
                        return new ScriptValue(AsCSharp(args[0].TryObject) == AsCSharp(_other));
                    return new ScriptValue(false);
                }, "other")
                .AddOperator("!=", args =>
                {
                    ScriptObject _other = args[1].TryObject;
                    if (_other != null && _other.IsTypeOrSubOf(BasicTypes.Float))
                        return new ScriptValue(AsCSharp(args[0].TryObject) != AsCSharp(_other));
                    return new ScriptValue(true);
                }, "other");
        }

        public override ScriptObject Create() => new ScriptObject(this, (double)0);
        public ScriptObject Create(double value) => new ScriptObject(this, value);
        public ScriptObject Create(decimal value) => this.Create((double)value);
        public ScriptObject Create(float value) => this.Create((double)value);
        public ScriptObject Create(byte value) => this.Create((double)value);
        public ScriptObject Create(short value) => this.Create((double)value);
        public ScriptObject Create(int value) => this.Create((double)value);
        public ScriptObject Create(sbyte value) => this.Create((double)value);
        public ScriptObject Create(ushort value) => this.Create((double)value);
        public ScriptObject Create(uint value) => this.Create((double)value);
        public ScriptObject Create(string value) => this.Create(double.Parse(value, CultureInfo.InvariantCulture));
        public ScriptObject Create(StringBuilder value) => this.Create(double.Parse(value.ToString(), CultureInfo.InvariantCulture));

        public static double AsCSharp(ScriptObject _this) => (double)_this.BuildInObject;
    }
}
