using HanabiLangLib.Lexers;
using HanabiLangLib.Parses;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace HanabiLangLib.Interprets.ScriptTypes
{
    public class ScriptVariable : ScriptType
    {
        public string Name { get; private set; }
        /// <summary>
        /// No Type Defined
        /// </summary>
        public HashSet<ScriptClass> DataTypes { get; private set; }
        public ScriptValue Value { get; set; }
        public ScriptFns Get { get; private set; }
        public ScriptFns Set { get; private set; }
        public bool IsConstant { get; private set; }
        public bool IsStatic { get; private set; }
        public AccessibilityLevel Level { get; private set; }

        public ScriptVariable(string name, HashSet<ScriptClass> dataTypes, ScriptValue value, bool isConstant, bool isStatic, AccessibilityLevel level)
        {
            this.Name = name;
            this.DataTypes = dataTypes;
            this.Value = value;
            this.IsConstant = isConstant;
            this.IsStatic = isStatic;
            this.Level = level;
        }

        public ScriptVariable(string name, HashSet<ScriptClass> dataTypes, ScriptFns Get, ScriptFns Set, bool isConstant, bool isStatic, AccessibilityLevel level)
        {
            this.Name = name;
            this.DataTypes = dataTypes;
            this.Get = Get;
            this.Set = Set;
            this.IsConstant = isConstant;
            this.IsStatic = isStatic;
            this.Level = level;
        }

        public ScriptVariable(string name, ScriptClass _class)
        {
            this.Name = name;
            this.DataTypes = null;
            this.Value = new ScriptValue(_class);
            this.IsConstant = true;
            this.IsStatic = _class.IsStatic;
            this.Level = _class.Level;
        }

        public ScriptVariable(string name, ScriptFns _fns, AccessibilityLevel level)
        {
            this.Name = name;
            this.DataTypes = null;
            this.Value = new ScriptValue(_fns);
            this.IsConstant = true;
            this.IsStatic = true;
            this.Level = level;
        }

        internal void SetDirectValue(ScriptValue x)
        {
            if (this.IsConstant)
                throw new InvalidOperationException($"const {this.Name} cannot be written");

            if (this.DataTypes != null)
            {
                if (!x.IsObject)
                    throw new Exceptions.ScriptTypeMismatchException($"{this.Name} cannot be written by value: {x}, due to wrong data type");
                if (!this.DataTypes.Contains(x.TryObject?.ClassType))
                    throw new Exceptions.ScriptTypeMismatchException($"{this.Name} cannot be written by value: {x}, due to wrong data type");
            }

            this.Value = x;
        }

        public ValueReference GetValueReference(ScriptObject _this, AccessibilityLevel accessLevel)
        {
            if (this.IsStatic)
                _this = null;

            if (this.Value == null)
            {
                return new ValueReference(
                    () =>
                    {
                        if (this.Get == null)
                            throw new InvalidOperationException($"{this.Name} cannot be read");
                        var fnInfo = this.Get.FindCallableInfo(_this);
                        if ((int)accessLevel < (int)fnInfo.Item1.Level)
                            throw new InvalidOperationException($"Cannot access {fnInfo.Item1.Level} getter of {this.Name}");
                        return this.Get.Call(fnInfo);
                    },
                    x =>
                    {
                        if (this.IsConstant || this.Set == null)
                            throw new InvalidOperationException($"{this.Name} cannot be written");

                        if (this.DataTypes != null)
                        {
                            if (!x.IsObject)
                                throw new Exceptions.ScriptTypeMismatchException($"{this.Name} cannot be written by value: {x}, due to wrong data type");
                            if (!this.DataTypes.Contains(x.TryObject?.ClassType))
                                throw new Exceptions.ScriptTypeMismatchException($"{this.Name} cannot be written by value: {x}, due to wrong data type");
                        }
                        var fnInfo = this.Set.FindCallableInfo(_this, x);
                        if ((int)accessLevel < (int)fnInfo.Item1.Level)
                            throw new InvalidOperationException($"Cannot access {fnInfo.Item1.Level} setter of {this.Name}");
                        this.Set.Call(fnInfo);
                    }
                );
            }
            return new ValueReference(this);
        } 

        public override string ToString()
        {
            return $"<variable: {this.Name}>";
        }
    }
}
