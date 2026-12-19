using System;
using System.Collections.Generic;
using static HanabiLangLib.Interprets.ScriptTypes.ScriptRange;

namespace HanabiLangLib.Interprets.ScriptTypes
{
    public class ScriptRange : ScriptClass
    {
        public ScriptRange() :
            base("Range", new List<ScriptClass> { BasicTypes.Iterable }, isStatic: false)
        {
            this.AddConstructor(new List<FnParameter> { new FnParameter("end", BasicTypes.Int) }, args =>
            {
                args[0].TryObject.BuildInObject = new Range(0, ScriptInt.AsCSharp(args[1].TryObject), 1);
                return ScriptValue.Null;
            })
            .AddConstructor(new List<FnParameter> { new FnParameter("start", BasicTypes.Int), new FnParameter("end", BasicTypes.Int) }, args =>
            {
                long start = ScriptInt.AsCSharp(args[1].TryObject);
                long end = ScriptInt.AsCSharp(args[2].TryObject);
                long step = start > end ? -1 : 1;
                args[0].TryObject.BuildInObject = new Range(start, end, step);
                return ScriptValue.Null;
            })
            .AddConstructor(new List<FnParameter> { new FnParameter("start", BasicTypes.Int), new FnParameter("end", BasicTypes.Int), new FnParameter("step", BasicTypes.Int) }, args =>
            {
                long start = ScriptInt.AsCSharp(args[1].TryObject);
                long end = ScriptInt.AsCSharp(args[2].TryObject);
                long step = ScriptInt.AsCSharp(args[3].TryObject);
                if (step == 0)
                    throw new ArgumentException("step cannot be zero.");
                args[0].TryObject.BuildInObject = new Range(start, end, step);
                return ScriptValue.Null;
            });

            this.AddProperty("Start", o => new ScriptValue(AsCSharp(o).Start))
                .AddProperty("End", o => new ScriptValue(AsCSharp(o).End))
                .AddProperty("Step", o => new ScriptValue(AsCSharp(o).Step))
                .AddProperty("Length", o => new ScriptValue(AsCSharp(o).GetLength()))
                .AddProperty(GET_ITERABLE, o =>
                {
                    var range = AsCSharp(o);
                    return new ScriptValue(BasicTypes.Iterable.Create(RangeIterable(range.Start, range.End, range.Step)));
                });

            this.AddMethod(GET_INDEXER, new List<FnParameter> { new FnParameter("indexes", BasicTypes.List) }, args =>
            {
                Range range = AsCSharp(args[0].TryObject);
                List<ScriptValue> indexes = ScriptList.AsCSharp(args[1].TryObject);
                if (indexes.Count > 1)
                    throw new ArgumentException("Only 1 indexer is allowed for range");

                var indexObj = indexes[0].TryObject;
                if (indexObj?.ClassType == BasicTypes.Slice)
                {
                    var slice = ScriptSlice.AsCSharp(indexObj);
                    return new ScriptValue(BasicTypes.Range.Create(Slice(range, slice.Start, slice.End, slice.Step)));
                }
                if (indexObj?.ClassType != BasicTypes.Int)
                    throw new ArgumentException("Only int/slice is allowed for range indexer");

                return new ScriptValue(Index(range, ScriptInt.AsCSharp(indexObj)));
            })
            .AddMethod("Contains", new List<FnParameter> { new FnParameter("value", BasicTypes.Int) }, args =>
            {
                var r = AsCSharp(args[0].TryObject);
                long v = ScriptInt.AsCSharp(args[1].TryObject);
                if (r.Step > 0)
                    return new ScriptValue(v >= r.Start && v < r.End && ((v - r.Start) % r.Step == 0));
                if (r.Step < 0)
                    return new ScriptValue(v <= r.Start && v > r.End && ((r.Start - v) % (-r.Step) == 0));
                return new ScriptValue(false);
            })
            .AddMethod(TO_STR, args =>
            {
                var range = AsCSharp(args[0].TryObject);
                return new ScriptValue(BasicTypes.Str.Create($"range({range.Start}, {range.End}, {range.Step})"));
            });

            this.AddOperator("==", args => new ScriptValue(OperatorEquals(args[0], args[1])), "other")
                .AddOperator("!=", args => new ScriptValue(!OperatorEquals(args[0], args[1])), "other");
        }

        private static bool OperatorEquals(ScriptValue value1, ScriptValue value2)
        {
            ScriptObject _this = value1.TryObject;
            ScriptObject _other = value2.TryObject;
            if (_other != null && _other.IsTypeOrSubOf(BasicTypes.Range))
            {
                if (object.ReferenceEquals(_this, _other))
                    return true;
                var a = AsCSharp(_this);
                var b = AsCSharp(_other);
                return a.Start == b.Start && a.End == b.End && a.Step == b.Step;
            }
            return false;
        }

        public override ScriptObject Create() => new ScriptObject(this, new Range(0, 0, 0));
        public ScriptObject Create(Range range) => new ScriptObject(this, range);

        private static IEnumerable<ScriptValue> RangeIterable(long start, long end, long step)
        {
            long x = start;
            while (true)
            {
                if ((step < 0 && x <= end) || (step > 0 && x >= end))
                    break;
                yield return new ScriptValue(x);
                x += step;
            }
        }

        public static long GetModuloIndex(long index, long length)
        {
            if (index >= length || (index < 0 && index < (length * -1)))
                throw new IndexOutOfRangeException();

            return ScriptInt.Modulo(index, length);
        }

        private static long Index(Range range, long index)
        {
            return range.Start + range.Step * GetModuloIndex(index, range.GetLength());
        }

        private static Range Slice(Range range, long? start, long? end, long? step)
        {
            long length = range.GetLength();
            var adjusted = ScriptSlice.Slice.FillNullValues(length, start, end, step);
            long newStart = (range.Step == 1) ? (range.Start + adjusted.Start.Value) : (range.Start + (adjusted.Start.Value * range.Step));
            long newStop = (range.Step == 1) ? (range.Start + adjusted.End.Value) : (range.Start + (adjusted.End.Value * range.Step));
            long newStep = range.Step * adjusted.Step.Value;
            return new Range(newStart, newStop, newStep);
        }

        public static Range AsCSharp(ScriptObject _this) => (Range)_this.BuildInObject;

        public class Range
        {
            public long Start;
            public long End;
            public long Step;

            public Range(long start, long end, long step)
            {
                this.Start = start;
                this.End = end;
                this.Step = step;
            }

            public long GetLength()
            {
                if (this.Step > 0 && this.Start < this.End)
                    return 1 + (this.End - 1 - this.Start) / this.Step;
                else if (this.Step < 0 && this.Start > this.End)
                    return 1 + (this.Start - 1 - this.End) / (-this.Step);
                else
                    return 0;
            }
        }
    }
}
