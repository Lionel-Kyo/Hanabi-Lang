using HanabiLangLib.Lexers;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace HanabiLangLib.Parses
{
    public class ParseException : Exception
    {
        public int Line { get; private set; }
        public int Pos { get; private set; }
        public string Reason { get; private set; }

        public ParseException(string message, Token token)
            : base(token != null ? $"{message}\nLine: {token.Line}" : message)
        {
            this.Line = token?.Line ?? 0;
            this.Pos = token?.Pos ?? 0;
            this.Reason = message;
        }
    }

    public class NotLambdaParseException : Exception
    {
        public NotLambdaParseException(string message, Token token)
            : base(token != null ? $"{message}\nLine: {token.Line}" : message)
        { }
    }

    public class ParseFormatNotCompleteException : ParseException
    {
        public ParseFormatNotCompleteException(string message, Token token) : base(message, token)
        { }
    }
}
