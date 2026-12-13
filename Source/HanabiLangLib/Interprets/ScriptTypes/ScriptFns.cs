using HanabiLangLib.Parses;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using HanabiLangLib.Parses.Nodes;

namespace HanabiLangLib.Interprets.ScriptTypes
{
    enum FunctionType
    {
        Normal,
        Get,
        Set
    }

    public class FnParameter
    {
        public string Name { get; private set; }
        public HashSet<ScriptClass> DataTypes { get; private set; }
        internal ScriptClass[] DataTypesArray { get; private set; }
        public ScriptValue DefaultValue { get; private set; }
        public bool IsMultiArgs { get; private set; }

        public FnParameter(string name, HashSet<ScriptClass> dataTypes = null, ScriptValue defaultValue = null, bool multipleArguments = false)
        {
            this.Name = name;
            this.DataTypes = dataTypes;
            this.DataTypesArray = dataTypes?.ToArray();
            this.DefaultValue = defaultValue;
            this.IsMultiArgs = multipleArguments;
        }

        public FnParameter(string name, ScriptClass dataType, ScriptValue defaultValue = null, bool multipleArguments = false) :
            this(name, dataType == null ? null : new HashSet<ScriptClass> { dataType }, defaultValue, multipleArguments)
        { 
        }

        public override string ToString()
        {
            return Name;
        }
    }

    internal class FnTempParameter
    {
        public bool IsMultiArgs { get; private set; }
        public ScriptClass[] DataTypes { get; private set; }
        public ScriptValue Value { get; set; }

        public bool IsValid => Value != null;

        public FnTempParameter(FnParameter fnParameter)
        {
            this.IsMultiArgs = fnParameter.IsMultiArgs;
            this.DataTypes = fnParameter.DataTypesArray;
            this.Value = fnParameter.DefaultValue;
        }

        public static bool CheckType(ScriptClass[] dataTypes, ScriptValue value)
        {
            if (value.TryFunction != null)
            {
                for (int i = 0; i < dataTypes.Length; i++)
                {
                    if (dataTypes[i] == BasicTypes.FunctionClass)
                        return true;
                }
            }
            ScriptObject obj = value.TryObject;
            if (obj != null)
            {
                for (int i = 0; i < dataTypes.Length; i++)
                {
                    if (obj.IsTypeOrSubOf(dataTypes[i]))
                        return true;
                }
            }
            return false;
        }

        public bool CheckType(ScriptValue value)
        {
            return CheckType(this.DataTypes, value);
        }
    }

    public class ScriptFn : ScriptType
    {
        public List<FnParameter> Parameters { get; private set; }
        //private Dictionary<string, int> ArgsMap { get; set; }
        internal List<AstNode> Body { get; private set; }
        /// <summary>
        /// The scope when the function is created 
        /// </summary>
        internal ScriptScope Scope { get; private set; }
        public BasicFns.ScriptFnType BuildInFn { get; private set; }
        public bool IsBuildIn => BuildInFn != null;
        public int MinArgs { get; private set; }
        public bool HasMultiArgs => Parameters.Count != 0 && Parameters[Parameters.Count - 1].IsMultiArgs;
        public bool IsStatic { get; private set; }
        public AccessibilityLevel Level { get; private set; }

        private ScriptFn(List<FnParameter> parameters, List<AstNode> body, ScriptScope scope, BasicFns.ScriptFnType fn, bool isStatic, AccessibilityLevel level)
        {
            this.Parameters = parameters;
            //this.ArgsMap = new Dictionary<string, int>();
            this.Body = body;
            this.Scope = scope;
            this.BuildInFn = fn;
            this.IsStatic = isStatic;
            this.Level = level;
            // Number of arguments with no default value
            this.MinArgs = this.Parameters.Count(x => x.DefaultValue == null);
            if (parameters.Count > 1)
            {
                for (int i = 0; i < parameters.Count - 1; i++)
                {
                    for (int j = i + 1; j < parameters.Count; j++)
                    {
                        if (parameters[i].Name == parameters[j].Name)
                            throw new SystemException($"Parameter name '{parameters[i].Name}' cannot be duplicated");
                    }
                }
            }
        }

        internal ScriptFn(List<FnParameter> parameters, ScriptScope scope, BasicFns.ScriptFnType fn, bool isStatic, AccessibilityLevel level) :
            this(parameters, null, scope, fn, isStatic, level)
        { }

        internal ScriptFn(List<FnParameter> parameters, List<AstNode> body, ScriptScope scope, bool isStatic, AccessibilityLevel level) :
            this(parameters, body, scope, null, isStatic, level)
        { }

    }

    public class ScriptFns : ScriptType
    {
        public static readonly string LambdaFnName = "Lambda";
        public string Name { get; private set; }
        public List<ScriptFn> Fns { get; private set; }

        public bool IsLambda => this.Name == LambdaFnName;

        public ScriptFns(string name, IEnumerable<ScriptFn> fns)
        {
            this.Name = name;
            if (string.IsNullOrEmpty(this.Name))
                this.Name = LambdaFnName;
            this.Fns = fns.ToList();
        }

        public ScriptFns(string name, params ScriptFn[] fns)
            : this(name, (IEnumerable<ScriptFn>)fns)
        {
        }

        public static ScriptFns Create(string name, BasicFns.ScriptFnType fn, params string[] paramNames)
        {
            var parameters = new List<FnParameter>(paramNames.Length);
            for (int i = 0; i < paramNames.Length; i++)
                parameters.Add(new FnParameter(paramNames[i]));
            return new ScriptFns(name, new ScriptFn(parameters, (ScriptScope)null, fn, true, AccessibilityLevel.Public));
        }

        public static ScriptFns Create(string name, Delegate fn)
        {
            var result = new ScriptFns(name);
            return result.AddOverload(fn);
        }

        public static ScriptFns CreateVariadic(string name, BasicFns.ScriptFnType fn, string paramName = "args")
        {
            var parameters = new List<FnParameter> { new FnParameter(paramName, multipleArguments: true) };
            return new ScriptFns(name, new ScriptFn(parameters, (ScriptScope)null, fn, true, AccessibilityLevel.Public));
        }

        public ScriptFns AddOverload(BasicFns.ScriptFnType fn, params string[] paramNames)
        {
            var parameters = new List<FnParameter>(paramNames.Length);
            for (int i = 0; i < paramNames.Length; i++)
                parameters.Add(new FnParameter(paramNames[i]));
            this.AddFn(new ScriptFn(parameters, (ScriptScope)null, fn, true, AccessibilityLevel.Public), true);
            return this;
        }

        public ScriptFns AddOverload(Delegate fn)
        {
            var scriptFn = BuildInClasses.ToScriptFn(fn.Method, fn.Target);
            this.AddFn(new ScriptFn(scriptFn.Item1, (ScriptScope)null, scriptFn.Item2, true, AccessibilityLevel.Public), true);
            return this;
        }

        public int IndexOfOverridableFn(ScriptFn fn) => this.Fns.FindIndex(x =>
        {
            if (x.Parameters.Count != fn.Parameters.Count)
                return false;
            for (int i = 0; i < x.Parameters.Count; i++)
            {
                if (x.Parameters[i].DataTypes == null && fn.Parameters[i].DataTypes == null)
                    continue;
                else if ((x.Parameters[i].DataTypes == null && fn.Parameters[i].DataTypes != null) ||
                    x.Parameters[i].DataTypes != null && fn.Parameters[i].DataTypes == null)
                    return false;
                if (!x.Parameters[i].DataTypes.SetEquals(fn.Parameters[i].DataTypes))
                    return false;
            }
            return true;
        });

        public void AddFn(ScriptFn fn, bool addOverridable)
        {
            int overrideIndex = IndexOfOverridableFn(fn);
            if (overrideIndex == -1)
            {
                this.Fns.Add(fn);
            }
            else if (addOverridable)
            {
                //this.Fns.RemoveAt(overrideIndex);
                //this.Fns.Add(fn);
                this.Fns[overrideIndex] = fn;
            }
        }

        public void AddFns(IEnumerable<ScriptFn> fns, AccessibilityLevel minLevel, bool addOverridable)
        {
            foreach (var fn in fns)
            {
                if (minLevel >= fn.Level)
                    AddFn(fn, addOverridable);
            }
        }

        private static List<ScriptValue> InterpretPositionalArgs(ScriptScope currentScope, ScriptObject _this, List<AstNode> args)
        {
            int count = (_this != null ? 1 : 0) + (args != null ? args.Count : 0);
            List<ScriptValue> resultArgs = new List<ScriptValue>(count);
            if (_this != null)
                resultArgs.Add(new ScriptValue(_this));
            if (args != null)
            {
                for (int i = 0; i < args.Count; i++)
                {
                    ScriptValue value = Interpreter.InterpretExpression(currentScope, args[i]).Ref;
                    if (value.IsUnzipable)
                        resultArgs.AddRange(value.TryUnzipable);
                    else
                        resultArgs.Add(value);
                }
            }
            return resultArgs;
        }

        private ScriptValue CallFastSingle(ScriptFn fn, List<ScriptValue> evalArgs)
        {
            int paramCount = fn.Parameters.Count;
            if (evalArgs.Count < fn.MinArgs || evalArgs.Count > paramCount)
            {
                throw new NotImplementedException($"Match function call for {this.Name} does not exist\n" +
                    $"Avaliable Functions: {string.Join(", ", this.Fns.Select(_fn => '(' + string.Join(", ", _fn.Parameters.Select(_params => _params.DataTypes == null ? "any" : string.Join(" | ", _params.DataTypes.Select(_type => _type.Name)))) + ')'))}");
            }

            for (int i = 0; i < evalArgs.Count; i++)
            {
                var dataTypes = fn.Parameters[i].DataTypesArray;
                if (dataTypes != null && !FnTempParameter.CheckType(dataTypes, evalArgs[i]))
                {
                    throw new NotImplementedException($"Match function call for {this.Name} does not exist\n" +
                        $"Avaliable Functions: {string.Join(", ", this.Fns.Select(_fn => '(' + string.Join(", ", _fn.Parameters.Select(_params => _params.DataTypes == null ? "any" : string.Join(" | ", _params.DataTypes.Select(_type => _type.Name)))) + ')'))}");
                }
            }

            for (int i = evalArgs.Count; i < paramCount; i++)
            {
                evalArgs.Add(fn.Parameters[i].DefaultValue);
            }

            if (fn.IsBuildIn)
                return fn.BuildInFn(evalArgs);

            var fnScope = new ScriptScope(fn, fn.Scope, paramCount);
            for (int i = 0; i < paramCount; i++)
            {
                string paramName = fn.Parameters[i].Name;
                fnScope.Variables[paramName] = new ScriptVariable(paramName, null, evalArgs[i], false, false, AccessibilityLevel.Private);
            }
            return ExecuteBody(fn, fnScope);
        }

        internal virtual ScriptValue CallFromAst(ScriptScope scope, ScriptObject _this, List<AstNode> args, Dictionary<string, AstNode> keyArgs)
        {
            if (this.Fns.Count == 1 && (keyArgs == null || keyArgs.Count == 0) && !this.Fns[0].HasMultiArgs)
            {
                var evalArgs = InterpretPositionalArgs(scope, _this, args);
                return CallFastSingle(this.Fns[0], evalArgs);
            }
            var info = FindCallableInfo(scope, _this, args, keyArgs);
            return Call(info);
        }

        private static Tuple<List<ScriptValue>, Dictionary<string, ScriptValue>> InterpretArgs(ScriptScope currentScope, ScriptObject _this, List<AstNode> args, Dictionary<string, AstNode> keyArgs)
        {
            List<ScriptValue> resultArgs = new List<ScriptValue>();
            Dictionary<string, ScriptValue> resultKeyArgs = new Dictionary<string, ScriptValue>();
            if (_this != null)
                resultArgs.Add(new ScriptValue(_this));
            foreach (var arg in args)
            {
                ScriptValue value = Interpreter.InterpretExpression(currentScope, arg).Ref;
                if (value.IsUnzipable)
                {
                    resultArgs.AddRange(value.TryUnzipable);
                }
                else
                {
                    resultArgs.Add(value);
                }
            }

            foreach (var kv in keyArgs)
            {
                ScriptValue value = Interpreter.InterpretExpression(currentScope, kv.Value).Ref;
                resultKeyArgs[kv.Key] = value;
            }
            return Tuple.Create(resultArgs, resultKeyArgs);
        }

        private static Tuple<ScriptFn, Dictionary<string, FnTempParameter>, int> FindMinAnyTypeFn(List<Tuple<ScriptFn, Dictionary<string, FnTempParameter>, int>> infos)
        {
            int min = infos[0].Item3;
            int minIndex = 0;

            for (int i = 1; i < infos.Count; ++i)
            {
                if (infos[i].Item3 < min)
                {
                    min = infos[i].Item3;
                    minIndex = i;
                }
            }

            return infos[minIndex];
        }

        private Tuple<ScriptFn, List<ScriptVariable>> FindCallableFnParams(List<ScriptValue> args, Dictionary<string, ScriptValue> keyArgs)
        {
            args = args ?? new List<ScriptValue>();
            keyArgs = keyArgs ?? new Dictionary<string, ScriptValue>();
            int totalArgsCount = args.Count + keyArgs.Count;
            var fns = new List<Tuple<ScriptFn, Dictionary<string, FnTempParameter>, int>>();
            foreach (var fn in this.Fns)
            {
                if ((totalArgsCount < fn.MinArgs || totalArgsCount > fn.Parameters.Count) && !fn.HasMultiArgs)
                    continue;

                var paramsMatch = fn.Parameters.ToDictionary(_param => _param.Name, _param => new FnTempParameter(_param));
                int anyTypeCount = paramsMatch.Values.Sum(x => x.DataTypes == null ? 1 : 0);
                bool isMatchFn = true;

                foreach (var kv in keyArgs)
                {
                    if (!paramsMatch.TryGetValue(kv.Key, out FnTempParameter tempParam))
                    {
                        isMatchFn = false;
                        break;
                    }
                    if (tempParam.DataTypes != null)
                    {
                        if (tempParam.IsMultiArgs)
                        {
                            if ((kv.Value.TryObject?.ClassType != BasicTypes.List) ||
                                (!ScriptList.AsCSharp(kv.Value.TryObject).All(arg => tempParam.CheckType(arg))))
                            {
                                isMatchFn = false;
                                break;
                            }
                        }
                        else
                        {
                            if (!tempParam.CheckType(kv.Value))
                            {
                                isMatchFn = false;
                                break;
                            }
                        }
                    }
                    tempParam.Value = kv.Value;
                }

                if (!isMatchFn)
                    continue;

                int argCount = 0;
                foreach (var _param in paramsMatch)
                {
                    if (argCount >= args.Count)
                        break;

                    if (_param.Value.IsMultiArgs)
                    {
                        var multiArgs = args.Skip(argCount).ToList();
                        if (_param.Value.DataTypes != null && !multiArgs.All(arg => _param.Value.CheckType(arg)))
                        {
                            isMatchFn = false;
                            break;
                        }
                        _param.Value.Value = new ScriptValue(multiArgs);
                    }
                    else
                    {
                        if (_param.Value.DataTypes != null && !_param.Value.CheckType(args[argCount]))
                        {
                            isMatchFn = false;
                            break;
                        }
                        _param.Value.Value = args[argCount];
                    }
                    argCount++;
                }

                if (!isMatchFn)
                    continue;

                FnTempParameter lastParam = paramsMatch.Count > 0 ? paramsMatch.Last().Value : null;

                if (lastParam != null && lastParam.IsMultiArgs)
                {
                    if (lastParam.Value == null)
                        lastParam.Value = new ScriptValue(BasicTypes.List.Create());
                    if (((ScriptObject)lastParam.Value.Value).ClassType != BasicTypes.List)
                    {
                        isMatchFn = false;
                        continue;
                    }
                }

                if (paramsMatch.Values.All(x => x.IsValid))
                {
                    fns.Add(Tuple.Create(fn, paramsMatch, anyTypeCount));
                }
            }

            if (fns.Count <= 0)
            {
                throw new NotImplementedException($"Match function call for {this.Name} does not exist\n" +
                    $"Avaliable Functions: {string.Join(", ", this.Fns.Select(_fn => '(' + string.Join(", ", _fn.Parameters.Select(_params => _params.DataTypes == null ? "any" : string.Join(" | ", _params.DataTypes.Select(_type => _type.Name)))) + ')'))}");
            }

            var scriptfn = FindMinAnyTypeFn(fns);
            return Tuple.Create(scriptfn.Item1, scriptfn.Item2.Select(x => new ScriptVariable(x.Key, null, x.Value.Value, false, false, AccessibilityLevel.Private)).ToList());
        }

        internal virtual Tuple<ScriptFn, List<ScriptVariable>> FindCallableInfo(ScriptScope scope, ScriptObject _this, List<AstNode> args, Dictionary<string, AstNode> keyArgs)
        {
            var kv = InterpretArgs(scope, _this, args, keyArgs);
            return FindCallableFnParams(kv.Item1, kv.Item2);
        }

        internal virtual Tuple<ScriptFn, List<ScriptVariable>> FindCallableInfo(ScriptObject _this, List<ScriptValue> args, Dictionary<string, ScriptValue> keyArgs)
        {
            List<ScriptValue> resultArgs = new List<ScriptValue>();
            if (_this != null)
                resultArgs.Add(new ScriptValue(_this));
            foreach (var value in args)
            {
                if (value.IsUnzipable)
                {
                    resultArgs.AddRange(value.TryUnzipable);
                }
                else
                {
                    resultArgs.Add(value);
                }
            }
            return FindCallableFnParams(resultArgs, keyArgs);
        }

        internal virtual Tuple<ScriptFn, List<ScriptVariable>> FindCallableInfo(ScriptObject _this, params ScriptValue[] values)
        {
            List<ScriptValue> resultArgs = new List<ScriptValue>();
            if (_this != null)
                resultArgs.Add(new ScriptValue(_this));
            foreach (var value in values)
            {
                if (value.IsUnzipable)
                {
                    resultArgs.AddRange(value.TryUnzipable);
                }
                else
                {
                    resultArgs.Add(value);
                }
            }
            return FindCallableFnParams(resultArgs, null);
        }

        internal ScriptValue Call(Tuple<ScriptFn, List<ScriptVariable>> callableInfo)
        {
            return Call(callableInfo.Item1, callableInfo.Item2);
        }

        public virtual ScriptValue Call(ScriptObject _this, params ScriptValue[] value)
        {
            if (this.Fns.Count == 1 && !this.Fns[0].HasMultiArgs)
            {
                int count = (_this != null ? 1 : 0) + (value != null ? value.Length : 0);
                List<ScriptValue> evalArgs = new List<ScriptValue>(count);
                if (_this != null)
                    evalArgs.Add(new ScriptValue(_this));
                if (value != null)
                {
                    for (int i = 0; i < value.Length; i++)
                    {
                        if (value[i].IsUnzipable)
                            evalArgs.AddRange(value[i].TryUnzipable);
                        else
                            evalArgs.Add(value[i]);
                    }
                }
                return CallFastSingle(this.Fns[0], evalArgs);
            }
            var fnInfo = FindCallableInfo(_this, value);
            return Call(fnInfo.Item1, fnInfo.Item2);
        }

        private ScriptValue Call(ScriptFn fn, List<ScriptVariable> args)
        {
            if (fn.IsBuildIn)
            {
                List<ScriptValue> valueArgs = new List<ScriptValue>(args.Count);
                for (int i = 0; i < args.Count; i++)
                    valueArgs.Add(args[i].Value);
                return fn.BuildInFn(valueArgs);
            }

            var fnScope = new ScriptScope(fn, fn.Scope, args.Count);
            for (int i = 0; i < args.Count; i++)
            {
                fnScope.Variables[args[i].Name] = args[i];
            }

            return ExecuteBody(fn, fnScope);
        }

        private static ScriptValue ExecuteBody(ScriptFn fn, ScriptScope fnScope)
        {
            foreach (var node in fn.Body)
            {
                if (node is ReturnNode returnNode)
                {
                    return Interpreter.EvaluateReturn(fnScope, returnNode);
                }
                if (Interpreter.IsStatementNode(node))
                {
                    var value = Interpreter.InterpretStatement(fnScope, node);
                    if (!value.IsEmpty)
                    {
                        return value.Ref;
                    }
                }
                else
                {
                    Interpreter.InterpretChild(fnScope, node, false);
                }
            }
            return ScriptValue.Null;
        }

        public override string ToString()
        {
            return $"<function: {this.Name}>";
        }
    }

    public class ScriptBoundFns : ScriptFns
    {
        public ScriptObject BoundObject { get; private set; }
        public AccessibilityLevel AccessLevel { get; private set; }

        public ScriptBoundFns(ScriptFns scriptFns, ScriptObject scriptObject, AccessibilityLevel accessLevel) : base(scriptFns.Name, FilterFns(scriptFns.Fns, accessLevel))
        {
            this.BoundObject = scriptObject;
            this.AccessLevel = accessLevel;
            if (this.Fns.Count <= 0)
                throw new SystemException($"No suitable function for {AccessLevel} access");
        }

        private static List<ScriptFn> FilterFns(List<ScriptFn> source, AccessibilityLevel accessLevel)
        {
            var result = new List<ScriptFn>(source.Count);
            for (int i = 0; i < source.Count; i++)
            {
                if (accessLevel >= source[i].Level)
                    result.Add(source[i]);
            }
            return result;
        }

        internal override ScriptValue CallFromAst(ScriptScope scope, ScriptObject _this, List<AstNode> args, Dictionary<string, AstNode> keyArgs)
        {
            return base.CallFromAst(scope, this.BoundObject, args, keyArgs);
        }

        internal override Tuple<ScriptFn, List<ScriptVariable>> FindCallableInfo(ScriptScope scope, ScriptObject _this, List<AstNode> args, Dictionary<string, AstNode> keyArgs)
        {
            return base.FindCallableInfo(scope, this.BoundObject, args, keyArgs);
        }

        internal override Tuple<ScriptFn, List<ScriptVariable>> FindCallableInfo(ScriptObject _this, List<ScriptValue> args, Dictionary<string, ScriptValue> keyArgs)
        {
            return base.FindCallableInfo(this.BoundObject, args, keyArgs);
        }

        internal override Tuple<ScriptFn, List<ScriptVariable>> FindCallableInfo(ScriptObject _this, params ScriptValue[] values)
        {
            return base.FindCallableInfo(this.BoundObject, values);
        }

        public override ScriptValue Call(ScriptObject _this, params ScriptValue[] value)
        {
            return base.Call(this.BoundObject, value);
        }

        public override string ToString()
        {
            return $"<function: {this.Name} (object: {(BoundObject?.ClassType?.Name ?? "null")})>";
        }
    }
}
