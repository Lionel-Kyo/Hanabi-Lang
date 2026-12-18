using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Linq.Expressions;
using System.Net.NetworkInformation;
using System.Runtime.CompilerServices;
using System.Text;
using System.Threading.Tasks;
using System.Xml.Linq;
using HanabiLangLib.Interprets;
using HanabiLangLib.Interprets.Exceptions;
using HanabiLangLib.Interprets.Json5Converter;
using HanabiLangLib.Lexers;
using HanabiLangLib.Parses.Nodes;

namespace HanabiLangLib.Parses
{
    public class Parser
    {
        private const bool DISABLE_ARROW_IF = true;
        private const bool DISABLE_ARROW_LOOP = true;

        private List<Token> tokens { get; set; }
        private int currentTokenIndex { get; set; }
        private List<AstNode> nodes { get; }

        private bool HasToken => this.currentTokenIndex < this.tokens.Count;
        private Token CurrentToken => this.tokens[this.currentTokenIndex];
        private Token LastToken => this.currentTokenIndex > 0 ? this.tokens[this.currentTokenIndex - 1] : null;

        private bool IsLambdaLookahead(int openParenIndex)
        {
            if (openParenIndex < 0 || openParenIndex >= this.tokens.Count ||
                this.tokens[openParenIndex].Type != TokenType.OPEN_ROUND_BRACKET)
                return false;

            int depth = 0;
            int idx = openParenIndex;
            while (idx < this.tokens.Count)
            {
                var t = this.tokens[idx].Type;
                if (t == TokenType.OPEN_ROUND_BRACKET)
                    depth++;
                else if (t == TokenType.CLOSE_ROUND_BRACKET)
                {
                    depth--;
                    if (depth == 0)
                    {
                        idx++;
                        break;
                    }
                }
                idx++;
            }

            if (depth != 0 || idx >= this.tokens.Count)
                return false;

            var next = this.tokens[idx].Type;
            return next == TokenType.DOUBLE_ARROW || next == TokenType.SINGLE_ARROW;
        }

        private static T WithLoc<T>(T node, Token token) where T : AstNode
        {
            if (token != null)
                node.SetLocation(token.Pos, token.Line);
            return node;
        }

        private static T WithLoc<T>(T node, AstNode source) where T : AstNode
        {
            if (source != null)
                node.SetLocation(source.Pos, source.Line);
            return node;
        }

        private Stack<ParseScope> parseScopes;

        public Parser(IEnumerable<Token> tokens)
        {
            this.nodes = new List<AstNode>();
            this.tokens = (tokens is List<Token>) ? (List<Token>)tokens : tokens.ToList();
            this.parseScopes = new Stack<ParseScope>();
        }

        public AbstractSyntaxTree Parse()
        {
            var ast = new AbstractSyntaxTree();

            while (this.currentTokenIndex < this.tokens.Count)
            {
                var child = this.ParseChild();

                if (child != null)
                    this.nodes.Add(child);
            }

            ast.Nodes = this.nodes;

            return ast;
        }

        public static string ExceptionToString(Exception ex)
        {
            return Interpreter.ExceptionToString(ex);
        }

        // Expressions
        private AstNode Factor(bool skipIndexer, bool skipArrowFn)
        {
            var currentToken = this.tokens[this.currentTokenIndex];
            switch (currentToken.Type)
            {
                case TokenType.IDENTIFIER:
                    if (!skipArrowFn && this.currentTokenIndex + 1 < this.tokens.Count &&
                        this.tokens[this.currentTokenIndex + 1].Type == TokenType.DOUBLE_ARROW)
                    {
                        return FnDefinition(false, AccessibilityLevel.Public, true, true);
                    }
                    break;
                case TokenType.INT:
                    {
                        this.Expect(TokenType.INT);
                        var i64Text = currentToken.Raw.Replace("_", "");
                        var isPositive = i64Text.Length > 0 && i64Text[0] == '-' ? false : true;
                        var i64TrimSignText = i64Text.TrimStart('+', '-');

                        long value;
                        if (i64TrimSignText.StartsWith("0x", StringComparison.InvariantCultureIgnoreCase))
                        {
                            value = Convert.ToInt64(i64TrimSignText.Substring(2), 16);
                        }
                        else if (i64TrimSignText.StartsWith("0o", StringComparison.InvariantCultureIgnoreCase))
                        {
                            value = Convert.ToInt64(i64TrimSignText.Substring(2), 8);
                        }
                        else if (i64TrimSignText.StartsWith("0b", StringComparison.InvariantCultureIgnoreCase))
                        {
                            value = Convert.ToInt64(i64TrimSignText.Substring(2), 2);
                        }
                        else if (long.TryParse(i64TrimSignText, NumberStyles.Integer, CultureInfo.InvariantCulture, out value))
                        {
                        }
                        else
                        {
                            throw new FormatException($"Invalid integer format '{i64Text}' at line {currentToken.Line}, position {currentToken.Pos}");
                        }
                        if (!isPositive)
                            value = -value;
                        return new InterpretedIntNode(new ScriptValue(value), currentToken.Pos, currentToken.Line);
                    }
                case TokenType.FLOAT:
                    {
                        this.Expect(TokenType.FLOAT);
                        var f64Text = currentToken.Raw.Replace("_", "");
                        var isPositive = f64Text.Length > 0 && f64Text[0] == '-' ? false : true;
                        var i64TrimSignText = f64Text.TrimStart('+', '-');

                        if (double.TryParse(f64Text, NumberStyles.Float, CultureInfo.InvariantCulture, out double f))
                            return new InterpretedFloatNode(new ScriptValue(f), currentToken.Pos, currentToken.Line);
                        throw new FormatException($"Invalid float format '{f64Text}' at line {currentToken.Line}, position {currentToken.Pos}");
                    }
                case TokenType.STRING:
                    this.Expect(TokenType.STRING);
                    return new ConstValueNode(new ScriptValue(currentToken.Raw), currentToken.Pos, currentToken.Line);
                case TokenType.INTERPOLATED_STRING:
                    {
                        InterpolatedStringToken interpolatedToken = (InterpolatedStringToken)this.Expect(TokenType.INTERPOLATED_STRING);

                        List<string> texts = new List<string>();
                        var tokenQueue = new Queue<List<Token>>(interpolatedToken.InterpolatedTokens);

                        Queue<AstNode> interpolatedNodes = new Queue<AstNode>();
                        foreach (string str in interpolatedToken.Texts)
                        {
                            if (str == null)
                            {
                                var tokens = tokenQueue.Dequeue();
                                Parser parser = new Parser(tokens);
                                var interpolatedNode = parser.Expression();
                                if (parser.HasToken)
                                    throw new ParseException($"Cannot end with {parser.tokens[parser.currentTokenIndex].Raw} in a interpolated string",
                                        parser.tokens[parser.currentTokenIndex]);
                                if (interpolatedNode is ConstValueNode)
                                {
                                    if (texts.Count > 0 && texts[texts.Count - 1] != null)
                                        texts[texts.Count - 1] += ((ConstValueNode)interpolatedNode).Value.ToString();
                                    else
                                        texts.Add(str);
                                }
                                else
                                {
                                    texts.Add(null);
                                    interpolatedNodes.Enqueue(interpolatedNode);
                                }
                            }
                            else
                            {
                                if (texts.Count > 0 && texts[texts.Count - 1] != null)
                                    texts[texts.Count - 1] += str;
                                else
                                    texts.Add(str);
                            }
                        }

                        if (texts.Count == 1 && interpolatedNodes.Count <= 0)
                        {
                            return new ConstValueNode(new ScriptValue(texts[0]), currentToken.Pos, currentToken.Line);
                        }
                        return new InterpolatedStringNode(texts, interpolatedNodes, currentToken.Pos, currentToken.Line);
                    }
                case TokenType.TRUE:
                    this.Expect(TokenType.TRUE);
                    return new ConstValueNode(new ScriptValue(true), currentToken.Pos, currentToken.Line);
                case TokenType.FALSE:
                    this.Expect(TokenType.FALSE);
                    return new ConstValueNode(new ScriptValue(false), currentToken.Pos, currentToken.Line);
                case TokenType.NULL:
                    this.Expect(TokenType.NULL);
                    return new ConstValueNode(ScriptValue.Null, currentToken.Pos, currentToken.Line);
                case TokenType.OPEN_ROUND_BRACKET:
                    {
                        if (IsLambdaLookahead(this.currentTokenIndex))
                        {
                            return FnDefinition(false, AccessibilityLevel.Public, true, false);
                        }
                        this.Expect(TokenType.OPEN_ROUND_BRACKET);
                        var expression = this.Expression();
                        this.Expect(TokenType.CLOSE_ROUND_BRACKET);
                        return expression;
                    }
                case TokenType.OPERATOR:
                    {
                        // Prefix increment/decrement
                        if (currentToken.Raw == "++" || currentToken.Raw == "--")
                        {
                            this.Expect(TokenType.OPERATOR);
                            var expression = this.TermDot(skipIndexer, skipArrowFn);
                            return WithLoc(new UnaryNode(expression, $"^{currentToken.Raw}"), currentToken);
                        }
                        throw new ParseException(
                            "Unexpected token: " + currentToken.Raw + ", " + currentToken.Type,
                            currentToken);
                    }
                case TokenType.OPEN_SQURE_BRACKET:
                    {
                        List<AstNode> elements = new List<AstNode>();

                        this.Expect(TokenType.OPEN_SQURE_BRACKET);

                        bool isAllConstNode = true;
                        while (this.HasToken && this.CurrentToken.Type != TokenType.CLOSE_SQURE_BRACKET)
                        {
                            var itemNode = this.Expression();
                            elements.Add(itemNode);
                            if (!(itemNode is ConstValueNode))
                                isAllConstNode = false;

                            if (HasToken && CurrentToken.Type == TokenType.CLOSE_SQURE_BRACKET)
                                break;
                            else if (HasToken && CurrentToken.Type == TokenType.COMMA)
                                Expect(TokenType.COMMA);
                            else
                                throw new ParseFormatNotCompleteException("List expected ',' or ']'", this.tokens[this.currentTokenIndex - 1]);
                        }

                        this.Expect(TokenType.CLOSE_SQURE_BRACKET);

                        var listNode = isAllConstNode ? 
                            new InterpretedListNode(new ScriptValue(elements.Select(n => ((ConstValueNode)n).Value).ToList()), currentToken.Pos, currentToken.Line) : 
                            (AstNode)WithLoc(new ListNode(elements), currentToken);

                        return CheckIndexerAccess(listNode);
                    }
                case TokenType.OPEN_CURLY_BRACKET:
                    {
                        var keyValues = new List<Tuple<AstNode, AstNode>>();

                        this.Expect(TokenType.OPEN_CURLY_BRACKET);

                        bool isAllConstNode = true;
                        while (this.HasToken && CurrentToken.Type != TokenType.CLOSE_CURLY_BRACKET)
                        {
                            AstNode key;
                            if (CurrentToken.Type == TokenType.IDENTIFIER &&
                                this.currentTokenIndex + 1 < this.tokens.Count &&
                                this.tokens[this.currentTokenIndex + 1].Type == TokenType.COLON)
                            {
                                Token keyTok = this.Expect(TokenType.IDENTIFIER);
                                key = new ConstValueNode(new ScriptValue(keyTok.Raw), keyTok.Pos, keyTok.Line);
                            }
                            else
                            {
                                key = this.Expression();
                            }
                            this.Expect(TokenType.COLON);
                            AstNode value = this.Expression();
                            keyValues.Add(Tuple.Create(key, value));
                            if (!(key is ConstValueNode) || !(value is ConstValueNode))
                                isAllConstNode = false;

                            if (this.HasToken && CurrentToken.Type == TokenType.CLOSE_CURLY_BRACKET)
                                break;
                            else if (this.HasToken && CurrentToken.Type == TokenType.COMMA)
                                Expect(TokenType.COMMA);
                            else
                                throw new ParseFormatNotCompleteException("Dict expected ',' or '}'", this.tokens[this.currentTokenIndex - 1]);
                        }

                        this.Expect(TokenType.CLOSE_CURLY_BRACKET);

                        AstNode dictNode;
                        if (isAllConstNode)
                        {
                            var constDict = new Dictionary<ScriptValue, ScriptValue>(keyValues.Count);
                            foreach (var kv in keyValues)
                            {
                                constDict[((ConstValueNode)kv.Item1).Value] = ((ConstValueNode)kv.Item2).Value;
                            }
                            dictNode = new InterpretedDictNode(new ScriptValue(constDict), currentToken.Pos, currentToken.Line);
                        }
                        else
                        {
                            dictNode = WithLoc(new DictNode(keyValues), currentToken);
                        }

                        return dictNode;
                    }
                case TokenType.KEYWORD:
                    if (currentToken.Raw == "this" || currentToken.Raw == "super")
                        return this.Identifier(skipIndexer);
                    else if (currentToken.Raw == "catch")
                        return this.CatchExpression();
                    else if (currentToken.Raw == "await")
                    {
                        this.Expect(TokenType.KEYWORD);
                        return WithLoc(new AwaitNode(this.TermDot(skipIndexer, skipArrowFn)), currentToken);
                    }
                    else if (currentToken.Raw == "async")
                    {
                        this.Expect(TokenType.KEYWORD);
                        if (!this.HasToken)
                            throw new ParseFormatNotCompleteException("Expected lambda parameters after 'async'", currentToken);
                        if (this.CurrentToken.Type == TokenType.IDENTIFIER)
                            return this.FnDefinition(false, AccessibilityLevel.Public, true, true, isAsync: true);
                        if (this.CurrentToken.Type == TokenType.OPEN_ROUND_BRACKET)
                            return this.FnDefinition(false, AccessibilityLevel.Public, true, false, isAsync: true);
                        throw new ParseException($"Unexpected token '{this.CurrentToken.Raw}' after 'async'", this.CurrentToken);
                    }
                    throw new ParseException($"Unexpected keyword: {currentToken.Raw}", currentToken);
                default:
                    break;
            }
            return this.Identifier(skipIndexer);
        }

        private AstNode TermDot(bool skipIndexer, bool skipArrowFn)
        {
            var left = this.Factor(skipIndexer, skipArrowFn);

            while (HasToken &&
                ((CurrentToken.Type == TokenType.OPERATOR && (CurrentToken.Raw == "++" || CurrentToken.Raw == "--")) ||
                (CurrentToken.Type == TokenType.DOT || CurrentToken.Type == TokenType.QUESTION_DOT ||
                CurrentToken.Type == TokenType.OPEN_ROUND_BRACKET || CurrentToken.Type == TokenType.QUESTION_OPEN_ROUND_BRACKET ||
                (!skipIndexer && (CurrentToken.Type == TokenType.OPEN_SQURE_BRACKET || CurrentToken.Type == TokenType.QUESTION_OPEN_SQURE_BRACKET)))))
            {
                if (CurrentToken.Type == TokenType.OPERATOR && (CurrentToken.Raw == "++" || CurrentToken.Raw == "--"))
                {
                    var currentToken = CurrentToken;
                    this.Expect(TokenType.OPERATOR);
                    left = WithLoc(new UnaryNode(left, $"{currentToken.Raw}$"), currentToken);
                }
                else if (CurrentToken.Type == TokenType.DOT)
                {
                    var dotToken = this.Expect(TokenType.DOT);
                    left = WithLoc(new ExpressionNode(left, this.Factor(skipIndexer, skipArrowFn), "."), dotToken);
                }
                else if (CurrentToken.Type == TokenType.QUESTION_DOT)
                {
                    var dotToken = this.Expect(TokenType.QUESTION_DOT);
                    left = WithLoc(new ExpressionNode(left, this.Factor(skipIndexer, skipArrowFn), "?."), dotToken);
                }
                // Function call
                else if (CurrentToken.Type == TokenType.OPEN_ROUND_BRACKET || CurrentToken.Type == TokenType.QUESTION_OPEN_ROUND_BRACKET)
                {
                    left = FunctionCall(left);
                }
                // Indexer
                else if (!skipIndexer && (CurrentToken.Type == TokenType.OPEN_SQURE_BRACKET || CurrentToken.Type == TokenType.QUESTION_OPEN_SQURE_BRACKET))
                {
                    left = this.CheckIndexerAccess(left);
                }
            }

            return left;
        }

        private AstNode TermArithmetic1(bool skipIndexer, bool skipArrowFn)
        {
            var left = this.TermDot(skipIndexer, skipArrowFn);

            if (HasToken && CurrentToken.Type == TokenType.OPERATOR && CurrentToken.Raw == "**")
            {
                var currentToken = CurrentToken;
                this.Expect(TokenType.OPERATOR);
                left = WithLoc(new ExpressionNode(left, this.TermUnary(skipIndexer, skipArrowFn), currentToken.Raw), currentToken);
            }

            return left;
        }

        private AstNode TermUnary(bool skipIndexer, bool skipArrowFn)
        {
            if (HasToken && CurrentToken.Type == TokenType.OPERATOR)
            {
                var currentToken = CurrentToken;
                switch (currentToken.Raw)
                {
                    case "~":
                    case "!":
                    case "+":
                    case "-":
                    case "*":
                        this.Expect(TokenType.OPERATOR);
                        return WithLoc(new UnaryNode(this.TermUnary(skipIndexer, skipArrowFn), currentToken.Raw), currentToken);
                }
            }
            return this.TermArithmetic1(skipIndexer, skipArrowFn);
        }

        private AstNode TermArithmetic2(bool skipIndexer, bool skipArrowFn)
        {
            var left = this.TermUnary(skipIndexer, skipArrowFn);

            while (HasToken &&
                (CurrentToken.Raw == "*" || CurrentToken.Raw == "/" || CurrentToken.Raw == "%"))
            {
                var currentToken = CurrentToken;
                this.Expect(TokenType.OPERATOR);
                left = WithLoc(new ExpressionNode(left, this.TermUnary(skipIndexer, skipArrowFn), currentToken.Raw), currentToken);
            }

            return left;
        }

        private AstNode TermArithmetic3(bool skipIndexer, bool skipArrowFn)
        {
            var left = this.TermArithmetic2(skipIndexer, skipArrowFn);

            while (HasToken &&
                (CurrentToken.Raw == "+" || CurrentToken.Raw == "-"))
            {
                var currentToken = CurrentToken;
                this.Expect(TokenType.OPERATOR);
                left = WithLoc(new ExpressionNode(left, this.TermArithmetic2(skipIndexer, skipArrowFn), currentToken.Raw), currentToken);
            }

            return left;
        }

        private AstNode TermShift(bool skipIndexer, bool skipArrowFn)
        {
            var left = this.TermArithmetic3(skipIndexer, skipArrowFn);

            while (HasToken && (CurrentToken.Raw == "<<" || CurrentToken.Raw == ">>"))
            {
                var currentToken = CurrentToken;
                this.Expect(TokenType.OPERATOR);
                left = WithLoc(new ExpressionNode(left, this.TermArithmetic3(skipIndexer, skipArrowFn), currentToken.Raw), currentToken);
            }

            return left;
        }

        private AstNode TermComparative(bool skipIndexer, bool skipArrowFn)
        {
            var left = this.TermShift(skipIndexer, skipArrowFn);

            while (HasToken &&
                (CurrentToken.Raw == ">=" || CurrentToken.Raw == "<=" ||
                 CurrentToken.Raw == ">" || CurrentToken.Raw == "<" ||
                 CurrentToken.Raw == "is" || CurrentToken.Raw == "is not"))
            {
                var currentToken = CurrentToken;
                this.Expect(TokenType.OPERATOR);
                left = WithLoc(new ExpressionNode(left, this.TermShift(skipIndexer, skipArrowFn), currentToken.Raw), currentToken);
            }

            return left;
        }

        private AstNode TermEqual(bool skipIndexer, bool skipArrowFn)
        {
            var left = this.TermComparative(skipIndexer, skipArrowFn);

            while (HasToken &&
                (CurrentToken.Raw == "==" || CurrentToken.Raw == "!="))
            {
                var currentToken = CurrentToken;
                this.Expect(TokenType.OPERATOR);
                left = WithLoc(new ExpressionNode(left, this.TermComparative(skipIndexer, skipArrowFn), currentToken.Raw), currentToken);
            }

            return left;
        }

        private AstNode TermBitwiseAnd(bool skipIndexer, bool skipArrowFn)
        {
            var left = this.TermEqual(skipIndexer, skipArrowFn);

            while (HasToken &&
                (CurrentToken.Raw == "&"))
            {
                var currentToken = CurrentToken;
                this.Expect(TokenType.OPERATOR);
                left = WithLoc(new ExpressionNode(left, this.TermEqual(skipIndexer, skipArrowFn), currentToken.Raw), currentToken);
            }

            return left;
        }

        private AstNode TermXor(bool skipIndexer, bool skipArrowFn)
        {
            var left = this.TermBitwiseAnd(skipIndexer, skipArrowFn);

            while (HasToken &&
                (CurrentToken.Raw == "^"))
            {
                var currentToken = CurrentToken;
                this.Expect(TokenType.OPERATOR);
                left = WithLoc(new ExpressionNode(left, this.TermBitwiseAnd(skipIndexer, skipArrowFn), currentToken.Raw), currentToken);
            }

            return left;
        }

        private AstNode TermBitwiseOr(bool skipIndexer, bool skipArrowFn)
        {
            var left = this.TermXor(skipIndexer, skipArrowFn);

            while (HasToken &&
                (CurrentToken.Raw == "|"))
            {
                var currentToken = CurrentToken;
                this.Expect(TokenType.OPERATOR);
                left = WithLoc(new ExpressionNode(left, this.TermXor(skipIndexer, skipArrowFn), currentToken.Raw), currentToken);
            }

            return left;
        }

        private AstNode TermAnd(bool skipIndexer, bool skipArrowFn)
        {
            var left = this.TermBitwiseOr(skipIndexer, skipArrowFn);

            while (HasToken &&
                (CurrentToken.Raw == "&&"))
            {
                var currentToken = CurrentToken;
                this.Expect(TokenType.OPERATOR);
                left = WithLoc(new ExpressionNode(left, this.TermBitwiseOr(skipIndexer, skipArrowFn), currentToken.Raw), currentToken);
            }

            return left;
        }

        private AstNode TermOr(bool skipIndexer, bool skipArrowFn)
        {
            var left = this.TermAnd(skipIndexer, skipArrowFn);

            while (HasToken &&
                (CurrentToken.Raw == "||"))
            {
                var currentToken = CurrentToken;
                this.Expect(TokenType.OPERATOR);
                left = WithLoc(new ExpressionNode(left, this.TermAnd(skipIndexer, skipArrowFn), currentToken.Raw), currentToken);
            }

            return left;
        }

        private AstNode TermNullCoalescing(bool skipIndexer, bool skipArrowFn)
        {
            var left = this.TermOr(skipIndexer, skipArrowFn);

            while (HasToken &&
                (CurrentToken.Raw == "??"))
            {
                var currentToken = CurrentToken;
                this.Expect(TokenType.OPERATOR);
                left = WithLoc(new ExpressionNode(left, this.TermOr(skipIndexer, skipArrowFn), currentToken.Raw), currentToken);
            }

            return left;
        }

        private AstNode Expression(bool skipIndexer = false, bool skipEquals = false, bool skipArrowFn = false)
        {
            if (!HasToken)
                throw new ParseFormatNotCompleteException("Format is not complete", LastToken);

            var left = this.TermNullCoalescing(skipIndexer, skipArrowFn);

            if (!HasToken)
                return left;

            Token currentToken = this.CurrentToken;
            string currentRaw = currentToken.Raw;

            if (this.HasToken &&
                currentToken.Type == TokenType.QUESTION_MARK)
            {
                var condition = left;
                this.Expect(TokenType.QUESTION_MARK);
                var consequent = this.Expression();
                this.Expect(TokenType.COLON);
                var alternative = this.Expression();
                left = WithLoc(new TernaryNode(condition, consequent, alternative), currentToken);
            }

            if (this.HasToken &&
                (currentRaw == "+=" || currentRaw == "-=" || currentRaw == "*=" || currentRaw == "/=" || currentRaw == "%="))
            {
                this.Expect(TokenType.OPERATOR);

                return WithLoc(new VariableAssignmentNode(left, WithLoc(new ExpressionNode(left, this.Expression(), currentRaw.TrimEnd('=')), currentToken)), currentToken);
            }

            if (!skipEquals && currentToken.Type == TokenType.EQUALS)
            {
                this.Expect(TokenType.EQUALS);
                if (left is ListNode)
                    return WithLoc(new VariableAssignmentNode(((ListNode)left).Elements, this.Expression()), currentToken);
                else
                    return WithLoc(new VariableAssignmentNode(left, this.Expression()), currentToken);
            }

            if (currentToken.Type == TokenType.SEMI_COLON)
            {
                this.Expect(TokenType.SEMI_COLON);
                return left;
            }

            return left;
        }

        private AstNode ParseTypes()
        {
            List<AstNode> types = new List<AstNode> { TermDot(true, true) };
            if (HasToken && (this.CurrentToken.Type == TokenType.QUESTION_MARK))
            {
                var token = this.Expect(TokenType.QUESTION_MARK);
                // null
                types.Add(new ConstValueNode(ScriptValue.Null, token.Pos, token.Line));
            }

            while (HasToken && (this.CurrentToken.Raw == "|"))
            {
                this.Expect(TokenType.OPERATOR);
                types.Add(TermDot(true, true));
                if (HasToken && (this.CurrentToken.Type == TokenType.QUESTION_MARK))
                {
                    var token = this.Expect(TokenType.QUESTION_MARK);
                    types.Add(new ConstValueNode(ScriptValue.Null, token.Pos, token.Line));
                }
            }
            return WithLoc(new TypeNode(types), LastToken);
        }


        private AstNode VariableDefinition(bool constant, bool isStatic, AccessibilityLevel level)
        {
            bool isClassMember = this.parseScopes.Count > 0 && this.parseScopes.Peek() == ParseScope.Class;

            if (constant)
                isStatic = true;

            if (!isClassMember)
                isStatic = true;

            Token keywordToken = this.Expect(TokenType.KEYWORD);

            List<string> variableNames = new List<string>();

            bool hasSquareBracket = false;
            if (this.HasToken && this.CurrentToken.Type == TokenType.OPEN_SQURE_BRACKET)
            {
                this.Expect(TokenType.OPEN_SQURE_BRACKET);
                hasSquareBracket = true;
            }
            while (this.HasToken && this.CurrentToken.Type == TokenType.IDENTIFIER)
            {
                variableNames.Add(this.CurrentToken.Raw);
                this.Expect(TokenType.IDENTIFIER);
                if (this.HasToken && this.CurrentToken.Type != TokenType.COMMA)
                    break;
                this.Expect(TokenType.COMMA);
            }
            if (hasSquareBracket)
            {
                this.Expect(TokenType.CLOSE_SQURE_BRACKET);
            }
            if (variableNames.Count == 0)
            {
                throw new ParseException("Expected variable name", this.HasToken ? this.CurrentToken : keywordToken);
            }

            // Check if datatype defined
            AstNode dataType = null;
            if (this.HasToken && this.CurrentToken.Type == TokenType.COLON)
            {
                this.Expect(TokenType.COLON);
                dataType = this.ParseTypes();
                if (this.HasToken && this.CurrentToken.Type == TokenType.COMMA)
                {
                    throw new ParseException("Variable can only define one type each time", this.CurrentToken);
                }
            }

            // check if it is get set variable
            AccessibilityLevel? lastLevel = null;
            FnDefineNode getFn = null;
            FnDefineNode setFn = null;
            if (this.HasToken && this.CurrentToken.Type == TokenType.EQUALS)
            {
                this.Expect(TokenType.EQUALS);

                List<AstNode> toDefined = new List<AstNode>() { this.Expression() };

                while (this.HasToken && this.CurrentToken.Type == TokenType.COMMA)
                {
                    this.Expect(TokenType.COMMA);
                    toDefined.Add(this.Expression());
                }
                if (toDefined.Count == 1)
                {
                    var valueNode1 = new VariableDefinitionNode(variableNames, toDefined[0], dataType, null, null, constant, isStatic, level, keywordToken.Pos, keywordToken.Line);
                    return valueNode1;
                }
                if (variableNames.Count != toDefined.Count)
                    throw new ParseException($"Cannot define {toDefined.Count} values to {variableNames.Count} variable{(variableNames.Count > 1 ? "s" : "")}", LastToken);
                
                var valueNode2 = new VariableDefinitionNode(variableNames, new ListNode(toDefined), dataType, null, null, constant, isStatic, level, keywordToken.Pos, keywordToken.Line);
                return valueNode2;
            }
            else if (this.HasToken && this.CurrentToken.Type == TokenType.OPEN_CURLY_BRACKET)
            {
                this.Expect(TokenType.OPEN_CURLY_BRACKET);
                while (this.HasToken &&
                    this.CurrentToken.Type == TokenType.IDENTIFIER ||
                    this.CurrentToken.Type == TokenType.KEYWORD)
                {
                    var keyword = this.CurrentToken.Raw;
                    this.Expect(TokenType.IDENTIFIER, TokenType.KEYWORD);

                    // Body.Count = 0 : Auto Implemented
                    List<AstNode> body = new List<AstNode>();
                    if (keyword.Equals("public") || keyword.Equals("protected") ||
                            keyword.Equals("private"))
                    {
                        if (lastLevel.HasValue)
                            throw new ParseException("Cannot redefine accessibility levels", this.tokens[this.currentTokenIndex - 1]);
                        lastLevel = ToAccessibilityLevel(keyword);
                    }
                    else if (keyword.Equals("get") || keyword.Equals("set"))
                    {
                        bool isGet = keyword.Equals("get");
                        if (isGet && getFn != null)
                            throw new ParseException($"Cannot redefine get function", this.tokens[this.currentTokenIndex - 1]);
                        if (!isGet && setFn != null)
                            throw new ParseException($"Cannot redefine set function", this.tokens[this.currentTokenIndex - 1]);

                        if (HasToken && CurrentToken.Type == TokenType.DOUBLE_ARROW)
                        {
                            this.parseScopes.Push(ParseScope.Fn);
                            this.Expect(TokenType.DOUBLE_ARROW);
                            var fnBody = this.ParseChild();

                            if (isGet)
                                body.Add(new ReturnNode(fnBody));
                            else
                                body.Add(fnBody);
                            this.parseScopes.Pop();
                        }
                        else if (HasToken && CurrentToken.Type == TokenType.OPEN_CURLY_BRACKET)
                        {
                            this.parseScopes.Push(ParseScope.Fn);
                            this.Expect(TokenType.OPEN_CURLY_BRACKET);

                            while (HasToken && CurrentToken.Type != TokenType.CLOSE_CURLY_BRACKET)
                            {
                                AstNode child = this.ParseChild();
                                if (child != null)
                                    body.Add(child);
                            }

                            this.Expect(TokenType.CLOSE_CURLY_BRACKET);
                            this.parseScopes.Pop();
                        }
                        else
                        {
                            this.Expect(TokenType.SEMI_COLON);
                        }

                        if (lastLevel.HasValue && (int)lastLevel.Value <= (int)level)
                        {
                            throw new ParseException($"Cannot define getter/setter with the same or a larger accessibility level",
                                this.tokens[this.currentTokenIndex - 1]);
                        }

                        if (isGet)
                        {
                            var parameters = new List<FnDefineParameter>();
                            if (isClassMember && !isStatic)
                            {
                                parameters.Add(new FnDefineParameter("this", null));
                            }
                            getFn = new FnDefineStatementNode($"get_{string.Join("_", variableNames)}", parameters, dataType, body, isStatic, lastLevel ?? level);
                        }
                        else
                        {
                            var parameters = new List<FnDefineParameter>() { new FnDefineParameter("value", dataType) };
                            if (isClassMember && !isStatic)
                            {
                                parameters.Insert(0, new FnDefineParameter("this", null));
                            }
                            setFn = new FnDefineStatementNode($"set_{string.Join("_", variableNames)}", parameters, new ConstValueNode(ScriptValue.Null, keywordToken.Pos, keywordToken.Line), body, isStatic, lastLevel ?? level);
                        }
                        lastLevel = null;
                    }
                    else
                    {
                        throw new ParseException($"Unexpected keyword {keyword}", this.tokens[this.currentTokenIndex - 1]);
                    }
                }
                this.Expect(TokenType.CLOSE_CURLY_BRACKET);
            }
            else if (this.HasToken && this.CurrentToken.Type == TokenType.DOUBLE_ARROW)
            {
                this.Expect(TokenType.DOUBLE_ARROW);
                var fnBody = new ReturnNode(this.ParseChild());

                var parameters = new List<FnDefineParameter>();
                if (isClassMember && !isStatic)
                {
                    parameters.Add(new FnDefineParameter("this", null));
                }
                getFn = new FnDefineStatementNode($"get_{string.Join("_", variableNames)}", parameters, dataType, new List<AstNode>() { fnBody }, isStatic, level);
            }
            else
            {
                throw new ParseException("Unexpected Variable format.", this.HasToken ? this.CurrentToken : this.LastToken);
            }

            if (getFn != null && setFn != null)
            {
                if (getFn.Body.Count > 0 && setFn.Body.Count == 0)
                    throw new ParseException("Setter is auto-implemented variable but Getter is not", this.tokens[this.currentTokenIndex - 1]);
                else if (setFn.Body.Count > 0 && getFn.Body.Count == 0)
                    throw new ParseException("Getter is auto-implemented variable but Setter is not", this.tokens[this.currentTokenIndex - 1]);

                if (constant)
                    throw new ParseException("Constant cannot have Setter", this.tokens[this.currentTokenIndex - 1]);
            }

            var node = new VariableDefinitionNode(variableNames, null, dataType, getFn, setFn, constant, isStatic, level, keywordToken.Pos, keywordToken.Line);
            return node;
        }

        private AstNode IfStatement()
        {
            Token keywordToken = this.Expect(TokenType.KEYWORD);

            var condition = this.Expression();
            List<AstNode> thenBody = new List<AstNode>();
            List<AstNode> elseBody = new List<AstNode>();

            if (!DISABLE_ARROW_IF && HasToken && CurrentToken.Type == TokenType.DOUBLE_ARROW)
            {
                this.parseScopes.Push(ParseScope.Condition);
                this.Expect(TokenType.DOUBLE_ARROW);
                AstNode child = this.ParseChild();
                if (child != null)
                    thenBody.Add(child);
                this.parseScopes.Pop();
            }
            else
            {
                this.parseScopes.Push(ParseScope.Condition);
                this.Expect(TokenType.OPEN_CURLY_BRACKET);

                while (HasToken && CurrentToken.Type != TokenType.CLOSE_CURLY_BRACKET)
                {
                    AstNode child = this.ParseChild();
                    if (child != null)
                        thenBody.Add(child);
                }

                this.Expect(true, TokenType.CLOSE_CURLY_BRACKET);
                this.parseScopes.Pop();
            }

            if (HasToken && this.CurrentToken.Raw == "else")
            {
                this.currentTokenIndex++;

                if (HasToken && this.CurrentToken.Raw == "if")
                {
                    elseBody.Add(this.IfStatement());
                }
                else
                {
                    if (!DISABLE_ARROW_IF && HasToken && CurrentToken.Type == TokenType.DOUBLE_ARROW)
                    {
                        this.parseScopes.Push(ParseScope.Condition);
                        this.Expect(TokenType.DOUBLE_ARROW);
                        AstNode child = this.ParseChild();
                        if (child != null)
                            elseBody.Add(child);
                        this.parseScopes.Pop();
                    }
                    else
                    {
                        this.parseScopes.Push(ParseScope.Condition);
                        this.Expect(TokenType.OPEN_CURLY_BRACKET);

                        while (HasToken && CurrentToken.Type != TokenType.CLOSE_CURLY_BRACKET)
                        {
                            AstNode child = this.ParseChild();
                            if (child != null)
                                elseBody.Add(child);
                        }

                        this.Expect(true, TokenType.CLOSE_CURLY_BRACKET);
                        this.parseScopes.Pop();
                    }
                }
            }

            return WithLoc(new IfNode(condition, thenBody, elseBody), keywordToken);
        }
        private void OutTryCatchBody(List<AstNode> body)
        {
            this.parseScopes.Push(ParseScope.TryCatchFinally);
            this.Expect(TokenType.OPEN_CURLY_BRACKET);

            while (HasToken && CurrentToken.Type != TokenType.CLOSE_CURLY_BRACKET)
            {
                AstNode child = this.ParseChild();
                if (child != null)
                    body.Add(child);
            }

            this.Expect(true, TokenType.CLOSE_CURLY_BRACKET);
            this.parseScopes.Pop();
        }

        private AstNode TryCatchStatement()
        {
            Token tryToken = this.Expect(TokenType.KEYWORD);
            List<AstNode> tryBody = new List<AstNode>();
            List<CatchNode> catchNodes = null;
            List<AstNode> finallyBody = null;

            OutTryCatchBody(tryBody);

            while (HasToken && CurrentToken.Raw.Equals("catch"))
            {
                Token catchToken = this.Expect(TokenType.KEYWORD);
                if (HasToken && CurrentToken.Type == TokenType.OPEN_ROUND_BRACKET)
                    this.Expect(TokenType.OPEN_ROUND_BRACKET);

                string paramName = "";
                AstNode paramType = null;

                bool hasParam = HasToken && CurrentToken.Type == TokenType.IDENTIFIER;
                if (hasParam)
                {
                    paramName = CurrentToken.Raw;
                    this.Expect(TokenType.IDENTIFIER);

                    if (HasToken && CurrentToken.Type == TokenType.COLON)
                    {
                        this.Expect(TokenType.COLON);
                        paramType = this.ParseTypes();
                    }
                }

                if (HasToken && CurrentToken.Type == TokenType.CLOSE_ROUND_BRACKET)
                    this.Expect(TokenType.CLOSE_ROUND_BRACKET);

                var catchBody = new List<AstNode>();
                OutTryCatchBody(catchBody);

                if (catchNodes == null)
                    catchNodes = new List<CatchNode>();

                catchNodes.Add(new CatchNode(paramName, paramType, catchBody));
            }

            if (HasToken && CurrentToken.Raw.Equals("finally"))
            {
                this.Expect(TokenType.KEYWORD);
                finallyBody = new List<AstNode>();
                OutTryCatchBody(finallyBody);
            }

            if (catchNodes == null && finallyBody == null)
                throw new ParseException("try keyword must work with catch or finally", this.tokens[this.currentTokenIndex - 1]);


            if (catchNodes != null && catchNodes.Where(node => node.DataType == null).Count() > 1)
                throw new ParseException("cannot define 2 type not defined catch", this.tokens[this.currentTokenIndex - 1]);

            return WithLoc(new TryCatchNode(tryBody, catchNodes, finallyBody), tryToken);
        }
        private AstNode WhileStatement()
        {
            Token keywordToken = this.Expect(TokenType.KEYWORD);

            var condition = this.Expression();
            List<AstNode> thenStatements = new List<AstNode>();

            if (!DISABLE_ARROW_LOOP && HasToken && CurrentToken.Type == TokenType.DOUBLE_ARROW)
            {
                this.parseScopes.Push(ParseScope.Loop);
                this.Expect(TokenType.DOUBLE_ARROW);
                AstNode child = this.ParseChild();
                if (child != null)
                    thenStatements.Add(child);
                this.parseScopes.Pop();
            }
            else
            {
                this.parseScopes.Push(ParseScope.Loop);
                this.Expect(TokenType.OPEN_CURLY_BRACKET);

                while (this.HasToken &&
                       this.CurrentToken.Type != TokenType.CLOSE_CURLY_BRACKET)
                {
                    AstNode child = this.ParseChild();
                    if (child != null)
                        thenStatements.Add(child);
                }
                this.Expect(true, TokenType.CLOSE_CURLY_BRACKET);
                this.parseScopes.Pop();
            }

            return WithLoc(new WhileNode(condition, thenStatements), keywordToken);
        }
        private AstNode ForStatement()
        {
            Token keywordToken = this.Expect(TokenType.KEYWORD);

            bool hasBracket = false;
            if (HasToken && CurrentToken.Type == TokenType.OPEN_ROUND_BRACKET)
            {
                hasBracket = true;
                this.Expect(TokenType.OPEN_ROUND_BRACKET);
            }

            List<string> initializer = new List<string>();
            while (this.HasToken && this.CurrentToken.Type == TokenType.IDENTIFIER)
            {
                initializer.Add(this.CurrentToken.Raw);
                this.Expect(TokenType.IDENTIFIER);
                if (this.HasToken && this.CurrentToken.Type != TokenType.COMMA)
                    break;
                this.Expect(TokenType.COMMA);
            }

            if (HasToken && this.CurrentToken.Raw != "in")
            {
                throw new ParseException("Keyword 'in' is essential in for loop", this.tokens[this.currentTokenIndex - 1]);
            }

            this.Expect(TokenType.KEYWORD);

            var iterable = this.Expression();

            if (hasBracket)
                Expect(true, TokenType.CLOSE_ROUND_BRACKET);

            List<AstNode> thenStatements = new List<AstNode>();

            if (!DISABLE_ARROW_LOOP && HasToken && CurrentToken.Type == TokenType.DOUBLE_ARROW)
            {
                this.parseScopes.Push(ParseScope.Loop);
                this.Expect(TokenType.DOUBLE_ARROW);
                AstNode child = this.ParseChild();
                if (child != null)
                    thenStatements.Add(child);
                this.parseScopes.Pop();
            }
            else
            {
                this.parseScopes.Push(ParseScope.Loop);
                this.Expect(TokenType.OPEN_CURLY_BRACKET);

                while (HasToken && CurrentToken.Type != TokenType.CLOSE_CURLY_BRACKET)
                {
                    AstNode child = this.ParseChild();
                    if (child != null)
                        thenStatements.Add(child);
                }

                this.Expect(true, TokenType.CLOSE_CURLY_BRACKET);
                this.parseScopes.Pop();
            }

            return WithLoc(new ForNode(initializer, iterable, thenStatements), keywordToken);
        }
        private AstNode ReturnStatement()
        {
            Token keywordToken = this.Expect(TokenType.KEYWORD);

            if (!this.HasToken)
                return WithLoc(new ReturnNode(), keywordToken);

            int lastTokenIndex = this.currentTokenIndex;
            AstNode astNode = null;
            try
            {
                var _node = ParseChild();
                if (_node is IExpressionNode)
                    astNode = _node;
            }
            catch (ParseException) { }

            if (astNode == null)
            {
                this.currentTokenIndex = lastTokenIndex;
                return WithLoc(new ReturnNode(), keywordToken);
            }

            List<AstNode> returnNodes = new List<AstNode>() { astNode };
            while (this.HasToken && this.CurrentToken.Type == TokenType.COMMA)
            {
                this.Expect(TokenType.COMMA);
                returnNodes.Add(this.Expression());
            }
            if (returnNodes.Count > 1)
                return WithLoc(new ReturnNode(WithLoc(new ListNode(returnNodes), keywordToken)), keywordToken);
            else
                return WithLoc(new ReturnNode(returnNodes[0]), keywordToken);
        }
        private AstNode ThrowStatement()
        {
            Token keywordToken = this.Expect(TokenType.KEYWORD);

            var currentToken = this.tokens[this.currentTokenIndex];

            var expression = this.Expression();
            return new ThrowNode(expression, keywordToken.Pos, keywordToken.Line);
        }

        private AstNode CatchExpression()
        {
            AstNode defaultValue = null;
            Token keywordToken = this.Expect(TokenType.KEYWORD);
            this.Expect(TokenType.OPEN_ROUND_BRACKET);
            var currentToken = this.tokens[this.currentTokenIndex];
            var expression = this.Expression();
            if (this.HasToken && this.CurrentToken.Type == TokenType.COMMA)
            {
                this.Expect(TokenType.COMMA);
                defaultValue = this.Expression();
            }
            this.Expect(TokenType.CLOSE_ROUND_BRACKET);
            return new CatchExpressionNode(expression, defaultValue, keywordToken.Pos, keywordToken.Line);
        }

        private AstNode ImportStatement()
        {
            Token keywordToken = this.Expect(TokenType.KEYWORD);

            List<Tuple<string, string>> imports = null;
            bool isImportAll = false;
            if (this.HasToken && (this.CurrentToken.Type == TokenType.IDENTIFIER || this.CurrentToken.Raw == "*"))
            {
                imports = new List<Tuple<string, string>>();
                while (this.HasToken && (this.CurrentToken.Type == TokenType.IDENTIFIER || this.CurrentToken.Type == TokenType.OPERATOR))
                {
                    if (this.CurrentToken.Type == TokenType.OPERATOR)
                    {
                        if (this.CurrentToken.Raw != "*")
                            throw new ParseException($"Unexpected operator: {this.CurrentToken.Raw}", this.CurrentToken);
                        isImportAll = true;
                        if (imports.Count > 0)
                            throw new ParseException("import * cannot use with other identifier", this.CurrentToken);
                        this.Expect(TokenType.OPERATOR);
                        if (this.HasToken && this.CurrentToken.Raw == "as")
                            throw new ParseException("import * cannot use as keyword", this.CurrentToken);
                    }
                    else
                    {
                        var token = this.CurrentToken;
                        string importItem = token.Raw;
                        if (imports.FindIndex(x => x.Item1 == token.Raw) >= 0)
                            throw new ParseException($"import {token.Raw} is exists", token);
                        this.Expect(TokenType.IDENTIFIER);
                        string itemAsName = null;
                        if (this.HasToken && this.CurrentToken.Raw == "as")
                        {
                            this.Expect(TokenType.KEYWORD);
                            this.Expect(TokenType.IDENTIFIER);
                            itemAsName = this.LastToken.Raw;
                            if (imports.FindIndex(x => x.Item2 == this.CurrentToken.Raw) >= 0)
                                throw new ParseException($"import as {this.CurrentToken.Raw} is exists", token);
                        }
                        imports.Add(Tuple.Create(importItem, itemAsName));
                    }

                    if (this.HasToken && this.CurrentToken.Type == TokenType.COMMA)
                    {
                        this.Expect(TokenType.COMMA);
                        if (isImportAll)
                            throw new ParseException("import * cannot use with other identifier", this.LastToken);
                    }
                    else
                    {
                        break;
                    }
                }
                if (this.CurrentToken.Raw != "from")
                    throw new ParseException("Correct format: import a, b, c from \"\";", this.CurrentToken);
                this.Expect(TokenType.KEYWORD);
            }

            this.Expect(TokenType.STRING);
            var importPath = this.LastToken.Raw;

            string asName = null;
            if (this.HasToken && this.CurrentToken.Raw == "as")
            {
                this.Expect(TokenType.KEYWORD);
                if (imports != null)
                    throw new ParseException("Cannot use as keyword after format: import ... from \"\";", this.LastToken);
                this.Expect(TokenType.IDENTIFIER);
                asName = this.LastToken.Raw;
            }

            return new ImportNode(importPath, imports, asName, keywordToken.Pos, keywordToken.Line);
        }

        private AstNode FnDefinition(bool isStatic, AccessibilityLevel level, bool isLambdaFn = false, bool isOneParam = false, bool isAsync = false)
        {
            bool isClassMember = this.parseScopes.Count > 0 && this.parseScopes.Peek() == ParseScope.Class;

            if (!isClassMember)
                isStatic = true;

            if (isLambdaFn)
                isStatic = true;

            if (!isLambdaFn)
            {
                this.Expect(TokenType.KEYWORD);
            }

            string functionName = "";
            if (!isLambdaFn)
            {
                Token functionNameToken = this.Expect(TokenType.IDENTIFIER);
                functionName = functionNameToken.Raw;
            }

            var parameters = new List<FnDefineParameter>();
            List<AstNode> body = new List<AstNode>();
            bool isLastDefaultValue = false;
            Token multiArgsToken = null;
            if (!isOneParam)
            {
                this.Expect(TokenType.OPEN_ROUND_BRACKET);
                if (CurrentToken.Type != TokenType.IDENTIFIER && CurrentToken.Type != TokenType.KEYWORD && CurrentToken.Type != TokenType.CLOSE_ROUND_BRACKET)
                    throw new NotLambdaParseException("Expected identifier, keyword, close round bracket", CurrentToken);

                while (this.HasToken && this.CurrentToken.Type != TokenType.CLOSE_ROUND_BRACKET)
                {
                    if (multiArgsToken != null)
                        throw new ParseException($"Cannot have parameter after multiple-arguments", multiArgsToken);

                    bool IsMultiArgs = false;
                    var currentToken = this.CurrentToken;

                    string paramName = null;

                    if (currentToken.Type == TokenType.KEYWORD)
                    {
                        if (currentToken.Raw == "this")
                        {
                            if (isLambdaFn)
                                throw new ParseException($"Unexpect keyword: {currentToken.Raw}, in lambda fn", currentToken);
                            if (!isClassMember)
                                throw new ParseException($"Unexpect keyword: {currentToken.Raw}, outside of class", currentToken);
                            if (parameters.Count > 0)
                                throw new ParseException($"Unexpect keyword: {currentToken.Raw}, must be the first parameter", currentToken);
                            if (isStatic)
                                throw new ParseException($"Unexpect keyword: {currentToken.Raw}, in static fn", currentToken);

                            paramName = "this";
                        }
                        else if (currentToken.Raw == "params")
                        {
                            multiArgsToken = currentToken;
                            this.Expect(TokenType.KEYWORD);
                            IsMultiArgs = true;
                        }
                        else
                        {
                            throw new ParseException($"Unexpect keyword: {currentToken.Raw}", currentToken);
                        }
                    }

                    if (paramName == null)
                    {
                        currentToken = this.CurrentToken;

                        if (currentToken.Type != TokenType.IDENTIFIER)
                            throw new ParseException("Expected identifier", currentToken);

                        paramName = currentToken.Raw;
                    }

                    AstNode paramType = null;
                    AstNode paramDefaultValue = null;
                    this.currentTokenIndex++;
                    if (this.HasToken && this.CurrentToken.Type == TokenType.COLON)
                    {
                        this.Expect(TokenType.COLON);
                        paramType = this.ParseTypes();
                    }

                    if (this.HasToken && this.CurrentToken.Type == TokenType.EQUALS)
                    {
                        this.Expect(TokenType.EQUALS);
                        paramDefaultValue = Expression();
                        isLastDefaultValue = true;
                    }
                    else
                    {
                        if (isLastDefaultValue)
                        {
                            throw new ParseException("Function default value cannot in the middle", this.tokens[this.currentTokenIndex - 1]);
                        }
                    }

                    parameters.Add(new FnDefineParameter(paramName, paramType, paramDefaultValue, IsMultiArgs));

                    if (this.currentTokenIndex != this.tokens.Count)
                    {
                        if (this.HasToken && this.CurrentToken.Type != TokenType.CLOSE_ROUND_BRACKET)
                        {
                            if (this.CurrentToken.Type != TokenType.COMMA)
                                throw new NotLambdaParseException("", this.CurrentToken);
                            this.Expect(TokenType.COMMA);
                        }
                    }
                }

                this.Expect(true, TokenType.CLOSE_ROUND_BRACKET);
            }
            else
            {
                if (this.HasToken && this.CurrentToken.Type != TokenType.IDENTIFIER)
                    throw new ParseException("Expected identifier" , this.CurrentToken);

                string paramName = this.CurrentToken.Raw;
                this.Expect(TokenType.IDENTIFIER);

                AstNode paramType = null;
                AstNode paramValue = null;

                if (this.HasToken && this.CurrentToken.Type == TokenType.COLON)
                {
                    this.Expect(TokenType.COLON);
                    paramType = Expression();
                }

                if (this.HasToken && 
                    this.CurrentToken.Type == TokenType.EQUALS)
                {
                    this.Expect(TokenType.EQUALS);
                    paramValue = Expression();
                }
                parameters.Add(new FnDefineParameter(paramName, paramType, paramValue));
            }

            AstNode returnType = null;
            if (this.HasToken && 
                this.CurrentToken.Type == TokenType.SINGLE_ARROW)
            {
                this.Expect(TokenType.SINGLE_ARROW);
                returnType = this.ParseTypes();
            }


            bool hasArrow = false;
            bool hasBracket = true;
            if (this.HasToken && this.CurrentToken.Type == TokenType.DOUBLE_ARROW)
            {
                this.currentTokenIndex++;
                hasArrow = true;
            }

            if (isLambdaFn && (!hasArrow && returnType == null))
            {
                throw new NotLambdaParseException("Lambda function must define return type or use double arrow", this.LastToken);
            }

            if (this.HasToken && 
                this.CurrentToken.Type != TokenType.OPEN_CURLY_BRACKET)
                hasBracket = false;

            if (hasBracket)
            {
                this.parseScopes.Push(ParseScope.Fn);
                this.Expect(TokenType.OPEN_CURLY_BRACKET);

                while (this.HasToken &&
                        this.CurrentToken.Type != TokenType.CLOSE_CURLY_BRACKET)
                {
                    AstNode child = this.ParseChild();
                    if (child != null)
                        body.Add(child);
                }

                this.Expect(true, TokenType.CLOSE_CURLY_BRACKET);
                this.parseScopes.Pop();
            }
            else
            {
                this.parseScopes.Push(ParseScope.Fn);
                if (!hasArrow)
                    throw new ParseException("Function cannot define without arrow and curly bracket ", this.LastToken);
                AstNode child = this.ParseChild();
                if (child != null)
                    body.Add(new ReturnNode(child));
                this.parseScopes.Pop();
            }

            if (isClassMember && !isStatic && (parameters.Count <= 0 || parameters[0].Name != "this"))
                throw new ParseException("Non-static class fn without this parameter", this.LastToken);

            if (isLambdaFn)
                return WithLoc(new FnDefineExpressionNode(functionName, parameters, returnType, body, isStatic, level, isAsync), LastToken);
            else
                return WithLoc(new FnDefineStatementNode(functionName, parameters, returnType, body, isStatic, level, isAsync), LastToken);
        }

        private AstNode MatchStatement()
        {
            Token keywordToken = this.Expect(TokenType.KEYWORD);
            var subject = this.Expression();
            this.parseScopes.Push(ParseScope.Condition);
            this.Expect(true, TokenType.OPEN_CURLY_BRACKET);

            var cases = new List<MatchCaseNode>();
            while (this.HasToken && this.CurrentToken.Type != TokenType.CLOSE_CURLY_BRACKET)
            {
                Token caseToken = this.CurrentToken;
                if (caseToken.Type != TokenType.KEYWORD || caseToken.Raw != "case")
                    throw new ParseException($"match only accepts 'case' keyword, found '{caseToken.Raw}'", caseToken);

                this.Expect(TokenType.KEYWORD);
                MatchPattern pattern = this.ParseMatchPattern();

                AstNode guard = null;
                if (this.HasToken && this.CurrentToken.Type == TokenType.KEYWORD && this.CurrentToken.Raw == "if")
                {
                    this.Expect(TokenType.KEYWORD);
                    guard = this.Expression();
                }

                var body = new List<AstNode>();
                this.parseScopes.Push(ParseScope.Condition);
                this.Expect(true, TokenType.OPEN_CURLY_BRACKET);
                while (this.HasToken && this.CurrentToken.Type != TokenType.CLOSE_CURLY_BRACKET)
                {
                    AstNode child = this.ParseChild();
                    if (child != null)
                        body.Add(child);
                }
                this.Expect(true, TokenType.CLOSE_CURLY_BRACKET);
                this.parseScopes.Pop();

                cases.Add(WithLoc(new MatchCaseNode(pattern, guard, body), caseToken));
            }

            this.Expect(true, TokenType.CLOSE_CURLY_BRACKET);
            this.parseScopes.Pop();

            return WithLoc(new MatchNode(subject, cases), keywordToken);
        }

        private MatchPattern ParseMatchPattern()
        {
            MatchPattern pattern = ParseMatchOrPattern();
            while (this.HasToken && this.CurrentToken.Type == TokenType.KEYWORD && this.CurrentToken.Raw == "as")
            {
                this.Expect(TokenType.KEYWORD);
                Token nameToken = this.Expect(TokenType.IDENTIFIER);
                if (nameToken.Raw == "_")
                    throw new ParseException("Cannot use '_' as target of 'as' pattern", nameToken);
                pattern = WithLoc(new AsPattern(pattern, nameToken.Raw), nameToken);
            }
            return pattern;
        }

        private MatchPattern ParseMatchOrPattern()
        {
            MatchPattern first = ParseMatchAtomPattern();
            if (this.HasToken && this.CurrentToken.Type == TokenType.OPERATOR && this.CurrentToken.Raw == "|")
            {
                var patterns = new List<MatchPattern> { first };
                while (this.HasToken && this.CurrentToken.Type == TokenType.OPERATOR && this.CurrentToken.Raw == "|")
                {
                    this.Expect(TokenType.OPERATOR);
                    patterns.Add(ParseMatchAtomPattern());
                }
                return WithLoc(new OrPattern(patterns), first);
            }
            return first;
        }

        private AstNode ParseMatchLiteralKey()
        {
            if (!this.HasToken)
                throw new ParseFormatNotCompleteException("Expected key in mapping pattern", LastToken);

            Token tok = this.CurrentToken;
            if (tok.Type == TokenType.OPERATOR && (tok.Raw == "-" || tok.Raw == "+"))
            {
                this.Expect(TokenType.OPERATOR);
                var num = this.Factor(true, true);
                return WithLoc(new UnaryNode(num, tok.Raw), tok);
            }
            if (tok.Type == TokenType.INT || tok.Type == TokenType.FLOAT || tok.Type == TokenType.STRING ||
                tok.Type == TokenType.TRUE || tok.Type == TokenType.FALSE || tok.Type == TokenType.NULL)
            {
                return this.Factor(true, true);
            }
            if (tok.Type == TokenType.IDENTIFIER)
            {
                if (this.currentTokenIndex + 1 < this.tokens.Count &&
                    this.tokens[this.currentTokenIndex + 1].Type == TokenType.COLON)
                {
                    Token keyTok = this.Expect(TokenType.IDENTIFIER);
                    return new ConstValueNode(new ScriptValue(keyTok.Raw), keyTok.Pos, keyTok.Line);
                }
                AstNode expr = this.Identifier(true);
                while (this.HasToken && this.CurrentToken.Type == TokenType.DOT)
                {
                    Token dot = this.Expect(TokenType.DOT);
                    expr = WithLoc(new ExpressionNode(expr, this.Identifier(true), "."), dot);
                }
                return expr;
            }
            throw new ParseException($"Unexpected token '{tok.Raw}' in mapping pattern key", tok);
        }

        private MatchPattern ParseMatchAtomPattern()
        {
            if (!this.HasToken)
                throw new ParseFormatNotCompleteException("Expected pattern in match case", LastToken);

            Token tok = this.CurrentToken;
            switch (tok.Type)
            {
                case TokenType.INT:
                case TokenType.FLOAT:
                case TokenType.STRING:
                case TokenType.TRUE:
                case TokenType.FALSE:
                case TokenType.NULL:
                    return WithLoc(new LiteralPattern(this.Factor(true, true)), tok);

                case TokenType.OPERATOR:
                    if (tok.Raw == "-" || tok.Raw == "+")
                    {
                        this.Expect(TokenType.OPERATOR);
                        var numNode = this.Factor(true, true);
                        return WithLoc(new LiteralPattern(WithLoc(new UnaryNode(numNode, tok.Raw), tok)), tok);
                    }
                    throw new ParseException($"Unexpected operator '{tok.Raw}' in pattern", tok);

                case TokenType.OPEN_ROUND_BRACKET:
                    {
                        this.Expect(TokenType.OPEN_ROUND_BRACKET);
                        MatchPattern inner = this.ParseMatchPattern();
                        this.Expect(true, TokenType.CLOSE_ROUND_BRACKET);
                        return inner;
                    }

                case TokenType.OPEN_SQURE_BRACKET:
                    {
                        this.Expect(TokenType.OPEN_SQURE_BRACKET);
                        var elements = new List<MatchPattern>();
                        int starIndex = -1;
                        string starName = null;

                        while (this.HasToken && this.CurrentToken.Type != TokenType.CLOSE_SQURE_BRACKET)
                        {
                            if (this.CurrentToken.Type == TokenType.OPERATOR && this.CurrentToken.Raw == "*")
                            {
                                if (starIndex != -1)
                                    throw new ParseException("Multiple starred expressions in sequence pattern", this.CurrentToken);
                                this.Expect(TokenType.OPERATOR);
                                Token starTok = this.Expect(TokenType.IDENTIFIER);
                                starIndex = elements.Count;
                                starName = starTok.Raw;
                                elements.Add(null);
                            }
                            else
                            {
                                elements.Add(this.ParseMatchPattern());
                            }

                            if (this.HasToken && this.CurrentToken.Type == TokenType.CLOSE_SQURE_BRACKET)
                                break;
                            else if (this.HasToken && this.CurrentToken.Type == TokenType.COMMA)
                                this.Expect(TokenType.COMMA);
                            else
                                throw new ParseFormatNotCompleteException("Sequence pattern expected ',' or ']'", LastToken);
                        }

                        this.Expect(true, TokenType.CLOSE_SQURE_BRACKET);
                        return WithLoc(new SequencePattern(elements, starIndex, starName), tok);
                    }

                case TokenType.OPEN_CURLY_BRACKET:
                    {
                        this.Expect(TokenType.OPEN_CURLY_BRACKET);
                        var entries = new List<Tuple<AstNode, MatchPattern>>();
                        string restName = null;

                        while (this.HasToken && this.CurrentToken.Type != TokenType.CLOSE_CURLY_BRACKET)
                        {
                            if (this.CurrentToken.Type == TokenType.OPERATOR && this.CurrentToken.Raw == "**")
                            {
                                if (restName != null)
                                    throw new ParseException("Multiple double-starred expressions in mapping pattern", this.CurrentToken);
                                this.Expect(TokenType.OPERATOR);
                                Token restTok = this.Expect(TokenType.IDENTIFIER);
                                if (restTok.Raw == "_")
                                    throw new ParseException("Cannot use '**_' in mapping pattern", restTok);
                                restName = restTok.Raw;
                            }
                            else
                            {
                                if (restName != null)
                                    throw new ParseException("Mapping pattern entries cannot follow '**rest'", this.CurrentToken);
                                AstNode keyExpr = this.ParseMatchLiteralKey();
                                this.Expect(TokenType.COLON);
                                MatchPattern valPat = this.ParseMatchPattern();
                                entries.Add(Tuple.Create(keyExpr, valPat));
                            }

                            if (this.HasToken && this.CurrentToken.Type == TokenType.CLOSE_CURLY_BRACKET)
                                break;
                            else if (this.HasToken && this.CurrentToken.Type == TokenType.COMMA)
                                this.Expect(TokenType.COMMA);
                            else
                                throw new ParseFormatNotCompleteException("Mapping pattern expected ',' or '}'", LastToken);
                        }

                        this.Expect(true, TokenType.CLOSE_CURLY_BRACKET);
                        return WithLoc(new MappingPattern(entries, restName), tok);
                    }

                case TokenType.IDENTIFIER:
                    {
                        AstNode expr = this.Identifier(true);
                        while (this.HasToken && this.CurrentToken.Type == TokenType.DOT)
                        {
                            Token dot = this.Expect(TokenType.DOT);
                            expr = WithLoc(new ExpressionNode(expr, this.Identifier(true), "."), dot);
                        }

                        if (this.HasToken && this.CurrentToken.Type == TokenType.OPEN_ROUND_BRACKET)
                        {
                            this.Expect(TokenType.OPEN_ROUND_BRACKET);
                            var positional = new List<MatchPattern>();
                            var keyword = new List<Tuple<string, MatchPattern>>();
                            bool hasKeyword = false;

                            while (this.HasToken && this.CurrentToken.Type != TokenType.CLOSE_ROUND_BRACKET)
                            {
                                if (this.currentTokenIndex + 1 < this.tokens.Count &&
                                    this.CurrentToken.Type == TokenType.IDENTIFIER &&
                                    this.tokens[this.currentTokenIndex + 1].Type == TokenType.COLON)
                                {
                                    string attrName = this.CurrentToken.Raw;
                                    this.Expect(TokenType.IDENTIFIER);
                                    this.Expect(TokenType.COLON);
                                    keyword.Add(Tuple.Create(attrName, this.ParseMatchPattern()));
                                    hasKeyword = true;
                                }
                                else
                                {
                                    if (hasKeyword)
                                        throw new ParseException("Positional pattern cannot follow keyword pattern", this.CurrentToken);
                                    positional.Add(this.ParseMatchPattern());
                                }

                                if (this.HasToken && this.CurrentToken.Type == TokenType.CLOSE_ROUND_BRACKET)
                                    break;
                                else if (this.HasToken && this.CurrentToken.Type == TokenType.COMMA)
                                    this.Expect(TokenType.COMMA);
                                else
                                    throw new ParseFormatNotCompleteException("Class pattern expected ',' or ')'", LastToken);
                            }

                            this.Expect(true, TokenType.CLOSE_ROUND_BRACKET);
                            return WithLoc(new ClassPattern(expr, positional, keyword), tok);
                        }

                        if (expr is ExpressionNode)
                            return WithLoc(new LiteralPattern(expr), tok);

                        if (tok.Raw == "_")
                            return WithLoc(new WildcardPattern(), tok);

                        return WithLoc(new CapturePattern(tok.Raw), tok);
                    }

                default:
                    throw new ParseException($"Unexpected token '{tok.Raw}' in pattern", tok);
            }
        }
        private AstNode ClassDefinition(bool isStatic, AccessibilityLevel level)
        {
            Token keywordToken = this.Expect(TokenType.KEYWORD);

            var name = this.CurrentToken.Raw;

            this.Expect(TokenType.IDENTIFIER);
            List<AstNode> superClasses = new List<AstNode>();

            if (HasToken && CurrentToken.Type == TokenType.COLON)
            {
                bool end = false;
                this.Expect(TokenType.COLON);
                while (!end)
                {
                    superClasses.Add(this.Expression(true, true, true));
                    if (HasToken && CurrentToken.Type == TokenType.COMMA)
                        this.Expect(TokenType.COMMA);
                    else
                        end = true;
                }
            }
            this.parseScopes.Push(ParseScope.Class);
            this.Expect(TokenType.OPEN_CURLY_BRACKET);

            var members = new List<AstNode>();

            while (HasToken && CurrentToken.Type != TokenType.CLOSE_CURLY_BRACKET)
            {
                AstNode child = this.ParseChild();
                if (child != null)
                    members.Add(child);
            }

            this.Expect(true, TokenType.CLOSE_CURLY_BRACKET);
            this.parseScopes.Pop();
            //this.currentTokenIndex++;

            if (!members.All(x => x is FnDefineNode || x is VariableDefinitionNode || x is ClassDefineNode))
            {
                throw new ParseException("Class can only contains definition but not implement", keywordToken);
            }

            if (members.Where(x => x is VariableDefinitionNode && ((VariableDefinitionNode)x).Names.Count > 1).Count() > 0) 
            {
                throw new ParseException("Class cannot define multiple variables in same statment", keywordToken);
            }

            if (members.Where(x => x is VariableDefinitionNode && ((VariableDefinitionNode)x).Names.Contains(name)).Count() > 0)
            {
                throw new ParseException($"Class cannot define variable with class name ({name})", keywordToken);
            }

            foreach (var fn in members.Where(x => x is FnDefineStatementNode).Select(x => (FnDefineStatementNode)x).Where(fn => fn.Name.Equals(name)))
            {
                fn.ChangeToConstructorName(name);
            }

            return WithLoc(new ClassDefineNode(name, members, superClasses, isStatic, level), keywordToken);
        }

        private AstNode EnumDefinition(AccessibilityLevel level)
        {
            Token keywordToken = this.Expect(TokenType.KEYWORD);

            Token nameToken = this.Expect(true, TokenType.IDENTIFIER);
            string name = nameToken.Raw;
            this.parseScopes.Push(ParseScope.Enum);
            this.Expect(true, TokenType.OPEN_CURLY_BRACKET);

            var members = new List<KeyValuePair<string, AstNode>>();
            var seenNames = new HashSet<string>();
            int count = 0;
            while (HasToken && CurrentToken.Type != TokenType.CLOSE_CURLY_BRACKET)
            {
                Token keyToken = this.Expect(true, TokenType.IDENTIFIER);
                string key = keyToken.Raw;
                if (!seenNames.Add(key))
                    throw new ParseException($"Duplicate enum member '{key}'", keyToken);

                if (HasToken && CurrentToken.Type == TokenType.EQUALS)
                {
                    this.Expect(TokenType.EQUALS);
                    AstNode value = this.Expression();
                    members.Add(new KeyValuePair<string, AstNode>(key, value));
                }
                else
                {
                    members.Add(new KeyValuePair<string, AstNode>(key, new InterpretedIntNode(new ScriptValue(count), keyToken.Pos, keyToken.Line)));
                    count++;
                }

                if (HasToken && CurrentToken.Type == TokenType.CLOSE_CURLY_BRACKET)
                    break;
                else if (HasToken && CurrentToken.Type == TokenType.COMMA)
                    Expect(TokenType.COMMA);
                else
                    throw new ParseFormatNotCompleteException("enum expected ',' or '}'", LastToken);
            }

            this.Expect(true, TokenType.CLOSE_CURLY_BRACKET);
            this.parseScopes.Pop();
            return WithLoc(new EnumDefineNode(name, members, level), keywordToken);
        }
        
        private AstNode FunctionCall(AstNode node)
        {
            Token bracketToken = this.Expect(TokenType.OPEN_ROUND_BRACKET, TokenType.QUESTION_OPEN_ROUND_BRACKET);

            var arguments = new List<AstNode>();
            var keyArguments = new Dictionary<string, AstNode>();
            bool isLastWithName = false;
            while (HasToken && CurrentToken.Type != TokenType.CLOSE_ROUND_BRACKET)
            {
                if (this.currentTokenIndex + 1 < this.tokens.Count &&
                    this.CurrentToken.Type == TokenType.IDENTIFIER &&
                    this.tokens[this.currentTokenIndex + 1].Type == TokenType.COLON)
                {
                    string argName = this.CurrentToken.Raw;
                    this.Expect(TokenType.IDENTIFIER);
                    this.Expect(TokenType.COLON);
                    keyArguments[argName] = this.Expression(false, true, false);
                    isLastWithName = true;
                }
                else
                {
                    // supporting multiple arguments
                    if (isLastWithName)
                        throw new ParseException("cannot pass argument without name after passing named argument", this.tokens[this.currentTokenIndex - 1]);

                    arguments.Add(this.Expression());
                }

                if (HasToken && CurrentToken.Type == TokenType.CLOSE_ROUND_BRACKET)
                    break;
                else if (HasToken && CurrentToken.Type == TokenType.COMMA)
                    Expect(TokenType.COMMA);
                else
                    throw new ParseException("Function call expected ',' or ')'", 
                        this.tokens[this.currentTokenIndex - 1]);
            }

            if (HasToken && CurrentToken.Type != TokenType.CLOSE_ROUND_BRACKET)
            {
                throw new ParseException("Function call expected ')'",
                    this.tokens[this.currentTokenIndex - 1]);
            }

            Expect(true, TokenType.CLOSE_ROUND_BRACKET);

            AstNode result = WithLoc(new FnReferenceCallNode(node, arguments, keyArguments, bracketToken.Type == TokenType.QUESTION_OPEN_ROUND_BRACKET), bracketToken);
            while (HasToken && 
                (CurrentToken.Type == TokenType.OPEN_SQURE_BRACKET || 
                CurrentToken.Type == TokenType.QUESTION_OPEN_SQURE_BRACKET || 
                CurrentToken.Type == TokenType.OPEN_ROUND_BRACKET ||
                CurrentToken.Type == TokenType.QUESTION_OPEN_ROUND_BRACKET))
            {
                if (CurrentToken.Type == TokenType.OPEN_SQURE_BRACKET || CurrentToken.Type == TokenType.QUESTION_OPEN_SQURE_BRACKET)
                {
                    result = CheckIndexerAccess(result);
                }
                else if (CurrentToken.Type == TokenType.OPEN_ROUND_BRACKET || CurrentToken.Type == TokenType.QUESTION_OPEN_ROUND_BRACKET)
                {
                    result = FunctionCall(result);
                }
            }

            return result;
        }
        private AstNode Identifier(bool skipIndexer)
        {
            var currentToken = Expect(TokenType.IDENTIFIER, TokenType.KEYWORD);
            AstNode result = new VariableReferenceNode(currentToken.Raw, currentToken.Pos, currentToken.Line);
            return result;
        }

        private AstNode CheckIndexerAccess(AstNode child)
        {
            if (!HasToken)
                return child;

            var startToken = this.CurrentToken;

            if (!(startToken.Type == TokenType.OPEN_SQURE_BRACKET || startToken.Type == TokenType.QUESTION_OPEN_SQURE_BRACKET))
                return child;

            this.Expect(TokenType.OPEN_SQURE_BRACKET, TokenType.QUESTION_OPEN_SQURE_BRACKET);

            List<AstNode> elements = new List<AstNode>();

            while (true)
            {
                bool isIndexer = false;
                AstNode startNode = null;
                AstNode endNode = null;
                AstNode stepNode = null;
                if (this.HasToken && this.CurrentToken.Type == TokenType.COLON)
                {
                    // null
                    startNode = new ConstValueNode(ScriptValue.Null, this.CurrentToken.Pos, this.CurrentToken.Line);
                }
                else
                {
                    startNode = this.Expression();
                }

                // indexer
                if (this.HasToken && this.CurrentToken.Type != TokenType.COLON)
                {
                    elements.Add(startNode);
                    isIndexer = true;
                }

                // slicer
                if (!isIndexer)
                {
                    this.Expect(TokenType.COLON);
                    if (this.HasToken && this.CurrentToken.Type == TokenType.COLON)
                    {
                        // null
                        endNode = new ConstValueNode(ScriptValue.Null, this.CurrentToken.Pos, this.CurrentToken.Line);
                    }
                    else if (this.HasToken && (this.CurrentToken.Type == TokenType.COMMA || this.CurrentToken.Type == TokenType.CLOSE_SQURE_BRACKET))
                    {
                        // null
                        endNode = new ConstValueNode(ScriptValue.Null, this.CurrentToken.Pos, this.CurrentToken.Line);
                    }
                    else
                    {
                        endNode = this.Expression();
                    }

                    if (this.HasToken && (this.CurrentToken.Type == TokenType.COMMA || this.CurrentToken.Type == TokenType.CLOSE_SQURE_BRACKET))
                    {
                        // null
                        stepNode = new ConstValueNode(ScriptValue.Null, this.CurrentToken.Pos, this.CurrentToken.Line);
                    }
                    else
                    {
                        this.Expect(TokenType.COLON);
                        if (this.HasToken && (this.CurrentToken.Type == TokenType.COMMA || this.CurrentToken.Type == TokenType.CLOSE_SQURE_BRACKET))
                        {
                            // null
                            stepNode = new ConstValueNode(ScriptValue.Null, this.CurrentToken.Pos, this.CurrentToken.Line);
                        }
                        else
                        {
                            stepNode = this.Expression();
                        }
                    }
                    elements.Add(WithLoc(new FnReferenceCallNode(new VariableReferenceNode("slice", startToken.Pos, startToken.Line), new List<AstNode>() { startNode, endNode, stepNode }, new Dictionary<string, AstNode>(), false), startToken));
                }
                Token lastToken = this.Expect(TokenType.COMMA, TokenType.CLOSE_SQURE_BRACKET);
                if (lastToken.Type == TokenType.CLOSE_SQURE_BRACKET)
                    break;
            }

            AstNode result = WithLoc(new IndexerNode(child, elements, startToken.Type == TokenType.QUESTION_OPEN_SQURE_BRACKET), startToken);

            while (HasToken &&
                (CurrentToken.Type == TokenType.OPEN_SQURE_BRACKET ||
                CurrentToken.Type == TokenType.QUESTION_OPEN_SQURE_BRACKET ||
                CurrentToken.Type == TokenType.OPEN_ROUND_BRACKET ||
                CurrentToken.Type == TokenType.QUESTION_OPEN_ROUND_BRACKET))
            {
                if (CurrentToken.Type == TokenType.OPEN_SQURE_BRACKET || CurrentToken.Type == TokenType.QUESTION_OPEN_SQURE_BRACKET)
                {
                    result = CheckIndexerAccess(result);
                }
                else if (CurrentToken.Type == TokenType.OPEN_ROUND_BRACKET || CurrentToken.Type == TokenType.QUESTION_OPEN_ROUND_BRACKET)
                {
                    result = FunctionCall(result);
                }
            }
            return result;
        }


        private Token Expect(bool isFormatNotComplete, params TokenType[] types)
        {
            if (!HasToken)
            {
                if (isFormatNotComplete)
                    throw new ParseFormatNotCompleteException("Format is not complete", LastToken);
                else
                    throw new ParseException("Format is not complete", LastToken);
            }

            Token currentToken = this.tokens[this.currentTokenIndex];

            this.currentTokenIndex++;

            if (!types.Contains(currentToken.Type))
            {
                StringBuilder typesText = new StringBuilder();
                typesText.Append('[');
                foreach (var type in types)
                {
                    typesText.Append($"{type}, ");
                }
                if (types.Length > 0)
                {
                    typesText.Remove(typesText.Length - 2, 2);
                }
                typesText.Append(']');
                if (isFormatNotComplete)
                    throw new ParseFormatNotCompleteException(
                            "Unexpected token: " + currentToken.Raw + ". Expected: " + typesText,
                            currentToken);
                else
                    throw new ParseException(
                           "Unexpected token: " + currentToken.Raw + ". Expected: " + typesText,
                           currentToken);
            }
            return currentToken;
        }

        private Token Expect(params TokenType[] types)
        {
            return Expect(false, types);
        }

        private AccessibilityLevel ToAccessibilityLevel(string level)
        {
            switch (level)
            {
                case "private":
                    return AccessibilityLevel.Private;
                case "protected":
                    return AccessibilityLevel.Protected;
                case "internal":
                    return AccessibilityLevel.Internal;
                case "public":
                default:
                    return AccessibilityLevel.Public;
            }
        }

        private AstNode CheckAccessibilityLevel(string level)
        {
            this.Expect(TokenType.KEYWORD);
            bool isStatic = level.Equals("static");
            AccessibilityLevel accessibilityLevel = ToAccessibilityLevel(level);

            while (HasToken && CurrentToken.Type == TokenType.KEYWORD)
            {
                string keyword = this.CurrentToken.Raw;
                if (keyword.Equals("static"))
                {
                    this.Expect(TokenType.KEYWORD);
                    if (isStatic)
                        throw new ParseException("Already defined static", this.LastToken);
                    isStatic = true;
                }
                else if (keyword.Equals("var") || keyword.Equals("let") || keyword.Equals("const"))
                {
                    return this.VariableDefinition(keyword.Equals("const"), isStatic, accessibilityLevel);
                }
                else if (keyword.Equals("fn"))
                {
                    return this.FnDefinition(isStatic, accessibilityLevel, false, false);
                }
                else if (keyword.Equals("async"))
                {
                    this.Expect(TokenType.KEYWORD);
                    if (!HasToken || !CurrentToken.Raw.Equals("fn"))
                        throw new ParseException("Expected 'fn' after 'async'", HasToken ? CurrentToken : LastToken);
                    return this.FnDefinition(isStatic, accessibilityLevel, false, false, isAsync: true);
                }
                else if (keyword.Equals("class"))
                {
                    return this.ClassDefinition(isStatic, accessibilityLevel);
                }
                else if (keyword.Equals("enum"))
                {
                    return this.EnumDefinition(accessibilityLevel);
                }
            }
            throw new ParseException($"Unexpected {level} defined",
                HasToken ? this.CurrentToken : LastToken);
        }

        private AstNode ParseChild()
        {
            var token = this.CurrentToken;

            switch (token.Type)
            {
                case TokenType.IDENTIFIER:
                    {
                        // for directly assign without []
                        // a, b = b, a
                        List<AstNode> references = new List<AstNode>() { this.Expression(skipEquals: true) };
                        int lastTokenIndex = this.currentTokenIndex;
                        while (this.HasToken && this.CurrentToken.Type == TokenType.COMMA)
                        {
                            this.Expect(TokenType.COMMA);
                            try
                            {
                                references.Add(this.Expression(skipEquals: true));
                            }
                            catch (ParseException) 
                            { 
                                this.currentTokenIndex = lastTokenIndex;
                                break; 
                            }
                        }
                        List<AstNode> toAssigned = new List<AstNode>();
                        if (this.HasToken && this.CurrentToken.Type == TokenType.EQUALS)
                        {
                            this.Expect(TokenType.EQUALS);
                            toAssigned.Add(this.Expression());
                            while (this.HasToken && this.CurrentToken.Type == TokenType.COMMA)
                            {
                                this.Expect(TokenType.COMMA);
                                toAssigned.Add(this.Expression());
                            }
                            if (toAssigned.Count == 1)
                                return WithLoc(new VariableAssignmentNode(references, toAssigned[0]), token);
                            if (references.Count != toAssigned.Count)
                                throw new ParseException($"Cannot assign {toAssigned.Count} values to {references.Count} variable{(references.Count > 1 ? "s" : "")}", LastToken);
                            return WithLoc(new VariableAssignmentNode(references, WithLoc(new ListNode(toAssigned), token)), token);
                        }
                        else
                        {
                            this.currentTokenIndex = lastTokenIndex;
                            return references[0];
                        }
                    }
                case TokenType.INTERPOLATED_STRING:
                case TokenType.STRING:
                case TokenType.OPEN_ROUND_BRACKET:
                case TokenType.OPERATOR:
                case TokenType.INT:
                case TokenType.FLOAT:
                case TokenType.TRUE:
                case TokenType.FALSE:
                case TokenType.NULL:
                case TokenType.OPEN_SQURE_BRACKET:
                case TokenType.OPEN_CURLY_BRACKET:
                    {
                        var expression = this.Expression();
                        return expression;
                    }
                case TokenType.KEYWORD:
                    {
                        AstNode result;

                        if (token.Raw.Equals("var") || token.Raw.Equals("let") || token.Raw.Equals("const"))
                            result = this.VariableDefinition(token.Raw.Equals("const"), false, AccessibilityLevel.Public);
                        else if (token.Raw.Equals("public") || token.Raw.Equals("protected") ||
                            token.Raw.Equals("private") || token.Raw.Equals("static"))
                            result = CheckAccessibilityLevel(token.Raw);
                        else if (token.Raw.Equals("if")) result = this.IfStatement();
                        else if (token.Raw.Equals("try")) result = this.TryCatchStatement();
                        else if (token.Raw.Equals("match")) result = this.MatchStatement();
                        else if (token.Raw.Equals("fn")) result = this.FnDefinition(false, AccessibilityLevel.Public, false, false);
                        else if (token.Raw.Equals("async"))
                        {
                            if (this.currentTokenIndex + 1 < this.tokens.Count &&
                                this.tokens[this.currentTokenIndex + 1].Type == TokenType.KEYWORD &&
                                this.tokens[this.currentTokenIndex + 1].Raw == "fn")
                            {
                                this.Expect(TokenType.KEYWORD);
                                result = this.FnDefinition(false, AccessibilityLevel.Public, false, false, isAsync: true);
                            }
                            else
                            {
                                return this.Expression();
                            }
                        }
                        else if (token.Raw.Equals("class")) result = this.ClassDefinition(false, AccessibilityLevel.Public);
                        else if (token.Raw.Equals("enum")) result = this.EnumDefinition(AccessibilityLevel.Public);
                        else if (token.Raw.Equals("for")) result = this.ForStatement();
                        else if (token.Raw.Equals("while")) result = this.WhileStatement();
                        else if (token.Raw.Equals("return")) result = this.ReturnStatement();
                        else if (token.Raw.Equals("import")) result = this.ImportStatement();
                        else if (token.Raw.Equals("throw")) result = this.ThrowStatement();
                        else if (token.Raw.Equals("break"))
                        {
                            this.currentTokenIndex++;
                            result = WithLoc(new BreakNode(), token);
                        }
                        else if (token.Raw.Equals("continue"))
                        {
                            this.currentTokenIndex++;
                            result = WithLoc(new ContinueNode(), token);
                        }
                        else if (token.Raw.Equals("this") || token.Raw.Equals("super") || token.Raw.Equals("catch") || token.Raw.Equals("await"))
                        {
                            var expression = this.Expression();
                            return expression;
                        }
                        else
                        {
                            throw new ParseException("Keyword is not implemented: " + token.Raw, token);
                        }

                        while (HasToken && CurrentToken.Type == TokenType.SEMI_COLON)
                        {
                            Expect(TokenType.SEMI_COLON);
                        }
                        return result;
                    }
                case TokenType.SEMI_COLON:
                        this.currentTokenIndex++;
                        return null;
                default:
                    throw new ParseException("Unexpected token: " + token.Type, token);
            }
        }
    }
}
