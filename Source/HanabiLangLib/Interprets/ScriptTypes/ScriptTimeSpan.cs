using System;
using System.Collections.Generic;
using System.Globalization;

namespace HanabiLangLib.Interprets.ScriptTypes
{
    public class ScriptTimeSpan : ScriptClass
    {
        public ScriptTimeSpan() : base("TimeSpan", isStatic: false)
        {
            // Constructors
            this.AddConstructor(new List<FnParameter> { new FnParameter("this") }, args =>
            {
                args[0].TryObject.BuildInObject = TimeSpan.Zero;
                return ScriptValue.Null;
            });

            this.AddConstructor(new List<FnParameter>
            {
                new FnParameter("this"),
                new FnParameter("ticks", BasicTypes.Int)
            }, args =>
            {
                args[0].TryObject.BuildInObject = new TimeSpan(ScriptInt.AsCSharp(args[1].TryObject));
                return ScriptValue.Null;
            });

            this.AddConstructor(new List<FnParameter>
            {
                new FnParameter("this"),
                new FnParameter("hours", BasicTypes.Int),
                new FnParameter("minutes", BasicTypes.Int),
                new FnParameter("seconds", BasicTypes.Int)
            }, args =>
            {
                int h = ScriptInt.ValidateToInt32(ScriptInt.AsCSharp(args[1].TryObject));
                int m = ScriptInt.ValidateToInt32(ScriptInt.AsCSharp(args[2].TryObject));
                int s = ScriptInt.ValidateToInt32(ScriptInt.AsCSharp(args[3].TryObject));
                args[0].TryObject.BuildInObject = new TimeSpan(h, m, s);
                return ScriptValue.Null;
            });

            this.AddConstructor(new List<FnParameter>
            {
                new FnParameter("this"),
                new FnParameter("days", BasicTypes.Int),
                new FnParameter("hours", BasicTypes.Int),
                new FnParameter("minutes", BasicTypes.Int),
                new FnParameter("seconds", BasicTypes.Int),
                new FnParameter("milliseconds", BasicTypes.Int, new ScriptValue(0))
            }, args =>
            {
                int d = ScriptInt.ValidateToInt32(ScriptInt.AsCSharp(args[1].TryObject));
                int h = ScriptInt.ValidateToInt32(ScriptInt.AsCSharp(args[2].TryObject));
                int m = ScriptInt.ValidateToInt32(ScriptInt.AsCSharp(args[3].TryObject));
                int s = ScriptInt.ValidateToInt32(ScriptInt.AsCSharp(args[4].TryObject));
                int ms = ScriptInt.ValidateToInt32(ScriptInt.AsCSharp(args[5].TryObject));
                args[0].TryObject.BuildInObject = new TimeSpan(d, h, m, s, ms);
                return ScriptValue.Null;
            });

            // Static Properties
            this.AddStaticProperty("Zero", () => new ScriptValue(Create(TimeSpan.Zero)))
                .AddStaticProperty("MinValue", () => new ScriptValue(Create(TimeSpan.MinValue)))
                .AddStaticProperty("MaxValue", () => new ScriptValue(Create(TimeSpan.MaxValue)));

            // Instance Properties
            this.AddProperty("Days", o => new ScriptValue(AsCSharp(o).Days))
                .AddProperty("Hours", o => new ScriptValue(AsCSharp(o).Hours))
                .AddProperty("Minutes", o => new ScriptValue(AsCSharp(o).Minutes))
                .AddProperty("Seconds", o => new ScriptValue(AsCSharp(o).Seconds))
                .AddProperty("Milliseconds", o => new ScriptValue(AsCSharp(o).Milliseconds))
                .AddProperty("Ticks", o => new ScriptValue(AsCSharp(o).Ticks))
                .AddProperty("TotalDays", o => new ScriptValue(AsCSharp(o).TotalDays))
                .AddProperty("TotalHours", o => new ScriptValue(AsCSharp(o).TotalHours))
                .AddProperty("TotalMinutes", o => new ScriptValue(AsCSharp(o).TotalMinutes))
                .AddProperty("TotalSeconds", o => new ScriptValue(AsCSharp(o).TotalSeconds))
                .AddProperty("TotalMilliseconds", o => new ScriptValue(AsCSharp(o).TotalMilliseconds));

            // Instance Methods
            this.AddMethod("Add", new List<FnParameter> { new FnParameter("other", this) },
                args => new ScriptValue(Create(AsCSharp(args[0].TryObject).Add(AsCSharp(args[1].TryObject)))))
                .AddMethod("Subtract", new List<FnParameter> { new FnParameter("other", this) },
                    args => new ScriptValue(Create(AsCSharp(args[0].TryObject).Subtract(AsCSharp(args[1].TryObject)))))
                .AddMethod("Duration", args => new ScriptValue(Create(AsCSharp(args[0].TryObject).Duration())))
                .AddMethod("Negate", args => new ScriptValue(Create(AsCSharp(args[0].TryObject).Negate())))
                .AddMethod("CompareTo", new List<FnParameter> { new FnParameter("other", this) },
                    args => new ScriptValue(AsCSharp(args[0].TryObject).CompareTo(AsCSharp(args[1].TryObject))))
                .AddMethod(TO_STR, new List<FnParameter> { new FnParameter("format", BasicTypes.Str, new ScriptValue("")) }, args =>
                {
                    var ts = AsCSharp(args[0].TryObject);
                    string fmt = ScriptStr.AsCSharp(args[1].TryObject);
                    return new ScriptValue(string.IsNullOrEmpty(fmt) ? ts.ToString() : ts.ToString(fmt, CultureInfo.InvariantCulture));
                });

            // Static Methods
            this.AddStaticMethod("FromDays", new Func<double, ScriptObject>(v => Create(TimeSpan.FromDays(v))))
                .AddStaticMethod("FromHours", new Func<double, ScriptObject>(v => Create(TimeSpan.FromHours(v))))
                .AddStaticMethod("FromMinutes", new Func<double, ScriptObject>(v => Create(TimeSpan.FromMinutes(v))))
                .AddStaticMethod("FromSeconds", new Func<double, ScriptObject>(v => Create(TimeSpan.FromSeconds(v))))
                .AddStaticMethod("FromMilliseconds", new Func<double, ScriptObject>(v => Create(TimeSpan.FromMilliseconds(v))))
                .AddStaticMethod("FromTicks", new Func<long, ScriptObject>(v => Create(TimeSpan.FromTicks(v))))
                .AddStaticMethod("Parse", new Func<string, ScriptObject>(s => Create(TimeSpan.Parse(s, CultureInfo.InvariantCulture))))
                .AddStaticMethod("TryParse", new List<FnParameter> { new FnParameter("value", BasicTypes.Str) }, args =>
                {
                    string s = ScriptStr.AsCSharp(args[0].TryObject);
                    return TimeSpan.TryParse(s, CultureInfo.InvariantCulture, out var ts) ? new ScriptValue(Create(ts)) : ScriptValue.Null;
                });

            // Operators
            this.AddOperator(OPEARTOR_POSITIVE, args => args[0])
                .AddOperator(OPEARTOR_NEGATIVE, args => new ScriptValue(Create(-AsCSharp(args[0].TryObject))))
                .AddOperator("+", new List<FnParameter> { new FnParameter("other", this) },
                    args => new ScriptValue(Create(AsCSharp(args[0].TryObject) + AsCSharp(args[1].TryObject))))
                .AddOperator("-", new List<FnParameter> { new FnParameter("other", this) },
                    args => new ScriptValue(Create(AsCSharp(args[0].TryObject) - AsCSharp(args[1].TryObject))))
                .AddOperator("==", args =>
                {
                    var o2 = args[1].TryObject;
                    return new ScriptValue(o2 != null && o2.IsTypeOrSubOf(this) && AsCSharp(args[0].TryObject) == AsCSharp(o2));
                }, "other")
                .AddOperator("!=", args =>
                {
                    var o2 = args[1].TryObject;
                    return new ScriptValue(!(o2 != null && o2.IsTypeOrSubOf(this) && AsCSharp(args[0].TryObject) == AsCSharp(o2)));
                }, "other")
                .AddOperator("<", new List<FnParameter> { new FnParameter("other", this) },
                    args => new ScriptValue(AsCSharp(args[0].TryObject) < AsCSharp(args[1].TryObject)))
                .AddOperator("<=", new List<FnParameter> { new FnParameter("other", this) },
                    args => new ScriptValue(AsCSharp(args[0].TryObject) <= AsCSharp(args[1].TryObject)))
                .AddOperator(">", new List<FnParameter> { new FnParameter("other", this) },
                    args => new ScriptValue(AsCSharp(args[0].TryObject) > AsCSharp(args[1].TryObject)))
                .AddOperator(">=", new List<FnParameter> { new FnParameter("other", this) },
                    args => new ScriptValue(AsCSharp(args[0].TryObject) >= AsCSharp(args[1].TryObject)));
        }

        public override ScriptObject Create() => new ScriptObject(this, TimeSpan.Zero);
        public ScriptObject Create(TimeSpan value) => new ScriptObject(this, value);

        public static TimeSpan AsCSharp(ScriptObject obj) => (TimeSpan)obj.BuildInObject;
    }
}
