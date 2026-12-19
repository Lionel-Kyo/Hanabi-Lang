using HanabiLangLib.Interprets.Json5Converter;
using System.Collections.Generic;

namespace HanabiLangLib.Interprets.ScriptTypes
{
    public class ScriptJson5 : ScriptClass
    {
        public ScriptJson5() : base("Json5", true)
        {
            this.AddStaticMethod("Deserialize", new List<FnParameter>
            {
                new FnParameter("input", BasicTypes.Str),
                new FnParameter("type", new HashSet<ScriptClass> { BasicTypes.TypeClass, BasicTypes.Null }, new ScriptValue())
            }, args =>
            {
                var input = ScriptStr.AsCSharp(args[0].TryObject);
                var targetType = args[1].IsNull ? null : (ScriptClass)args[1].TryObject.BuildInObject;
                var lexer = new Json5Lexer(input);
                var tokens = lexer.Tokenize();
                var parser = new Json5Parser(tokens, targetType);
                return parser.Parse();
            })
            .AddStaticMethod("Serialize", new List<FnParameter>
            {
                new FnParameter("input"),
                new FnParameter("indent", new HashSet<ScriptClass> { BasicTypes.Str, BasicTypes.Null }, new ScriptValue()),
                new FnParameter("checkCircularRef", BasicTypes.Bool, new ScriptValue(true)),
                new FnParameter("quoteAllKeys", BasicTypes.Bool, new ScriptValue(true)),
                new FnParameter("useSingleQuote", BasicTypes.Bool, new ScriptValue(false)),
                new FnParameter("nanAsNull", BasicTypes.Bool, new ScriptValue(false)),
                new FnParameter("infinityAsNull", BasicTypes.Bool, new ScriptValue(false)),
                new FnParameter("trailingComma", BasicTypes.Bool, new ScriptValue(false)),
                new FnParameter("allowScientific", BasicTypes.Bool, new ScriptValue(false)),
                new FnParameter("allowJson5EscapeSequences", BasicTypes.Bool, new ScriptValue(false)),
                new FnParameter("ensureAscii", BasicTypes.Bool, new ScriptValue(false))
            }, args =>
            {
                var serializer = new Json5Serializer(
                    args[1].IsNull ? null : ScriptStr.AsCSharp(args[1].TryObject),
                    ScriptBool.AsCSharp(args[2].TryObject),
                    ScriptBool.AsCSharp(args[3].TryObject),
                    ScriptBool.AsCSharp(args[4].TryObject),
                    ScriptBool.AsCSharp(args[5].TryObject),
                    ScriptBool.AsCSharp(args[6].TryObject),
                    ScriptBool.AsCSharp(args[7].TryObject),
                    ScriptBool.AsCSharp(args[8].TryObject),
                    ScriptBool.AsCSharp(args[9].TryObject),
                    ScriptBool.AsCSharp(args[10].TryObject)
                );
                return new ScriptValue(serializer.Serialize(args[0]));
            });
        }
    }
}
