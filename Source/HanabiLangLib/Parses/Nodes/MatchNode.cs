using System;
using System.Collections.Generic;
using System.Text;

namespace HanabiLangLib.Parses.Nodes
{
    abstract class MatchPattern : AstNode { }

    class WildcardPattern : MatchPattern
    {
        public override string ToString() => "_";
    }

    class CapturePattern : MatchPattern
    {
        public string Name { get; private set; }
        public CapturePattern(string name) { this.Name = name; }
        public override string ToString() => Name;
    }

    class LiteralPattern : MatchPattern
    {
        public AstNode Value { get; private set; }
        public LiteralPattern(AstNode value) { this.Value = value; }
        public override string ToString() => Value.ToString();
    }

    class OrPattern : MatchPattern
    {
        public List<MatchPattern> Patterns { get; private set; }
        public OrPattern(List<MatchPattern> patterns) { this.Patterns = patterns; }
        public override string ToString() => string.Join(" | ", Patterns);
    }

    class AsPattern : MatchPattern
    {
        public MatchPattern Pattern { get; private set; }
        public string Name { get; private set; }
        public AsPattern(MatchPattern pattern, string name)
        {
            this.Pattern = pattern;
            this.Name = name;
        }
        public override string ToString() => $"{Pattern} as {Name}";
    }

    class SequencePattern : MatchPattern
    {
        public List<MatchPattern> Elements { get; private set; }
        public int StarIndex { get; private set; }
        public string StarName { get; private set; }

        public SequencePattern(List<MatchPattern> elements, int starIndex, string starName)
        {
            this.Elements = elements;
            this.StarIndex = starIndex;
            this.StarName = starName;
        }
    }

    class MappingPattern : MatchPattern
    {
        public List<Tuple<AstNode, MatchPattern>> Entries { get; private set; }
        public string RestName { get; private set; }

        public MappingPattern(List<Tuple<AstNode, MatchPattern>> entries, string restName)
        {
            this.Entries = entries;
            this.RestName = restName;
        }
    }

    class ClassPattern : MatchPattern
    {
        public AstNode ClassExpr { get; private set; }
        public List<MatchPattern> Positional { get; private set; }
        public List<Tuple<string, MatchPattern>> Keyword { get; private set; }

        public ClassPattern(AstNode classExpr, List<MatchPattern> positional, List<Tuple<string, MatchPattern>> keyword)
        {
            this.ClassExpr = classExpr;
            this.Positional = positional;
            this.Keyword = keyword;
        }
    }

    class MatchCaseNode : AstNode
    {
        public MatchPattern Pattern { get; private set; }
        public AstNode Guard { get; private set; }
        public List<AstNode> Body { get; private set; }

        public MatchCaseNode(MatchPattern pattern, AstNode guard, List<AstNode> body)
        {
            this.Pattern = pattern;
            this.Guard = guard;
            this.Body = body;
        }
    }

    class MatchNode : AstNode, IStatementNode
    {
        public AstNode Subject { get; private set; }
        public List<MatchCaseNode> Cases { get; private set; }

        public MatchNode(AstNode subject, List<MatchCaseNode> cases)
        {
            this.Subject = subject;
            this.Cases = cases;
        }

        public override string ToString()
        {
            StringBuilder result = new StringBuilder();
            result.Append($"{this.NodeName}({Subject})");
            return result.ToString();
        }
    }
}
