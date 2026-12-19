using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace HanabiLangLib.Interprets.ScriptTypes
{
    public class ScriptTask : ScriptClass
    {
        public ScriptTask() : base("Task", isStatic: false)
        {
            this.AddProperty("IsCompleted", o => new ScriptValue(AsCSharp(o).IsCompleted))
                .AddProperty("IsFaulted", o => new ScriptValue(AsCSharp(o).IsFaulted))
                .AddProperty("IsCanceled", o => new ScriptValue(AsCSharp(o).IsCanceled))
                .AddProperty("Result", o => AsCSharp(o).GetAwaiter().GetResult());

            this.AddMethod(TO_STR, args =>
            {
                var t = AsCSharp(args[0].TryObject);
                return new ScriptValue($"<Task Status={t.Status}>");
            });

            this.AddStaticMethod("Delay", new List<FnParameter> { new FnParameter("milliseconds", BasicTypes.Int) }, args =>
            {
                int ms = ScriptInt.ValidateToInt32(ScriptInt.AsCSharp(args[0].TryObject));
                Task<ScriptValue> task = Task.Delay(ms).ContinueWith(_ => ScriptValue.Null);
                return new ScriptValue(Create(task));
            });

            this.AddStaticMethod("FromResult", new List<FnParameter> { new FnParameter("value", (ScriptClass)null, new ScriptValue()) }, args =>
            {
                return new ScriptValue(Create(Task.FromResult(args[0])));
            });

            this.AddStaticMethod("Run", new List<FnParameter> { new FnParameter("fn") }, args =>
            {
                var fn = args[0].TryFunction;
                if (fn == null)
                    throw new Exceptions.ScriptTypeMismatchException($"{args[0]} is not a function");
                Task<ScriptValue> task = Task.Run(() =>
                {
                    ScriptValue res = fn.Call((ScriptObject)null);
                    var resObj = res.TryObject;
                    if (resObj != null && resObj.IsTypeOrSubOf(this))
                        return AsCSharp(resObj).GetAwaiter().GetResult();
                    return res;
                });
                return new ScriptValue(Create(task));
            });

            this.AddStaticMethod("WhenAll", new List<FnParameter> { new FnParameter("tasks", BasicTypes.Iterable) }, args =>
            {
                ScriptIterable.TryGetIterable(args[0].TryObject, out var iter);
                var taskList = new List<Task<ScriptValue>>();
                foreach (var item in iter)
                {
                    var obj = item.TryObject;
                    if (obj == null || !obj.IsTypeOrSubOf(this))
                        throw new Exceptions.ScriptTypeMismatchException($"{item} is not a Task");
                    taskList.Add(AsCSharp(obj));
                }
                Task<ScriptValue> allTask = Task.WhenAll(taskList).ContinueWith(t =>
                {
                    if (t.IsFaulted && t.Exception != null)
                        throw t.Exception.InnerException ?? t.Exception;
                    return new ScriptValue(t.Result.ToList());
                });
                return new ScriptValue(Create(allTask));
            });

            this.AddStaticMethod("WhenAny", new List<FnParameter> { new FnParameter("tasks", BasicTypes.Iterable) }, args =>
            {
                ScriptIterable.TryGetIterable(args[0].TryObject, out var iter);
                var scriptTasks = new List<ScriptObject>();
                var rawTasks = new List<Task<ScriptValue>>();
                foreach (var item in iter)
                {
                    var obj = item.TryObject;
                    if (obj == null || !obj.IsTypeOrSubOf(this))
                        throw new Exceptions.ScriptTypeMismatchException($"{item} is not a Task");
                    scriptTasks.Add(obj);
                    rawTasks.Add(AsCSharp(obj));
                }
                Task<ScriptValue> anyTask = Task.WhenAny(rawTasks).ContinueWith(t =>
                {
                    int idx = rawTasks.IndexOf(t.Result);
                    return new ScriptValue(scriptTasks[idx]);
                });
                return new ScriptValue(Create(anyTask));
            });
        }

        public override ScriptObject Create() => new ScriptObject(this, Task.FromResult(ScriptValue.Null));
        public ScriptObject Create(Task<ScriptValue> task) => new ScriptObject(this, task);

        public static Task<ScriptValue> AsCSharp(ScriptObject obj) => (Task<ScriptValue>)obj.BuildInObject;
    }
}
