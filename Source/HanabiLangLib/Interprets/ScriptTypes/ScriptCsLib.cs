using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;

namespace HanabiLangLib.Interprets.ScriptTypes
{
    public class ScriptCsLib : ScriptClass
    {
        private static ScriptClass TypeToScriptClass(Type csType)
        {
            return ImportedItems.Types.GetOrAdd(csType, t => BuildInClasses.CSharpClassToScriptClass(t, t.Name));
        }

        private static ScriptClass AssemblyToScriptClass(Assembly csAssembly)
        {
            return ImportedItems.Assemblies.GetOrAdd(csAssembly, asm =>
            {
                string[] splitedManifestModuleName = asm.ManifestModule.Name.Split('.');
                string moduleName = splitedManifestModuleName.Length >= 2
                    ? splitedManifestModuleName[splitedManifestModuleName.Length - 2]
                    : asm.GetName().Name;
                var scriptClass = new ScriptClass(moduleName, null, null, null, true, AccessibilityLevel.Public);
                foreach (Type csType in asm.GetExportedTypes())
                {
                    try
                    {
                        var subScriptClass = TypeToScriptClass(csType);
                        scriptClass.Scope.Variables[subScriptClass.Name] = new ScriptVariable(subScriptClass.Name, subScriptClass);
                    }
                    catch { }
                }
                return scriptClass;
            });
        }

        private static object ResolveTypeOrAssembly(bool isFromAssemblyName, string text)
        {
            string baseLoc = isFromAssemblyName ? typeof(Random).Assembly.Location : text;
            string directory = Path.GetDirectoryName(baseLoc);
            if (string.IsNullOrEmpty(directory) || !Directory.Exists(directory))
                return null;

            string typeName = isFromAssemblyName ? text : Path.GetFileNameWithoutExtension(text);
            string[] dlls = Directory.GetFiles(directory, "*.dll", SearchOption.TopDirectoryOnly);
            string[] splitedTypeName = typeName.Split('.');
            for (int i = 0; i < splitedTypeName.Length; i++)
            {
                string tempDllName = Path.Combine(directory, string.Join(".", splitedTypeName.Take(splitedTypeName.Length - i)) + ".dll");
                int index = Array.FindIndex(dlls, f => f.EndsWith(tempDllName, StringComparison.OrdinalIgnoreCase));
                if (index >= 0)
                {
                    try
                    {
                        Assembly assembly = Assembly.LoadFrom(dlls[index]);
                        return (object)assembly.GetType(typeName) ?? assembly;
                    }
                    catch { }
                }
            }
            return null;
        }

        public static ScriptClass Import(string pathOrTypeName)
        {
            if (string.IsNullOrEmpty(pathOrTypeName))
                throw new ArgumentException("Library path or type name cannot be empty");

            if (File.Exists(pathOrTypeName))
            {
                string fullPath = Path.GetFullPath(pathOrTypeName);
                Assembly asm = Assembly.LoadFrom(fullPath);
                return AssemblyToScriptClass(asm);
            }

            Type directType = Type.GetType(pathOrTypeName);
            if (directType == null)
            {
                foreach (var asm in AppDomain.CurrentDomain.GetAssemblies())
                {
                    directType = asm.GetType(pathOrTypeName);
                    if (directType != null) break;
                }
            }
            if (directType != null)
                return TypeToScriptClass(directType);

            object resolved = ResolveTypeOrAssembly(true, pathOrTypeName);
            if (resolved is Type t)
                return TypeToScriptClass(t);
            if (resolved is Assembly a)
                return AssemblyToScriptClass(a);

            throw new FileNotFoundException($"Failed to load C# library or type: {pathOrTypeName}");
        }

        public ScriptCsLib() : base("CsLib", isStatic: true)
        {
            this.AddStaticMethod("Import", new List<FnParameter> { new FnParameter("pathOrTypeName", BasicTypes.Str) }, args =>
            {
                return new ScriptValue(Import(ScriptStr.AsCSharp(args[0].TryObject)));
            })
            .AddStaticMethod("LoadType", new List<FnParameter> { new FnParameter("typeName", BasicTypes.Str) }, args =>
            {
                string typeName = ScriptStr.AsCSharp(args[0].TryObject);
                Type t = Type.GetType(typeName);
                if (t == null)
                {
                    object resolved = ResolveTypeOrAssembly(true, typeName);
                    t = resolved as Type;
                }
                if (t == null)
                    throw new KeyNotFoundException($"C# type '{typeName}' not found");
                return new ScriptValue(TypeToScriptClass(t));
            })
            .AddStaticMethod("LoadAssembly", new List<FnParameter> { new FnParameter("pathOrName", BasicTypes.Str) }, args =>
            {
                string pathOrName = ScriptStr.AsCSharp(args[0].TryObject);
                Assembly asm = File.Exists(pathOrName)
                    ? Assembly.LoadFrom(Path.GetFullPath(pathOrName))
                    : Assembly.Load(pathOrName);
                return new ScriptValue(AssemblyToScriptClass(asm));
            });
        }
    }
}
