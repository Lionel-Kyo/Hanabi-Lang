using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace HanabiLangLib.Interprets.ScriptTypes
{
    public class ScriptDecimal : ScriptClass
    {
        public ScriptDecimal() :
            base("decimal", isStatic: false)
        {
            this.AddConstructor(new List<FnParameter> { new FnParameter("value") }, args =>
            {
                ScriptObject _this = args[0].TryObject;
                ScriptObject value = args[1].TryObject;
                if (value == null)
                    throw new ArgumentException("Cannot convert null to decimal");
                if (value.ClassType is ScriptInt)
                    _this.BuildInObject = (decimal)ScriptInt.AsCSharp(value);
                else if (value.ClassType is ScriptDecimal)
                    _this.BuildInObject = AsCSharp(value);
                else if (value.ClassType is ScriptFloat)
                    _this.BuildInObject = (decimal)ScriptFloat.AsCSharp(value);
                else if (value.ClassType is ScriptStr)
                    _this.BuildInObject = decimal.Parse(ScriptStr.AsCSharp(value), CultureInfo.InvariantCulture);
                else
                    throw new ArgumentException($"{value.ClassType.Name} cannot convert to decimal");
                return ScriptValue.Null;
            });

            this.AddStaticProperty("MinValue", () => new ScriptValue(decimal.MinValue))
                .AddStaticProperty("MaxValue", () => new ScriptValue(decimal.MaxValue))
                .AddStaticProperty("Zero", () => new ScriptValue(decimal.Zero))
                .AddStaticProperty("One", () => new ScriptValue(decimal.One))
                .AddStaticProperty("MinusOne", () => new ScriptValue(decimal.MinusOne));

            this.AddStaticMethod("Parse", new Func<string, decimal>(s => decimal.Parse(s, CultureInfo.InvariantCulture)))
                .AddStaticMethod("TryParse", new List<FnParameter> { new FnParameter("value", BasicTypes.Str) }, args =>
                {
                    return decimal.TryParse(ScriptStr.AsCSharp(args[0].TryObject), NumberStyles.Number, CultureInfo.InvariantCulture, out decimal res)
                        ? new ScriptValue(res)
                        : ScriptValue.Null;
                });

            this.AddMethod("CompareTo", args =>
            {
                decimal _this = AsCSharp(args[0].TryObject);
                ScriptObject value = args[1].TryObject;
                if (value == null) return new ScriptValue(1);
                if (value.ClassType is ScriptInt)
                    return new ScriptValue(_this.CompareTo((decimal)ScriptInt.AsCSharp(value)));
                if (value.ClassType is ScriptDecimal)
                    return new ScriptValue(_this.CompareTo(AsCSharp(value)));
                if (value.ClassType is ScriptFloat)
                    return new ScriptValue(_this.CompareTo((decimal)ScriptFloat.AsCSharp(value)));
                return new ScriptValue(0);
            }, "value")
            .AddMethod(TO_STR, args => new ScriptValue(BasicTypes.Str.Create(AsCSharp(args[0].TryObject).ToString(CultureInfo.InvariantCulture))))
            .AddMethod(TO_STR, new List<FnParameter> { new FnParameter("format", BasicTypes.Str) }, args =>
            {
                decimal v = AsCSharp(args[0].TryObject);
                string fmt = ScriptStr.AsCSharp(args[1].TryObject);
                return new ScriptValue(BasicTypes.Str.Create(string.IsNullOrEmpty(fmt) ? v.ToString(CultureInfo.InvariantCulture) : v.ToString(fmt, CultureInfo.InvariantCulture)));
            });

            InitializeOperators();
        }

        private void InitializeOperators()
        {
            this.AddOperator(OPEARTOR_POSITIVE, args => args[0])
                .AddOperator(OPEARTOR_NEGATIVE, args => new ScriptValue(BasicTypes.Decimal.Create(-AsCSharp(args[0].TryObject))))
                .AddOperator(OPEARTOR_PRE_INCREMENT, args =>
                {
                    ScriptObject _this = args[0].TryObject;
                    _this.BuildInObject = AsCSharp(_this) + 1;
                    return new ScriptValue(BasicTypes.Decimal.Create(AsCSharp(_this)));
                })
                .AddOperator(OPEARTOR_PRE_DECREMENT, args =>
                {
                    ScriptObject _this = args[0].TryObject;
                    _this.BuildInObject = AsCSharp(_this) - 1;
                    return new ScriptValue(BasicTypes.Decimal.Create(AsCSharp(_this)));
                })
                .AddOperator(OPEARTOR_POST_INCREMENT, args =>
                {
                    ScriptObject _this = args[0].TryObject;
                    var original = AsCSharp(_this);
                    _this.BuildInObject = original + 1;
                    return new ScriptValue(BasicTypes.Decimal.Create(original));
                })
                .AddOperator(OPEARTOR_POST_DECREMENT, args =>
                {
                    ScriptObject _this = args[0].TryObject;
                    var original = AsCSharp(_this);
                    _this.BuildInObject = original - 1;
                    return new ScriptValue(BasicTypes.Decimal.Create(original));
                })
                .AddOperator("+", args =>
                {
                    ScriptObject _this = args[0].TryObject;
                    ScriptObject _other = args[1].TryObject;
                    if (_other != null)
                    {
                        if (_other.IsTypeOrSubOf(BasicTypes.Int))
                            return new ScriptValue(BasicTypes.Decimal.Create(AsCSharp(_this) + ScriptInt.AsCSharp(_other)));
                        if (_other.IsTypeOrSubOf(BasicTypes.Float))
                            return new ScriptValue(BasicTypes.Decimal.Create(AsCSharp(_this) + (decimal)ScriptFloat.AsCSharp(_other)));
                        if (_other.IsTypeOrSubOf(BasicTypes.Decimal))
                            return new ScriptValue(BasicTypes.Decimal.Create(AsCSharp(_this) + AsCSharp(_other)));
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
                            return new ScriptValue(BasicTypes.Decimal.Create(AsCSharp(_this) - ScriptInt.AsCSharp(_other)));
                        if (_other.IsTypeOrSubOf(BasicTypes.Float))
                            return new ScriptValue(BasicTypes.Decimal.Create(AsCSharp(_this) - (decimal)ScriptFloat.AsCSharp(_other)));
                        if (_other.IsTypeOrSubOf(BasicTypes.Decimal))
                            return new ScriptValue(BasicTypes.Decimal.Create(AsCSharp(_this) - AsCSharp(_other)));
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
                            return new ScriptValue(BasicTypes.Decimal.Create(AsCSharp(_this) * ScriptInt.AsCSharp(_other)));
                        if (_other.IsTypeOrSubOf(BasicTypes.Float))
                            return new ScriptValue(BasicTypes.Decimal.Create(AsCSharp(_this) * (decimal)ScriptFloat.AsCSharp(_other)));
                        if (_other.IsTypeOrSubOf(BasicTypes.Decimal))
                            return new ScriptValue(BasicTypes.Decimal.Create(AsCSharp(_this) * AsCSharp(_other)));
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
                            return new ScriptValue(BasicTypes.Decimal.Create(AsCSharp(_this) / ScriptInt.AsCSharp(_other)));
                        if (_other.IsTypeOrSubOf(BasicTypes.Float))
                            return new ScriptValue(BasicTypes.Decimal.Create(AsCSharp(_this) / (decimal)ScriptFloat.AsCSharp(_other)));
                        if (_other.IsTypeOrSubOf(BasicTypes.Decimal))
                            return new ScriptValue(BasicTypes.Decimal.Create(AsCSharp(_this) / AsCSharp(_other)));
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
                            return new ScriptValue(BasicTypes.Decimal.Create(ScriptInt.Modulo(AsCSharp(_this), ScriptInt.AsCSharp(_other))));
                        if (_other.IsTypeOrSubOf(BasicTypes.Float))
                            return new ScriptValue(BasicTypes.Decimal.Create(ScriptInt.Modulo(AsCSharp(_this), (decimal)ScriptFloat.AsCSharp(_other))));
                        if (_other.IsTypeOrSubOf(BasicTypes.Decimal))
                            return new ScriptValue(BasicTypes.Decimal.Create(ScriptInt.Modulo(AsCSharp(_this), AsCSharp(_other))));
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
                            return new ScriptValue(BasicTypes.Decimal.Create(Math.Pow((double)AsCSharp(_this), ScriptInt.AsCSharp(_other))));
                        if (_other.IsTypeOrSubOf(BasicTypes.Float))
                            return new ScriptValue(BasicTypes.Decimal.Create(Math.Pow((double)AsCSharp(_this), ScriptFloat.AsCSharp(_other))));
                        if (_other.IsTypeOrSubOf(BasicTypes.Decimal))
                            return new ScriptValue(BasicTypes.Decimal.Create(Math.Pow((double)AsCSharp(_this), (double)AsCSharp(_other))));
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
                            return new ScriptValue(BasicTypes.Bool.Create((double)AsCSharp(_this) < ScriptFloat.AsCSharp(_other)));
                        if (_other.IsTypeOrSubOf(BasicTypes.Decimal))
                            return new ScriptValue(BasicTypes.Bool.Create(AsCSharp(_this) < AsCSharp(_other)));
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
                            return new ScriptValue(BasicTypes.Bool.Create((double)AsCSharp(_this) <= ScriptFloat.AsCSharp(_other)));
                        if (_other.IsTypeOrSubOf(BasicTypes.Decimal))
                            return new ScriptValue(BasicTypes.Bool.Create(AsCSharp(_this) <= AsCSharp(_other)));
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
                            return new ScriptValue(BasicTypes.Bool.Create((double)AsCSharp(_this) > ScriptFloat.AsCSharp(_other)));
                        if (_other.IsTypeOrSubOf(BasicTypes.Decimal))
                            return new ScriptValue(BasicTypes.Bool.Create(AsCSharp(_this) > AsCSharp(_other)));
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
                            return new ScriptValue(BasicTypes.Bool.Create((double)AsCSharp(_this) >= ScriptFloat.AsCSharp(_other)));
                        if (_other.IsTypeOrSubOf(BasicTypes.Decimal))
                            return new ScriptValue(BasicTypes.Bool.Create(AsCSharp(_this) >= AsCSharp(_other)));
                    }
                    throw new Exceptions.ScriptTypeMismatchException($"{_this} >= {_other} is not defined");
                }, "other")
                .AddOperator("==", args =>
                {
                    ScriptObject _other = args[1].TryObject;
                    if (_other != null && _other.IsTypeOrSubOf(BasicTypes.Decimal))
                        return new ScriptValue(AsCSharp(args[0].TryObject) == AsCSharp(_other));
                    return new ScriptValue(false);
                }, "other")
                .AddOperator("!=", args =>
                {
                    ScriptObject _other = args[1].TryObject;
                    if (_other != null && _other.IsTypeOrSubOf(BasicTypes.Decimal))
                        return new ScriptValue(AsCSharp(args[0].TryObject) != AsCSharp(_other));
                    return new ScriptValue(true);
                }, "other");
        }

        public override ScriptObject Create() => new ScriptObject(this, (decimal)0);
        public ScriptObject Create(decimal value) => new ScriptObject(this, value);
        public ScriptObject Create(double value) => this.Create((decimal)value);
        public ScriptObject Create(float value) => this.Create((decimal)value);
        public ScriptObject Create(byte value) => this.Create((decimal)value);
        public ScriptObject Create(short value) => this.Create((decimal)value);
        public ScriptObject Create(int value) => this.Create((decimal)value);
        public ScriptObject Create(sbyte value) => this.Create((decimal)value);
        public ScriptObject Create(ushort value) => this.Create((decimal)value);
        public ScriptObject Create(uint value) => this.Create((decimal)value);
        public ScriptObject Create(string value) => this.Create(decimal.Parse(value, CultureInfo.InvariantCulture));
        public ScriptObject Create(StringBuilder value) => this.Create(decimal.Parse(value.ToString(), CultureInfo.InvariantCulture));

        public static decimal AsCSharp(ScriptObject _this) => (decimal)_this.BuildInObject;
    }
}
