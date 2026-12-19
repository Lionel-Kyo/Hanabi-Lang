using System;
using System.Collections.Generic;
using System.Linq;

namespace HanabiLangLib.Interprets.ScriptTypes
{
    public class ScriptFnEvent : ScriptClass
    {
        public ScriptFnEvent() :
            base("FnEvent", null, isStatic: false)
        {
            this.AddConstructor(new List<FnParameter>
            {
                new FnParameter("args", (ScriptClass)null, null, true)
            }, args =>
            {
                ScriptObject _this = args[0].TryObject;
                var _args = ScriptList.AsCSharp(args[1].TryObject);
                var values = new List<ScriptFns>(_args.Count);
                foreach (var arg in _args)
                {
                    var fn = arg.TryFunction;
                    if (fn == null)
                        throw new ArgumentException("FnEvent only accepts functions");
                    values.Add(fn);
                }
                _this.BuildInObject = values;
                return ScriptValue.Null;
            });

            this.AddProperty("Length", o =>
            {
                var list = AsCSharp(o);
                lock (list) { return new ScriptValue(list.Count); }
            })
            .AddProperty("Count", o =>
            {
                var list = AsCSharp(o);
                lock (list) { return new ScriptValue(list.Count); }
            });

            this.AddMethod("Add", args =>
            {
                var fn = args[1].TryFunction;
                if (fn == null)
                    throw new ArgumentException("FnEvent can only add a function");
                return new ScriptValue(AddFn(args[0].TryObject, fn));
            }, "function")
            .AddMethod("Remove", args =>
            {
                ScriptObject _this = args[0].TryObject;
                var fn = args[1].TryFunction;
                if (fn == null)
                {
                    var idObj = args[1].TryObject;
                    if (idObj == null || !idObj.IsTypeOrSubOf(BasicTypes.Int))
                        throw new ArgumentException("FnEvent can only remove by function or id");
                    int hashCode = ScriptInt.ValidateToInt32(ScriptInt.AsCSharp(idObj));
                    return new ScriptValue(RemoveFn(_this, hashCode));
                }
                return new ScriptValue(RemoveFn(_this, fn));
            }, "function")
            .AddMethod("Clear", args =>
            {
                var list = AsCSharp(args[0].TryObject);
                lock (list) { list.Clear(); }
                return ScriptValue.Null;
            })
            .AddMethod("Contains", args =>
            {
                var fn = args[1].TryFunction;
                if (fn == null)
                    return new ScriptValue(false);
                var list = AsCSharp(args[0].TryObject);
                lock (list) { return new ScriptValue(list.Contains(fn)); }
            }, "function")
            .AddMethod("Invoke", new List<FnParameter> { new FnParameter("args", (ScriptClass)null, null, true) }, args =>
            {
                var _args = ScriptList.AsCSharp(args[1].TryObject);
                return Invoke(args[0].TryObject, false, _args.ToArray());
            })
            .AddMethod("Call", new List<FnParameter> { new FnParameter("args", (ScriptClass)null, null, true) }, args =>
            {
                var _args = ScriptList.AsCSharp(args[1].TryObject);
                return Invoke(args[0].TryObject, false, _args.ToArray());
            })
            .AddMethod("SafeCall", new List<FnParameter> { new FnParameter("args", (ScriptClass)null, null, true) }, args =>
            {
                var _args = ScriptList.AsCSharp(args[1].TryObject);
                return Invoke(args[0].TryObject, true, _args.ToArray());
            })
            .AddMethod(TO_STR, args => new ScriptValue(BasicTypes.Str.Create($"<FnEvent Count={Length(args[0].TryObject)}>")));

            // C#-style += and -= event subscription operators
            this.AddOperator("+", args =>
            {
                var fn = args[1].TryFunction;
                if (fn == null)
                    throw new Exceptions.ScriptTypeMismatchException("FnEvent '+' requires a function");
                AddFn(args[0].TryObject, fn);
                return args[0];
            }, "handler")
            .AddOperator("-", args =>
            {
                var fn = args[1].TryFunction;
                if (fn == null)
                    throw new Exceptions.ScriptTypeMismatchException("FnEvent '-' requires a function");
                RemoveFn(args[0].TryObject, fn);
                return args[0];
            }, "handler");
        }

        public override ScriptObject Create() => new ScriptObject(this, new List<ScriptFns>());
        public ScriptObject Create(IEnumerable<ScriptFns> fns) => new ScriptObject(this, new List<ScriptFns>(fns));

        public static int Length(ScriptObject _this)
        {
            var list = AsCSharp(_this);
            lock (list) { return list.Count; }
        }

        public static int AddFn(ScriptObject _this, ScriptFns fn)
        {
            var fns = AsCSharp(_this);
            lock (fns)
            {
                fns.Add(fn);
            }
            return fn.GetHashCode();
        }

        public static int RemoveFn(ScriptObject _this, ScriptFns fn)
        {
            var fns = AsCSharp(_this);
            lock (fns)
            {
                int idx = fns.LastIndexOf(fn);
                if (idx >= 0)
                {
                    fns.RemoveAt(idx);
                    return fn.GetHashCode();
                }
            }
            return 0;
        }

        public static int RemoveFn(ScriptObject _this, int hashCode)
        {
            var fns = AsCSharp(_this);
            lock (fns)
            {
                if (fns.RemoveAll(fn => fn.GetHashCode() == hashCode) > 0)
                    return hashCode;
            }
            return 0;
        }

        public static ScriptValue Invoke(ScriptObject _this, bool skipEachFnError, params ScriptValue[] args)
        {
            var fns = AsCSharp(_this);
            ScriptFns[] snapshot;
            lock (fns)
            {
                if (fns.Count == 0)
                    return ScriptValue.Null;
                snapshot = fns.ToArray();
            }

            ScriptValue lastResult = ScriptValue.Null;
            for (int i = 0; i < snapshot.Length; i++)
            {
                try
                {
                    var fn = snapshot[i];
                    if (args.Length == 0)
                        lastResult = fn.CallFast();
                    else if (args.Length == 1)
                        lastResult = fn.CallFast(null, args[0]);
                    else if (args.Length == 2)
                        lastResult = fn.CallFast(null, args[0], args[1]);
                    else
                        lastResult = fn.Call(null, args);
                }
                catch
                {
                    if (!skipEachFnError)
                        throw;
                }
            }
            return lastResult;
        }

        public static void Call(ScriptObject _this, bool skipEachFnError, params ScriptValue[] args)
        {
            Invoke(_this, skipEachFnError, args);
        }

        public static void SafeCall(ScriptObject _this, bool skipEachFnError, params ScriptValue[] args)
        {
            Invoke(_this, skipEachFnError, args);
        }

        public static List<ScriptFns> AsCSharp(ScriptObject _this)
        {
            return (List<ScriptFns>)_this.BuildInObject;
        }
    }
}
