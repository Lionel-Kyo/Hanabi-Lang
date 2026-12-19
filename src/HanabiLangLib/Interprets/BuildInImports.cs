using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Threading.Tasks;
using HanabiLangLib.Interprets.ScriptTypes;

namespace HanabiLangLib.Interprets
{
    public static class BuildInImports
    {
        public static Dictionary<string, ScriptClass> Classes = new Dictionary<string, ScriptClass>();

        static BuildInImports()
        {
            Classes["Function"] = BasicTypes.FunctionClass;
            Classes["Type"] = BasicTypes.TypeClass;
            Classes["decimal"] = BasicTypes.Decimal;
            Classes["Iterable"] = BasicTypes.Iterable;
            Classes["FnEvent"] = BasicTypes.FnEvent;
            Classes["Json5"] = BasicTypes.Json5;
            Classes["TimeSpan"] = BasicTypes.TimeSpan;
            Classes["DateTime"] = BasicTypes.DateTime;
            Classes["Task"] = BasicTypes.Task;
            Classes["File"] = BasicTypes.File;
            Classes["Path"] = BasicTypes.Path;
            Classes["Math"] = BasicTypes.Math;
            Classes["Thread"] = BasicTypes.Thread;
            Classes["CsLib"] = BasicTypes.CsLib;
            Classes["Directory"] = BasicTypes.Directory;
            Classes["Stopwatch"] = BasicTypes.Stopwatch;
        }
    }
}
