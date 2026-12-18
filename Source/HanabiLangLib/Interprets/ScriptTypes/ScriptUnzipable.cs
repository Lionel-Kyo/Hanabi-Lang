using System.Collections.Generic;

namespace HanabiLangLib.Interprets.ScriptTypes
{
    public class ScriptUnzipable : ScriptClass
    {
        public ScriptUnzipable() :
            base("Unzipable", new List<ScriptClass> { BasicTypes.Iterable }, isStatic: false)
        {
            this.AddConstructor(args =>
            {
                ScriptObject _this = args[0].TryObject;
                if (!ScriptIterable.TryGetIterable(args[1].TryObject, out var iter))
                    throw new Exceptions.ScriptTypeMismatchException("Create Unzipable failed, variable is not iterable");
                _this.BuildInObject = iter;
                return ScriptValue.Null;
            }, "value")
            .AddProperty(GET_ITERABLE, o => new ScriptValue(BasicTypes.Iterable.Create(AsCSharp(o))))
            .AddMethod(TO_STR, args => new ScriptValue($"<object: {args[0].TryObject.ClassType.Name}>"));
        }

        public override ScriptObject Create() => new ScriptObject(this, (IEnumerable<ScriptValue>)new List<ScriptValue>());
        public ScriptObject Create(IEnumerable<ScriptValue> value) => new ScriptObject(this, value);

        public static IEnumerable<ScriptValue> AsCSharp(ScriptObject _this)
        {
            return (IEnumerable<ScriptValue>)_this.BuildInObject;
        }
    }
}
