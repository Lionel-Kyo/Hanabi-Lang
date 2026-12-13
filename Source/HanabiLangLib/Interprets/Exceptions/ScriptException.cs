using HanabiLangLib.Parses;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using System.Text;
using System.Threading.Tasks;
using HanabiLangLib.Interprets.ScriptTypes;

namespace HanabiLangLib.Interprets.Exceptions
{
    public class ScriptTypeMismatchException : Exception
    {
        public ScriptTypeMismatchException(string message) : base(message) { }
    }

    public class ScriptException : ScriptClass
    {
        public ScriptException() : this("Exception", null) { }

        public ScriptException(string name, ScriptClass superClass) :
            base(name, superClass == null ? null : new List<ScriptClass> { superClass }, isStatic: false)
        {
            if (superClass == null)
            {
                this.AddFunction(OBJECT_INITIALZATION, new List<FnParameter>() { new FnParameter("this") }, args =>
                {
                    ScriptObject _this = (ScriptObject)args[0].Value;
                    _this.BuildInObject = new HanibiException(_this);

                    return ScriptValue.Null;
                });

                this.AddFunction(OBJECT_INITIALZATION, new List<FnParameter>()
                {
                    new FnParameter("this"),
                    new FnParameter("message", BasicTypes.Str)
                }, args =>
                {
                    ScriptObject _this = (ScriptObject)args[0].Value;
                    ScriptObject message = (ScriptObject)args[1].Value;
                    _this.BuildInObject = new HanibiException(_this, (string)message.BuildInObject);

                    return ScriptValue.Null;
                });

                AddVariable("Name", args =>
                {
                    ScriptObject _this = (ScriptObject)args[0].Value;
                    return new ScriptValue(((ScriptObject)args[0].Value).ClassType.Name);
                }, null, false, null);

                AddVariable("Message", args =>
                {
                    ScriptObject _this = (ScriptObject)args[0].Value;
                    return new ScriptValue(((Exception)((ScriptObject)args[0].Value).BuildInObject).Message);
                }, null, false, null);

                this.AddFunction(TO_STR, new List<FnParameter>()
                {
                    new FnParameter("this")
                }, args =>
                {
                    ScriptObject _this = (ScriptObject)args[0].Value;
                    return new ScriptValue(BasicTypes.Str.Create($"{_this.ClassType.Name}: {((Exception)_this.BuildInObject).Message}"));
                });
            }
        }
        public override ScriptObject Create() 
        { 
            var result = new ScriptObject(this);
            result.BuildInObject = new HanibiException(result);
            return result;
        }
        public ScriptObject Create(string message)
        {
            var result = new ScriptObject(this);
            result.BuildInObject = new HanibiException(result, message);
            return result;
        }

        public ScriptObject Create(Exception ex) => new ScriptObject(this, ex);
    }
}
