namespace HanabiLangLib.Interprets.ScriptTypes
{
    public class ScriptObjectClass : ScriptClass
    {
        public ScriptObjectClass() :
            base("object", isStatic: false)
        {
            this.AddOperator("==", args => new ScriptValue(object.ReferenceEquals(args[0].Value, args[1].Value)), "other")
                .AddMethod(TO_STR, args =>
                {
                    ScriptObject _this = args[0].TryObject;
                    return new ScriptValue($"<object: {_this.ClassType.Name}>");
                });
        }
    }
}
