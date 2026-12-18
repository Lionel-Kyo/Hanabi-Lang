using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Xml.Linq;
using HanabiLangLib.Interprets.ScriptTypes;
using HanabiLangLib.Parses.Nodes;

namespace HanabiLangLib.Interprets.ScriptTypes
{
    public class ScriptObject : ScriptType
    {
        private ScriptScope scope;
        internal ScriptScope Scope
        {
            get
            {
                if (scope == null)
                    System.Threading.Interlocked.CompareExchange(ref scope, new ScriptScope(this, ClassType.Scope), null);
                return scope;
            }
        }
        public ScriptClass ClassType { get; private set; }
        public object BuildInObject { get; set; }

        public ScriptObject(ScriptClass objectClass, object buildInObject = null)
        {
            this.ClassType = objectClass;
            this.BuildInObject = buildInObject;

            if (objectClass.Body != null && objectClass.Body.Count > 0)
            {
                this.scope = new ScriptScope(this, objectClass.Scope);
                ScriptScope initalizeVariablesScope = new ScriptScope(new ScriptFn(new List<FnParameter>() { new FnParameter("this") }, new List<AstNode>(), this.scope, true, AccessibilityLevel.Private), this.scope);
                initalizeVariablesScope.Variables["this"] = new ScriptVariable("this", null, new ScriptValue(this), true, true, AccessibilityLevel.Private);
                foreach (object item in objectClass.Body)
                {
                    if (item is VariableDefinitionNode)
                        Interpreter.VariableDefinition((VariableDefinitionNode)item, this.scope, initalizeVariablesScope);
                    else if (item is ScriptVariable)
                        this.scope.Variables[((ScriptVariable)item).Name] = (ScriptVariable)item;
                }
            }
        }

        private ScriptObject() { }

        public bool TryGetValue(string name, out ScriptVariable value)
        {
            if (this.scope != null)
                return this.scope.TryGetValue(name, out value);
            return this.ClassType.Scope.TryGetValue(name, out value);
        }

        public bool IsTypeOrSubOf(ScriptClass type)
        {
            return this.ClassType == type || (this.ClassType?.SuperClasses?.Contains(type) ?? false);
        }

        public override string ToString()
        {
            if (this.ClassType.TryGetValue(ScriptClass.TO_STR, out ScriptVariable fns) && fns.Value.IsFunction)
            {
                var _fns  = fns.Value.TryFunction;
                return ScriptStr.AsCSharp(_fns.Call(this).TryObject);
            }
            return $"<object: {this.ClassType.Name}>";
        }

        public override int GetHashCode()
        {
            if (ClassType.IsBuildIn)
            {
                return BuildInObject == null ? 0 : BuildInObject.GetHashCode();
            }
            return base.GetHashCode();
        }
    }
}
