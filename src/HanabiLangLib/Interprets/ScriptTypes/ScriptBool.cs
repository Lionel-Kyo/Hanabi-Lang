using System;
using System.Collections.Generic;

namespace HanabiLangLib.Interprets.ScriptTypes
{
    public class ScriptBool : ScriptClass
    {
        private readonly ScriptObject trueObj;
        private readonly ScriptObject falseObj;

        public ScriptBool() :
            base("bool", isStatic: false)
        {
            this.trueObj = new ScriptObject(this, true);
            this.falseObj = new ScriptObject(this, false);

            this.AddConstructor(new List<FnParameter> { new FnParameter("value") }, args =>
            {
                ScriptObject _this = args[0].TryObject;
                ScriptObject value = args[1].TryObject;
                if (value == null)
                    throw new ArgumentException("Non-object cannot convert to bool");

                if (value.ClassType is ScriptBool)
                    _this.BuildInObject = AsCSharp(value);
                else if (value.ClassType is ScriptInt)
                    _this.BuildInObject = Convert.ToBoolean(ScriptInt.AsCSharp(value));
                else if (value.ClassType is ScriptDecimal)
                    _this.BuildInObject = Convert.ToBoolean(ScriptDecimal.AsCSharp(value));
                else if (value.ClassType is ScriptFloat)
                    _this.BuildInObject = Convert.ToBoolean(ScriptFloat.AsCSharp(value));
                else if (value.ClassType is ScriptStr)
                    _this.BuildInObject = Convert.ToBoolean(ScriptStr.AsCSharp(value));
                else
                    throw new ArgumentException($"{value.ClassType.Name} cannot convert to bool");

                return ScriptValue.Null;
            });

            this.AddStaticProperty("TrueString", () => new ScriptValue(bool.TrueString))
                .AddStaticProperty("FalseString", () => new ScriptValue(bool.FalseString));

            this.AddStaticMethod("Parse", new Func<string, bool>(bool.Parse))
                .AddStaticMethod("TryParse", new List<FnParameter> { new FnParameter("value", BasicTypes.Str) }, args =>
                {
                    return bool.TryParse(ScriptStr.AsCSharp(args[0].TryObject), out bool res) ? new ScriptValue(res) : ScriptValue.Null;
                });

            this.AddMethod("CompareTo", args =>
            {
                ScriptObject _other = args[1].TryObject;
                if (_other == null || !_other.IsTypeOrSubOf(BasicTypes.Bool))
                    throw new ArgumentException("Object must be of type bool");
                return new ScriptValue(AsCSharp(args[0].TryObject).CompareTo(AsCSharp(_other)));
            }, "value")
            .AddMethod(TO_STR, args => new ScriptValue(BasicTypes.Str.Create(AsCSharp(args[0].TryObject) ? "true" : "false")));

            this.AddOperator("&", args =>
            {
                ScriptObject _this = args[0].TryObject;
                ScriptObject _other = args[1].TryObject;
                if (_other != null && _other.IsTypeOrSubOf(BasicTypes.Bool))
                    return new ScriptValue(BasicTypes.Bool.Create(AsCSharp(_this) & AsCSharp(_other)));
                throw new Exceptions.ScriptTypeMismatchException($"{_this} & {_other} is not defined");
            }, "other")
            .AddOperator("|", args =>
            {
                ScriptObject _this = args[0].TryObject;
                ScriptObject _other = args[1].TryObject;
                if (_other != null && _other.IsTypeOrSubOf(BasicTypes.Bool))
                    return new ScriptValue(BasicTypes.Bool.Create(AsCSharp(_this) | AsCSharp(_other)));
                throw new Exceptions.ScriptTypeMismatchException($"{_this} | {_other} is not defined");
            }, "other")
            .AddOperator("^", args =>
            {
                ScriptObject _this = args[0].TryObject;
                ScriptObject _other = args[1].TryObject;
                if (_other != null && _other.IsTypeOrSubOf(BasicTypes.Bool))
                    return new ScriptValue(BasicTypes.Bool.Create(AsCSharp(_this) ^ AsCSharp(_other)));
                throw new Exceptions.ScriptTypeMismatchException($"{_this} ^ {_other} is not defined");
            }, "other")
            .AddOperator("!", args => new ScriptValue(BasicTypes.Bool.Create(!AsCSharp(args[0].TryObject))))
            .AddOperator("&&", args =>
            {
                ScriptObject _this = args[0].TryObject;
                ScriptObject _other = args[1].TryObject;
                if (_other != null && _other.IsTypeOrSubOf(BasicTypes.Bool))
                    return new ScriptValue(BasicTypes.Bool.Create(AsCSharp(_this) && AsCSharp(_other)));
                throw new Exceptions.ScriptTypeMismatchException($"{_this} && {_other} is not defined");
            }, "other")
            .AddOperator("||", args =>
            {
                ScriptObject _this = args[0].TryObject;
                ScriptObject _other = args[1].TryObject;
                if (_other != null && _other.IsTypeOrSubOf(BasicTypes.Bool))
                    return new ScriptValue(BasicTypes.Bool.Create(AsCSharp(_this) || AsCSharp(_other)));
                throw new Exceptions.ScriptTypeMismatchException($"{_this} || {_other} is not defined");
            }, "other")
            .AddOperator("==", args =>
            {
                ScriptObject _other = args[1].TryObject;
                if (_other != null && _other.IsTypeOrSubOf(BasicTypes.Bool))
                    return new ScriptValue(AsCSharp(args[0].TryObject) == AsCSharp(_other));
                return new ScriptValue(false);
            }, "other")
            .AddOperator("!=", args =>
            {
                ScriptObject _other = args[1].TryObject;
                if (_other != null && _other.IsTypeOrSubOf(BasicTypes.Bool))
                    return new ScriptValue(AsCSharp(args[0].TryObject) != AsCSharp(_other));
                return new ScriptValue(true);
            }, "other");
        }

        public override ScriptObject Create() => new ScriptObject(this, false);
        public ScriptObject Create(bool value) => value ? trueObj : falseObj;

        public static ScriptObject True => BasicTypes.Bool.Create(true);
        public static ScriptObject False => BasicTypes.Bool.Create(false);

        public static bool AsCSharp(ScriptObject _this) => (bool)_this.BuildInObject;
    }
}
