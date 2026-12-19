using HanabiLangLib.Lexers;
using HanabiLangLib.Parses.Nodes;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace HanabiLangLib.Interprets.Exceptions
{
    public class InterpretException : SystemException
    {
        public int Line { get; private set; }
        public int Pos { get; private set; }
        public string Reason { get; private set; }

        public InterpretException(string message, AstNode token)
            : base(token != null && token.Line > 0 ? $"{message}\nLine: {token.Line}" : message)
        {
            this.Line = token?.Line ?? 0;
            this.Pos = token?.Pos ?? 0;
            this.Reason = message;
        }

        public InterpretException(string message, AstNode token, Exception innerException)
            : base(token != null && token.Line > 0 ? $"{message}\nLine: {token.Line}" : message, innerException)
        {
            this.Line = token?.Line ?? 0;
            this.Pos = token?.Pos ?? 0;
            this.Reason = message;
        }
    }
}
