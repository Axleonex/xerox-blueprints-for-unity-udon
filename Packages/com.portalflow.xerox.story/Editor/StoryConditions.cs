// Condition grammar v1 ported from the original PortalFlow Visual Novel compiler.
using System;
using System.Collections.Generic;
using System.Globalization;

namespace PortalFlow.Xerox.Story.Editor
{
    internal abstract record ConditionAst;

    // ── Literals ─────────────────────────────────────────────────────────────────
    internal sealed record LiteralBool(bool Value) : ConditionAst;
    internal sealed record LiteralInt(int Value) : ConditionAst;
    internal sealed record LiteralString(string Value) : ConditionAst;

    // ── Variable reference ────────────────────────────────────────────────────────
    internal sealed record VariableRef(string VariableName) : ConditionAst;

    // ── Comparison ────────────────────────────────────────────────────────────────
    internal enum ComparisonOp
    {
        Eq = 0,
        NotEq = 1,
        Lt = 2,
        LtEq = 3,
        Gt = 4,
        GtEq = 5
    }
    internal sealed record Comparison(ConditionAst Left, ComparisonOp Op, ConditionAst Right) : ConditionAst;

    // ── Boolean binary ────────────────────────────────────────────────────────────
    internal enum BooleanBinaryOp
    {
        And = 0,
        Or = 1
    }
    internal sealed record BooleanBinary(ConditionAst Left, BooleanBinaryOp Op, ConditionAst Right) : ConditionAst;

    // ── Boolean unary ─────────────────────────────────────────────────────────────
    internal enum BooleanUnaryOp
    {
        Not = 0
    }
    internal sealed record BooleanUnary(BooleanUnaryOp Op, ConditionAst Operand) : ConditionAst;

    // ── Parenthesis ───────────────────────────────────────────────────────────────
    internal sealed record Parenthesis(ConditionAst Inner) : ConditionAst;
}

namespace PortalFlow.Xerox.Story.Editor
{
    internal enum ConditionParseDiagnosticKind
    {
        SyntaxError = 0,
        UnknownVariable = 1,
        TypeMismatch = 2,
        TokenLimitExceeded = 3,
        DepthLimitExceeded = 4,
        UnsupportedGrammarVersion = 5
    }
    internal sealed record ConditionParseDiagnostic(
        ConditionParseDiagnosticKind Kind,
        string I18nKey,
        int SourceOffset,
        int SourceLength,
        IReadOnlyDictionary<string, string> Args);
}

namespace PortalFlow.Xerox.Story.Editor
{
    internal readonly struct ParseResult
    {
        public ParseResult(
            ConditionAst ast,
            IReadOnlyList<ConditionParseDiagnostic> diagnostics)
        {
            Ast = ast;
            Diagnostics = diagnostics;
        }

        public ConditionAst Ast { get; }
        public IReadOnlyList<ConditionParseDiagnostic> Diagnostics { get; }
        public bool Success => Ast is not null && Diagnostics.Count == 0;
    }
    internal interface IConditionParser
    {
        ParseResult Parse(string source, IConditionScopeIndex scopeIndex, GrammarVersion version);
    }
    internal interface IConditionScopeIndex
    {
        bool TryGetVariable(string name, out ConditionVariableType type);
    }
    internal enum ConditionVariableType
    {
        Bool = 0,
        Int = 1,
        String = 2
    }
}

namespace PortalFlow.Xerox.Story.Editor
{
    internal enum GrammarVersion
    {
        V1 = 1
    }
    internal static class ConditionGrammarVersion
    {
        public const int MaxTokens = 64;
        public const int MaxDepth = 16;
        public static int MaxDepthFor(GrammarVersion version)
        {
            switch (version)
            {
                case GrammarVersion.V1:
                    return MaxDepth;
                default:
                    return 0;
            }
        }
        public static int MaxTokensFor(GrammarVersion version)
        {
            switch (version)
            {
                case GrammarVersion.V1:
                    return MaxTokens;
                default:
                    return 0;
            }
        }
    }
}

namespace PortalFlow.Xerox.Story.Editor
{
    internal enum TokenKind
    {
        // Literals
        BoolLiteral,
        IntLiteral,
        StringLiteral,

        // Identifier (variable reference)
        Identifier,

        // Comparison operators
        Eq,     // ==
        NotEq,  // !=
        Lt,     // <
        LtEq,   // <=
        Gt,     // >
        GtEq,   // >=

        // Boolean operators
        And,    // &&
        Or,     // ||
        Not,    // !

        // Grouping
        LParen, // (
        RParen, // )

        // EOF sentinel
        Eof
    }
    internal sealed class Token
    {
        public TokenKind Kind { get; }
        public string Text { get; }
        public int Offset { get; }   // 0-based character offset in source string
        public bool BoolValue { get; }   // valid when Kind == BoolLiteral
        public int IntValue { get; }     // valid when Kind == IntLiteral
        public string StringValue { get; } // valid when Kind == StringLiteral or Identifier

        private Token(TokenKind kind, string text, int offset,
            bool boolVal = false, int intVal = 0, string strVal = null)
        {
            Kind = kind;
            Text = text;
            Offset = offset;
            BoolValue = boolVal;
            IntValue = intVal;
            StringValue = strVal ?? text;
        }

        public static Token Bool(bool value, int offset) =>
            new Token(TokenKind.BoolLiteral, value ? "true" : "false", offset, boolVal: value);
        public static Token Int(int value, string text, int offset) =>
            new Token(TokenKind.IntLiteral, text, offset, intVal: value);
        public static Token Str(string value, string rawText, int offset) =>
            new Token(TokenKind.StringLiteral, rawText, offset, strVal: value);
        public static Token Id(string name, int offset) =>
            new Token(TokenKind.Identifier, name, offset, strVal: name);
        public static Token Op(TokenKind kind, string text, int offset) =>
            new Token(kind, text, offset);
        public static Token Eof(int offset) =>
            new Token(TokenKind.Eof, "", offset);
    }
    internal sealed class LexResult
    {
        public IReadOnlyList<Token> Tokens { get; }
        public IReadOnlyList<ConditionParseDiagnostic> Diagnostics { get; }
        public bool HasErrors => Diagnostics.Count > 0;

        public LexResult(IReadOnlyList<Token> tokens, IReadOnlyList<ConditionParseDiagnostic> diagnostics)
        {
            Tokens = tokens;
            Diagnostics = diagnostics;
        }
    }
    internal static class ConditionLexer
    {
        private const string I18nSyntaxError = "vn.error.condition.syntax";

        public static LexResult Tokenize(string source)
        {
            if (source == null) source = "";
            var tokens = new List<Token>();
            var diagnostics = new List<ConditionParseDiagnostic>();
            int pos = 0;
            int len = source.Length;

            while (pos < len)
            {
                // Skip whitespace
                if (char.IsWhiteSpace(source[pos])) { pos++; continue; }

                int start = pos;
                char c = source[pos];

                // Two-character operators
                if (pos + 1 < len)
                {
                    string two = source.Substring(pos, 2);
                    switch (two)
                    {
                        case "==": tokens.Add(Token.Op(TokenKind.Eq, "==", start)); pos += 2; continue;
                        case "!=": tokens.Add(Token.Op(TokenKind.NotEq, "!=", start)); pos += 2; continue;
                        case "<=": tokens.Add(Token.Op(TokenKind.LtEq, "<=", start)); pos += 2; continue;
                        case ">=": tokens.Add(Token.Op(TokenKind.GtEq, ">=", start)); pos += 2; continue;
                        case "&&": tokens.Add(Token.Op(TokenKind.And, "&&", start)); pos += 2; continue;
                        case "||": tokens.Add(Token.Op(TokenKind.Or, "||", start)); pos += 2; continue;
                    }
                }

                // Single-character operators
                switch (c)
                {
                    case '<': tokens.Add(Token.Op(TokenKind.Lt, "<", start)); pos++; continue;
                    case '>': tokens.Add(Token.Op(TokenKind.Gt, ">", start)); pos++; continue;
                    case '!': tokens.Add(Token.Op(TokenKind.Not, "!", start)); pos++; continue;
                    case '(': tokens.Add(Token.Op(TokenKind.LParen, "(", start)); pos++; continue;
                    case ')': tokens.Add(Token.Op(TokenKind.RParen, ")", start)); pos++; continue;
                }

                // String literal "..."
                if (c == '"')
                {
                    var sb = new System.Text.StringBuilder();
                    int rawStart = pos;
                    pos++; // skip opening "
                    bool closed = false;
                    while (pos < len)
                    {
                        char ch = source[pos];
                        if (ch == '\\' && pos + 1 < len)
                        {
                            pos++;
                            char esc = source[pos];
                            switch (esc)
                            {
                                case '"': sb.Append('"'); break;
                                case '\\': sb.Append('\\'); break;
                                default: sb.Append('\\'); sb.Append(esc); break;
                            }
                            pos++;
                        }
                        else if (ch == '"')
                        {
                            pos++; // skip closing "
                            closed = true;
                            break;
                        }
                        else
                        {
                            sb.Append(ch);
                            pos++;
                        }
                    }
                    if (!closed)
                    {
                        diagnostics.Add(new ConditionParseDiagnostic(
                            ConditionParseDiagnosticKind.SyntaxError,
                            I18nSyntaxError, rawStart, pos - rawStart,
                            new System.Collections.Generic.Dictionary<string, string>
                            { ["detail"] = "Unclosed string literal" }));
                    }
                    string raw = source.Substring(rawStart, pos - rawStart);
                    tokens.Add(Token.Str(sb.ToString(), raw, rawStart));
                    continue;
                }

                // Int literal or negative int
                if (char.IsDigit(c) || (c == '-' && pos + 1 < len && char.IsDigit(source[pos + 1])))
                {
                    int numStart = pos;
                    if (c == '-') pos++;
                    while (pos < len && char.IsDigit(source[pos])) pos++;
                    string numText = source.Substring(numStart, pos - numStart);
                    if (int.TryParse(numText, NumberStyles.Integer, CultureInfo.InvariantCulture, out int intVal))
                        tokens.Add(Token.Int(intVal, numText, numStart));
                    else
                        diagnostics.Add(new ConditionParseDiagnostic(
                            ConditionParseDiagnosticKind.SyntaxError,
                            I18nSyntaxError, numStart, pos - numStart,
                            new System.Collections.Generic.Dictionary<string, string>
                            { ["detail"] = $"Integer literal overflow: {numText}" }));
                    continue;
                }

                // Identifier or bool literal (true/false)
                if (char.IsLetter(c) || c == '_')
                {
                    int idStart = pos;
                    while (pos < len && (char.IsLetterOrDigit(source[pos]) || source[pos] == '_'))
                        pos++;
                    string word = source.Substring(idStart, pos - idStart);
                    if (word == "true") tokens.Add(Token.Bool(true, idStart));
                    else if (word == "false") tokens.Add(Token.Bool(false, idStart));
                    else tokens.Add(Token.Id(word, idStart));
                    continue;
                }

                // Unknown character — SyntaxError
                diagnostics.Add(new ConditionParseDiagnostic(
                    ConditionParseDiagnosticKind.SyntaxError,
                    I18nSyntaxError, pos, 1,
                    new System.Collections.Generic.Dictionary<string, string>
                    { ["char"] = c.ToString() }));
                pos++;
            }

            tokens.Add(Token.Eof(len));
            return new LexResult(tokens, diagnostics);
        }
    }
}

namespace PortalFlow.Xerox.Story.Editor
{
    internal sealed class ConditionParser : IConditionParser
    {
        private static readonly IReadOnlyList<ConditionParseDiagnostic> EmptyDiagnostics =
            Array.Empty<ConditionParseDiagnostic>();

        private const string I18nSyntax = "vn.error.condition.syntax";
        private const string I18nUnknownVar = "vn.error.condition.unknown_variable";
        private const string I18nTypeMismatch = "vn.error.condition.type_mismatch";
        private const string I18nTokenLimit = "vn.error.condition.token_limit";
        private const string I18nDepthLimit = "vn.error.condition.depth_limit";
        private const string I18nUnsupportedVersion = "vn.error.condition.unsupported_grammar_version";

        public ParseResult Parse(string source, IConditionScopeIndex scopeIndex, GrammarVersion version)
        {
            // Unsupported grammar version check — before lexing
            if (version != GrammarVersion.V1)
            {
                return Fail(new ConditionParseDiagnostic(
                    ConditionParseDiagnosticKind.UnsupportedGrammarVersion,
                    I18nUnsupportedVersion, 0, source?.Length ?? 0,
                    new Dictionary<string, string> { ["version"] = ((int)version).ToString() }));
            }

            // Lex
            var lexResult = ConditionLexer.Tokenize(source ?? "");

            // Propagate lex errors
            if (lexResult.HasErrors)
            {
                return new ParseResult(null, lexResult.Diagnostics);
            }

            // Token limit check (EOF not counted)
            int tokenCount = lexResult.Tokens.Count - 1; // subtract EOF
            if (tokenCount > ConditionGrammarVersion.MaxTokens)
            {
                return Fail(new ConditionParseDiagnostic(
                    ConditionParseDiagnosticKind.TokenLimitExceeded,
                    I18nTokenLimit, 0, source?.Length ?? 0,
                    new Dictionary<string, string>
                    {
                        ["count"] = tokenCount.ToString(),
                        ["max"] = ConditionGrammarVersion.MaxTokens.ToString()
                    }));
            }

            // Parse
            var ctx = new ParseContext(lexResult.Tokens, scopeIndex ?? new EmptyScopeIndex());
            var ast = ctx.ParseOr();

            if (ctx.Diagnostics.Count > 0)
                return new ParseResult(null, ctx.Diagnostics);

            // Must consume all tokens (except EOF)
            if (ctx.Current.Kind != TokenKind.Eof)
            {
                ctx.AddDiagnostic(new ConditionParseDiagnostic(
                    ConditionParseDiagnosticKind.SyntaxError,
                    I18nSyntax, ctx.Current.Offset, ctx.Current.Text.Length,
                    new Dictionary<string, string> { ["token"] = ctx.Current.Text }));
                return new ParseResult(null, ctx.Diagnostics);
            }

            if (ast == null || ctx.Diagnostics.Count > 0)
                return new ParseResult(null, ctx.Diagnostics);

            return new ParseResult(ast, EmptyDiagnostics);
        }

        private static ParseResult Fail(ConditionParseDiagnostic diag)
            => new ParseResult(null, new[] { diag });

        // ── Parse context ─────────────────────────────────────────────────────────

        private sealed class ParseContext
        {
            private readonly IReadOnlyList<Token> _tokens;
            private readonly IConditionScopeIndex _scope;
            private int _pos;
            private int _depth;
            public List<ConditionParseDiagnostic> Diagnostics { get; } = new List<ConditionParseDiagnostic>();

            public ParseContext(IReadOnlyList<Token> tokens, IConditionScopeIndex scope)
            {
                _tokens = tokens;
                _scope = scope;
                _pos = 0;
                _depth = 0;
            }

            public Token Current => _tokens[_pos];

            private Token Consume()
            {
                var t = _tokens[_pos];
                if (t.Kind != TokenKind.Eof) _pos++;
                return t;
            }

            public void AddDiagnostic(ConditionParseDiagnostic diag)
                => Diagnostics.Add(diag);

            private bool HasErrors => Diagnostics.Count > 0;

            // ── Recursive descent ─────────────────────────────────────────────────

            // Level 6 (lowest precedence): Or
            public ConditionAst ParseOr()
            {
                if (HasErrors) return null;
                var left = ParseAnd();
                if (HasErrors) { return null; }

                while (Current.Kind == TokenKind.Or)
                {
                    Consume();
                    var right = ParseAnd();
                    if (HasErrors) { return null; }

                    // Type check: both sides must be bool-typed
                    if (!TypeCheckBoolOperand("||", left, right))
                    { return null; }

                    left = new BooleanBinary(left, BooleanBinaryOp.Or, right);
                }
                return left;
            }

            // Level 5: And
            private ConditionAst ParseAnd()
            {
                if (HasErrors) return null;
                var left = ParseEquality();
                if (HasErrors) return null;

                while (Current.Kind == TokenKind.And)
                {
                    Consume();
                    var right = ParseEquality();
                    if (HasErrors) return null;

                    if (!TypeCheckBoolOperand("&&", left, right)) return null;

                    left = new BooleanBinary(left, BooleanBinaryOp.And, right);
                }
                return left;
            }

            // Level 4: Equality (== !=)
            private ConditionAst ParseEquality()
            {
                if (HasErrors) return null;
                var left = ParseRelational();
                if (HasErrors) return null;

                while (Current.Kind == TokenKind.Eq || Current.Kind == TokenKind.NotEq)
                {
                    var opToken = Consume();
                    var right = ParseRelational();
                    if (HasErrors) return null;

                    var op = opToken.Kind == TokenKind.Eq ? ComparisonOp.Eq : ComparisonOp.NotEq;

                    // Type check: Eq/NotEq — both sides must be same type
                    var leftType = InferExprType(left);
                    var rightType = InferExprType(right);
                    if (!TypeCheckSameType(op, left, leftType, right, rightType, allowRelational: false))
                        return null;

                    left = new Comparison(left, op, right);
                }
                return left;
            }

            // Level 3: Relational (< <= > >=)
            private ConditionAst ParseRelational()
            {
                if (HasErrors) return null;
                var left = ParseUnary();
                if (HasErrors) return null;

                while (Current.Kind == TokenKind.Lt || Current.Kind == TokenKind.LtEq ||
                       Current.Kind == TokenKind.Gt || Current.Kind == TokenKind.GtEq)
                {
                    var opToken = Consume();
                    var right = ParseUnary();
                    if (HasErrors) return null;

                    var op = OpFromToken(opToken.Kind);

                    // Type check: relational requires int/int
                    var leftType = InferExprType(left);
                    var rightType = InferExprType(right);
                    if (!TypeCheckSameType(op, left, leftType, right, rightType, allowRelational: true))
                        return null;

                    left = new Comparison(left, op, right);
                }
                return left;
            }

            // Level 2: Unary (!)
            private ConditionAst ParseUnary()
            {
                if (HasErrors) return null;
                // CR-01: track depth here to prevent DoS via deeply nested `!(!(!...))` chains.
                // ParseOr covers parenthesis nesting; ParseUnary covers right-recursive `!` nesting.
                _depth++;
                if (_depth > ConditionGrammarVersion.MaxDepth)
                {
                    AddDiagnostic(new ConditionParseDiagnostic(
                        ConditionParseDiagnosticKind.DepthLimitExceeded,
                        "vn.error.condition.depth_limit", Current.Offset, 0,
                        new Dictionary<string, string>
                        { ["max"] = ConditionGrammarVersion.MaxDepth.ToString() }));
                    _depth--;
                    return null;
                }
                if (Current.Kind == TokenKind.Not)
                {
                    var notToken = Consume();
                    var operand = ParseUnary(); // right-associative
                    if (HasErrors) { _depth--; return null; }

                    // Type check: ! requires bool operand
                    var operandType = InferExprType(operand);
                    if (operandType != null && operandType != ExprType.Bool)
                    {
                        AddDiagnostic(new ConditionParseDiagnostic(
                            ConditionParseDiagnosticKind.TypeMismatch,
                            "vn.error.condition.type_mismatch", notToken.Offset, 1,
                            new Dictionary<string, string>
                            { ["op"] = "!", ["expected"] = "bool", ["got"] = operandType.ToString().ToLower() }));
                        _depth--;
                        return null;
                    }
                    _depth--;
                    return new BooleanUnary(BooleanUnaryOp.Not, operand);
                }
                var result = ParsePrimary();
                _depth--;
                return result;
            }

            // Level 1: Primary (literals, identifiers, parentheses)
            private ConditionAst ParsePrimary()
            {
                if (HasErrors) return null;
                var token = Current;

                switch (token.Kind)
                {
                    case TokenKind.BoolLiteral:
                        Consume();
                        return new LiteralBool(token.BoolValue);

                    case TokenKind.IntLiteral:
                        Consume();
                        return new LiteralInt(token.IntValue);

                    case TokenKind.StringLiteral:
                        Consume();
                        return new LiteralString(token.StringValue);

                    case TokenKind.Identifier:
                    {
                        Consume();
                        var name = token.StringValue;
                        // Check scope index
                        if (!_scope.TryGetVariable(name, out _))
                        {
                            AddDiagnostic(new ConditionParseDiagnostic(
                                ConditionParseDiagnosticKind.UnknownVariable,
                                I18nUnknownVar, token.Offset, token.Text.Length,
                                new Dictionary<string, string> { ["name"] = name }));
                            return null;
                        }
                        return new VariableRef(name);
                    }

                    case TokenKind.LParen:
                    {
                        Consume(); // (
                        var inner = ParseOr();
                        if (HasErrors) return null;
                        if (Current.Kind != TokenKind.RParen)
                        {
                            AddDiagnostic(new ConditionParseDiagnostic(
                                ConditionParseDiagnosticKind.SyntaxError,
                                I18nSyntax, Current.Offset, Current.Text.Length,
                                new Dictionary<string, string> { ["expected"] = ")", ["got"] = Current.Text }));
                            return null;
                        }
                        Consume(); // )
                        return new Parenthesis(inner);
                    }

                    case TokenKind.Eof:
                        AddDiagnostic(new ConditionParseDiagnostic(
                            ConditionParseDiagnosticKind.SyntaxError,
                            I18nSyntax, token.Offset, 0,
                            new Dictionary<string, string> { ["detail"] = "Unexpected end of expression" }));
                        return null;

                    default:
                        AddDiagnostic(new ConditionParseDiagnostic(
                            ConditionParseDiagnosticKind.SyntaxError,
                            I18nSyntax, token.Offset, token.Text.Length,
                            new Dictionary<string, string> { ["token"] = token.Text }));
                        Consume(); // consume bad token to avoid infinite loop
                        return null;
                }
            }

            // ── Type inference ────────────────────────────────────────────────────

            private enum ExprType { Bool, Int, String }

            private ExprType? InferExprType(ConditionAst ast)
            {
                if (ast == null) return null;
                switch (ast)
                {
                    case LiteralBool _: return ExprType.Bool;
                    case LiteralInt _: return ExprType.Int;
                    case LiteralString _: return ExprType.String;
                    case VariableRef vr:
                    {
                        if (_scope.TryGetVariable(vr.VariableName, out var vt))
                        {
                            switch (vt)
                            {
                                case ConditionVariableType.Bool: return ExprType.Bool;
                                case ConditionVariableType.Int: return ExprType.Int;
                                case ConditionVariableType.String: return ExprType.String;
                            }
                        }
                        return null; // unknown variable type (already reported as UnknownVariable)
                    }
                    case Parenthesis paren: return InferExprType(paren.Inner);
                    case Comparison _: return ExprType.Bool;
                    case BooleanBinary _: return ExprType.Bool;
                    case BooleanUnary _: return ExprType.Bool;
                    default: return null;
                }
            }

            // ── Type checks ───────────────────────────────────────────────────────

            private bool TypeCheckBoolOperand(string op, ConditionAst left, ConditionAst right)
            {
                var lt = InferExprType(left);
                var rt = InferExprType(right);

                // Nulls from VariableRef that already got UnknownVariable — already failed
                if (HasErrors) return false;

                bool leftOk = lt == null || lt == ExprType.Bool;
                bool rightOk = rt == null || rt == ExprType.Bool;

                if (!leftOk || !rightOk)
                {
                    var badType = !leftOk ? lt : rt;
                    AddDiagnostic(new ConditionParseDiagnostic(
                        ConditionParseDiagnosticKind.TypeMismatch,
                        I18nTypeMismatch, 0, 0,
                        new Dictionary<string, string>
                        {
                            ["op"] = op,
                            ["expected"] = "bool",
                            ["got"] = badType?.ToString().ToLower() ?? "unknown"
                        }));
                    return false;
                }
                return true;
            }

            private bool TypeCheckSameType(ComparisonOp op,
                ConditionAst left, ExprType? leftType,
                ConditionAst right, ExprType? rightType,
                bool allowRelational)
            {
                // Resolve type: if one side is null (VariableRef), use the other side's type
                ExprType? resolved;
                if (leftType == null && rightType == null) resolved = null;
                else if (leftType == null) resolved = rightType;
                else if (rightType == null) resolved = leftType;
                else if (leftType != rightType)
                {
                    // Explicit mismatch
                    AddDiagnostic(new ConditionParseDiagnostic(
                        ConditionParseDiagnosticKind.TypeMismatch,
                        I18nTypeMismatch, 0, 0,
                        new Dictionary<string, string>
                        {
                            ["op"] = OpText(op),
                            ["left"] = leftType.ToString().ToLower(),
                            ["right"] = rightType.ToString().ToLower()
                        }));
                    return false;
                }
                else resolved = leftType;

                // Relational ops require int/int
                if (allowRelational && op != ComparisonOp.Eq && op != ComparisonOp.NotEq)
                {
                    if (resolved != null && resolved != ExprType.Int)
                    {
                        AddDiagnostic(new ConditionParseDiagnostic(
                            ConditionParseDiagnosticKind.TypeMismatch,
                            I18nTypeMismatch, 0, 0,
                            new Dictionary<string, string>
                            {
                                ["op"] = OpText(op),
                                ["expected"] = "int",
                                ["got"] = resolved.ToString().ToLower()
                            }));
                        return false;
                    }
                }
                return true;
            }

            // ── Helpers ────────────────────────────────────────────────────────────

            private static ComparisonOp OpFromToken(TokenKind kind)
            {
                switch (kind)
                {
                    case TokenKind.Lt: return ComparisonOp.Lt;
                    case TokenKind.LtEq: return ComparisonOp.LtEq;
                    case TokenKind.Gt: return ComparisonOp.Gt;
                    case TokenKind.GtEq: return ComparisonOp.GtEq;
                    case TokenKind.Eq: return ComparisonOp.Eq;
                    case TokenKind.NotEq: return ComparisonOp.NotEq;
                    default: return ComparisonOp.Eq;
                }
            }

            private static string OpText(ComparisonOp op)
            {
                switch (op)
                {
                    case ComparisonOp.Eq: return "==";
                    case ComparisonOp.NotEq: return "!=";
                    case ComparisonOp.Lt: return "<";
                    case ComparisonOp.LtEq: return "<=";
                    case ComparisonOp.Gt: return ">";
                    case ComparisonOp.GtEq: return ">=";
                    default: return "?";
                }
            }

            private static readonly IReadOnlyList<ConditionParseDiagnostic> NoI18nDiagnostics =
                Array.Empty<ConditionParseDiagnostic>();
        }

        private sealed class EmptyScopeIndex : IConditionScopeIndex
        {
            public bool TryGetVariable(string name, out ConditionVariableType type)
            {
                type = default;
                return false;
            }
        }
    }
}

// Polyfill required for C# 9 'init' setters under .NET Standard 2.0 (Unity).
namespace System.Runtime.CompilerServices
{
    internal sealed class IsExternalInit { }
}
