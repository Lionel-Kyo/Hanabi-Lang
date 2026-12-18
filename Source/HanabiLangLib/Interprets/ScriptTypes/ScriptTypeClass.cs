using System;

namespace HanabiLangLib.Interprets.ScriptTypes
{
    public class ScriptTypeClass : ScriptClass
    {
        public ScriptTypeClass() : base("Type", false)
        {
            this.AddConstructor(args =>
            {
                ScriptObject _this = args[0].TryObject;
                if (args[1].Value is ScriptClass)
                    _this.BuildInObject = args[1].Value;
                else if (args[1].Value is ScriptObject obj)
                    _this.BuildInObject = obj.ClassType;
                else if (args[1].Value is ScriptFns)
                    _this.BuildInObject = BasicTypes.FunctionClass;
                else
                    throw new Exceptions.ScriptTypeMismatchException($"{args[1].Value} is not class or object");
                return ScriptValue.Null;
            }, "value")
            .AddMethod("IsSubOf", args =>
            {
                ScriptObject valueObject = args[1].TryObject;
                ScriptClass valueClass = valueObject != null && valueObject.ClassType == BasicTypes.TypeClass ? AsCSharp(valueObject) : null;
                if (valueClass == null)
                    throw new Exceptions.ScriptTypeMismatchException("input is not Type object");

                ScriptClass thisType = AsCSharp(args[0].TryObject);
                if (thisType == valueClass)
                    return new ScriptValue(true);
                return new ScriptValue(thisType.SuperClasses?.Contains(valueClass) ?? false);
            }, "value")
            .AddMethod("IsSuperOf", args =>
            {
                ScriptObject valueObject = args[1].TryObject;
                ScriptClass valueClass = valueObject != null && valueObject.ClassType == BasicTypes.TypeClass ? AsCSharp(valueObject) : null;
                if (valueClass == null)
                    throw new Exceptions.ScriptTypeMismatchException("input is not Type object");

                ScriptClass thisType = AsCSharp(args[0].TryObject);
                if (thisType == valueClass)
                    return new ScriptValue(true);
                return new ScriptValue(valueClass.SuperClasses?.Contains(thisType) ?? false);
            }, "value")
            .AddProperty("Value", o => new ScriptValue(AsCSharp(o)))
            .AddProperty("Super", o => new ScriptValue(AsCSharp(o).SuperClass))
            .AddMethod(TO_STR, args => new ScriptValue($"<Type: {AsCSharp(args[0].TryObject).Name}>"))
            .AddOperator("==", args => new ScriptValue(OperatorEquals(args[0], args[1])), "other")
            .AddOperator("!=", args => new ScriptValue(!OperatorEquals(args[0], args[1])), "other");
        }

        private static bool OperatorEquals(ScriptValue value1, ScriptValue value2)
        {
            ScriptObject _this = value1.TryObject;
            ScriptObject _other = value2.TryObject;
            if (_other != null && _other.IsTypeOrSubOf(BasicTypes.TypeClass))
            {
                if (object.ReferenceEquals(_this, _other))
                    return true;
                return AsCSharp(_this) == AsCSharp(_other);
            }
            return false;
        }

        public static ScriptClass AsCSharp(ScriptObject _this)
        {
            return (ScriptClass)_this.BuildInObject;
        }
    }
}
