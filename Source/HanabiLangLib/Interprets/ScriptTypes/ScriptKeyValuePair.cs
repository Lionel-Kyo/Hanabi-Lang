using System;
using System.Collections.Generic;

namespace HanabiLangLib.Interprets.ScriptTypes
{
    public class ScriptKeyValuePair : ScriptClass
    {
        public ScriptKeyValuePair() :
            base("KeyValuePair", new List<ScriptClass> { BasicTypes.Iterable }, isStatic: false)
        {
            this.AddProperty("Key", o => AsCSharp(o).Key)
                .AddProperty("Value", o => AsCSharp(o).Value)
                .AddProperty(GET_ITERABLE, o =>
                {
                    var kv = AsCSharp(o);
                    return new ScriptValue(BasicTypes.Iterable.Create(new List<ScriptValue> { kv.Key, kv.Value }));
                })
                .AddMethod(GET_INDEXER, new List<FnParameter> { new FnParameter("indexes", BasicTypes.List) }, args =>
                {
                    var kvValue = AsCSharp(args[0].TryObject);
                    List<ScriptValue> indexes = ScriptList.AsCSharp(args[1].TryObject);
                    if (indexes.Count > 1)
                        throw new ArgumentException("Only 1 indexer is allowed for KeyValuePair");

                    var indexObj = indexes[0].TryObject;
                    if (indexObj?.ClassType == BasicTypes.Slice)
                    {
                        var slice = ScriptSlice.AsCSharp(indexObj);
                        return new ScriptValue(ScriptIterable.Slice(new List<ScriptValue> { kvValue.Key, kvValue.Value }, slice.Start, slice.End, slice.Step));
                    }

                    if (indexObj?.ClassType != BasicTypes.Int)
                        throw new ArgumentException("Only int/slice is allowed for KeyValuePair indexer");

                    long index = ScriptRange.GetModuloIndex(ScriptInt.AsCSharp(indexObj), 2);
                    return index == 0 ? kvValue.Key : kvValue.Value;
                })
                .AddMethod(TO_STR, args =>
                {
                    var kv = AsCSharp(args[0].TryObject);
                    return new ScriptValue($"[{kv.Key}, {kv.Value}]");
                })
                .AddOperator("==", args => new ScriptValue(OperatorEquals(args[0], args[1])), "other")
                .AddOperator("!=", args => new ScriptValue(!OperatorEquals(args[0], args[1])), "other");
        }

        private static bool OperatorEquals(ScriptValue value1, ScriptValue value2)
        {
            ScriptObject _this = value1.TryObject;
            ScriptObject _other = value2.TryObject;
            if (_other != null && _other.IsTypeOrSubOf(BasicTypes.KeyValuePair))
            {
                if (object.ReferenceEquals(_this, _other))
                    return true;
                var a = AsCSharp(_this);
                var b = AsCSharp(_other);
                return a.Key.Equals(b.Key) && a.Value.Equals(b.Value);
            }
            return false;
        }

        public override ScriptObject Create() => new ScriptObject(this, new KeyValuePair<ScriptValue, ScriptValue>());
        public ScriptObject Create(KeyValuePair<ScriptValue, ScriptValue> value) => new ScriptObject(this, value);

        public static KeyValuePair<ScriptValue, ScriptValue> AsCSharp(ScriptObject _this)
        {
            return (KeyValuePair<ScriptValue, ScriptValue>)_this.BuildInObject;
        }
    }
}
