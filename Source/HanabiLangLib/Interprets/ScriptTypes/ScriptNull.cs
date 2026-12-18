namespace HanabiLangLib.Interprets.ScriptTypes
{
    public class ScriptNull : ScriptClass
    {
        public ScriptNull() :
            base("null", isStatic: false)
        {
            this.AddOperator("==", args =>
            {
                ScriptObject _other = args[1].TryObject;
                return new ScriptValue(_other != null && _other.IsTypeOrSubOf(BasicTypes.Null));
            }, "other")
            .AddOperator("!=", args =>
            {
                ScriptObject _other = args[1].TryObject;
                return new ScriptValue(!(_other != null && _other.IsTypeOrSubOf(BasicTypes.Null)));
            }, "other")
            .AddMethod(TO_STR, _ => new ScriptValue(BasicTypes.Str.Create("null")));
        }
    }
}
