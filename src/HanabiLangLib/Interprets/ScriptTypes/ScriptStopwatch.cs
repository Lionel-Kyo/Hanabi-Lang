using System;
using System.Collections.Generic;
using System.Diagnostics;

namespace HanabiLangLib.Interprets.ScriptTypes
{
    public class ScriptStopwatch : ScriptClass
    {
        public ScriptStopwatch() : base("Stopwatch", isStatic: false)
        {
            this.AddConstructor(args =>
            {
                ScriptObject _this = args[0].TryObject;
                _this.BuildInObject = new Stopwatch();
                return ScriptValue.Null;
            });

            this.AddStaticField("Frequency", new ScriptValue(Stopwatch.Frequency), isConstant: true);
            this.AddStaticField("IsHighResolution", new ScriptValue(Stopwatch.IsHighResolution), isConstant: true);

            this.AddStaticMethod("StartNew", args => new ScriptValue(Create(Stopwatch.StartNew())));
            this.AddStaticMethod("GetTimestamp", args => new ScriptValue(Stopwatch.GetTimestamp()));

            this.AddProperty("IsRunning", _this => new ScriptValue(AsCSharp(_this).IsRunning));
            this.AddProperty("Elapsed", _this => new ScriptValue(BasicTypes.TimeSpan.Create(AsCSharp(_this).Elapsed)));
            this.AddProperty("ElapsedMilliseconds", _this => new ScriptValue(AsCSharp(_this).ElapsedMilliseconds));
            this.AddProperty("ElapsedTicks", _this => new ScriptValue(AsCSharp(_this).ElapsedTicks));

            this.AddMethod("Start", args =>
            {
                AsCSharp(args[0].TryObject).Start();
                return ScriptValue.Null;
            });

            this.AddMethod("Stop", args =>
            {
                AsCSharp(args[0].TryObject).Stop();
                return ScriptValue.Null;
            });

            this.AddMethod("Reset", args =>
            {
                AsCSharp(args[0].TryObject).Reset();
                return ScriptValue.Null;
            });

            this.AddMethod("Restart", args =>
            {
                AsCSharp(args[0].TryObject).Restart();
                return ScriptValue.Null;
            });

            this.AddMethod(TO_STR, args =>
            {
                Stopwatch sw = AsCSharp(args[0].TryObject);
                return new ScriptValue($"Stopwatch(Elapsed: {sw.Elapsed}, IsRunning: {sw.IsRunning})");
            });
        }

        public override ScriptObject Create() => new ScriptObject(this, new Stopwatch());
        public ScriptObject Create(Stopwatch sw) => new ScriptObject(this, sw);
        public static Stopwatch AsCSharp(ScriptObject _this) => (Stopwatch)_this.BuildInObject;
    }
}
