using HanabiLangLib.Interprets.Json5Converter;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

namespace HanabiLangLib.Interprets.ScriptTypes
{
    public class ScriptDict : ScriptClass
    {
        public ScriptDict() :
            base("Dict", new List<ScriptClass> { BasicTypes.Iterable }, isStatic: false)
        {
            this.AddConstructor(args =>
            {
                args[0].TryObject.BuildInObject = new Dictionary<ScriptValue, ScriptValue>();
                return ScriptValue.Null;
            });

            this.AddProperty("Length", o =>
            {
                var dict = AsCSharp(o);
                lock (dict) { return new ScriptValue(dict.Count); }
            })
            .AddProperty(GET_ITERABLE, o =>
            {
                var dict = AsCSharp(o);
                KeyValuePair<ScriptValue, ScriptValue>[] snapshot;
                lock (dict) { snapshot = dict.ToArray(); }
                return new ScriptValue(BasicTypes.Iterable.Create(snapshot.Select(kv => new ScriptValue(BasicTypes.KeyValuePair.Create(kv)))));
            })
            .AddProperty("Keys", o =>
            {
                var dict = AsCSharp(o);
                lock (dict) { return new ScriptValue(dict.Keys.ToList()); }
            })
            .AddProperty("Values", o =>
            {
                var dict = AsCSharp(o);
                lock (dict) { return new ScriptValue(dict.Values.ToList()); }
            });

            this.AddMethod("Clear", args =>
            {
                var dict = AsCSharp(args[0].TryObject);
                lock (dict) { dict.Clear(); }
                return ScriptValue.Null;
            })
            .AddMethod("ContainsKey", args =>
            {
                var dict = AsCSharp(args[0].TryObject);
                lock (dict) { return new ScriptValue(dict.ContainsKey(args[1])); }
            }, "key")
            .AddMethod("ContainsValue", args =>
            {
                var dict = AsCSharp(args[0].TryObject);
                lock (dict) { return new ScriptValue(dict.ContainsValue(args[1])); }
            }, "value")
            .AddMethod("Remove", args =>
            {
                var dict = AsCSharp(args[0].TryObject);
                lock (dict) { return new ScriptValue(dict.Remove(args[1])); }
            }, "key")
            .AddMethod("GetValue", args =>
            {
                var dict = AsCSharp(args[0].TryObject);
                lock (dict)
                {
                    if (dict.TryGetValue(args[1], out var value))
                        return value;
                    return ScriptValue.Null;
                }
            }, "key")
            .AddMethod("ToObject", args =>
            {
                var dict = AsCSharp(args[0].TryObject);
                KeyValuePair<ScriptValue, ScriptValue>[] snapshot;
                lock (dict) { snapshot = dict.ToArray(); }
                ScriptObject obj = BasicTypes.ObjectClass.Create();
                foreach (var kv in snapshot)
                {
                    if (kv.Key.TryObject?.ClassType == BasicTypes.Str)
                    {
                        string name = ScriptStr.AsCSharp(kv.Key.TryObject);
                        obj.Scope.Variables[name] = new ScriptVariable(name, null, kv.Value, true, false, AccessibilityLevel.Public);
                    }
                }
                return new ScriptValue(obj);
            })
            .AddMethod(GET_INDEXER, new List<FnParameter> { new FnParameter("key", BasicTypes.List) }, args =>
            {
                var dict = AsCSharp(args[0].TryObject);
                List<ScriptValue> indexes = ScriptList.AsCSharp(args[1].TryObject);
                if (indexes.Count > 1)
                    throw new ArgumentException("Only 1 indexer is allowed for Dict");
                lock (dict) { return dict[indexes[0]]; }
            })
            .AddMethod(SET_INDEXER, new List<FnParameter> { new FnParameter("key", BasicTypes.List), new FnParameter("value") }, args =>
            {
                var dict = AsCSharp(args[0].TryObject);
                List<ScriptValue> indexes = ScriptList.AsCSharp(args[1].TryObject);
                if (indexes.Count > 1)
                    throw new ArgumentException("Only 1 indexer is allowed for Dict");
                lock (dict) { dict[indexes[0]] = args[2]; }
                return ScriptValue.Null;
            })
            .AddMethod(TO_STR, args =>
            {
                return new ScriptValue(BasicTypes.Str.Create(ToStr(args[0].TryObject, null)));
            });

            this.AddOperator("==", args => new ScriptValue(OperatorEquals(args[0], args[1])), "other")
                .AddOperator("!=", args => new ScriptValue(!OperatorEquals(args[0], args[1])), "other");
        }

        public override ScriptObject Create() => new ScriptObject(this, new Dictionary<ScriptValue, ScriptValue>());
        public ScriptObject Create(Dictionary<ScriptValue, ScriptValue> value) => new ScriptObject(this, value);

        private bool OperatorEquals(ScriptValue value1, ScriptValue value2)
        {
            ScriptObject _this = value1.TryObject;
            ScriptObject _other = value2.TryObject;
            if (_other != null && _other.IsTypeOrSubOf(BasicTypes.Dict))
            {
                if (object.ReferenceEquals(_this, _other))
                    return true;

                var a = AsCSharp(_this);
                var b = AsCSharp(_other);
                if (object.ReferenceEquals(a, b))
                    return true;

                KeyValuePair<ScriptValue, ScriptValue>[] snapA;
                lock (a) { snapA = a.ToArray(); }
                lock (b)
                {
                    if (snapA.Length != b.Count)
                        return false;
                    foreach (var kv in snapA)
                    {
                        if (!b.TryGetValue(kv.Key, out var bVal) ||
                            ScriptBool.AsCSharp(ScriptValue.NotEquals(kv.Value, bVal).TryObject))
                            return false;
                    }
                    return true;
                }
            }
            return false;
        }

        public static string ToStr(ScriptObject _this, string indent = null)
        {
            return ToStr(_this, indent, 0, new HashSet<ScriptValue>(ReferenceEqualityComparer.Instance));
        }

        public static string ToStr(ScriptObject _this, string indent, int level, HashSet<ScriptValue> visited)
        {
            var dict = AsCSharp(_this);
            KeyValuePair<ScriptValue, ScriptValue>[] snapshot;
            lock (dict)
            {
                if (dict.Count == 0)
                    return "{}";
                snapshot = dict.ToArray();
            }

            var result = new StringBuilder();
            result.Append('{');
            if (indent != null)
                result.AppendLine();

            int count = 0;
            foreach (var kv in snapshot)
            {
                result.Append(GetIndent(indent, level + 1));
                var keyObject = kv.Key.TryObject;
                if (visited.Contains(kv.Key))
                {
                    result.Append("{...}");
                }
                else
                {
                    visited.Add(kv.Key);
                    if (keyObject?.IsTypeOrSubOf(BasicTypes.Str) ?? false)
                        result.Append(Json5Serializer.QuoteString(ScriptStr.AsCSharp(keyObject), '"', false, true));
                    else if (keyObject?.IsTypeOrSubOf(BasicTypes.List) ?? false)
                        result.Append(ScriptList.ToStr(keyObject, indent, level + 1, visited));
                    else if (keyObject?.IsTypeOrSubOf(BasicTypes.Dict) ?? false)
                        result.Append(ToStr(keyObject, indent, level + 1, visited));
                    else
                        result.Append(keyObject.ToString());
                    visited.Remove(kv.Key);
                }

                result.Append(": ");
                var valueObject = kv.Value.TryObject;
                if (visited.Contains(kv.Value))
                {
                    result.Append("{...}");
                }
                else
                {
                    visited.Add(kv.Value);
                    if (valueObject?.IsTypeOrSubOf(BasicTypes.Str) ?? false)
                        result.Append(Json5Serializer.QuoteString(ScriptStr.AsCSharp(valueObject), '"', false, true));
                    else if (valueObject?.IsTypeOrSubOf(BasicTypes.List) ?? false)
                        result.Append(ScriptList.ToStr(valueObject, indent, level + 1, visited));
                    else if (valueObject?.IsTypeOrSubOf(BasicTypes.Dict) ?? false)
                        result.Append(ToStr(valueObject, indent, level + 1, visited));
                    else
                        result.Append(valueObject.ToString());
                    visited.Remove(kv.Value);
                }

                count++;
                if (count < snapshot.Length)
                    result.Append(", ");
                if (indent != null)
                    result.AppendLine();
            }

            result.Append(GetIndent(indent, level));
            result.Append('}');
            return result.ToString();
        }

        public static string GetIndent(string indent, int level)
        {
            if (indent == null || indent.Length <= 0 || level <= 0)
                return "";

            if (level == 1)
                return indent;

            var result = new StringBuilder(indent.Length * level);
            for (int i = 0; i < level; i++)
                result.Append(indent);
            return result.ToString();
        }

        public static Dictionary<ScriptValue, ScriptValue> AsCSharp(ScriptObject _this)
        {
            return (Dictionary<ScriptValue, ScriptValue>)_this.BuildInObject;
        }
    }
}
