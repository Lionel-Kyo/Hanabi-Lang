using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using HanabiLangLib.Parses;
using HanabiLangLib.Lexers;
using HanabiLangLib.Interprets.ScriptTypes;
using HanabiLangLib.Interprets.Exceptions;
using HanabiLangLib.Parses.Nodes;
using System.Threading;
using System.Xml.Linq;
using System.Reflection;
using System.Runtime.ExceptionServices;
using HanabiLangLib.Interprets.Json5Converter;

namespace HanabiLangLib.Interprets
{
    public class Interpreter
    {
        public ScriptScope PredefinedScope { get; private set; }
        public ScriptScope CurrentScope { get; private set; }
        private AbstractSyntaxTree ast { get; set; }
        public string Path { get; private set; }
        public static IEnumerable<string> Arguments { get; set; }
        [ThreadStatic]
        private static int suppressInterpretExceptionDepth;

        public Interpreter RegisterFunction(string name, BasicFns.ScriptFnType fn, params string[] paramNames)
        {
            var scriptFns = ScriptFns.Create(name, fn, paramNames);
            this.CurrentScope.Variables[name] = new ScriptVariable(name, scriptFns, AccessibilityLevel.Public);
            return this;
        }

        public Interpreter RegisterFunction(string name, Delegate fn)
        {
            var scriptFns = ScriptFns.Create(name, fn);
            this.CurrentScope.Variables[name] = new ScriptVariable(name, scriptFns, AccessibilityLevel.Public);
            return this;
        }

        public Interpreter RegisterClass(ScriptClass scriptClass)
        {
            this.CurrentScope.Variables[scriptClass.Name] = new ScriptVariable(scriptClass.Name, scriptClass);
            return this;
        }

        public Interpreter RegisterClass<T>(string name = null)
        {
            return RegisterClass(ScriptClass.CreateClass<T>(name));
        }

        public Interpreter RegisterVariable(string name, ScriptValue value, bool isConstant = false)
        {
            this.CurrentScope.Variables[name] = new ScriptVariable(name, null, value ?? ScriptValue.Null, isConstant, true, AccessibilityLevel.Public);
            return this;
        }

        public Interpreter RegisterVariable(string name, object value, bool isConstant = false)
        {
            return RegisterVariable(name, BuildInClasses.FromCsObject(value), isConstant);
        }

        /// <summary>
        /// Script Start or Import Script
        /// </summary>
        public Interpreter(AbstractSyntaxTree ast, ScriptScope existedScope, ScriptScope predefinedScope, string path, bool isMain)
        {
            this.ast = ast;
            this.PredefinedScope = predefinedScope;
            if (existedScope == null)
            {
                this.CurrentScope = new ScriptScope(null, this);
                this.Path = path.Replace("\\", "/");
                BuildInImports.Classes["Script"] = new ScriptScript(isMain, Arguments);
                // this.CurrentScope.Variables["Script"] = new ScriptVariable("Script", new ScriptScript(isMain, Arguments));
                this.CurrentScope.Variables.Add("object", new ScriptVariable(BasicTypes.ObjectClass.Name, BasicTypes.ObjectClass));
                // this.CurrentScope.Variables.Add("Type", new ScriptVariable(BasicTypes.TypeClass.Name, BasicTypes.TypeClass));
                // this.CurrentScope.Variables.Add("Function", new ScriptVariable(BasicTypes.FunctionClass.Name, BasicTypes.FunctionClass));
                this.CurrentScope.Variables.Add("str", new ScriptVariable(BasicTypes.Str.Name, BasicTypes.Str));
                this.CurrentScope.Variables.Add("int", new ScriptVariable(BasicTypes.Int.Name, BasicTypes.Int));
                this.CurrentScope.Variables.Add("float", new ScriptVariable(BasicTypes.Float.Name, BasicTypes.Float));
                // this.CurrentScope.Variables.Add("decimal", new ScriptVariable(BasicTypes.Decimal.Name, BasicTypes.Decimal));
                this.CurrentScope.Variables.Add("bool", new ScriptVariable(BasicTypes.Bool.Name, BasicTypes.Bool));
                this.CurrentScope.Variables.Add("range", new ScriptVariable(BasicTypes.Range.Name, BasicTypes.Range));
                this.CurrentScope.Variables.Add("slice", new ScriptVariable(BasicTypes.Slice.Name, BasicTypes.Slice));
                this.CurrentScope.Variables.Add("List", new ScriptVariable(BasicTypes.List.Name, BasicTypes.List));
                this.CurrentScope.Variables.Add("Dict", new ScriptVariable(BasicTypes.Dict.Name, BasicTypes.Dict));
                //this.CurrentScope.Variables.Add("Iterable", new ScriptVariable(BasicTypes.Iterable.Name, BasicTypes.Iterable));
                this.CurrentScope.Variables.Add("Exception", new ScriptVariable(BasicTypes.Exception.Name, BasicTypes.Exception));
                this.CurrentScope.Variables.Add("ArgumentException", new ScriptVariable(BasicTypes.ArgumentException.Name, BasicTypes.ArgumentException));
                this.CurrentScope.Variables.Add("ArgumentOutOfRangeException", new ScriptVariable(BasicTypes.ArgumentOutOfRangeException.Name, BasicTypes.ArgumentOutOfRangeException));
                this.CurrentScope.Variables.Add("DivideByZeroException", new ScriptVariable(BasicTypes.DivideByZeroException.Name, BasicTypes.DivideByZeroException));
                this.CurrentScope.Variables.Add("FormatException", new ScriptVariable(BasicTypes.FormatException.Name, BasicTypes.FormatException));
                this.CurrentScope.Variables.Add("IndexOutOfRangeException", new ScriptVariable(BasicTypes.IndexOutOfRangeException.Name, BasicTypes.IndexOutOfRangeException));
                this.CurrentScope.Variables.Add("InvalidOperationException", new ScriptVariable(BasicTypes.InvalidOperationException.Name, BasicTypes.InvalidOperationException));
                this.CurrentScope.Variables.Add("KeyNotFoundException", new ScriptVariable(BasicTypes.KeyNotFoundException.Name, BasicTypes.KeyNotFoundException));
                this.CurrentScope.Variables.Add("NotImplementedException", new ScriptVariable(BasicTypes.NotImplementedException.Name, BasicTypes.NotImplementedException));
                this.CurrentScope.Variables.Add("NullReferenceException", new ScriptVariable(BasicTypes.NullReferenceException.Name, BasicTypes.NullReferenceException));
                this.CurrentScope.Variables.Add("TypeException", new ScriptVariable(BasicTypes.TypeException.Name, BasicTypes.TypeException));
                this.CurrentScope.Variables.Add("RuntimeException", new ScriptVariable(BasicTypes.RuntimeException.Name, BasicTypes.RuntimeException));
                //this.CurrentScope.Variables.Add("FnEvent", new ScriptVariable(BasicTypes.FnEvent.Name, BasicTypes.FnEvent));
                //this.CurrentScope.Variables.Add("Json", new ScriptVariable(BasicTypes.Json.Name, BasicTypes.Json));
                BasicFns.AddBasicFunctions(this.CurrentScope);
            }
            else
            {
                this.CurrentScope = existedScope;
            }
        }

        public void Interpret(bool isThrowException, bool isPrintExpression)
        {
            try
            {
                if (this.PredefinedScope != null)
                {
                    foreach (var kv in this.PredefinedScope.Variables)
                    {
                        this.CurrentScope.Variables[kv.Key] = kv.Value;
                    }
                }

                foreach (var child in this.ast.Nodes)
                {
                    InterpretChild(this.CurrentScope, child, isPrintExpression);
                }
            }
            catch (Exception ex)
            {
                if (isThrowException)
                {
                    throw;
                }
                else
                {
                    Console.Error.WriteLine(ExceptionToString(ex));
                    Environment.ExitCode = ex.HResult != 0 ? ex.HResult : 1;
                }
            }
        }

        public static string ExceptionToString(Exception ex)
        {
            if (ex is InterpretException iex)
            {
                Exception inner = iex.InnerException;
                string typeName = inner is HanibiException hex
                    ? hex.ExceptionObject.ClassType.Name
                    : (inner is ScriptTypeMismatchException ? "TypeException" : (inner?.GetType().Name ?? nameof(InterpretException)));
                string reason = !string.IsNullOrEmpty(iex.Reason) ? iex.Reason : iex.Message;
                return iex.Line > 0
                    ? $"Unhandled Exception ({typeName}): {reason}\nLine: {iex.Line}"
                    : $"Unhandled Exception ({typeName}): {reason}";
            }
            if (ex is ParseException pex)
            {
                string reason = !string.IsNullOrEmpty(pex.Reason) ? pex.Reason : pex.Message;
                return pex.Line > 0
                    ? $"Syntax Error ({nameof(ParseException)}): {reason}\nLine: {pex.Line}"
                    : $"Syntax Error ({nameof(ParseException)}): {reason}";
            }
            StringBuilder result = new StringBuilder();
            for (Exception exception = ex; exception != null; exception = exception.InnerException)
            {
                if (exception is HanibiException)
                    result.AppendLine($"Unhandled Exception ({((HanibiException)exception).ExceptionObject.ClassType.Name}): {exception.Message}");
                else
                    result.AppendLine($"Unhandled Exception ({exception.GetType().Name}): {exception.Message}");
            }
            return result.ToString().TrimEnd();
        }

        /// <returns>Type/Assembly/null</returns>
        private static object LoadTypeWithAssebly(bool isFromAssemblyName, string text)
        {
            //bool isFromAssemblyName = !System.IO.Path.IsPathRooted(text);
            string directory = System.IO.Path.GetDirectoryName(isFromAssemblyName ? typeof(System.Random).Assembly.Location : text);
            string typeName = isFromAssemblyName ? text : System.IO.Path.GetFileNameWithoutExtension(text);

            string[] dlls = System.IO.Directory.GetFiles(directory, "*.dll", System.IO.SearchOption.TopDirectoryOnly);
            string[] splitedTypeName = typeName.Split('.');
            for (int i = 0; i < splitedTypeName.Length; i++)
            {
                string tempDllName = System.IO.Path.Combine(directory, string.Join(".", splitedTypeName.Take(splitedTypeName.Length - i)) + ".dll");
                int index = Array.FindIndex(dlls, f => f.EndsWith(tempDllName));
                if (index >= 0)
                {
                    try
                    {
                        Assembly assembly = Assembly.LoadFrom(dlls[index]);
                        string[] splitedManifestModuleName = assembly.ManifestModule.Name.Split('.');
                        string assemblyName = string.Join(".", splitedManifestModuleName.Take(splitedManifestModuleName.Length - 1));
                        return ((object)assembly.GetType(typeName)) ?? assembly;
                    }
                    catch { }
                }
            }
            return null;
        }

        public static void ImportFile(ScriptScope interpretScope, AstNode node)
        {
            var realNode = (ImportNode)node;

            List<string> fullPaths = new List<string>();
            if (!string.IsNullOrEmpty(interpretScope?.ParentInterpreter?.Path))
                fullPaths.Add(System.IO.Path.Combine(System.IO.Path.GetDirectoryName(interpretScope.ParentInterpreter.Path), realNode.Path));
            fullPaths.Add(realNode.Path);
            fullPaths = fullPaths.Select(x => System.IO.Path.GetFullPath(x).Replace("\\", "/")).ToList();

            int fullPathIndex = fullPaths.FindIndex(x => System.IO.File.Exists(x));

            object loadReferenceResult = fullPathIndex >= 0 ? LoadTypeWithAssebly(false, fullPaths[fullPathIndex]) : Type.GetType(realNode.Path) ?? LoadTypeWithAssebly(true, realNode.Path);
            ScriptClass scriptClass = null;
            if (loadReferenceResult != null)
            {
                if (loadReferenceResult is Type)
                {
                    Type csType = (Type)loadReferenceResult;

                    if (!ImportedItems.Types.TryGetValue(csType, out scriptClass))
                    {
                        scriptClass = BuildInClasses.CSharpClassToScriptClass(csType, csType.Name);
                        ImportedItems.Types[csType] = scriptClass;
                    }
                }
                else if (loadReferenceResult is Assembly)
                {
                    Assembly csAssembly = (Assembly)loadReferenceResult;
                    string[] splitedManifestModuleName = csAssembly.ManifestModule.Name.Split('.');

                    if (!ImportedItems.Assemblies.TryGetValue(csAssembly, out scriptClass))
                    {
                        scriptClass = new ScriptClass(splitedManifestModuleName[splitedManifestModuleName.Length - 2], null, null, null, true, AccessibilityLevel.Public);
                        Type[] csTypes = csAssembly.DefinedTypes.Where(t => t.Attributes.HasFlag(TypeAttributes.Public)).ToArray();
                        foreach (Type csType in csTypes)
                        {
                            try
                            {
                                if (!ImportedItems.Types.TryGetValue(csType, out ScriptClass subScriptClass))
                                {
                                    subScriptClass = BuildInClasses.CSharpClassToScriptClass(csType, csType.Name);
                                    ImportedItems.Types[csType] = subScriptClass;
                                }
                                scriptClass.Scope.Variables[subScriptClass.Name] = new ScriptVariable(subScriptClass.Name, subScriptClass);
                            }
                            catch { continue; }
                        }
                        ImportedItems.Assemblies[csAssembly] = scriptClass;
                    }
                }

                if (scriptClass == null)
                    throw new SystemException($"Fail to load {realNode.Path}");

                ScriptScope scriptScope = scriptClass.Scope;
                string className = realNode.AsName ?? scriptClass.Name;

                // Import as variable
                if (realNode.Imports == null)
                {
                    if (string.IsNullOrEmpty(realNode.AsName))
                        interpretScope.Variables[className] = new ScriptVariable(className, scriptClass);
                    else
                        interpretScope.Variables[realNode.AsName] = new ScriptVariable(realNode.AsName, scriptClass);
                }
                // Import all
                else if (realNode.Imports.Count <= 0)
                {
                    foreach (var kv in scriptScope.Variables)
                    {
                        if (kv.Value.Level != AccessibilityLevel.Public)
                            continue;
                        interpretScope.Variables[kv.Key] = kv.Value;
                    }
                }
                // Import some
                else
                {
                    foreach (var item in realNode.Imports)
                    {
                        string toBeImportName = item.Item1;
                        string importedName = item.Item2 ?? item.Item1;
                        if (interpretScope.TryGetValue(importedName, out _))
                            throw new SystemException($"Import failed, {importedName} exists");

                        if (scriptScope.TryGetValue(toBeImportName, out ScriptVariable scriptType))
                        {
                            if (scriptType.Level != AccessibilityLevel.Public)
                                throw new SystemException($"Import failed, {toBeImportName} is not public");
                            interpretScope.Variables[importedName] = (ScriptVariable)scriptType;
                        }
                        else
                        {
                            throw new SystemException($"{toBeImportName} is not defined in {realNode.Path}");
                        }
                    }
                }
                return;
            }

            else if (fullPathIndex >= 0)
            {
                string fullPath = fullPaths[fullPathIndex];
                string fileNameWithoutExtension = System.IO.Path.GetFileNameWithoutExtension(fullPath);
                string extension = System.IO.Path.GetExtension(realNode.Path).ToLower();

                DateTime lastWriteTimeUtc = System.IO.File.GetLastWriteTimeUtc(fullPath);
                Interpreter newInterpreter = null;
                if (!ImportedItems.Files.TryGetValue(fullPath, out Tuple<DateTime, Interpreter> scriptInfo) || lastWriteTimeUtc != scriptInfo.Item1)
                {
                    string code = System.IO.File.ReadAllText(fullPath);
                    var tokens = new NewLexer(code).Tokenize();
                    var parser = new Parser(tokens);
                    var ast = parser.Parse();
                    //Interpreter interpreter = new Interpreter(ast, fullPath, false, this.Arguments);
                    newInterpreter = new Interpreter(ast, null, interpretScope?.ParentInterpreter?.PredefinedScope, fullPath, false);
                    newInterpreter.Interpret(true, false);
                    ImportedItems.Files[fullPath] = Tuple.Create(lastWriteTimeUtc, newInterpreter);
                }
                else
                {
                    newInterpreter = scriptInfo.Item2;
                }

                // Import as variable
                if (realNode.Imports == null)
                {
                    if (string.IsNullOrEmpty(realNode.AsName))
                        interpretScope.Variables[fileNameWithoutExtension] = new ScriptVariable(
                            fileNameWithoutExtension,
                            new ScriptClass(fileNameWithoutExtension, newInterpreter.ast.Nodes,
                                newInterpreter.CurrentScope, null, true, AccessibilityLevel.Public, true)
                        );
                    else
                        interpretScope.Variables[realNode.AsName] = new ScriptVariable(
                            realNode.AsName,
                            new ScriptClass(realNode.AsName, newInterpreter.ast.Nodes,
                                newInterpreter.CurrentScope, null, true, AccessibilityLevel.Public, true)
                        );
                }
                // Import all
                else if (realNode.Imports.Count <= 0)
                {
                    foreach (var kv in newInterpreter.CurrentScope.Variables)
                    {
                        if (kv.Value.Level != AccessibilityLevel.Public)
                            continue;
                        interpretScope.Variables[kv.Key] = kv.Value;
                    }
                }
                // Import some
                else
                {
                    foreach (var item in realNode.Imports)
                    {
                        string toBeImportName = item.Item1;
                        string importedName = item.Item2 ?? item.Item1;
                        if (interpretScope.TryGetValue(importedName, out _))
                            throw new SystemException($"Import failed, {importedName} exists");

                        if (newInterpreter.CurrentScope.TryGetValue(toBeImportName, out ScriptVariable scriptType))
                        {
                            if (scriptType.Level != AccessibilityLevel.Public)
                                throw new SystemException($"Import failed, {toBeImportName} is not public");
                            interpretScope.Variables[importedName] = (ScriptVariable)scriptType;
                        }
                        else
                        {
                            throw new SystemException($"{toBeImportName} is not defined in {realNode.Path}");
                        }
                    }
                }
            }

            else if (BuildInImports.Classes.TryGetValue(realNode.Path, out var buildInClassImport))
            {
                // Import as variable
                if (realNode.Imports == null)
                {
                    if (string.IsNullOrEmpty(realNode.AsName))
                        interpretScope.Variables[buildInClassImport.Name] = new ScriptVariable(buildInClassImport.Name, buildInClassImport);
                    else
                        interpretScope.Variables[realNode.AsName] = new ScriptVariable(realNode.AsName, buildInClassImport);
                }
                // Import all
                else if (realNode.Imports.Count <= 0)
                {
                    foreach (var kv in buildInClassImport.Scope.Variables)
                    {
                        if (kv.Value.Level != AccessibilityLevel.Public)
                            continue;
                        interpretScope.Variables[kv.Key] = kv.Value;
                    }
                }
                // Import some
                else
                {
                    foreach (var item in realNode.Imports)
                    {
                        string toBeImportName = item.Item1;
                        string importedName = item.Item2 ?? item.Item1;
                        if (interpretScope.TryGetValue(importedName, out _))
                            throw new SystemException($"Import failed, {item.Item1} exists");

                        if (buildInClassImport.Scope.TryGetValue(toBeImportName, out ScriptVariable scriptType))
                        {
                            if (scriptType.Level != AccessibilityLevel.Public)
                                throw new SystemException($"Import failed, {toBeImportName} is not public");
                            interpretScope.Variables[importedName] = (ScriptVariable)scriptType;
                        }
                        else
                        {
                            throw new SystemException($"{toBeImportName} is not defined in {realNode.Path}");
                        }
                    }
                }
            }

            else
            {
                throw new SystemException($"{realNode.Path} is not a valid import.");
            }
        }

        private static bool TryGetValueAllScope(ScriptScope interpretScope, string name, out ScriptVariable result)
        {
            for (var scope = interpretScope; scope != null; scope = scope.Parent)
            {
                if (scope.TryGetValue(name, out result))
                {
                    return true;
                }
            }
            result = null;
            return false;
        }

        private static ValueReference VariableReference(VariableReferenceNode node, ScriptValue left,
            ScriptScope leftScope, AccessibilityLevel accessLevel, bool isStaticAccess)
        {
            if (leftScope.TryGetValue(node.Name, out ScriptVariable variable))
            {
                var fns = variable.Value?.TryFunction;
                if (fns != null && !(fns is ScriptBoundFns))
                {
                    if (left.IsObject)
                        return new ValueReference(new ScriptValue(new ScriptBoundFns(fns, left.TryObject, accessLevel)));

                    else if (left.IsClass)
                        return new ValueReference(new ScriptValue(new ScriptBoundFns(fns, null, accessLevel)));

                    return new ValueReference(new ScriptValue(fns));
                }

                if (accessLevel < variable.Level)
                    throw new SystemException($"Cannot access {variable.Level} {variable.Name}");

                return variable.GetValueReference(isStaticAccess ? null : (ScriptObject)left.Value, accessLevel);
            }
            else
            {
                throw new SystemException($"{left} does not contains {node.Name}");
            }
        }

        private static ValueReference VariableReference(VariableReferenceNode node, ScriptScope interpretScope)
        {
            if (node.Name.Equals("super"))
            {
                ScriptObject _object = null;
                if (!TryGetValueAllScope(interpretScope, "this", out ScriptVariable scriptVariable) || (_object = scriptVariable.Value.TryObject) == null)
                    throw new SystemException($"Unexpected super access");

                ScriptClass _superClass = FindSuperClassFromScope(interpretScope);

                if (_superClass == null)
                    throw new SystemException("Unexpected super access");

                _superClass = new ScriptBoundSuperClass(_superClass, _object);

                return new ValueReference(new ScriptValue(_superClass));
            }

            // Checking if the variable is defined in any scope above the current one
            if (TryGetValueAllScope(interpretScope, node.Name, out var ScriptVariable))
            {
                return ScriptVariable.GetValueReference(null, AccessibilityLevel.Public);
            }

            throw new SystemException($"{node.Name} is not defined");
        }

        internal static void VariableDefinition(VariableDefinitionNode node, ScriptScope scope, ScriptScope InterpretExpressionScope = null)
        {
            try
            {
            if (InterpretExpressionScope == null)
                InterpretExpressionScope = scope;

            bool isMultiDefine = node.Names.Count > 1;

            ScriptValue setValue = node.Value == null ? null : InterpretExpression(InterpretExpressionScope, node.Value).Ref;
            List<ScriptValue> setValues = null;
            int setVarCount = node.Names.Count;

            if (setValue != null && setValue.IsCatchedExpresion) 
            {
                isMultiDefine = node.Names.Count > 2;
                var catchedExpresion = ScriptCatchedExpression.AsCSharp(setValue.TryObject);

                if (node.Names.Count == 1)
                {
                    var variable = new ScriptVariable(node.Names[0], null, catchedExpresion.Item2 == null ? ScriptValue.Null : new ScriptValue(BasicTypes.CreateExceptionObject(catchedExpresion.Item2)), node.IsConstant, node.IsStatic, node.Level);
                    scope.Variables[node.Names[0]] = variable;
                    return;
                }

                if (catchedExpresion.Item2 == null)
                {
                    var _value = catchedExpresion.Item1 ?? ScriptValue.Null;
                    if (isMultiDefine)
                    {
                        if (ScriptIterable.TryGetIterable(_value.TryObject, out var _setValues))
                        {
                            if (_setValues is List<ScriptValue>)
                                setValues = (List<ScriptValue>)_setValues;
                            else
                                setValues = _setValues.ToList();

                            if (setValues.Count + 1 != node.Names.Count)
                            {
                                var ex = new SystemException($"Expect {setValues.Count + 1} variables to define, found {node.Names.Count} variable{(node.Names.Count > 1 ? "s" : "")}");
                                var variable = new ScriptVariable(node.Names[node.Names.Count - 1], null, new ScriptValue(BasicTypes.CreateExceptionObject(ex)), node.IsConstant, node.IsStatic, node.Level);
                                scope.Variables[node.Names[node.Names.Count - 1]] = variable;
                                setValues = Enumerable.Repeat(ScriptValue.Null, node.Names.Count - 1).ToList();
                            }
                            else
                            {
                                var variable = new ScriptVariable(node.Names[node.Names.Count - 1], null, ScriptValue.Null, node.IsConstant, node.IsStatic, node.Level);
                                scope.Variables[node.Names[node.Names.Count - 1]] = variable;
                            }
                            setVarCount = node.Names.Count - 1;
                        }
                        else
                        {
                            var ex = new SystemException($"{_value} is not iterable");
                            var variable = new ScriptVariable(node.Names[node.Names.Count - 1], null, new ScriptValue(BasicTypes.CreateExceptionObject(ex)), node.IsConstant, node.IsStatic, node.Level);
                            scope.Variables[node.Names[node.Names.Count - 1]] = variable;
                            setValues = Enumerable.Repeat(ScriptValue.Null, node.Names.Count - 1).ToList();
                            setVarCount = node.Names.Count - 1;
                        }
                    }
                    else
                    {
                        var variable = new ScriptVariable(node.Names[node.Names.Count - 1], null, ScriptValue.Null, node.IsConstant, node.IsStatic, node.Level);
                        scope.Variables[node.Names[node.Names.Count - 1]] = variable;
                        setValue = _value;
                        setVarCount = node.Names.Count - 1;
                    }
                }
                else
                {
                    var ex = catchedExpresion.Item2;
                    var variable = new ScriptVariable(node.Names[node.Names.Count - 1], null, new ScriptValue(BasicTypes.CreateExceptionObject(ex)), node.IsConstant, node.IsStatic, node.Level);
                    scope.Variables[node.Names[node.Names.Count - 1]] = variable;
                    if (isMultiDefine)
                        setValues = Enumerable.Repeat(ScriptValue.Null, node.Names.Count - 1).ToList();
                    else
                        setValue = ScriptValue.Null;
                    setVarCount = node.Names.Count - 1;
                }
            }


            if (isMultiDefine && setValue != null && setValues == null)
            {
                if (!ScriptIterable.TryGetIterable(setValue.TryObject, out var _setValues))
                    throw new SystemException($"{setValue} is not iterable");

                if (_setValues is List<ScriptValue>)
                    setValues = (List<ScriptValue>)_setValues;
                else
                    setValues = _setValues.ToList();

                if (setValues.Count != node.Names.Count)
                    throw new SystemException($"Expect {node.Names.Count} variables to define, found {setValues.Count} value{(setValues.Count > 1 ? "s" : "")}");
            }

            DefinedTypes dataTypes = null;
            if (node.DataType != null)
            {
                ScriptValue type = InterpretExpression(InterpretExpressionScope, node.DataType).Ref;
                if (!type.IsDefinedTypes)
                    throw new SystemException($"Unexpected error: {node.Names}");
                dataTypes = (DefinedTypes)type.Value;
            }

            for (int i = 0; i < setVarCount; i++) 
            {
                if (scope.Variables.TryGetValue(node.Names[i], out ScriptVariable existedVariable))
                {
                    if (existedVariable.IsConstant)
                        throw new SystemException($"Cannot reassigned constant variable {node.Names}");
                }

                if (setValue != null)
                {
                    if (dataTypes != null)
                    {
                        if (!setValue.IsObject)
                            throw new SystemException($"Variable ({node.Names}) cannot be assigned with {setValue}");

                        if (!dataTypes.Value.Contains(setValue.TryObject?.ClassType))
                            throw new SystemException($"Variable ({node.Names}) cannot be assigned with {setValue}");
                    }

                    var variable = new ScriptVariable(node.Names[i], dataTypes?.Value, isMultiDefine ? setValues[i] : setValue, node.IsConstant, node.IsStatic, node.Level);
                    scope.Variables[node.Names[i]] = variable;
                }
                else
                {
                    setValue = setValue ?? new ScriptValue();

                    ScriptFns getFns = null;
                    ScriptFns setFns = null;

                    if (node.GetFn != null)
                    {
                        if (node.GetFn.Body.Count == 0)
                        {
                            getFns = new ScriptFns($"get_{string.Join("_", node.Names)}");
                            if (node.GetFn.IsStatic)
                                getFns.Fns.Add(new ScriptFn(new List<FnParameter>(), null, args => setValue, node.GetFn.IsStatic, node.GetFn.Level));
                            else
                                getFns.Fns.Add(new ScriptFn(new List<FnParameter>() { new FnParameter("this") }, null, args => setValue, node.GetFn.IsStatic, node.GetFn.Level));
                        }
                        else
                        {
                            var fn = InterpretExpression(InterpretExpressionScope, node.GetFn).Ref;
                            if (!fn.IsFunction)
                                throw new SystemException("Getter must be a function");
                            getFns = (ScriptFns)fn.Value;
                        }
                    }
                    if (node.SetFn != null)
                    {
                        if (node.GetFn.Body.Count == 0)
                        {
                            setFns = new ScriptFns($"set_{string.Join("_", node.Names)}");
                            if (node.SetFn.IsStatic)
                                setFns.Fns.Add(new ScriptFn(new List<FnParameter>() { new FnParameter("value") },
                                    null, args => setValue = args[0], node.SetFn.IsStatic, node.SetFn.Level));
                            else
                                setFns.Fns.Add(new ScriptFn(new List<FnParameter>() { new FnParameter("this"), new FnParameter("value") },
                                    null, args => setValue = args[1], node.SetFn.IsStatic, node.SetFn.Level));
                        }
                        else
                        {
                            var fn = InterpretExpression(InterpretExpressionScope, node.SetFn).Ref;
                            if (!fn.IsFunction)
                                throw new SystemException("Setter must be a function");
                            setFns = (ScriptFns)fn.Value;
                        }
                    }

                    var variable = new ScriptVariable(node.Names[i], dataTypes?.Value, getFns, setFns,
                        node.IsConstant, node.IsStatic, node.Level);
                    scope.Variables[node.Names[i]] = variable;
                }
            }
            }
            catch (InterpretException)
            {
                throw;
            }
            catch (HanibiException hex)
            {
                if (suppressInterpretExceptionDepth > 0)
                    throw;
                string msg = string.IsNullOrEmpty(hex.Message) ? hex.ExceptionObject.ClassType.Name : hex.Message;
                throw new InterpretException(msg, node, hex);
            }
            catch (Exception ex)
            {
                if (suppressInterpretExceptionDepth > 0)
                    throw;
                throw new InterpretException(ex.Message, node, ex);
            }
        }

        private static ValueReference VariableAssignment(VariableAssignmentNode node, ScriptScope scope)
        {
            var returnRef = InterpretExpression(scope, node.Value);
            var assignValue = returnRef.Ref;
            bool isCatchedExpresion = assignValue.IsCatchedExpresion;
            bool isMultiAssign = isCatchedExpresion ? node.References.Count > 2 : node.References.Count > 1;

            List<ScriptValue> assignValues = null;
            int assignVarCount = node.References.Count;

            if (isCatchedExpresion)
            {
                var catchedExpresion = ScriptCatchedExpression.AsCSharp(assignValue.TryObject);

                if (node.References.Count == 1)
                {
                    ValueReference toAssign = InterpretExpression(scope, node.References[0]);
                    var errorValue = catchedExpresion.Item2 == null ? ScriptValue.Null : new ScriptValue(BasicTypes.CreateExceptionObject(catchedExpresion.Item2));
                    toAssign.Ref = errorValue;
                    return toAssign;
                }

                if (catchedExpresion.Item2 == null)
                {
                    var _value = catchedExpresion.Item1 ?? new ScriptValue();
                    if (isMultiAssign)
                    {
                        if (ScriptIterable.TryGetIterable(_value.TryObject, out var _assignValues))
                        {
                            if (_assignValues is List<ScriptValue>)
                                assignValues = (List<ScriptValue>)_assignValues;
                            else
                                assignValues = _assignValues.ToList();

                            if (assignValues.Count + 1 != node.References.Count)
                            {
                                var ex = new SystemException($"Expect {assignValues.Count + 1} variables to define, found {node.References.Count} variable(s)");
                                ValueReference toAssign = InterpretExpression(scope, node.References[node.References.Count - 1]);
                                toAssign.Ref = new ScriptValue(BasicTypes.Exception.Create(ex));
                                assignValues = Enumerable.Range(0, node.References.Count - 1).Select(i => new ScriptValue()).ToList();

                                // If there is no reading, the value will not be executed.
                                returnRef = new ValueReference(() =>
                                {
                                    var returnValue = assignValues.ToList();
                                    returnValue.Add(toAssign.Ref);
                                    return new ScriptValue(returnValue);
                                }, ___ => throw new SystemException("Multiple assigned value cannot be written"));
                            }
                            else
                            {
                                ValueReference toAssign = InterpretExpression(scope, node.References[node.References.Count - 1]);
                                toAssign.Ref = new ScriptValue();

                                // If there is no reading, the value will not be executed.
                                returnRef = new ValueReference(() =>
                                {
                                    var returnValue = assignValues.ToList();
                                    returnValue.Add(toAssign.Ref);
                                    return new ScriptValue(returnValue);
                                }, ___ => throw new SystemException("Multiple assigned value cannot be written"));
                            }
                            assignVarCount = node.References.Count - 1;
                        }
                        else
                        {
                            var ex = new SystemException($"{_value} is not iterable");
                            ValueReference toAssign = InterpretExpression(scope, node.References[node.References.Count - 1]);
                            toAssign.Ref = new ScriptValue(BasicTypes.Exception.Create(ex));
                            assignValues = Enumerable.Range(0, node.References.Count - 1).Select(i => new ScriptValue()).ToList();
                            assignVarCount = node.References.Count - 1;

                            // If there is no reading, the value will not be executed.
                            returnRef = new ValueReference(() =>
                            {
                                var returnValue = assignValues.ToList();
                                returnValue.Add(toAssign.Ref);
                                return new ScriptValue(returnValue);
                            }, ___ => throw new SystemException("Multiple assigned value cannot be written"));
                        }
                    }
                    else
                    {
                        ValueReference toAssign = InterpretExpression(scope, node.References[node.References.Count - 1]);
                        toAssign.Ref = new ScriptValue();
                        assignValue = _value;

                        assignVarCount = node.References.Count - 1;

                        // If there is no reading, the value will not be executed.
                        returnRef = new ValueReference(() =>
                        {
                            var returnValue = new List<ScriptValue>() { assignValue, toAssign.Ref };
                            return new ScriptValue(returnValue);
                        }, ___ => throw new SystemException("Multiple assigned value cannot be written"));
                    }
                }
                else
                {
                    var ex = catchedExpresion.Item2;
                    ValueReference toAssign = InterpretExpression(scope, node.References[node.References.Count - 1]);
                    toAssign.Ref = new ScriptValue(BasicTypes.Exception.Create(ex));
                    if (isMultiAssign)
                    {
                        assignValues = Enumerable.Range(0, node.References.Count - 1).Select(i => new ScriptValue()).ToList();

                        // If there is no reading, the value will not be executed.
                        returnRef = new ValueReference(() =>
                        {
                            var returnValue = assignValues.ToList();
                            returnValue.Add(toAssign.Ref);
                            return new ScriptValue(returnValue);
                        }, ___ => throw new SystemException("Multiple assigned value cannot be written"));
                    }
                    else
                    {
                        assignValue = new ScriptValue();

                        // If there is no reading, the value will not be executed.
                        returnRef = new ValueReference(() =>
                        {
                            var returnValue = new List<ScriptValue>() { assignValue, toAssign.Ref };
                            return new ScriptValue(returnValue);
                        }, ___ => throw new SystemException("Multiple assigned value cannot be written"));
                    }
                    assignVarCount = node.References.Count - 1;
                }
            }

            if (isMultiAssign && assignValues == null)
            {
                if (!ScriptIterable.TryGetIterable(assignValue.TryObject, out var _assignValues))
                    throw new SystemException($"{assignValue} is not iterable");

                if (_assignValues is List<ScriptValue>)
                    assignValues = (List<ScriptValue>)_assignValues;
                else
                    assignValues = _assignValues.ToList();

                if (assignValues.Count != node.References.Count)
                    throw new SystemException($"Expect {node.References.Count} variables to assign, found {assignValues.Count} value(s)");
            }

            for (int i = 0; i < assignVarCount; i++)
            {
                ValueReference left = InterpretExpression(scope, node.References[i]);
                left.Ref = isMultiAssign ? assignValues[i] : assignValue;
            }

            return returnRef;
        }

        private static ValueReference FnReferenceCall(FnReferenceCallNode realNode, ScriptScope interpretScope)
        {
            ValueReference valueReference = InterpretExpression(interpretScope, realNode.Reference);
            ScriptValue scriptValue = valueReference.Ref;

            if (scriptValue.IsFunction)
            {
                var fn = scriptValue.TryFunction;
                return new ValueReference(fn.CallFromAst(interpretScope, null, realNode.Args, realNode.KeyArgs));
            }
            else if (scriptValue.IsClass)
            {
                if (scriptValue.Value is ScriptBoundSuperClass)
                {
                    var _superClass = (ScriptBoundSuperClass)scriptValue.Value;
                    ScriptFns _superFns = null;
                    if (!_superClass.TryGetValue(ScriptClass.OBJECT_INITIALZATION, out ScriptVariable superFns) || (_superFns = superFns.Value.TryFunction) == null)
                        throw new SystemException($"Unexpected super access");

                    return new ValueReference(_superFns.CallFromAst(interpretScope, _superClass.BoundObject, realNode.Args, realNode.KeyArgs));
                }
                var _class = scriptValue.TryClass;
                return new ValueReference(_class.Call(interpretScope, realNode.Args, realNode.KeyArgs));
            }
            // Null-Conditional
            else if (scriptValue.IsNull && (realNode.IsNullConditional || (realNode.Reference is ExpressionNode && ((ExpressionNode)realNode.Reference).Operator == "?.")))
            {
                return new ValueReference(scriptValue);
            }

            throw new SystemException($"{realNode.Reference.NodeName} is not a class or a function");
        }

        internal static ScriptValue EvaluateReturn(ScriptScope scope, ReturnNode returnNode)
        {
            if (returnNode.Value == null)
                return ScriptValue.Null;
            try
            {
                return InterpretExpression(scope, returnNode.Value).Ref;
            }
            catch (InterpretException)
            {
                throw;
            }
            catch (HanibiException hex)
            {
                string msg = string.IsNullOrEmpty(hex.Message) ? hex.ExceptionObject.ClassType.Name : hex.Message;
                throw new InterpretException(msg, returnNode, hex);
            }
            catch (Exception ex)
            {
                throw new InterpretException(ex.Message, returnNode, ex);
            }
        }

        public static bool IsStatementNode(AstNode node)
        {
            return node is IStatementNode;
        }

        public static bool IsExpressionNode(AstNode node)
        {
            return node is IExpressionNode;
        }

        public static ValueReference InterpretChild(ScriptScope interpretScope, AstNode node, bool isPrintExpression)
        {
            try
            {
                if (IsExpressionNode(node))
                {
                    var resultRef = InterpretExpression(interpretScope, node);
                    if (isPrintExpression)
                    {
                        var result = resultRef.Ref;
                        if (result.IsClassTypeOf(BasicTypes.Str))
                            Console.WriteLine(Json5Serializer.QuoteString(result.ToString(), '\"', false, true));
                        else
                            Console.WriteLine(result.ToString());
                    }
                    return resultRef;
                }
                else if (IsStatementNode(node))
                {
                    return InterpretStatement(interpretScope, node);
                }
                throw new SystemException("Unexcepted child: " + node.NodeName);
            }
            catch (InterpretException)
            {
                throw;
            }
            catch (HanibiException hex)
            {
                if (suppressInterpretExceptionDepth > 0)
                    throw;
                string msg = string.IsNullOrEmpty(hex.Message) ? hex.ExceptionObject.ClassType.Name : hex.Message;
                throw new InterpretException(msg, node, hex);
            }
            catch (Exception ex)
            {
                if (suppressInterpretExceptionDepth > 0)
                    throw;
                throw new InterpretException(ex.Message, node, ex);
            }
        }

        /// <summary>
        /// </summary>
        /// <param name="interpretScope"></param>
        /// <param name="node"></param>
        /// <returns>
        /// Empty = Normal Statement<br/>
        /// Empty AND Ref.IsBreak = Break<br/>
        /// Empty AND NOT Ref.IsContinue = Continue<br/>
        /// Empty AND NOT Ref.IsBreak AND NOT Ref.IsContinue = return value
        /// </returns>
        public static ValueReference InterpretStatement(ScriptScope interpretScope, AstNode node)
        {
            try
            {
            switch (node)
            {
                case TryCatchNode realNode:
                    {
                        var tryScope = new ScriptScope(null, interpretScope);

                        ScriptObject exceptionObject = null;
                        Exception uncaughtException = null;
                        bool catched = false;
                        try
                        {
                            foreach (var item in realNode.TryBranch)
                            {
                                if (item is ReturnNode returnNode)
                                {
                                    return new ValueReference(EvaluateReturn(tryScope, returnNode));
                                }
                                else if (item is BreakNode)
                                {
                                    return new ValueReference(ScriptValue.Break);
                                }
                                else if (item is ContinueNode)
                                {
                                    return new ValueReference(ScriptValue.Continue);
                                }
                                else if (IsStatementNode(item))
                                {
                                    var statementResult = InterpretStatement(tryScope, item);
                                    if (!statementResult.IsEmpty)
                                        return statementResult;
                                }
                                else
                                {
                                    InterpretChild(tryScope, item, false);
                                }
                            }
                        }
                        catch (Exception ex)
                        {
                            uncaughtException = ex;
                            Exception actualEx = ex is InterpretException ? (ex.InnerException ?? ex) : ex;
                            exceptionObject = BasicTypes.CreateExceptionObject(actualEx);
                        }

                        if (exceptionObject != null && realNode.CatchBranch != null)
                        {
                            var catchScope = new ScriptScope(null, interpretScope);
                            foreach (var item in realNode.CatchBranch)
                            {
                                DefinedTypes dataTypes = null;

                                if (item.DataType != null)
                                {
                                    ScriptValue type = InterpretExpression(interpretScope, item.DataType).Ref;
                                    if (!type.IsDefinedTypes)
                                        throw new SystemException($"Unexpected error: {item.Name}");
                                    dataTypes = (DefinedTypes)type.Value;

                                    if (!dataTypes.Value.Any(ex => exceptionObject.IsTypeOrSubOf(ex)))
                                        continue;
                                }

                                if (!string.IsNullOrEmpty(item.Name))
                                {
                                    catchScope.Variables[item.Name] = new ScriptVariable(item.Name, null, new ScriptValue(exceptionObject), false, false, AccessibilityLevel.Public);
                                }

                                catched = true;
                                foreach (var body in item.Body)
                                {
                                    if (body is ReturnNode returnNode)
                                    {
                                        return new ValueReference(EvaluateReturn(catchScope, returnNode));
                                    }
                                    else if (body is BreakNode)
                                    {
                                        return new ValueReference(ScriptValue.Break);
                                    }
                                    else if (body is ContinueNode)
                                    {
                                        return new ValueReference(ScriptValue.Continue);
                                    }
                                    else if (IsStatementNode(body))
                                    {
                                        var statementResult = InterpretStatement(catchScope, body);
                                        if (!statementResult.IsEmpty)
                                            return statementResult;
                                    }
                                    else
                                    {
                                        InterpretChild(catchScope, body, false);
                                    }
                                }
                                break;
                            }
                        }

                        if (realNode.FinallyBranch != null)
                        {
                            var finallyScope = new ScriptScope(null, interpretScope);
                            foreach (var item in realNode.FinallyBranch)
                            {
                                if (item is ReturnNode returnNode)
                                {
                                    var value = EvaluateReturn(finallyScope, returnNode);
                                    if (exceptionObject != null && !catched)
                                    {
                                        if (uncaughtException != null)
                                            ExceptionDispatchInfo.Capture(uncaughtException).Throw();
                                        throw (Exception)exceptionObject.BuildInObject;
                                    }
                                    return new ValueReference(value);
                                }
                                else if (item is BreakNode)
                                {
                                    if (exceptionObject != null && !catched)
                                        throw (Exception)exceptionObject.BuildInObject;
                                    return new ValueReference(ScriptValue.Break);
                                }
                                else if (item is ContinueNode)
                                {
                                    if (exceptionObject != null && !catched)
                                        throw (Exception)exceptionObject.BuildInObject;
                                    return new ValueReference(ScriptValue.Continue);
                                }
                                else if (IsStatementNode(item))
                                {
                                    var statementResult = InterpretStatement(finallyScope, item);
                                    if (!statementResult.IsEmpty)
                                        return statementResult;
                                }
                                else
                                {
                                    InterpretChild(finallyScope, item, false);
                                }
                            }
                        }

                        if (exceptionObject != null && !catched)
                        {
                            if (uncaughtException != null)
                                ExceptionDispatchInfo.Capture(uncaughtException).Throw();
                            throw (Exception)exceptionObject.BuildInObject;
                        }

                        return ValueReference.Empty;
                    }
                case IfNode realNode:
                    {
                        var scope = new ScriptScope(null, interpretScope);

                        var compareResult = InterpretExpression(scope, realNode.Condition).Ref;
                        var compareResultObj = compareResult.TryObject;
                        if (compareResultObj == null)
                            throw new SystemException($"Cannot compare {compareResult}");

                        if (!(compareResultObj.ClassType is ScriptBool))
                            throw new SystemException($"Cannot compare {compareResult}");

                        List<AstNode> currentBranch;
                        if (ScriptBool.AsCSharp(compareResultObj))
                            currentBranch = realNode.ThenBranch;
                        else
                            currentBranch = realNode.ElseBranch;

                        foreach (var item in currentBranch)
                        {
                            if (item is ReturnNode returnNode)
                            {
                                return new ValueReference(EvaluateReturn(scope, returnNode));
                            }
                            else if (item is BreakNode)
                            {
                                return new ValueReference(ScriptValue.Break);
                            }
                            else if (item is ContinueNode)
                            {
                                return new ValueReference(ScriptValue.Continue);
                            }
                            else if (IsStatementNode(item))
                            {
                                var statementResult = InterpretStatement(scope, item);
                                if (!statementResult.IsEmpty)
                                    return statementResult;
                            }
                            else if (IsExpressionNode(item))
                            {
                                InterpretChild(scope, item, false);
                            }
                            else
                            {
                                throw new SystemException($"Unexpected if body");
                            }
                        }

                        return ValueReference.Empty;
                    }
                case MatchNode realNode:
                    {
                        ScriptValue subject = InterpretExpression(interpretScope, realNode.Subject).Ref;
                        foreach (var matchCase in realNode.Cases)
                        {
                            var bindings = new Dictionary<string, ScriptValue>();
                            if (!TryMatchPattern(interpretScope, matchCase.Pattern, subject, bindings))
                                continue;

                            var scope = new ScriptScope(null, interpretScope, bindings.Count);
                            foreach (var kv in bindings)
                            {
                                scope.Variables[kv.Key] = new ScriptVariable(kv.Key, null, kv.Value, false, false, AccessibilityLevel.Private);
                            }

                            if (matchCase.Guard != null)
                            {
                                var guardVal = InterpretExpression(scope, matchCase.Guard).Ref;
                                var guardObj = guardVal.TryObject;
                                if (guardObj == null || !(guardObj.ClassType is ScriptBool))
                                    throw new SystemException($"Cannot compare {guardVal}");
                                if (!ScriptBool.AsCSharp(guardObj))
                                    continue;
                            }

                            foreach (var item in matchCase.Body)
                            {
                                if (item is ReturnNode returnNode)
                                {
                                    return new ValueReference(EvaluateReturn(scope, returnNode));
                                }
                                else if (item is BreakNode)
                                {
                                    return new ValueReference(ScriptValue.Break);
                                }
                                else if (item is ContinueNode)
                                {
                                    return new ValueReference(ScriptValue.Continue);
                                }
                                else if (IsStatementNode(item))
                                {
                                    var statementResult = InterpretStatement(scope, item);
                                    if (!statementResult.IsEmpty)
                                        return statementResult;
                                }
                                else
                                {
                                    InterpretChild(scope, item, false);
                                }
                            }
                            return ValueReference.Empty;
                        }
                        return ValueReference.Empty;
                    }
                case WhileNode realNode:
                    {
                        var condition = realNode.Condition;

                        while (true)
                        {
                            var condVal = InterpretExpression(interpretScope, condition).Ref;
                            var condObj = condVal.TryObject;
                            if (condObj == null || !(condObj.ClassType is ScriptBool))
                                throw new SystemException($"Cannot compare {condVal}");
                            if (!ScriptBool.AsCSharp(condObj))
                                break;

                            var scope = new ScriptScope(null, interpretScope);
                            var hasBreak = false;

                            foreach (var bodyNode in realNode.Body)
                            {
                                if (bodyNode is BreakNode)
                                {
                                    hasBreak = true;
                                    break;
                                }
                                else if (bodyNode is ContinueNode)
                                {
                                    break;
                                }
                                else if (bodyNode is ReturnNode returnNode)
                                {
                                    return new ValueReference(EvaluateReturn(scope, returnNode));
                                }
                                else if (IsStatementNode(bodyNode))
                                {
                                    var statementResult = InterpretStatement(scope, bodyNode);
                                    if (!statementResult.IsEmpty)
                                    {
                                        if (statementResult.Ref.IsBreak)
                                        {
                                            hasBreak = true;
                                            break;
                                        }
                                        else if (statementResult.Ref.IsContinue)
                                        {
                                            break;
                                        }
                                        return statementResult;
                                    }
                                }
                                else
                                {
                                    InterpretChild(scope, bodyNode, false);
                                }
                            }

                            if (hasBreak)
                                break;
                        }

                        return ValueReference.Empty;
                    }
                case ForNode realNode:
                    {
                        var location = InterpretExpression(interpretScope, realNode.Iterable).Ref;

                        if (!ScriptIterable.TryGetIterable(location.TryObject, out var iter))
                            throw new SystemException("For loop running failed, variable is not iterable");

                        var hasBreak = false;

                        foreach (var item in iter)
                        {
                            var scope = new ScriptScope(null, interpretScope);

                            if (realNode.Initializers.Count == 1)
                            {
                                scope.Variables[realNode.Initializers[0]] =
                                    new ScriptVariable(realNode.Initializers[0], null, item, false, true, AccessibilityLevel.Private);
                            }
                            else
                            {
                                if (!ScriptIterable.TryGetIterable(item.TryObject, out var _initializerValues))
                                    throw new SystemException($"{item} is not iterable");

                                List<ScriptValue> initializerValues;
                                if (_initializerValues is List<ScriptValue>)
                                    initializerValues = (List<ScriptValue>)_initializerValues;
                                else
                                    initializerValues = _initializerValues.ToList();

                                if (initializerValues.Count != realNode.Initializers.Count)
                                    throw new SystemException($"Expect {realNode.Initializers.Count} initializers in for loop, found {initializerValues.Count} initializers");

                                for (int i = 0; i < initializerValues.Count; i++)
                                {
                                    scope.Variables[realNode.Initializers[i]] =
                                        new ScriptVariable(realNode.Initializers[i], null, initializerValues[i], false, true, AccessibilityLevel.Private);
                                }
                            }

                            foreach (var bodyNode in realNode.Body)
                            {
                                if (bodyNode is BreakNode)
                                {
                                    hasBreak = true;
                                    break;
                                }
                                else if (bodyNode is ContinueNode)
                                {
                                    break;
                                }
                                else if (bodyNode is ReturnNode returnNode)
                                {
                                    return new ValueReference(EvaluateReturn(scope, returnNode));
                                }
                                else if (IsStatementNode(bodyNode))
                                {
                                    var statementResult = InterpretStatement(scope, bodyNode);
                                    if (!statementResult.IsEmpty)
                                    {
                                        if (statementResult.Ref.IsBreak)
                                        {
                                            hasBreak = true;
                                            break;
                                        }
                                        else if (statementResult.Ref.IsContinue)
                                        {
                                            break;
                                        }
                                        return statementResult;
                                    }
                                }
                                else if (IsExpressionNode(bodyNode))
                                {
                                    InterpretExpression(scope, bodyNode);
                                }
                                else
                                {
                                    throw new SystemException($"Unexpected for loop body");
                                }
                            }

                            if (hasBreak)
                                break;
                        }

                        //this.currentScope = this.currentScope.Parent;
                        return ValueReference.Empty;
                    }
                case ImportNode realNode:
                    {
                        ImportFile(interpretScope, node);
                        return ValueReference.Empty;
                    }
                case ThrowNode realNode:
                    {
                        var result = InterpretExpression(interpretScope, realNode.Value);
                        if (!result.Ref.IsObject)
                            throw new SystemException($"{result.Ref} is not exception type");
                        object exception = ((ScriptObject)result.Ref.Value).BuildInObject;
                        if (!(exception is Exception))
                            throw new SystemException($"{result.Ref} is not exception type");
                        throw (Exception)exception;
                    }
                case VariableDefinitionNode realnode:
                    {
                        VariableDefinition(realnode, interpretScope);
                        return ValueReference.Empty;
                    }
                //case VariableAssignmentNode realnode:
                //{
                //    VariableAssignment((VariableAssignmentNode)node, interpretScope);
                //    return ValueReference.Empty;
                //}
                case FnDefineNode realNode:
                    {
                        // Normal Function

                        ScriptFns scriptFns = null;
                        if (interpretScope.Variables.TryGetValue(realNode.Name, out ScriptVariable scriptVar))
                        {
                            if (scriptVar.Value.IsFunction)
                            {
                                scriptFns = scriptVar.Value.TryFunction;
                            }
                            else
                            {
                                if (scriptVar.IsConstant)
                                    throw new SystemException($"Cannot define fn {realNode.Name} to constant variable.");
                            }
                        }
                        if (scriptFns == null)
                        {
                            scriptFns = new ScriptFns(realNode.Name);
                            scriptVar = new ScriptVariable(realNode.Name, scriptFns, AccessibilityLevel.Public);
                            interpretScope.Variables[realNode.Name] = scriptVar;
                        }

                        List<FnParameter> fnParameters = new List<FnParameter>();
                        foreach (var param in realNode.Parameters)
                        {
                            DefinedTypes dataTypes = null;
                            ScriptValue defaultValue = null;
                            if (param.DataType != null)
                            {
                                ScriptValue type = InterpretExpression(interpretScope, param.DataType).Ref;
                                if (!type.IsDefinedTypes)
                                    throw new SystemException($"Unexpected error: {realNode.Name}.{param.Name}");
                                dataTypes = (DefinedTypes)type.Value;
                            }
                            if (param.DefaultValue != null)
                                defaultValue = InterpretExpression(interpretScope, param.DefaultValue).Ref;
                            fnParameters.Add(new FnParameter(param.Name, dataTypes?.Value, defaultValue, param.IsMultiArgs));
                        }

                        scriptFns.AddFn(new ScriptFn(fnParameters,
                            realNode.Body, interpretScope, realNode.IsStatic, realNode.Level), true);
                        return ValueReference.Empty;
                    }
                case ClassDefineNode realNode:
                    {
                        List<ScriptClass> superClasses = new List<ScriptClass>();
                        foreach (var item in realNode.SuperClasses)
                        {
                            var superClass = InterpretExpression(interpretScope, item);
                            if (!superClass.Ref.IsClass)
                                throw new SystemException($"{superClass} cannot be inherited");
                            superClasses.Add((ScriptClass)superClass.Ref.Value);
                        }

                        if (interpretScope.Variables.TryGetValue(realNode.Name, out ScriptVariable scriptVar))
                        {
                            if (scriptVar.IsConstant && !scriptVar.Value.IsClass)
                                throw new SystemException($"Cannot define class {realNode.Name} to constant variable.");
                        }

                        ScriptClass scriptClass = new ScriptClass(realNode.Name, realNode.Body, interpretScope, superClasses, realNode.IsStatic, realNode.Level);
                        scriptVar = new ScriptVariable(realNode.Name, scriptClass);
                        interpretScope.Variables[realNode.Name] = scriptVar;

                        return ValueReference.Empty;
                    }
                case EnumDefineNode realNode:
                    {
                        var enumClass = new ScriptClass(realNode.Name, new List<AstNode>(),
                            null, new List<ScriptClass> { BasicTypes.Enum }, false, realNode.Level);

                        if (interpretScope.Variables.TryGetValue(realNode.Name, out ScriptVariable scriptVar))
                        {
                            if (scriptVar.IsConstant && !scriptVar.Value.IsClass)
                                throw new SystemException($"Cannot define class {realNode.Name} to constant variable.");
                        }

                        scriptVar = new ScriptVariable(realNode.Name, enumClass);
                        interpretScope.Variables[realNode.Name] = scriptVar;

                        foreach (var kv in realNode.Members)
                        {
                            var value = InterpretExpression(interpretScope, kv.Value).Ref;
                            ScriptObject obj = enumClass.Create();
                            obj.BuildInObject = Tuple.Create(kv.Key, value);
                            enumClass.Scope.Variables[kv.Key] = new ScriptVariable(kv.Key, null,
                                new ScriptValue(obj), true, true, AccessibilityLevel.Public);
                        }
                        return ValueReference.Empty;
                    }
                default:
                    throw new SystemException("Unexcepted interpret statement: " + node.NodeName);
            }
            }
            catch (InterpretException)
            {
                throw;
            }
            catch (HanibiException hex)
            {
                if (suppressInterpretExceptionDepth > 0)
                    throw;
                string msg = string.IsNullOrEmpty(hex.Message) ? hex.ExceptionObject.ClassType.Name : hex.Message;
                throw new InterpretException(msg, node, hex);
            }
            catch (Exception ex)
            {
                if (suppressInterpretExceptionDepth > 0)
                    throw;
                throw new InterpretException(ex.Message, node, ex);
            }
        }

        private static bool TryMatchPattern(ScriptScope evalScope, MatchPattern pattern, ScriptValue subject, Dictionary<string, ScriptValue> bindings)
        {
            switch (pattern)
            {
                case WildcardPattern _:
                    return true;

                case CapturePattern cap:
                    bindings[cap.Name] = subject;
                    return true;

                case LiteralPattern lit:
                    {
                        ScriptValue litVal = InterpretExpression(evalScope, lit.Value).Ref;
                        return ScriptBool.AsCSharp(ScriptValue.Equals(subject, litVal).TryObject);
                    }

                case AsPattern asPat:
                    if (!TryMatchPattern(evalScope, asPat.Pattern, subject, bindings))
                        return false;
                    bindings[asPat.Name] = subject;
                    return true;

                case OrPattern orPat:
                    for (int i = 0; i < orPat.Patterns.Count; i++)
                    {
                        var altBindings = new Dictionary<string, ScriptValue>();
                        if (TryMatchPattern(evalScope, orPat.Patterns[i], subject, altBindings))
                        {
                            foreach (var kv in altBindings)
                                bindings[kv.Key] = kv.Value;
                            return true;
                        }
                    }
                    return false;

                case SequencePattern seqPat:
                    {
                        ScriptObject obj = subject.TryObject;
                        if (obj == null || !obj.IsTypeOrSubOf(BasicTypes.List))
                            return false;
                        var list = ScriptList.AsCSharp(obj);
                        if (seqPat.StarIndex == -1)
                        {
                            if (list.Count != seqPat.Elements.Count)
                                return false;
                            for (int i = 0; i < list.Count; i++)
                            {
                                if (!TryMatchPattern(evalScope, seqPat.Elements[i], list[i], bindings))
                                    return false;
                            }
                            return true;
                        }
                        else
                        {
                            int minLen = seqPat.Elements.Count - 1;
                            if (list.Count < minLen)
                                return false;
                            for (int i = 0; i < seqPat.StarIndex; i++)
                            {
                                if (!TryMatchPattern(evalScope, seqPat.Elements[i], list[i], bindings))
                                    return false;
                            }
                            int starLen = list.Count - minLen;
                            if (seqPat.StarName != "_")
                            {
                                bindings[seqPat.StarName] = new ScriptValue(list.GetRange(seqPat.StarIndex, starLen));
                            }
                            for (int i = seqPat.StarIndex + 1; i < seqPat.Elements.Count; i++)
                            {
                                int listIdx = i - 1 + starLen;
                                if (!TryMatchPattern(evalScope, seqPat.Elements[i], list[listIdx], bindings))
                                    return false;
                            }
                            return true;
                        }
                    }

                case MappingPattern mapPat:
                    {
                        ScriptObject obj = subject.TryObject;
                        if (obj == null || !obj.IsTypeOrSubOf(BasicTypes.Dict))
                            return false;
                        var dict = ScriptDict.AsCSharp(obj);
                        HashSet<ScriptValue> matchedKeys = mapPat.RestName != null ? new HashSet<ScriptValue>() : null;

                        for (int i = 0; i < mapPat.Entries.Count; i++)
                        {
                            ScriptValue keyVal = InterpretExpression(evalScope, mapPat.Entries[i].Item1).Ref;
                            if (!dict.TryGetValue(keyVal, out ScriptValue dictVal))
                                return false;
                            if (!TryMatchPattern(evalScope, mapPat.Entries[i].Item2, dictVal, bindings))
                                return false;
                            matchedKeys?.Add(keyVal);
                        }

                        if (mapPat.RestName != null)
                        {
                            var restDict = new Dictionary<ScriptValue, ScriptValue>();
                            foreach (var kv in dict)
                            {
                                if (!matchedKeys.Contains(kv.Key))
                                    restDict[kv.Key] = kv.Value;
                            }
                            bindings[mapPat.RestName] = new ScriptValue(restDict);
                        }
                        return true;
                    }

                case ClassPattern clsPat:
                    {
                        ScriptValue clsVal = InterpretExpression(evalScope, clsPat.ClassExpr).Ref;
                        if (!clsVal.IsClass)
                            throw new SystemException($"{clsPat.ClassExpr} is not a class");
                        ScriptClass cls = clsVal.TryClass;
                        ScriptObject obj = subject.TryObject;
                        if (obj == null || !obj.IsTypeOrSubOf(cls))
                            return false;

                        if ((cls == BasicTypes.Int || cls == BasicTypes.Float || cls == BasicTypes.Decimal ||
                             cls == BasicTypes.Bool || cls == BasicTypes.Str || cls == BasicTypes.List || cls == BasicTypes.Dict) &&
                            clsPat.Keyword.Count == 0 && clsPat.Positional.Count == 1)
                        {
                            return TryMatchPattern(evalScope, clsPat.Positional[0], subject, bindings);
                        }

                        if (clsPat.Positional.Count > 0)
                        {
                            List<string> attrNames = new List<string>();
                            if (cls.TryGetValue("__MATCH_ARGS__", out ScriptVariable matchArgsVar) &&
                                matchArgsVar.Value != null &&
                                matchArgsVar.Value.TryObject?.ClassType == BasicTypes.List)
                            {
                                foreach (var item in ScriptList.AsCSharp(matchArgsVar.Value.TryObject))
                                {
                                    if (item.TryObject?.ClassType == BasicTypes.Str)
                                        attrNames.Add(ScriptStr.AsCSharp(item.TryObject));
                                }
                            }
                            else if (cls.Body != null)
                            {
                                foreach (var bodyItem in cls.Body)
                                {
                                    if (bodyItem is VariableDefinitionNode vd && vd.Names.Count > 0)
                                        attrNames.Add(vd.Names[0]);
                                    else if (bodyItem is ScriptVariable sv)
                                        attrNames.Add(sv.Name);
                                }
                            }

                            if (clsPat.Positional.Count > attrNames.Count)
                                return false;

                            AccessibilityLevel accessLevel = evalScope.ContainsScope(obj.ClassType.Scope)
                                ? AccessibilityLevel.Private
                                : AccessibilityLevel.Public;

                            for (int i = 0; i < clsPat.Positional.Count; i++)
                            {
                                if (!obj.TryGetValue(attrNames[i], out ScriptVariable attrVar) || accessLevel < attrVar.Level)
                                    return false;
                                ScriptValue attrVal = attrVar.GetValueReference(obj, accessLevel).Ref;
                                if (!TryMatchPattern(evalScope, clsPat.Positional[i], attrVal, bindings))
                                    return false;
                            }
                        }

                        AccessibilityLevel kwAccessLevel = evalScope.ContainsScope(obj.ClassType.Scope)
                            ? AccessibilityLevel.Private
                            : AccessibilityLevel.Public;

                        for (int i = 0; i < clsPat.Keyword.Count; i++)
                        {
                            string attrName = clsPat.Keyword[i].Item1;
                            if (!obj.TryGetValue(attrName, out ScriptVariable attrVar) || kwAccessLevel < attrVar.Level)
                                return false;
                            ScriptValue attrVal = attrVar.GetValueReference(obj, kwAccessLevel).Ref;
                            if (!TryMatchPattern(evalScope, clsPat.Keyword[i].Item2, attrVal, bindings))
                                return false;
                        }
                        return true;
                    }

                default:
                    return false;
            }
        }

        private static ScriptObject FindThisFromScope(ScriptScope interpretScope)
        {
            ScriptScope tempScope;
            if (interpretScope.Type is ScriptObject)
                return (ScriptObject)interpretScope.Type;
            else if ((tempScope = interpretScope.GetParentScope(s => s.Type is ScriptObject)) != null)
                return (ScriptObject)tempScope.Type;

            return null;
        }

        private static ScriptClass FindSuperClassFromScope(ScriptScope interpretScope)
        {
            ScriptClass currentClass = null;
            ScriptScope _scope = interpretScope;
            while (_scope != null)
            {
                if (_scope.Type is ScriptClass)
                {
                    currentClass = (ScriptClass)_scope.Type;
                    break;
                }

                if (_scope.Type is ScriptFn)
                {
                    _scope = ((ScriptFn)_scope.Type).Scope;
                }
                else if (_scope.Type is ScriptObject)
                {
                    currentClass = ((ScriptObject)_scope.Type).ClassType;
                    break;
                }
                else
                {
                    break;
                }
            }

            if (currentClass != null)
                return currentClass.SuperClass;

            return null;
        }

        public static ValueReference InterpretExpression(ScriptScope interpretScope, AstNode node)
        {
            try
            {
            switch (node)
            {
                case ExpressionNode realNode:
                    {
                        var _operater = realNode.Operator;

                        ValueReference leftRef = InterpretExpression(interpretScope, realNode.Left);
                        ScriptValue left = leftRef.Ref;

                        if (_operater == "." || _operater == "?.")
                        {
                            if (left.IsNull && _operater == "?.")
                            {
                                return new ValueReference(left);
                            }
                            bool isStaticAccess = left.Value is ScriptClass;

                            ScriptScope leftScope = null;
                            AccessibilityLevel accessLevel = AccessibilityLevel.Public;
                            if (left.Value is ScriptBoundSuperClass)
                            {
                                leftScope = ((ScriptBoundSuperClass)left.Value).Scope;
                                left = new ScriptValue(((ScriptBoundSuperClass)left.Value).BoundObject);
                                if (interpretScope.ContainsScope(((ScriptObject)left.Value).ClassType.Scope))
                                    accessLevel = AccessibilityLevel.Protected;
                            }
                            else if (left.Value is ScriptObject)
                            {
                                leftScope = ((ScriptObject)left.Value).Scope;
                                if (interpretScope.ContainsScope(((ScriptObject)left.Value).ClassType.Scope))
                                    accessLevel = AccessibilityLevel.Private;
                            }
                            else if (left.Value is ScriptClass)
                            {
                                leftScope = ((ScriptClass)left.Value).Scope;
                                if (interpretScope.ContainsScope(leftScope))
                                    accessLevel = AccessibilityLevel.Private;
                                //if (((ScriptClass)left.Value).SuperClasses
                            }
                            else/* if (left.Value is ScriptFns)*/
                            {
                                throw new SystemException("Function cannot use operator '.'");
                            }

                            if (realNode.Right is VariableReferenceNode vr)
                            {
                                if (left.Value is ScriptObject dictObj && dictObj.IsTypeOrSubOf(BasicTypes.Dict) && !dictObj.TryGetValue(vr.Name, out _))
                                {
                                    var dict = ScriptDict.AsCSharp(dictObj);
                                    var keyVal = new ScriptValue(vr.Name);
                                    return new ValueReference(
                                        () =>
                                        {
                                            if (dict.TryGetValue(keyVal, out var val))
                                                return val;
                                            throw new KeyNotFoundException($"Key '{vr.Name}' not found in Dict");
                                        },
                                        x => { dict[keyVal] = x; }
                                    );
                                }
                                return VariableReference(vr, left,
                                    leftScope, accessLevel, isStaticAccess);
                            }
                            else if (realNode.Right is FnReferenceCallNode)
                            {
                                // Obsolete
                                throw new SystemException($"Unexcepted obsolete operation {left}'{_operater}'");
                            }
                            throw new SystemException($"Unexcepted operation {left}'{_operater}'");
                        }

                        ScriptValue right = null;

                        //if (_operater == "&&")
                        //{
                        //    // Short-Circuit Evaluation
                        //    // Left operand is false, the entire expression will always be false.
                        //    ScriptObject leftObj = left.TryObject;
                        //    if (leftObj != null && leftObj.IsTypeOrSubOf(BasicTypes.Bool) && !ScriptBool.AsCSharp(leftObj))
                        //        return new ValueReference(new ScriptValue(false));
                        //    right = InterpretExpression(interpretScope, realNode.Right).Ref;
                        //    return new ValueReference(ScriptValue.And(left, right));
                        //}
                        //else if (_operater == "||")
                        //{
                        //    // Short-Circuit Evaluation
                        //    // Left operand is true, the entire expression will always be true.
                        //    ScriptObject leftObj = left.TryObject;
                        //    if (leftObj != null && leftObj.IsTypeOrSubOf(BasicTypes.Bool) && ScriptBool.AsCSharp(leftObj))
                        //        return new ValueReference(new ScriptValue(true));
                        //    right = InterpretExpression(interpretScope, realNode.Right).Ref;
                        //    return new ValueReference(ScriptValue.Or(left, right));
                        //}

                        //right = InterpretExpression(interpretScope, realNode.Right).Ref;
                        //if (_operater == "+") return new ValueReference(left + right);
                        //else if (_operater == "-") return new ValueReference(left - right);
                        //else if (_operater == "*") return new ValueReference(left * right);
                        //else if (_operater == "/") return new ValueReference(left / right);
                        //else if (_operater == "%") return new ValueReference(left % right);
                        //else if (_operater == "==") return new ValueReference(new ScriptValue(left.Equals(right)));
                        //else if (_operater == "!=") return new ValueReference(new ScriptValue(!left.Equals(right)));
                        //else if (_operater == "<") return new ValueReference(left < right);
                        //else if (_operater == ">") return new ValueReference(left > right);
                        //else if (_operater == "<=") return new ValueReference(left <= right);
                        //else if (_operater == ">=") return new ValueReference(left >= right);
                        //else throw new SystemException("Unknown operator " + _operater);

                        // // Short-Circuit Evaluation
                        switch (_operater)
                        {
                            case "&&":
                                {
                                    // Left operand is false, the entire expression will always be false.
                                    ScriptObject leftObj = left.TryObject;
                                    if (leftObj != null && leftObj.IsTypeOrSubOf(BasicTypes.Bool) && !ScriptBool.AsCSharp(leftObj))
                                        return new ValueReference(new ScriptValue(false));
                                    right = InterpretExpression(interpretScope, realNode.Right).Ref;
                                    return new ValueReference(ScriptValue.And(left, right));
                                }
                            case "||":
                                {
                                    // Left operand is true, the entire expression will always be true.
                                    ScriptObject leftObj = left.TryObject;
                                    if (leftObj != null && leftObj.IsTypeOrSubOf(BasicTypes.Bool) && ScriptBool.AsCSharp(leftObj))
                                        return new ValueReference(new ScriptValue(true));
                                    right = InterpretExpression(interpretScope, realNode.Right).Ref;
                                    return new ValueReference(ScriptValue.Or(left, right));
                                }
                            case "??":
                                if (!left.IsNull)
                                    return new ValueReference(left);
                                return InterpretExpression(interpretScope, realNode.Right);
                        }

                        right = InterpretExpression(interpretScope, realNode.Right).Ref;

                        switch (_operater)
                        {
                            case "&":
                                return new ValueReference(ScriptValue.BitAnd(left, right));
                            case "|":
                                return new ValueReference(ScriptValue.BitOr(left, right));
                            case "^":
                                return new ValueReference(ScriptValue.BitXor(left, right));
                            case "<<":
                                return new ValueReference(ScriptValue.BitLeftShift(left, right));
                            case ">>":
                                return new ValueReference(ScriptValue.BitRightShift(left, right));
                            case "+":
                                return new ValueReference(ScriptValue.Add(left, right));
                            case "-":
                                return new ValueReference(ScriptValue.Minus(left, right));
                            case "*":
                                return new ValueReference(ScriptValue.Multiply(left, right));
                            case "/":
                                return new ValueReference(ScriptValue.Divide(left, right));
                            case "%":
                                return new ValueReference(ScriptValue.Modulo(left, right));
                            case "**":
                                return new ValueReference(ScriptValue.Power(left, right));
                            case ">":
                                return new ValueReference(ScriptValue.Larger(left, right));
                            case ">=":
                                return new ValueReference(ScriptValue.LargerEquals(left, right));
                            case "<":
                                return new ValueReference(ScriptValue.Less(left, right));
                            case "<=":
                                return new ValueReference(ScriptValue.LessEquals(left, right));
                            case "==":
                                return new ValueReference(ScriptValue.Equals(left, right));
                            case "!=":
                                return new ValueReference(ScriptValue.NotEquals(left, right));
                            case "is":
                                return new ValueReference(ScriptValue.ReferenceEquals(left, right));
                            case "is not":
                                return new ValueReference(ScriptValue.ReferenceNotEquals(left, right));
                            default:
                                throw new SystemException($"Unexpected Operator: {_operater}");
                        }
                    }
                case ConstValueNode realNode:
                    {
                        return new ValueReference(realNode.Value);
                    }
                case InterpretedNode realNode:
                    {
                        return new ValueReference(realNode.CloneValue());
                    }
                case InterpolatedStringNode realNode:
                    {
                        StringBuilder text = new StringBuilder();
                        var interpolatedNodes = realNode.InterpolatedNodes;
                        int nodeIdx = 0;
                        foreach (string str in realNode.Texts)
                        {
                            if (str == null)
                            {
                                text.Append(InterpretExpression(interpretScope, interpolatedNodes[nodeIdx++]).Ref.ToString());
                            }
                            else
                            {
                                text.Append(str);
                            }
                        }
                        return new ValueReference(new ScriptValue(text.ToString()));
                    }
                case UnaryNode realNode:
                    {
                        string op = realNode.Operator;
                        if (op == "^++" || op == "^--" || op == "++$" || op == "--$")
                        {
                            ValueReference valRef = InterpretExpression(interpretScope, realNode.Node);
                            ScriptValue val = valRef.Ref;
                            ScriptObject obj = val.TryObject;
                            bool isInc = op == "^++" || op == "++$";
                            bool isPrefix = op[0] == '^';
                            if (obj != null && obj.ClassType == BasicTypes.Int)
                            {
                                long cur = ScriptInt.AsCSharp(obj);
                                ScriptValue nextVal = new ScriptValue(isInc ? cur + 1 : cur - 1);
                                valRef.Ref = nextVal;
                                return new ValueReference(isPrefix ? nextVal : val);
                            }
                            if (obj != null && obj.ClassType == BasicTypes.Float)
                            {
                                double cur = ScriptFloat.AsCSharp(obj);
                                ScriptValue nextVal = new ScriptValue(isInc ? cur + 1 : cur - 1);
                                valRef.Ref = nextVal;
                                return new ValueReference(isPrefix ? nextVal : val);
                            }
                            if (obj != null && obj.ClassType == BasicTypes.Decimal)
                            {
                                decimal cur = ScriptDecimal.AsCSharp(obj);
                                ScriptValue nextVal = new ScriptValue(isInc ? cur + 1 : cur - 1);
                                valRef.Ref = nextVal;
                                return new ValueReference(isPrefix ? nextVal : val);
                            }
                            switch (op)
                            {
                                case "^++": return new ValueReference(ScriptValue.PrefixIncrement(val));
                                case "^--": return new ValueReference(ScriptValue.PrefixDecrement(val));
                                case "++$": return new ValueReference(ScriptValue.PostfixIncrement(val));
                                default: return new ValueReference(ScriptValue.PostfixDecrement(val));
                            }
                        }

                        ScriptValue value = InterpretExpression(interpretScope, realNode.Node).Ref;

                        switch (op)
                        {
                            case "~":
                                return new ValueReference(ScriptValue.BitNot(value));
                            case "!":
                                return new ValueReference(ScriptValue.Not(value));
                            case "+":
                                return new ValueReference(ScriptValue.Positive(value));
                            case "-":
                                return new ValueReference(ScriptValue.Negative(value));
                            case "*":
                                return new ValueReference(ScriptValue.OperatorSingleUnzip(value));
                            default:
                                throw new SystemException($"Unexpected Unary Operator: {op}");
                        }
                    }
                case VariableReferenceNode realNode:
                    {
                        return VariableReference((VariableReferenceNode)node, interpretScope);
                    }
                case FnReferenceCallNode realNode:
                    {
                        return FnReferenceCall((FnReferenceCallNode)node, interpretScope);
                    }
                case ListNode realNode:
                    {
                        List<ScriptValue> values = new List<ScriptValue>();

                        foreach (var value in realNode.Elements)
                        {
                            ScriptValue scriptValue = InterpretExpression(interpretScope, value).Ref;
                            if (scriptValue.IsUnzipable)
                                values.AddRange(scriptValue.TryUnzipable);
                            else
                                values.Add(scriptValue);
                        }

                        return new ValueReference(new ScriptValue(values));
                    }
                case DictNode realNode:
                    {
                        var keyValues = new Dictionary<ScriptValue, ScriptValue>();

                        foreach (var keyValue in realNode.KeyValues)
                        {
                            var key = InterpretExpression(interpretScope, keyValue.Item1).Ref;
                            var value = InterpretExpression(interpretScope, keyValue.Item2).Ref;
                            keyValues[key] = value;
                        }

                        return new ValueReference(new ScriptValue(keyValues));
                    }
                case IndexerNode realNode:
                    {
                        var left = InterpretExpression(interpretScope, realNode.Object);

                        if (realNode.IsNullConditional && left.Ref.IsNull)
                            return new ValueReference(new ScriptValue());

                        ScriptObject obj = left.Ref.TryObject;
                        if (obj == null)
                            throw new SystemException("Indexer can only apply in object");

                        List<ScriptValue> indexes = new List<ScriptValue>();
                        foreach (var index in realNode.Indexes)
                        {
                            indexes.Add(InterpretExpression(interpretScope, index).Ref);
                        }
                        ScriptValue indexer = new ScriptValue(indexes);

                        obj.ClassType.Scope.Variables.TryGetValue(ScriptClass.GET_INDEXER, out ScriptVariable getFn);
                        obj.ClassType.Scope.Variables.TryGetValue(ScriptClass.SET_INDEXER, out ScriptVariable setFn);

                        bool hasGet = getFn != null && getFn.Value.IsFunction;
                        bool hasSet = setFn != null && setFn.Value.IsFunction;
                        if (hasGet || hasSet)
                        {
                            return new ValueReference(
                                () =>
                                {
                                    if (!hasGet)
                                        throw new SystemException("Indexer cannot be read");
                                    return getFn.Value.TryFunction.Call(obj, indexer);
                                },
                                x =>
                                {
                                    if (!hasSet)
                                        throw new SystemException("Indexer cannot be written");
                                    setFn.Value.TryFunction.Call(obj, indexer, x);
                                });
                        }
                        else
                        {
                            throw new SystemException("The variable cannot use indexer");
                        }
                    }
                case FnDefineNode realNode:
                    {
                        // Lambda Function / get_fn / set_fn
                        List<FnParameter> fnParameters = new List<FnParameter>();
                        foreach (var param in realNode.Parameters)
                        {
                            HashSet<ScriptClass> dataTypes = null;
                            ScriptValue defaultValue = null;
                            if (param.DataType != null)
                            {
                                ScriptValue type = InterpretExpression(interpretScope, param.DataType).Ref;
                                if (!type.IsDefinedTypes)
                                    throw new SystemException($"Unexpected error: {realNode.Name}.{param.Name}");
                                dataTypes = ((DefinedTypes)type.Value).Value;
                            }
                            if (param.DefaultValue != null)
                                defaultValue = InterpretExpression(interpretScope, param.DefaultValue).Ref;
                            fnParameters.Add(new FnParameter(param.Name, dataTypes, defaultValue, param.IsMultiArgs));
                        }
                        var scriptFns = new ScriptFns(realNode.Name);
                        scriptFns.Fns.Add(new ScriptFn(fnParameters, realNode.Body,
                                        interpretScope, realNode.IsStatic, realNode.Level));

                        if (scriptFns.IsLambda)
                            return new ValueReference(new ScriptValue(new ScriptBoundFns(scriptFns, null, AccessibilityLevel.Public)));
                        else
                            return new ValueReference(new ScriptValue(scriptFns));
                    }
                case TernaryNode realNode:
                    {
                        var condition = InterpretExpression(interpretScope, realNode.Condition);

                        if (!(condition.Ref.Value is ScriptObject))
                            throw new SystemException("Ternary condition should be boolean");

                        if (!(((ScriptObject)condition.Ref.Value).ClassType is ScriptBool))
                            throw new SystemException("Ternary condition should be boolean");

                        if ((bool)((ScriptObject)condition.Ref.Value).BuildInObject)
                        {
                            return InterpretExpression(interpretScope, realNode.Consequent);
                        }
                        return InterpretExpression(interpretScope, realNode.Alternative);
                    }
                case VariableAssignmentNode realNode:
                    {
                        return VariableAssignment(realNode, interpretScope);
                    }
                case TypeNode realNode:
                    {
                        HashSet<ScriptClass> types = new HashSet<ScriptClass>();
                        foreach (var value in realNode.Types)
                        {
                            ScriptValue scriptValue = InterpretExpression(interpretScope, value).Ref;
                            if (scriptValue.IsNull)
                                types.Add(BasicTypes.Null);
                            else if (scriptValue.IsClass)
                                types.Add(scriptValue.TryClass);
                            else
                                throw new SystemException($"{scriptValue} is not a type");
                        }
                        return new ValueReference(new ScriptValue(new DefinedTypes(types)));
                    }
                case CatchExpressionNode realNode:
                    {
                        ScriptValue result = null;
                        Exception catchedException = null;
                        suppressInterpretExceptionDepth++;
                        try
                        {
                            result = InterpretExpression(interpretScope, realNode.Expression).Ref;
                        }
                        catch (Exception _ex)
                        {
                            catchedException = _ex is InterpretException ? (_ex.InnerException ?? _ex) : _ex;
                        }
                        finally
                        {
                            suppressInterpretExceptionDepth--;
                        }
                        if (realNode.DefaultValue != null)
                        {
                            if (catchedException == null)
                                return new ValueReference(result);
                            else
                                return InterpretExpression(interpretScope, realNode.DefaultValue);
                        }
                        return new ValueReference(new ScriptValue(BasicTypes.CatchedExpression.Create(result, catchedException)));
                    }
                default:
                    throw new SystemException("Unexcepted interpret expression: " + node.NodeName);
            }
            }
            catch (InterpretException)
            {
                throw;
            }
            catch (HanibiException hex)
            {
                if (suppressInterpretExceptionDepth > 0)
                    throw;
                string msg = string.IsNullOrEmpty(hex.Message) ? hex.ExceptionObject.ClassType.Name : hex.Message;
                throw new InterpretException(msg, node, hex);
            }
            catch (Exception ex)
            {
                if (suppressInterpretExceptionDepth > 0)
                    throw;
                throw new InterpretException(ex.Message, node, ex);
            }
        }
    }
}
