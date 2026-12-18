using System;

namespace HanabiLangLib.Interprets.ScriptTypes
{
    public class ScriptCatchedExpression : ScriptClass
    {
        public ScriptCatchedExpression() :
            base("CatchedExpression", isStatic: false)
        {
            this.AddProperty("Result", o => AsCSharp(o).Item1 ?? ScriptValue.Null)
                .AddProperty("Error", o =>
                {
                    Exception exception = AsCSharp(o).Item2;
                    return exception == null ? ScriptValue.Null : new ScriptValue(BasicTypes.CreateExceptionObject(exception));
                })
                .AddMethod(TO_STR, _ => new ScriptValue(BasicTypes.Str.Create("<object: CatchedExpression>")));
        }

        public override ScriptObject Create() => new ScriptObject(this, new Tuple<ScriptValue, Exception>(null, null));
        public ScriptObject Create(ScriptValue result, Exception exception) => new ScriptObject(this, Tuple.Create(result, exception));

        public static Tuple<ScriptValue, Exception> AsCSharp(ScriptObject _this)
        {
            return (Tuple<ScriptValue, Exception>)_this.BuildInObject;
        }
    }
}
