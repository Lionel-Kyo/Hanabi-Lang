using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

using HanabiLangLib.Interprets.ScriptTypes;

namespace HanabiLangLib.Interprets
{
    public struct ValueReference
    {
        private readonly ScriptValue directValue;
        private readonly ScriptVariable variable;
        private readonly Func<ScriptValue> getter;
        private readonly Action<ScriptValue> setter;
        public static readonly ValueReference Empty = new ValueReference();

        public ValueReference(Func<ScriptValue> getter, Action<ScriptValue> setter)
        {
            this.directValue = null;
            this.variable = null;
            this.getter = getter;
            this.setter = setter;
        }

        public ValueReference(ScriptValue value)
        {
            this.directValue = value;
            this.variable = null;
            this.getter = null;
            this.setter = null;
        }

        internal ValueReference(ScriptVariable variable)
        {
            this.directValue = null;
            this.variable = variable;
            this.getter = null;
            this.setter = null;
        }

        public bool IsEmpty => directValue == null && variable == null && getter == null && setter == null;

        public ScriptValue Ref
        {
            get
            {
                if (directValue != null)
                    return directValue;
                if (variable != null)
                    return variable.Value;
                return getter();
            }
            set
            {
                if (variable != null)
                    variable.SetDirectValue(value);
                else if (setter != null)
                    setter(value);
                else
                    throw new SystemException("Target cannot be assigned");
            }
        }
    }
}
