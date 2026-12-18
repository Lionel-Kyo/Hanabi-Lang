using System;
using System.Collections.Generic;

namespace HanabiLangLib.Interprets.ScriptTypes
{
    public class ScriptEnum : ScriptClass
    {
        public ScriptEnum() :
            base("Enum", isStatic: false)
        {
            this.AddConstructor(_ => throw new NotSupportedException("Enum class cannot be called"))
                .AddProperty("Name", o => new ScriptValue(GetEnumName(o)))
                .AddProperty("Value", o => GetEnumValue(o))
                .AddMethod(TO_STR, args =>
                {
                    ScriptObject _this = args[0].TryObject;
                    return new ScriptValue($"<enum {_this.ClassType.Name}.{GetEnumName(_this)}: {GetEnumValue(_this)}>");
                })
                .AddOperator("==", args => new ScriptValue(OperatorEquals(args[0], args[1])), "other")
                .AddOperator("!=", args => new ScriptValue(!OperatorEquals(args[0], args[1])), "other");
        }

        private static bool OperatorEquals(ScriptValue value1, ScriptValue value2)
        {
            ScriptObject _this = value1.TryObject;
            ScriptObject _other = value2.TryObject;
            if (_other != null && _other.IsTypeOrSubOf(BasicTypes.Enum))
            {
                if (_this.ClassType != _other.ClassType)
                    return false;

                return GetEnumValue(_this).Equals(GetEnumValue(_other));
            }
            return false;
        }

        public static string GetEnumName(ScriptObject _this) => AsCSharp(_this).Item1;
        public static ScriptValue GetEnumValue(ScriptObject _this) => AsCSharp(_this).Item2;

        /// <returns>Name, Value</returns>
        public static Tuple<string, ScriptValue> AsCSharp(ScriptObject _this)
        {
            return (Tuple<string, ScriptValue>)_this.BuildInObject;
        }
    }
}
