using System;
using System.Collections.Concurrent;
using System.Reflection;
using HanabiLangLib.Interprets.ScriptTypes;

namespace HanabiLangLib.Interprets
{
    public static class ImportedItems
    {
        public static ConcurrentDictionary<string, Tuple<DateTime, Interpreter>> Files = new ConcurrentDictionary<string, Tuple<DateTime, Interpreter>>();
        public static ConcurrentDictionary<Type, ScriptClass> Types = new ConcurrentDictionary<Type, ScriptClass>();
        public static ConcurrentDictionary<Assembly, ScriptClass> Assemblies = new ConcurrentDictionary<Assembly, ScriptClass>();
    }
}
