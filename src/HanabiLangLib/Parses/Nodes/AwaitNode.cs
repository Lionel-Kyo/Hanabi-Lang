using System;

namespace HanabiLangLib.Parses.Nodes
{
    class AwaitNode : AstNode, IExpressionNode
    {
        public AstNode Expression { get; private set; }

        public AwaitNode(AstNode expression)
        {
            this.Expression = expression;
        }

        public override string ToString()
        {
            return $"Await({Expression})";
        }
    }
}
