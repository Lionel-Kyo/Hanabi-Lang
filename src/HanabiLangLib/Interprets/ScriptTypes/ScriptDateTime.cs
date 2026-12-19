using System;
using System.Collections.Generic;
using System.Globalization;

namespace HanabiLangLib.Interprets.ScriptTypes
{
    public class ScriptDateTime : ScriptClass
    {
        private static double ToDouble(ScriptObject obj)
        {
            if (obj.ClassType == BasicTypes.Int)
                return ScriptInt.AsCSharp(obj);
            return ScriptFloat.AsCSharp(obj);
        }

        public ScriptDateTime() :
            base("DateTime", isStatic: false)
        {
            // Constructors
            this.AddConstructor(args =>
            {
                args[0].TryObject.BuildInObject = DateTime.Now;
                return ScriptValue.Null;
            });

            this.AddConstructor(new List<FnParameter>
            {
                new FnParameter("this"),
                new FnParameter("year", BasicTypes.Int),
                new FnParameter("month", BasicTypes.Int),
                new FnParameter("day", BasicTypes.Int),
                new FnParameter("hour", BasicTypes.Int, new ScriptValue(0)),
                new FnParameter("minute", BasicTypes.Int, new ScriptValue(0)),
                new FnParameter("second", BasicTypes.Int, new ScriptValue(0)),
                new FnParameter("millisecond", BasicTypes.Int, new ScriptValue(0))
            }, args =>
            {
                int year = ScriptInt.ValidateToInt32(ScriptInt.AsCSharp(args[1].TryObject));
                int month = ScriptInt.ValidateToInt32(ScriptInt.AsCSharp(args[2].TryObject));
                int day = ScriptInt.ValidateToInt32(ScriptInt.AsCSharp(args[3].TryObject));
                int hour = ScriptInt.ValidateToInt32(ScriptInt.AsCSharp(args[4].TryObject));
                int minute = ScriptInt.ValidateToInt32(ScriptInt.AsCSharp(args[5].TryObject));
                int second = ScriptInt.ValidateToInt32(ScriptInt.AsCSharp(args[6].TryObject));
                int ms = ScriptInt.ValidateToInt32(ScriptInt.AsCSharp(args[7].TryObject));
                args[0].TryObject.BuildInObject = new DateTime(year, month, day, hour, minute, second, ms);
                return ScriptValue.Null;
            });

            // Static Properties
            this.AddStaticProperty("Now", () => new ScriptValue(Create(DateTime.Now)))
                .AddStaticProperty("UtcNow", () => new ScriptValue(Create(DateTime.UtcNow)))
                .AddStaticProperty("Today", () => new ScriptValue(Create(DateTime.Today)))
                .AddStaticProperty("MinValue", () => new ScriptValue(Create(DateTime.MinValue)))
                .AddStaticProperty("MaxValue", () => new ScriptValue(Create(DateTime.MaxValue)));

            // Instance Properties
            this.AddProperty("Year", o => new ScriptValue(AsCSharp(o).Year))
                .AddProperty("Month", o => new ScriptValue(AsCSharp(o).Month))
                .AddProperty("Day", o => new ScriptValue(AsCSharp(o).Day))
                .AddProperty("Hour", o => new ScriptValue(AsCSharp(o).Hour))
                .AddProperty("Minute", o => new ScriptValue(AsCSharp(o).Minute))
                .AddProperty("Second", o => new ScriptValue(AsCSharp(o).Second))
                .AddProperty("Millisecond", o => new ScriptValue(AsCSharp(o).Millisecond))
                .AddProperty("Ticks", o => new ScriptValue(AsCSharp(o).Ticks))
                .AddProperty("DayOfWeek", o => new ScriptValue(AsCSharp(o).DayOfWeek.ToString()))
                .AddProperty("DayOfYear", o => new ScriptValue(AsCSharp(o).DayOfYear))
                .AddProperty("Date", o => new ScriptValue(Create(AsCSharp(o).Date)))
                .AddProperty("TimeOfDay", o => new ScriptValue(BasicTypes.TimeSpan.Create(AsCSharp(o).TimeOfDay)));

            // Instance Methods
            var numTypes = new HashSet<ScriptClass> { BasicTypes.Int, BasicTypes.Float };
            this.AddMethod("AddDays", new List<FnParameter> { new FnParameter("days", numTypes) },
                    args => new ScriptValue(Create(AsCSharp(args[0].TryObject).AddDays(ToDouble(args[1].TryObject)))))
                .AddMethod("AddMonths", new List<FnParameter> { new FnParameter("months", BasicTypes.Int) },
                    args => new ScriptValue(Create(AsCSharp(args[0].TryObject).AddMonths(ScriptInt.ValidateToInt32(ScriptInt.AsCSharp(args[1].TryObject))))))
                .AddMethod("AddYears", new List<FnParameter> { new FnParameter("years", BasicTypes.Int) },
                    args => new ScriptValue(Create(AsCSharp(args[0].TryObject).AddYears(ScriptInt.ValidateToInt32(ScriptInt.AsCSharp(args[1].TryObject))))))
                .AddMethod("AddHours", new List<FnParameter> { new FnParameter("hours", numTypes) },
                    args => new ScriptValue(Create(AsCSharp(args[0].TryObject).AddHours(ToDouble(args[1].TryObject)))))
                .AddMethod("AddMinutes", new List<FnParameter> { new FnParameter("minutes", numTypes) },
                    args => new ScriptValue(Create(AsCSharp(args[0].TryObject).AddMinutes(ToDouble(args[1].TryObject)))))
                .AddMethod("AddSeconds", new List<FnParameter> { new FnParameter("seconds", numTypes) },
                    args => new ScriptValue(Create(AsCSharp(args[0].TryObject).AddSeconds(ToDouble(args[1].TryObject)))))
                .AddMethod("AddMilliseconds", new List<FnParameter> { new FnParameter("milliseconds", numTypes) },
                    args => new ScriptValue(Create(AsCSharp(args[0].TryObject).AddMilliseconds(ToDouble(args[1].TryObject)))))
                .AddMethod("AddTicks", new List<FnParameter> { new FnParameter("ticks", BasicTypes.Int) },
                    args => new ScriptValue(Create(AsCSharp(args[0].TryObject).AddTicks(ScriptInt.AsCSharp(args[1].TryObject)))))
                .AddMethod("Add", new List<FnParameter> { new FnParameter("value", BasicTypes.TimeSpan) },
                    args => new ScriptValue(Create(AsCSharp(args[0].TryObject).Add(ScriptTimeSpan.AsCSharp(args[1].TryObject)))))
                .AddMethod("Subtract", new List<FnParameter> { new FnParameter("value", BasicTypes.TimeSpan) },
                    args => new ScriptValue(Create(AsCSharp(args[0].TryObject).Subtract(ScriptTimeSpan.AsCSharp(args[1].TryObject)))))
                .AddMethod("Subtract", new List<FnParameter> { new FnParameter("value", this) },
                    args => new ScriptValue(BasicTypes.TimeSpan.Create(AsCSharp(args[0].TryObject).Subtract(AsCSharp(args[1].TryObject)))))
                .AddMethod("CompareTo", new List<FnParameter> { new FnParameter("value", this) },
                    args => new ScriptValue(AsCSharp(args[0].TryObject).CompareTo(AsCSharp(args[1].TryObject))))
                .AddMethod("ToLocalTime", args => new ScriptValue(Create(AsCSharp(args[0].TryObject).ToLocalTime())))
                .AddMethod("ToUniversalTime", args => new ScriptValue(Create(AsCSharp(args[0].TryObject).ToUniversalTime())))
                .AddMethod(TO_STR, new List<FnParameter> { new FnParameter("format", BasicTypes.Str, new ScriptValue("yyyy-MM-dd HH:mm:ss")) }, args =>
                {
                    var dt = AsCSharp(args[0].TryObject);
                    string fmt = ScriptStr.AsCSharp(args[1].TryObject);
                    return new ScriptValue(dt.ToString(fmt, CultureInfo.InvariantCulture));
                });

            // Static Methods
            this.AddStaticMethod("Parse", new Func<string, ScriptObject>(s => Create(DateTime.Parse(s, CultureInfo.InvariantCulture))))
                .AddStaticMethod("TryParse", new List<FnParameter> { new FnParameter("value", BasicTypes.Str) }, args =>
                {
                    string str = ScriptStr.AsCSharp(args[0].TryObject);
                    return DateTime.TryParse(str, CultureInfo.InvariantCulture, DateTimeStyles.None, out var dt)
                        ? new ScriptValue(Create(dt))
                        : ScriptValue.Null;
                })
                .AddStaticMethod("FromTicks", new Func<long, ScriptObject>(ticks => Create(new DateTime(ticks))))
                .AddStaticMethod("DaysInMonth", new Func<int, int, int>((y, m) => DateTime.DaysInMonth(y, m)))
                .AddStaticMethod("IsLeapYear", new Func<int, bool>(y => DateTime.IsLeapYear(y)));

            // Operators
            this.AddOperator("+", new List<FnParameter> { new FnParameter("span", BasicTypes.TimeSpan) },
                    args => new ScriptValue(Create(AsCSharp(args[0].TryObject) + ScriptTimeSpan.AsCSharp(args[1].TryObject))))
                .AddOperator("-", new List<FnParameter> { new FnParameter("span", BasicTypes.TimeSpan) },
                    args => new ScriptValue(Create(AsCSharp(args[0].TryObject) - ScriptTimeSpan.AsCSharp(args[1].TryObject))))
                .AddOperator("-", new List<FnParameter> { new FnParameter("other", this) },
                    args => new ScriptValue(BasicTypes.TimeSpan.Create(AsCSharp(args[0].TryObject) - AsCSharp(args[1].TryObject))))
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

        public override ScriptObject Create() => new ScriptObject(this, DateTime.MinValue);
        public ScriptObject Create(DateTime value) => new ScriptObject(this, value);

        public static DateTime AsCSharp(ScriptObject obj) => (DateTime)obj.BuildInObject;
    }
}
