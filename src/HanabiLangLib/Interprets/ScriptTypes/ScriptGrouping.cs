using System.Collections.Generic;
using System.Linq;

namespace HanabiLangLib.Interprets.ScriptTypes
{
    public class ScriptGrouping : ScriptClass
    {
        public ScriptGrouping() :
            base("Grouping", new List<ScriptClass> { BasicTypes.Iterable }, isStatic: false)
        {
            AddVariable("Key", args =>
            {
                ScriptObject _this = args[0].TryObject;
                return AsCSharp(_this).Key;
            }, null, false, null);

            AddVariable(GET_ITERABLE, args =>
            {
                ScriptObject _this = args[0].TryObject;
                return new ScriptValue(BasicTypes.Iterable.Create(AsCSharp(_this)));
            }, null, false, null);

            this.AddFunction(TO_STR, new List<FnParameter>()
            {
                new FnParameter("this")
            }, args =>
            {
                ScriptObject _this = args[0].TryObject;
                var grp = AsCSharp(_this);
                return new ScriptValue(BasicTypes.Str.Create($"<Grouping Key={grp.Key}>"));
            });
        }

        public ScriptObject Create(IGrouping<ScriptValue, ScriptValue> grouping) => new ScriptObject(this, grouping);

        public static IGrouping<ScriptValue, ScriptValue> AsCSharp(ScriptObject _this)
        {
            return (IGrouping<ScriptValue, ScriptValue>)_this.BuildInObject;
        }
    }
}
