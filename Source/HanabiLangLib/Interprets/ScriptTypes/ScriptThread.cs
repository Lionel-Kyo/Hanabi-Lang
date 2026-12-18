using System;
using System.Collections.Generic;
using System.Threading;

namespace HanabiLangLib.Interprets.ScriptTypes
{
    public class ScriptThread : ScriptClass
    {
        public ScriptThread() : base("Thread", isStatic: false)
        {
            this.AddConstructor(args =>
            {
                var fn = args[1].TryFunction;
                if (fn == null)
                    throw new Exceptions.ScriptTypeMismatchException($"{args[1]} is not a function");
                args[0].TryObject.BuildInObject = new Thread(() => fn.Call((ScriptObject)null));
                return ScriptValue.Null;
            }, "start");

            this.AddProperty("IsAlive", o => new ScriptValue(AsCSharp(o).IsAlive))
                .AddProperty("ManagedThreadId", o => new ScriptValue(AsCSharp(o).ManagedThreadId))
                .AddProperty("Name",
                    o => new ScriptValue(AsCSharp(o).Name ?? ""),
                    (o, v) => AsCSharp(o).Name = ScriptStr.AsCSharp(v.TryObject));

            this.AddMethod("Start", args =>
            {
                AsCSharp(args[0].TryObject).Start();
                return ScriptValue.Null;
            })
            .AddMethod("Join", args =>
            {
                AsCSharp(args[0].TryObject).Join();
                return ScriptValue.Null;
            })
            .AddMethod("Join", new List<FnParameter> { new FnParameter("millisecondsTimeout", BasicTypes.Int) }, args =>
            {
                int ms = ScriptInt.ValidateToInt32(ScriptInt.AsCSharp(args[1].TryObject));
                return new ScriptValue(AsCSharp(args[0].TryObject).Join(ms));
            })
            .AddMethod(TO_STR, args => new ScriptValue($"<Thread Id={AsCSharp(args[0].TryObject).ManagedThreadId}>"));

            this.AddStaticProperty("CurrentThread", () => new ScriptValue(Create(Thread.CurrentThread)))
                .AddStaticMethod("Sleep", new List<FnParameter> { new FnParameter("millisecondsTimeout", BasicTypes.Int) }, args =>
                {
                    Thread.Sleep(ScriptInt.ValidateToInt32(ScriptInt.AsCSharp(args[0].TryObject)));
                    return ScriptValue.Null;
                });
        }

        public override ScriptObject Create() => new ScriptObject(this, Thread.CurrentThread);
        public ScriptObject Create(Thread thread) => new ScriptObject(this, thread);

        public static Thread AsCSharp(ScriptObject obj) => (Thread)obj.BuildInObject;
    }
}
