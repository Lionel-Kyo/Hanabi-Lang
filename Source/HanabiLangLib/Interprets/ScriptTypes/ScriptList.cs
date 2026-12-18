using HanabiLangLib.Interprets.Json5Converter;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

namespace HanabiLangLib.Interprets.ScriptTypes
{
    public class ScriptList : ScriptClass
    {
        public ScriptList() :
            base("List", new List<ScriptClass> { BasicTypes.Iterable }, isStatic: false)
        {
            this.AddConstructor(new List<FnParameter>
            {
                new FnParameter("value", (ScriptClass)null, new ScriptValue(), false)
            }, args =>
            {
                ScriptObject _this = args[0].TryObject;
                ScriptObject value = args[1].TryObject;

                if (args[1].IsNull)
                {
                    _this.BuildInObject = new List<ScriptValue>();
                }
                else if (value.IsTypeOrSubOf(BasicTypes.Int))
                {
                    int size = ScriptInt.ValidateToInt32(ScriptInt.AsCSharp(value));
                    _this.BuildInObject = Enumerable.Repeat(ScriptValue.Null, size).ToList();
                }
                else if (value.IsTypeOrSubOf(BasicTypes.Iterable))
                {
                    if (!ScriptIterable.TryGetIterable(value, out var iter))
                        throw new Exceptions.ScriptTypeMismatchException("Create List failed, variable is not Iterable");

                    _this.BuildInObject = new List<ScriptValue>(iter);
                }
                else
                {
                    throw new Exceptions.ScriptTypeMismatchException("Create List failed, variable is not int/Iterable");
                }
                return ScriptValue.Null;
            });

            this.AddProperty("Length", o =>
            {
                var list = AsCSharp(o);
                lock (list) { return new ScriptValue(list.Count); }
            })
            .AddProperty(GET_ITERABLE, o =>
            {
                var list = AsCSharp(o);
                ScriptValue[] snapshot;
                lock (list) { snapshot = list.ToArray(); }
                return new ScriptValue(BasicTypes.Iterable.Create(snapshot));
            });

            this.AddMethod("Add", args =>
            {
                var list = AsCSharp(args[0].TryObject);
                lock (list) { list.Add(args[1]); }
                return ScriptValue.Null;
            }, "item")
            .AddMethod("AddRange", new List<FnParameter> { new FnParameter("collection", BasicTypes.Iterable) }, args =>
            {
                var list = AsCSharp(args[0].TryObject);
                ScriptIterable.TryGetIterable(args[1].TryObject, out var collection);
                var items = collection.ToArray();
                lock (list) { list.AddRange(items); }
                return ScriptValue.Null;
            })
            .AddMethod("Clear", args =>
            {
                var list = AsCSharp(args[0].TryObject);
                lock (list) { list.Clear(); }
                return ScriptValue.Null;
            })
            .AddMethod("Contains", args =>
            {
                var list = AsCSharp(args[0].TryObject);
                lock (list) { return new ScriptValue(list.Contains(args[1])); }
            }, "item")
            .AddMethod("Exists", args =>
            {
                var list = AsCSharp(args[0].TryObject);
                ScriptValue[] snap;
                lock (list) { snap = list.ToArray(); }
                ScriptFns match = args[1].TryFunction;
                for (int i = 0; i < snap.Length; i++)
                {
                    if (ScriptBool.AsCSharp(match.Call(null, snap[i]).TryObject))
                        return new ScriptValue(true);
                }
                return new ScriptValue(false);
            }, "match")
            .AddMethod("Find", args =>
            {
                var list = AsCSharp(args[0].TryObject);
                ScriptValue[] snap;
                lock (list) { snap = list.ToArray(); }
                ScriptFns match = args[1].TryFunction;
                for (int i = 0; i < snap.Length; i++)
                {
                    if (ScriptBool.AsCSharp(match.Call(null, snap[i]).TryObject))
                        return snap[i];
                }
                return ScriptValue.Null;
            }, "match")
            .AddMethod("FindLast", args =>
            {
                var list = AsCSharp(args[0].TryObject);
                ScriptValue[] snap;
                lock (list) { snap = list.ToArray(); }
                ScriptFns match = args[1].TryFunction;
                for (int i = snap.Length - 1; i >= 0; i--)
                {
                    if (ScriptBool.AsCSharp(match.Call(null, snap[i]).TryObject))
                        return snap[i];
                }
                return ScriptValue.Null;
            }, "match")
            .AddMethod("FindAll", args =>
            {
                var list = AsCSharp(args[0].TryObject);
                ScriptValue[] snap;
                lock (list) { snap = list.ToArray(); }
                ScriptFns match = args[1].TryFunction;
                var result = new List<ScriptValue>();
                for (int i = 0; i < snap.Length; i++)
                {
                    if (ScriptBool.AsCSharp(match.Call(null, snap[i]).TryObject))
                        result.Add(snap[i]);
                }
                return new ScriptValue(result);
            }, "match")
            .AddMethod("FindIndex", args =>
            {
                var list = AsCSharp(args[0].TryObject);
                ScriptValue[] snap;
                lock (list) { snap = list.ToArray(); }
                ScriptFns match = args[1].TryFunction;
                for (int i = 0; i < snap.Length; i++)
                {
                    if (ScriptBool.AsCSharp(match.Call(null, snap[i]).TryObject))
                        return new ScriptValue(i);
                }
                return new ScriptValue(-1);
            }, "match")
            .AddMethod("FindIndex", new List<FnParameter> { new FnParameter("startIndex", BasicTypes.Int), new FnParameter("match") }, args =>
            {
                var list = AsCSharp(args[0].TryObject);
                int startIndex = ScriptInt.ValidateToInt32(ScriptInt.AsCSharp(args[1].TryObject));
                ScriptFns match = args[2].TryFunction;
                lock (list)
                {
                    return new ScriptValue(list.FindIndex(startIndex, x => ScriptBool.AsCSharp(match.Call(null, x).TryObject)));
                }
            })
            .AddMethod("FindIndex", new List<FnParameter> { new FnParameter("startIndex", BasicTypes.Int), new FnParameter("count", BasicTypes.Int), new FnParameter("match") }, args =>
            {
                var list = AsCSharp(args[0].TryObject);
                int startIndex = ScriptInt.ValidateToInt32(ScriptInt.AsCSharp(args[1].TryObject));
                int count = ScriptInt.ValidateToInt32(ScriptInt.AsCSharp(args[2].TryObject));
                ScriptFns match = args[3].TryFunction;
                lock (list)
                {
                    return new ScriptValue(list.FindIndex(startIndex, count, x => ScriptBool.AsCSharp(match.Call(null, x).TryObject)));
                }
            })
            .AddMethod("FindLastIndex", args =>
            {
                var list = AsCSharp(args[0].TryObject);
                ScriptValue[] snap;
                lock (list) { snap = list.ToArray(); }
                ScriptFns match = args[1].TryFunction;
                for (int i = snap.Length - 1; i >= 0; i--)
                {
                    if (ScriptBool.AsCSharp(match.Call(null, snap[i]).TryObject))
                        return new ScriptValue(i);
                }
                return new ScriptValue(-1);
            }, "match")
            .AddMethod("FindLastIndex", new List<FnParameter> { new FnParameter("startIndex", BasicTypes.Int), new FnParameter("match") }, args =>
            {
                var list = AsCSharp(args[0].TryObject);
                int startIndex = ScriptInt.ValidateToInt32(ScriptInt.AsCSharp(args[1].TryObject));
                ScriptFns match = args[2].TryFunction;
                lock (list)
                {
                    return new ScriptValue(list.FindLastIndex(startIndex, x => ScriptBool.AsCSharp(match.Call(null, x).TryObject)));
                }
            })
            .AddMethod("FindLastIndex", new List<FnParameter> { new FnParameter("startIndex", BasicTypes.Int), new FnParameter("count", BasicTypes.Int), new FnParameter("match") }, args =>
            {
                var list = AsCSharp(args[0].TryObject);
                int startIndex = ScriptInt.ValidateToInt32(ScriptInt.AsCSharp(args[1].TryObject));
                int count = ScriptInt.ValidateToInt32(ScriptInt.AsCSharp(args[2].TryObject));
                ScriptFns match = args[3].TryFunction;
                lock (list)
                {
                    return new ScriptValue(list.FindLastIndex(startIndex, count, x => ScriptBool.AsCSharp(match.Call(null, x).TryObject)));
                }
            })
            .AddMethod("ForEach", args =>
            {
                var list = AsCSharp(args[0].TryObject);
                ScriptValue[] snap;
                lock (list) { snap = list.ToArray(); }
                ScriptFns action = args[1].TryFunction;
                for (int i = 0; i < snap.Length; i++)
                    action.Call(null, snap[i]);
                return ScriptValue.Null;
            }, "match")
            .AddMethod("GetRange", new List<FnParameter> { new FnParameter("index", BasicTypes.Int), new FnParameter("count", BasicTypes.Int) }, args =>
            {
                var list = AsCSharp(args[0].TryObject);
                int startIndex = ScriptInt.ValidateToInt32(ScriptInt.AsCSharp(args[1].TryObject));
                int count = ScriptInt.ValidateToInt32(ScriptInt.AsCSharp(args[2].TryObject));
                lock (list) { return new ScriptValue(list.GetRange(startIndex, count)); }
            })
            .AddMethod("IndexOf", new List<FnParameter>
            {
                new FnParameter("item"),
                new FnParameter("index", BasicTypes.Int, new ScriptValue(0)),
                new FnParameter("count", BasicTypes.Int, new ScriptValue())
            }, args =>
            {
                var list = AsCSharp(args[0].TryObject);
                ScriptValue item = args[1];
                int startIndex = ScriptInt.ValidateToInt32(ScriptInt.AsCSharp(args[2].TryObject));
                lock (list)
                {
                    if (args[3].IsNull)
                        return new ScriptValue(list.IndexOf(item, startIndex));
                    int count = ScriptInt.ValidateToInt32(ScriptInt.AsCSharp(args[3].TryObject));
                    return new ScriptValue(list.IndexOf(item, startIndex, count));
                }
            })
            .AddMethod("LastIndexOf", new List<FnParameter>
            {
                new FnParameter("item"),
                new FnParameter("index", BasicTypes.Int, new ScriptValue(0)),
                new FnParameter("count", BasicTypes.Int, new ScriptValue())
            }, args =>
            {
                var list = AsCSharp(args[0].TryObject);
                ScriptValue item = args[1];
                int startIndex = ScriptInt.ValidateToInt32(ScriptInt.AsCSharp(args[2].TryObject));
                lock (list)
                {
                    if (args[3].IsNull)
                        return new ScriptValue(list.LastIndexOf(item, startIndex));
                    int count = ScriptInt.ValidateToInt32(ScriptInt.AsCSharp(args[3].TryObject));
                    return new ScriptValue(list.LastIndexOf(item, startIndex, count));
                }
            })
            .AddMethod("Insert", new List<FnParameter> { new FnParameter("index", BasicTypes.Int), new FnParameter("item") }, args =>
            {
                var list = AsCSharp(args[0].TryObject);
                int index = ScriptInt.ValidateToInt32(ScriptInt.AsCSharp(args[1].TryObject));
                lock (list) { list.Insert(index, args[2]); }
                return ScriptValue.Null;
            })
            .AddMethod("InsertRange", new List<FnParameter> { new FnParameter("index", BasicTypes.Int), new FnParameter("collection", BasicTypes.List) }, args =>
            {
                var list = AsCSharp(args[0].TryObject);
                int index = ScriptInt.ValidateToInt32(ScriptInt.AsCSharp(args[1].TryObject));
                ScriptIterable.TryGetIterable(args[2].TryObject, out var collection);
                var items = collection.ToArray();
                lock (list) { list.InsertRange(index, items); }
                return ScriptValue.Null;
            })
            .AddMethod("Remove", args =>
            {
                var list = AsCSharp(args[0].TryObject);
                lock (list) { return new ScriptValue(list.Remove(args[1])); }
            }, "item")
            .AddMethod("RemoveAll", args =>
            {
                var list = AsCSharp(args[0].TryObject);
                ScriptFns match = args[1].TryFunction;
                lock (list)
                {
                    return new ScriptValue(list.RemoveAll(x => ScriptBool.AsCSharp(match.Call(null, x).TryObject)));
                }
            }, "match")
            .AddMethod("RemoveAt", new List<FnParameter> { new FnParameter("index", BasicTypes.Int) }, args =>
            {
                var list = AsCSharp(args[0].TryObject);
                int index = ScriptInt.ValidateToInt32(ScriptInt.AsCSharp(args[1].TryObject));
                lock (list) { list.RemoveAt(index); }
                return ScriptValue.Null;
            })
            .AddMethod("RemoveRange", new List<FnParameter> { new FnParameter("index", BasicTypes.Int), new FnParameter("count", BasicTypes.Int) }, args =>
            {
                var list = AsCSharp(args[0].TryObject);
                int index = ScriptInt.ValidateToInt32(ScriptInt.AsCSharp(args[1].TryObject));
                int count = ScriptInt.ValidateToInt32(ScriptInt.AsCSharp(args[2].TryObject));
                lock (list) { list.RemoveRange(index, count); }
                return ScriptValue.Null;
            })
            .AddMethod("Reverse", new List<FnParameter> { new FnParameter("index", BasicTypes.Int), new FnParameter("count", BasicTypes.Int) }, args =>
            {
                var list = AsCSharp(args[0].TryObject);
                int index = ScriptInt.ValidateToInt32(ScriptInt.AsCSharp(args[1].TryObject));
                int count = ScriptInt.ValidateToInt32(ScriptInt.AsCSharp(args[2].TryObject));
                lock (list) { list.Reverse(index, count); }
                return ScriptValue.Null;
            })
            .AddMethod("Reverse", args =>
            {
                var list = AsCSharp(args[0].TryObject);
                lock (list) { list.Reverse(); }
                return ScriptValue.Null;
            })
            .AddMethod("TrimExcess", args =>
            {
                var list = AsCSharp(args[0].TryObject);
                lock (list) { list.TrimExcess(); }
                return ScriptValue.Null;
            })
            .AddMethod("TrueForAll", args =>
            {
                var list = AsCSharp(args[0].TryObject);
                ScriptValue[] snap;
                lock (list) { snap = list.ToArray(); }
                ScriptFns match = args[1].TryFunction;
                for (int i = 0; i < snap.Length; i++)
                {
                    if (!ScriptBool.AsCSharp(match.Call(null, snap[i]).TryObject))
                        return new ScriptValue(false);
                }
                return new ScriptValue(true);
            }, "match");

            ScriptFns defaultSortFns = ScriptFns.Create("", args =>
            {
                if (ScriptBool.AsCSharp(ScriptValue.Less(args[0], args[1]).TryObject))
                    return new ScriptValue(-1);
                else if (args[0].Equals(args[1]))
                    return new ScriptValue(0);
                return new ScriptValue(1);
            }, "left", "right");

            this.AddMethod("Sort", new List<FnParameter>
            {
                new FnParameter("compareFn", defaultValue: new ScriptValue(defaultSortFns))
            }, args =>
            {
                var list = AsCSharp(args[0].TryObject);
                ScriptFns fns = args[1].TryFunction;
                lock (list)
                {
                    list.Sort((x, y) =>
                    {
                        ScriptObject compare = fns.Call(null, x, y).TryObject;
                        return ScriptInt.ValidateToInt32(ScriptInt.AsCSharp(compare));
                    });
                }
                return ScriptValue.Null;
            })
            .AddMethod(GET_INDEXER, new List<FnParameter> { new FnParameter("indexes", BasicTypes.List) }, args =>
            {
                List<ScriptValue> listValue = AsCSharp(args[0].TryObject);
                List<ScriptValue> indexes = AsCSharp(args[1].TryObject);
                if (indexes.Count > 1)
                    throw new ArgumentException("Only 1 indexer is allowed for List");

                var indexObj = indexes[0].TryObject;
                if (indexObj?.ClassType == BasicTypes.Slice)
                {
                    var slice = ScriptSlice.AsCSharp(indexObj);
                    ScriptValue[] snap;
                    lock (listValue) { snap = listValue.ToArray(); }
                    return new ScriptValue(ScriptIterable.Slice(snap, slice.Start, slice.End, slice.Step));
                }

                if (indexObj?.ClassType != BasicTypes.Int)
                    throw new ArgumentException("Only int/slice is allowed for List indexer");

                long index = ScriptInt.AsCSharp(indexObj);
                lock (listValue)
                {
                    return listValue[ScriptInt.ValidateToInt32(ScriptRange.GetModuloIndex(index, listValue.Count))];
                }
            })
            .AddMethod(SET_INDEXER, new List<FnParameter> { new FnParameter("indexes", BasicTypes.List), new FnParameter("value") }, args =>
            {
                List<ScriptValue> listValue = AsCSharp(args[0].TryObject);
                List<ScriptValue> indexes = AsCSharp(args[1].TryObject);
                if (indexes.Count > 1)
                    throw new ArgumentException("Only 1 indexer is allowed for List");

                var indexObj = indexes[0].TryObject;
                if (indexObj?.ClassType != BasicTypes.Int)
                    throw new ArgumentException("Only int is allowed for List indexer");

                long index = ScriptInt.AsCSharp(indexObj);
                lock (listValue)
                {
                    listValue[ScriptInt.ValidateToInt32(ScriptRange.GetModuloIndex(index, listValue.Count))] = args[2];
                }
                return ScriptValue.Null;
            })
            .AddMethod(TO_STR, args => new ScriptValue(ToStr(args[0].TryObject, null)));

            this.AddOperator("+", args =>
            {
                ScriptObject _this = args[0].TryObject;
                ScriptObject _other = args[1].TryObject;
                if (_other != null && ScriptIterable.TryGetIterable(_other, out var otherIter))
                {
                    var list = AsCSharp(_this);
                    ScriptValue[] snap;
                    lock (list) { snap = list.ToArray(); }
                    return new ScriptValue(BasicTypes.List.Create(snap.Concat(otherIter).ToList()));
                }
                throw new Exceptions.ScriptTypeMismatchException($"{_this} + {_other} is not defined");
            }, "other")
            .AddOperator("*", args =>
            {
                ScriptObject _this = args[0].TryObject;
                ScriptObject _other = args[1].TryObject;
                if (_other != null && _other.IsTypeOrSubOf(BasicTypes.Int))
                {
                    long value = ScriptInt.AsCSharp(_other);
                    List<ScriptValue> leftList = AsCSharp(_this);
                    ScriptValue[] snap;
                    lock (leftList) { snap = leftList.ToArray(); }
                    List<ScriptValue> result = new List<ScriptValue>(ScriptInt.ValidateToInt32(snap.Length * value));
                    for (long i = 0; i < value; i++)
                        result.AddRange(snap);
                    return new ScriptValue(BasicTypes.List.Create(result));
                }
                throw new Exceptions.ScriptTypeMismatchException($"{_this} * {_other} is not defined");
            }, "other")
            .AddOperator("==", args => new ScriptValue(OperatorEquals(args[0], args[1])), "other")
            .AddOperator("!=", args => new ScriptValue(!OperatorEquals(args[0], args[1])), "other");
        }

        public override ScriptObject Create() => new ScriptObject(this, new List<ScriptValue>());
        public ScriptObject Create(List<ScriptValue> value) => new ScriptObject(this, value);

        private bool OperatorEquals(ScriptValue value1, ScriptValue value2)
        {
            ScriptObject _this = value1.TryObject;
            ScriptObject _other = value2.TryObject;
            if (_other != null && _other.IsTypeOrSubOf(BasicTypes.List))
            {
                if (object.ReferenceEquals(_this, _other))
                    return true;

                var a = AsCSharp(_this);
                var b = AsCSharp(_other);
                if (object.ReferenceEquals(a, b))
                    return true;

                ScriptValue[] snapA, snapB;
                lock (a) { snapA = a.ToArray(); }
                lock (b) { snapB = b.ToArray(); }
                if (snapA.Length != snapB.Length)
                    return false;

                for (int i = 0; i < snapA.Length; i++)
                {
                    if (ScriptBool.AsCSharp(ScriptValue.NotEquals(snapA[i], snapB[i]).TryObject))
                        return false;
                }
                return true;
            }
            return false;
        }

        public static string ToStr(ScriptObject _this, string indent = null)
        {
            return ToStr(_this, indent, 0, new HashSet<ScriptValue>(ReferenceEqualityComparer.Instance));
        }

        public static string ToStr(ScriptObject _this, string indent, int level, HashSet<ScriptValue> visited)
        {
            var list = AsCSharp(_this);
            ScriptValue[] snapshot;
            lock (list)
            {
                if (list.Count <= 0)
                    return "[]";
                snapshot = list.ToArray();
            }

            StringBuilder result = new StringBuilder();
            result.Append('[');
            if (indent != null)
                result.AppendLine();

            for (int i = 0; i < snapshot.Length; i++)
            {
                var item = snapshot[i];
                var _object = item.TryObject;
                if (visited.Contains(item))
                {
                    result.Append("[...]");
                }
                else
                {
                    visited.Add(item);
                    if (_object?.IsTypeOrSubOf(BasicTypes.Str) ?? false)
                        result.Append(Json5Serializer.QuoteString(ScriptStr.AsCSharp(_object), '"', false, true));
                    else if (_object?.IsTypeOrSubOf(BasicTypes.List) ?? false)
                        result.Append(ToStr(_object, indent, level + 1, visited));
                    else if (_object?.IsTypeOrSubOf(BasicTypes.Dict) ?? false)
                        result.Append(ScriptDict.ToStr(_object, indent, level + 1, visited));
                    else
                        result.Append(item.ToString());
                    visited.Remove(item);
                }

                if (i + 1 < snapshot.Length)
                    result.Append(", ");
                if (indent != null)
                    result.AppendLine();
            }
            result.Append(ScriptDict.GetIndent(indent, level));
            result.Append(']');
            return result.ToString();
        }

        public static List<ScriptValue> AsCSharp(ScriptObject _this)
        {
            return (List<ScriptValue>)_this.BuildInObject;
        }
    }
}
