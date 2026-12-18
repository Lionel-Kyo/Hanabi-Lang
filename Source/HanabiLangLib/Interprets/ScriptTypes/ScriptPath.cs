using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace HanabiLangLib.Interprets.ScriptTypes
{
    public class ScriptPath : ScriptClass
    {
        public ScriptPath() : base("Path", isStatic: true)
        {
            this.AddStaticProperty("ScriptPath", () =>
            {
                string p = Interpreter.CurrentScriptPath;
                return string.IsNullOrEmpty(p) ? ScriptValue.Null : new ScriptValue(p);
            })
            .AddStaticProperty("ScriptDirectory", () =>
            {
                string p = Interpreter.CurrentScriptPath;
                if (string.IsNullOrEmpty(p))
                    return new ScriptValue(Directory.GetCurrentDirectory());
                return new ScriptValue(Path.GetDirectoryName(p) ?? "");
            })
            .AddStaticProperty("CurrentDirectory", () => new ScriptValue(Directory.GetCurrentDirectory()))
            .AddStaticProperty("DirectorySeparatorChar", () => new ScriptValue(Path.DirectorySeparatorChar.ToString()));

            this.AddStaticMethod("Combine", new List<FnParameter>
            {
                new FnParameter("paths", BasicTypes.Str, null, multipleArguments: true)
            }, args =>
            {
                var list = ScriptList.AsCSharp(args[0].TryObject).Select(x => ScriptStr.AsCSharp(x.TryObject)).ToArray();
                return new ScriptValue(Path.Combine(list));
            })
            .AddStaticMethod("GetFileName", new Func<string, string>(Path.GetFileName))
            .AddStaticMethod("GetFileNameWithoutExtension", new Func<string, string>(Path.GetFileNameWithoutExtension))
            .AddStaticMethod("GetExtension", new Func<string, string>(Path.GetExtension))
            .AddStaticMethod("GetDirectoryName", new Func<string, string>(Path.GetDirectoryName))
            .AddStaticMethod("GetFullPath", new Func<string, string>(Path.GetFullPath))
            .AddStaticMethod("ChangeExtension", new Func<string, string, string>(Path.ChangeExtension))
            .AddStaticMethod("HasExtension", new Func<string, bool>(Path.HasExtension))
            .AddStaticMethod("IsPathRooted", new Func<string, bool>(Path.IsPathRooted));
        }
    }
}
