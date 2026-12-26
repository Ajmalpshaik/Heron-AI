// Heron-Agent:  none
// Heron-Step:   14
// Heron-Status: DRAFT
// Heron-Since:  0.1.0
// Heron-Layer:  revit
// See docs/29-metadata-standard.md

using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Heron.Revit.Addin
{
    /// <summary>
    /// Turns runaway recursion in a fragment into a FINDING instead of a dead
    /// Revit.
    ///
    /// THE HOLE THIS CLOSES. RunScript catches Exception and its comment says
    /// "a fragment that throws is a finding, not a crash". That is true of
    /// every exception except one. StackOverflowException cannot be caught -
    /// since .NET 2.0 the runtime fails fast on it, no handler runs, no
    /// finally runs, nothing is written and nothing is asked. A fragment that
    /// recurses without a floor does not return an error. It ends the process
    /// it is running in, and that process is REVIT, holding the user's unsaved
    /// model.
    ///
    /// RuntimeHelpers.EnsureSufficientExecutionStack() throws a CATCHABLE
    /// InsufficientExecutionStackException just before the stack would
    /// actually run out. Injected at the top of every body that recursion must
    /// pass through, it converts the uncatchable failure into the ordinary one
    /// RunScript already handles.
    ///
    /// WHY THIS GUARDS LAMBDAS WHEN THE IDEA IT CAME FROM DELIBERATELY DOES
    /// NOT. The technique is well known and the usual advice is to guard named
    /// members and leave anonymous functions alone, on the grounds that
    /// recursion flowing only through lambdas is not a real-world shape. THAT
    /// REASONING IS CORRECT FOR ORDINARY C# AND WRONG HERE. A Heron fragment
    /// is a SCRIPT: measured 2026-09-16 across all 372 fragments, NOT ONE
    /// declares a method or a local function. They are top-level statements
    /// and `Func<>` / `Action<>` lambdas, so guarding named members only would
    /// guard nothing at all in this repository. Taking that rule unexamined
    /// would have produced a guard that compiles, passes review, and protects
    /// against nothing.
    ///
    /// WHAT IS DELIBERATELY LEFT ALONE, and it is a real gap rather than an
    /// oversight: an EXPRESSION-bodied lambda (`x => expr`). Rewriting one
    /// into a statement lambda changes what it converts to - Func versus
    /// Expression - and can silently pick a different overload. A fragment
    /// that breaks its own recursion entirely through expression-bodied
    /// lambdas is still unguarded. Nothing in the library does that today, and
    /// the trade is deliberate: a guard that occasionally misses is worth far
    /// more than one that changes what working code means.
    ///
    /// LINE NUMBERS SURVIVE. The injected statement carries no trivia of its
    /// own, so it shares a line with the brace it follows and every original
    /// statement keeps its line - and it goes BEFORE that brace's line
    /// ending, not after it, so a #if opening the body still begins its line
    /// (see AtHead). That matters because Compile() reports compiler
    /// diagnostics with a prologue offset and tells the reader to subtract it
    /// to find the line in fragment.cs. Column positions within that one line
    /// do move, which is why this must never be used for anything that maps
    /// character offsets.
    ///
    /// IT MUST NEVER BE THE REASON A FRAGMENT STOPS WORKING. Compile() calls
    /// Guard() inside a try and falls back to the original source if anything
    /// at all goes wrong. A rewriter that hardens the common case and breaks
    /// the rare one has made the trade backwards.
    ///
    /// IT ALSO PUTS THE RUN CLOCK IN, since 2026-10-17 (D-129). A loop that
    /// never ends is the other way a fragment takes Revit down with it - not
    /// by crashing it, by never handing the thread back. So beside the stack
    /// check at the entry of every body above, and at the head of every loop
    /// body - for, foreach, a deconstructing foreach, while and do - goes a
    /// call to HeronRunClock.Check(), which throws when the job is out of
    /// time or Heron was told to stop. A loop whose body is one statement
    /// gets braces round it, carrying that statement's own trivia so that no
    /// line moves. Recursion needs no loop of its own: every call passes the
    /// entry check. What stays unchecked is what stays unguarded above - an
    /// expression-bodied lambda, and so every LINQ query - and a loop made
    /// with goto, which no fragment writes today.
    ///
    /// AND IT MARKS A TOOL'S OWN REFUSAL, since 2026-12-26 (issue #2266). A
    /// tool that stops on purpose throws InvalidOperationException with plain
    /// words, and .NET and Revit throw the same type of their own accord, so
    /// once it is caught nothing on it says which it was. Here it can be
    /// said for certain, because here is where the tool's own text is: the
    /// one `throw new InvalidOperationException("...")` that the tool wrote
    /// is given a mark in the exception's own Data, and nothing else is.
    /// HeronToolRefusal reads it. WITHOUT THE MARK IT IS A FAULT, so whatever
    /// this misses is told as a crash and never the other way about - see
    /// Refusals for what it leaves unmarked on purpose.
    ///
    /// AND IT CHECKS A RIBBON COMMAND'S NAME AS IT IS USED (issue #2254). A
    /// tool may post any button's command but Heron's own, and a name kept in
    /// a variable is only known while the tool runs - so every name handed to
    /// RevitCommandId.LookupCommandId goes through one plain expression first,
    /// which stops the tool when it is Heron's and hands on any other name as
    /// it was. HeronOwnButtons.PressesHeron reads the text this makes, before
    /// anything is compiled: a call it finds without the check is refused, so
    /// a tool this could not rewrite does not get past.
    /// </summary>
    internal sealed class HeronStackGuard : CSharpSyntaxRewriter
    {
        /// <summary>
        /// Fully qualified with `global::` so it needs no using directive and
        /// cannot be captured by a type a fragment happens to declare.
        /// </summary>
        private const string GuardText =
            "global::System.Runtime.CompilerServices.RuntimeHelpers"
            + ".EnsureSufficientExecutionStack();";

        /// <summary>
        /// The run clock's check, qualified the same way. HeronRunClock is a
        /// public top-level type of the add-in's assembly, which every script
        /// already references because its globals type lives there.
        /// </summary>
        private const string ClockText =
            "global::Heron.Revit.Addin.HeronRunClock.Check();";

        /// <summary>
        /// The mark, as the initializer of the exception the tool makes. The
        /// type thrown is unchanged, so a tool's own catch still meets it, and
        /// a `throw;` further out still carries it. The key is
        /// HeronToolRefusal.Key: this file is built into Heron.Scripting too,
        /// which links no third file, so tests/Heron.StackGuard.TestHost holds
        /// the two together.
        /// </summary>
        private const string MarkText =
            "new object() { Data = { [\"Heron.ToolRefusal\"] = true } }";

        /// <summary>
        /// The check on a ribbon command's name, with the name to follow in
        /// brackets. Everything in it is written in full, so it needs no using
        /// and no reference a tool has not got, and what it throws carries the
        /// mark above: the tool is refused, it did not crash. The same text as
        /// HeronOwnButtons.CheckedName, and OwnText the same as its OwnMark -
        /// tests/Heron.StackGuard.TestHost puts the two classes together.
        /// </summary>
        private const string CheckText =
            "((global::System.Func<string, string>)(heronName => heronName != null"
            + " && heronName.IndexOf(\"Heron\", global::System.StringComparison.OrdinalIgnoreCase) >= 0"
            + " ? throw new global::System.InvalidOperationException(\"This tool would press one of"
            + " Heron's own ribbon buttons, and only a person presses those.\")"
            + " { Data = { [\"Heron.ToolRefusal\"] = true } } : heronName))";

        private const string Finds = "LookupCommandId";

        /// <summary>Put after the word where it is the tool's own name for something, or in code this release leaves out.</summary>
        private const string OwnText = "/*Heron: not Revit's*/";

        private readonly HashSet<int> _refusals;   // where each one starts
        private readonly bool _finds;              // the word is in the tool at all
        private readonly bool _namesItsOwn;        // the tool declares something by that name
        private readonly HashSet<string> _revits = new HashSet<string>(StringComparer.Ordinal) { "RevitCommandId" };
        private readonly bool _bareIsRevits;

        private HeronStackGuard(SyntaxNode root)
        {
            _refusals = Refusals.In(root);
            var words = root.DescendantTokens().Where(IsFinds).ToList();
            _finds = words.Count > 0 || root.ToFullString().Contains(Finds);
            _namesItsOwn = words.Any(Declares);
            if (!_namesItsOwn) return;

            foreach (var one in root.DescendantNodes().OfType<UsingDirectiveSyntax>())
            {
                if (one.Name == null || !one.Name.ToString().EndsWith("RevitCommandId", StringComparison.Ordinal)) continue;
                if (one.Alias != null) _revits.Add(one.Alias.Name.Identifier.ValueText);
                if (one.StaticKeyword.IsKind(SyntaxKind.StaticKeyword)) _bareIsRevits = true;
            }
        }

        private static InitializerExpressionSyntax Mark()
        {
            return ((ObjectCreationExpressionSyntax)SyntaxFactory.ParseExpression(MarkText))
                .Initializer.WithLeadingTrivia().WithTrailingTrivia();
        }

        private static StatementSyntax Guard()
        {
            return SyntaxFactory.ParseStatement(GuardText)
                .WithLeadingTrivia()
                .WithTrailingTrivia();
        }

        private static StatementSyntax Clock()
        {
            return SyntaxFactory.ParseStatement(ClockText)
                .WithLeadingTrivia()
                .WithTrailingTrivia();
        }

        /// <summary>
        /// The fragment's source with the guard injected, or the source
        /// unchanged if it cannot be parsed or rewritten.
        ///
        /// Parsed as a SCRIPT, which is how CSharpScript will parse it too - a
        /// fragment's top-level statements are not legal in a regular
        /// compilation unit and would come back as a tree full of errors.
        /// </summary>
        public static string Apply(string source)
        {
            if (string.IsNullOrEmpty(source)) return source;

            try
            {
                var options = new CSharpParseOptions(kind: SourceCodeKind.Script);
                var tree = CSharpSyntaxTree.ParseText(source, options);

                // A fragment that does not parse is a compile error, and
                // Compile() is about to report it far better than this can.
                // Rewriting a broken tree could only make that message worse.
                if (tree.GetDiagnostics().GetEnumerator().MoveNext())
                    return source;

                var root = tree.GetRoot();
                var rewritten = new HeronStackGuard(root).Visit(root);
                return rewritten == null ? source : rewritten.ToFullString();
            }
            catch (Exception)
            {
                // Deliberately silent and deliberately total. The guard is a
                // safety net; a safety net that can itself fail the run is a
                // hazard. If it cannot be applied, the fragment runs exactly
                // as it did before this class existed.
                return source;
            }
        }

        private static BlockSyntax Prepend(BlockSyntax body)
        {
            return AtHead(body, Guard(), Clock());
        }

        /// <summary>
        /// The statements put first in a block, ON THE BRACE'S OWN LINE.
        ///
        /// The opening brace hands its trailing trivia - its line ending, and
        /// any comment before it - to the last statement put in, so the
        /// injected text sits between the brace and the end of that line.
        /// Placed after it instead, it would share a line with whatever opens
        /// the body, and when that is an #if the directive is no longer first
        /// on its line: CS1040, a fragment that compiled yesterday and does
        /// not today. Measured 2026-10-17 on find-untagged-elements and
        /// tag-elements-in-view, whose foreach bodies open with
        /// `#if REVIT2020 || REVIT2021`. Trivia is moved, never added.
        /// </summary>
        private static BlockSyntax AtHead(BlockSyntax body, params StatementSyntax[] first)
        {
            var open = body.OpenBraceToken;
            first[first.Length - 1] = first[first.Length - 1]
                .WithTrailingTrivia(open.TrailingTrivia);
            return body
                .WithOpenBraceToken(open.WithTrailingTrivia())
                .WithStatements(body.Statements.InsertRange(0, first));
        }

        /// <summary>
        /// A loop body with the clock's check at its head. A body that is one
        /// statement becomes a block of two, and the statement's own leading
        /// and trailing trivia move out onto the new braces - so its comments,
        /// its newline and any #if around it stay where they were, and nothing
        /// is added that could move a line.
        /// </summary>
        private static StatementSyntax Checked(StatementSyntax body)
        {
            var block = body as BlockSyntax;
            if (block != null) return AtHead(block, Clock());

            var open = SyntaxFactory.Token(SyntaxKind.OpenBraceToken)
                .WithLeadingTrivia(body.GetLeadingTrivia())
                .WithTrailingTrivia();
            var close = SyntaxFactory.Token(SyntaxKind.CloseBraceToken)
                .WithLeadingTrivia()
                .WithTrailingTrivia(body.GetTrailingTrivia());
            var inner = body.WithLeadingTrivia().WithTrailingTrivia();

            return SyntaxFactory.Block(open,
                SyntaxFactory.List(new[] { Clock(), inner }), close);
        }

        // ---- the shapes a Heron fragment actually contains ----

        public override SyntaxNode VisitParenthesizedLambdaExpression(
            ParenthesizedLambdaExpressionSyntax node)
        {
            var visited = (ParenthesizedLambdaExpressionSyntax)
                base.VisitParenthesizedLambdaExpression(node);
            return visited.Block == null
                ? (SyntaxNode)visited
                : visited.WithBlock(Prepend(visited.Block));
        }

        public override SyntaxNode VisitSimpleLambdaExpression(
            SimpleLambdaExpressionSyntax node)
        {
            var visited = (SimpleLambdaExpressionSyntax)
                base.VisitSimpleLambdaExpression(node);
            return visited.Block == null
                ? (SyntaxNode)visited
                : visited.WithBlock(Prepend(visited.Block));
        }

        public override SyntaxNode VisitAnonymousMethodExpression(
            AnonymousMethodExpressionSyntax node)
        {
            var visited = (AnonymousMethodExpressionSyntax)
                base.VisitAnonymousMethodExpression(node);
            return visited.Block == null
                ? (SyntaxNode)visited
                : visited.WithBlock(Prepend(visited.Block));
        }

        // ---- shapes no fragment uses today, guarded so the first one that
        // ---- does is not silently unprotected ----

        public override SyntaxNode VisitLocalFunctionStatement(
            LocalFunctionStatementSyntax node)
        {
            var visited = (LocalFunctionStatementSyntax)
                base.VisitLocalFunctionStatement(node);
            return visited.Body == null
                ? (SyntaxNode)visited
                : visited.WithBody(Prepend(visited.Body));
        }

        public override SyntaxNode VisitMethodDeclaration(MethodDeclarationSyntax node)
        {
            var visited = (MethodDeclarationSyntax)base.VisitMethodDeclaration(node);
            return visited.Body == null
                ? (SyntaxNode)visited
                : visited.WithBody(Prepend(visited.Body));
        }

        // ---- every loop, for the run clock (D-129). A fragment that loops
        // ---- for ever goes round one of these, so each pass asks the clock.

        public override SyntaxNode VisitForStatement(ForStatementSyntax node)
        {
            var visited = (ForStatementSyntax)base.VisitForStatement(node);
            return visited.WithStatement(Checked(visited.Statement));
        }

        public override SyntaxNode VisitForEachStatement(ForEachStatementSyntax node)
        {
            var visited = (ForEachStatementSyntax)base.VisitForEachStatement(node);
            return visited.WithStatement(Checked(visited.Statement));
        }

        public override SyntaxNode VisitForEachVariableStatement(
            ForEachVariableStatementSyntax node)
        {
            var visited = (ForEachVariableStatementSyntax)
                base.VisitForEachVariableStatement(node);
            return visited.WithStatement(Checked(visited.Statement));
        }

        public override SyntaxNode VisitWhileStatement(WhileStatementSyntax node)
        {
            var visited = (WhileStatementSyntax)base.VisitWhileStatement(node);
            return visited.WithStatement(Checked(visited.Statement));
        }

        public override SyntaxNode VisitDoStatement(DoStatementSyntax node)
        {
            var visited = (DoStatementSyntax)base.VisitDoStatement(node);
            return visited.WithStatement(Checked(visited.Statement));
        }

        // ---- the tool's own refusal, marked (issue #2266)

        public override SyntaxNode VisitObjectCreationExpression(
            ObjectCreationExpressionSyntax node)
        {
            var visited = (ObjectCreationExpressionSyntax)
                base.VisitObjectCreationExpression(node);
            if (!_refusals.Contains(node.SpanStart)) return visited;

            // The line ending after the closing bracket, if there is one, goes
            // after the mark: nothing moves line.
            var arguments = visited.ArgumentList;
            return visited
                .WithArgumentList(arguments.WithTrailingTrivia())
                .WithInitializer(Mark().WithTrailingTrivia(arguments.GetTrailingTrivia()));
        }

        // ---- the name of a ribbon button's command (issue #2254)

        private static bool IsFinds(SyntaxToken token)
        {
            return token.IsKind(SyntaxKind.IdentifierToken) && token.ValueText == Finds;
        }

        /// <summary>A method, a variable, a parameter, a member the tool itself gives this name.</summary>
        private static bool Declares(SyntaxToken token)
        {
            var name = token.Parent as IdentifierNameSyntax;
            return name == null || name.Parent is NameColonSyntax || name.Parent is NameEqualsSyntax;
        }

        /// <summary>
        /// Whether this is Revit's call. IT IS, UNLESS THE TOOL SAYS OTHERWISE -
        /// by declaring the name itself, or by using it as Revit's cannot be.
        /// </summary>
        private bool IsRevits(IdentifierNameSyntax name)
        {
            if (Declares(name.Identifier) || name.Parent is MemberBindingExpressionSyntax) return false;

            var member = name.Parent as MemberAccessExpressionSyntax;
            if (member != null && member.Name != name) member = null;
            var whole = Outside(member ?? (ExpressionSyntax)name);
            var assigned = whole.Parent as AssignmentExpressionSyntax;
            if (assigned != null && assigned.Left == whole) return false;
            var call = whole.Parent as InvocationExpressionSyntax;
            if (call != null && call.Expression == whole
                && (call.ArgumentList.Arguments.Count != 1
                    || !call.ArgumentList.Arguments[0].RefKindKeyword.IsKind(SyntaxKind.None))) return false;

            if (!_namesItsOwn) return true;
            if (member == null) return _bareIsRevits;
            var on = member.Expression.DescendantNodesAndSelf().OfType<SimpleNameSyntax>().LastOrDefault();
            return on != null && _revits.Contains(on.Identifier.ValueText);
        }

        private static ExpressionSyntax Outside(ExpressionSyntax expression)
        {
            while (expression.Parent is ParenthesizedExpressionSyntax) expression = (ExpressionSyntax)expression.Parent;
            return expression;
        }

        /// <summary>The name an expression is, or ends in, when that is the call's.</summary>
        private static IdentifierNameSyntax FindsIn(ExpressionSyntax expression)
        {
            while (expression is ParenthesizedExpressionSyntax)
                expression = ((ParenthesizedExpressionSyntax)expression).Expression;
            var member = expression as MemberAccessExpressionSyntax;
            var name = (member == null ? expression : member.Name) as IdentifierNameSyntax;
            return name != null && IsFinds(name.Identifier) ? name : null;
        }

        /// <summary>`name` put through the check. Its comments and line endings stay round it.</summary>
        private static ExpressionSyntax CheckedName(ExpressionSyntax name)
        {
            return SyntaxFactory.InvocationExpression(
                    SyntaxFactory.ParseExpression(CheckText).WithLeadingTrivia(name.GetLeadingTrivia()),
                    SyntaxFactory.ArgumentList(SyntaxFactory.SingletonSeparatedList(
                        SyntaxFactory.Argument(name.WithLeadingTrivia()))));
        }

        public override SyntaxNode VisitInvocationExpression(InvocationExpressionSyntax node)
        {
            var visited = (InvocationExpressionSyntax)base.VisitInvocationExpression(node);
            if (!_finds) return visited;
            var name = FindsIn(node.Expression);
            if (name == null || !IsRevits(name)) return visited;

            var given = visited.ArgumentList.Arguments[0];
            return visited.WithArgumentList(visited.ArgumentList.WithArguments(
                SyntaxFactory.SingletonSeparatedList(given.WithExpression(CheckedName(given.Expression)))));
        }

        /// <summary>
        /// The call handed on as it is - `names.Select(RevitCommandId.LookupCommandId)` -
        /// becomes a lambda that checks and then makes the same call. Not inside
        /// `nameof`, where a lambda cannot stand: that one stays without the
        /// check, and so is refused.
        /// </summary>
        private SyntaxNode HandedOn(ExpressionSyntax node, SyntaxNode visited)
        {
            if (!_finds) return visited;
            var name = FindsIn(node);
            if (name == null || !IsRevits(name)) return visited;
            var whole = Outside(node);
            var call = whole.Parent as InvocationExpressionSyntax;
            if (call != null && call.Expression == whole) return visited;
            var asked = whole.Parent is ArgumentSyntax ? whole.Parent.Parent.Parent as InvocationExpressionSyntax : null;
            if (asked != null && asked.Expression.ToString() == "nameof") return visited;

            var lambda = SyntaxFactory.ParseExpression("((string heronGiven) => heronCall(" + CheckText + "(heronGiven)))");
            var stands = lambda.DescendantNodes().OfType<IdentifierNameSyntax>()
                .First(n => n.Identifier.ValueText == "heronCall");
            return lambda.ReplaceNode(stands, visited.WithoutTrivia())
                .WithLeadingTrivia(visited.GetLeadingTrivia()).WithTrailingTrivia(visited.GetTrailingTrivia());
        }

        public override SyntaxNode VisitMemberAccessExpression(MemberAccessExpressionSyntax node)
        {
            return HandedOn(node, base.VisitMemberAccessExpression(node));
        }

        public override SyntaxNode VisitIdentifierName(IdentifierNameSyntax node)
        {
            var visited = base.VisitIdentifierName(node);
            var member = node.Parent as MemberAccessExpressionSyntax;
            return member != null && member.Name == node ? visited : HandedOn(node, visited);
        }

        public override SyntaxToken VisitToken(SyntaxToken token)
        {
            var visited = base.VisitToken(token);
            if (!_finds || !IsFinds(token)) return visited;
            var name = token.Parent as IdentifierNameSyntax;
            if (name != null && IsRevits(name)) return visited;
            return visited.WithTrailingTrivia(visited.TrailingTrivia.Insert(0, SyntaxFactory.Comment(OwnText)));
        }

        /// <summary>The `#if` branch this release leaves out is not compiled, so it finds nothing.</summary>
        public override SyntaxTrivia VisitTrivia(SyntaxTrivia trivia)
        {
            return _finds && trivia.IsKind(SyntaxKind.DisabledTextTrivia)
                ? SyntaxFactory.DisabledText(trivia.ToFullString().Replace(Finds, Finds + OwnText))
                : base.VisitTrivia(trivia);
        }

        /// <summary>
        /// Which `throw new InvalidOperationException("...")` in a tool are
        /// certainly the tool's own decision to stop.
        ///
        /// ONLY WHAT IS CERTAIN. A tool that catches a crash and throws a
        /// sentence of its own over it - "Revit refused this: " and whatever
        /// it caught - must not make a crash read as a refusal, so these are
        /// left unmarked and stay a fault:
        ///
        ///   - one thrown inside a catch, or in a helper a catch calls;
        ///   - one whose sentence holds anything that came from a caught
        ///     exception, however many names it went through, or that a helper
        ///     hands back from its own catch (row 5b-2374);
        ///   - one whose sentence, or a question round it, reads something a
        ///     catch set, however many names on - "it failed" kept in a flag
        ///     and thrown further down, or left standing after `if (fine) return;`
        ///   - one with an inner exception, no sentence, or an initializer of
        ///     its own.
        ///
        /// Names are matched as names, whatever their scope, which can only
        /// leave more unmarked. SO A STOP BEFORE EVERY CATCH IS TOLD APART BY
        /// ITS PLACE (row 5b-2374): where nothing can have been caught yet,
        /// the sentence is the tool's own whatever its names are used for
        /// further down. See NothingCaughtYet.
        ///
        /// What it cannot see is a tool that swallows a crash - in an empty
        /// catch, or in a helper whose catch answers "no" or nothing - and
        /// later stops over what is then missing: nothing in the tool says so.
        /// Nor a helper that keeps the caught words in a name and hands that
        /// back after its catch.
        /// </summary>
        private sealed class Refusals
        {
            private static readonly HashSet<string> Fills = new HashSet<string>(StringComparer.Ordinal)
            {
                "Add", "AddRange", "Append", "AppendLine", "AppendFormat", "Insert",
                "Enqueue", "Push", "UnionWith",
            };

            private readonly SyntaxNode _root;

            // Holds something of a caught exception; set by a catch; called from one.
            private readonly HashSet<string> _carries = new HashSet<string>(StringComparer.Ordinal);
            private readonly HashSet<string> _set = new HashSet<string>(StringComparer.Ordinal);
            private readonly HashSet<string> _called = new HashSet<string>(StringComparer.Ordinal);

            // Helpers that hand back something of what a catch of theirs caught.
            private readonly HashSet<string> _tells = new HashSet<string>(StringComparer.Ordinal);

            private Refusals(SyntaxNode root)
            {
                _root = root;
            }

            internal static HashSet<int> In(SyntaxNode root)
            {
                var own = new HashSet<int>();
                var made = root.DescendantNodes().OfType<ObjectCreationExpressionSyntax>()
                    .Where(IsPlainThrow).ToList();
                if (made.Count == 0) return own;

                var reads = new Refusals(root);
                reads.ReadCatches();
                foreach (var one in made)
                    if (reads.IsOwn(one) || reads.NothingCaughtYet(one)) own.Add(one.SpanStart);
                return own;
            }

            /// <summary>`throw new InvalidOperationException(one argument)`, and nothing more.</summary>
            private static bool IsPlainThrow(ObjectCreationExpressionSyntax made)
            {
                if (!(made.Parent is ThrowStatementSyntax || made.Parent is ThrowExpressionSyntax)) return false;
                if (made.Initializer != null || made.ArgumentList == null
                    || made.ArgumentList.Arguments.Count != 1) return false;
                var type = string.Concat(made.Type.DescendantTokens().Select(t => t.Text));
                return type == "InvalidOperationException" || type == "System.InvalidOperationException"
                    || type == "global::System.InvalidOperationException";
            }

            private bool IsOwn(ObjectCreationExpressionSyntax made)
            {
                var sentence = made.ArgumentList;
                if (Names(sentence, _carries) || Names(sentence, _set)) return false;

                foreach (var above in made.Ancestors())
                {
                    if (above is CatchClauseSyntax) return false;
                    var function = NameOf(above);
                    if (function != null && _called.Contains(function)) return false;
                    if (Reads(QuestionOf(above)) || LeftBefore(above)) return false;
                }
                return true;
            }

            /// <summary>
            /// Whether the tool gets to this stop before any catch of its own
            /// can have run. Every catch must stand further down, and nothing
            /// may bring the tool back up from one: no loop round both, no
            /// goto, and no method that is called from above. A catch in a
            /// lambda further down is one of them - it cannot be called before
            /// it is made. A stop inside a helper is never counted, because
            /// where the helper stands says nothing about when it runs.
            /// </summary>
            private bool NothingCaughtYet(ObjectCreationExpressionSyntax made)
            {
                if (made.Ancestors().Any(IsFunction)
                    || _root.DescendantNodes().OfType<GotoStatementSyntax>().Any()) return false;
                return _root.DescendantNodes().OfType<CatchClauseSyntax>().All(one =>
                    one.SpanStart > made.Span.End
                    && !one.Ancestors().Any(above => IsCalledByName(above)
                                                     || (IsLoop(above) && above.Span.Contains(made.Span))));
            }

            private static bool IsFunction(SyntaxNode node)
            {
                return node is AnonymousFunctionExpressionSyntax || IsCalledByName(node);
            }

            /// <summary>What can be called from above where it is written.</summary>
            private static bool IsCalledByName(SyntaxNode node)
            {
                return node is LocalFunctionStatementSyntax || node is BaseTypeDeclarationSyntax
                    || node is MemberDeclarationSyntax && !(node is GlobalStatementSyntax || node is FieldDeclarationSyntax);
            }

            private static bool IsLoop(SyntaxNode node)
            {
                return node is ForStatementSyntax || node is CommonForEachStatementSyntax
                    || node is WhileStatementSyntax || node is DoStatementSyntax;
            }

            private bool Reads(SyntaxNode asked)
            {
                return asked != null && (Names(asked, _set) || Names(asked, _carries));
            }

            /// <summary>What decides whether the inside of this node runs, or null.</summary>
            private static SyntaxNode QuestionOf(SyntaxNode node)
            {
                var asks = node as IfStatementSyntax;
                if (asks != null) return asks.Condition;
                var either = node as ConditionalExpressionSyntax;
                if (either != null) return either.Condition;
                var orElse = node as BinaryExpressionSyntax;
                if (orElse != null) return orElse.Left;
                var goesOn = node as WhileStatementSyntax;
                if (goesOn != null) return goesOn.Condition;
                var counts = node as ForStatementSyntax;
                if (counts != null) return counts.Condition;
                var each = node as ForEachStatementSyntax;
                if (each != null) return each.Expression;
                var picks = node as SwitchStatementSyntax;
                if (picks != null) return picks.Expression;
                var picked = node as SwitchExpressionSyntax;
                return picked == null ? null : picked.GoverningExpression;
            }

            /// <summary>An `if` before this one, over something a catch set, that leaves: what follows it answers it.</summary>
            private bool LeftBefore(SyntaxNode node)
            {
                if (!(node is StatementSyntax || node is GlobalStatementSyntax) || node.Parent == null) return false;
                foreach (var before in node.Parent.ChildNodes())
                {
                    if (before == node) return false;
                    var global = before as GlobalStatementSyntax;
                    var asks = (global == null ? before : global.Statement) as IfStatementSyntax;
                    if (asks != null && Reads(asks.Condition) && asks.DescendantNodes().Any(n =>
                            n is ReturnStatementSyntax || n is BreakStatementSyntax
                            || n is ContinueStatementSyntax || n is GotoStatementSyntax)) return true;
                }
                return false;
            }

            private void ReadCatches()
            {
                var catches = _root.DescendantNodes().OfType<CatchClauseSyntax>().ToList();
                foreach (var one in catches)
                {
                    if (one.Declaration != null && one.Declaration.Identifier.ValueText.Length > 0)
                        _carries.Add(one.Declaration.Identifier.ValueText);
                    foreach (var node in one.DescendantNodes())
                    {
                        Filled(node, _set);
                        var call = node as InvocationExpressionSyntax;
                        var called = call == null ? null : call.Expression as IdentifierNameSyntax;
                        if (called != null) _called.Add(called.Identifier.ValueText);
                    }
                }
                // A helper handed the exception itself.
                foreach (var parameter in _root.DescendantNodes().OfType<ParameterSyntax>())
                    if (parameter.Type != null
                        && parameter.Type.ToString().TrimEnd('?').EndsWith("Exception", StringComparison.Ordinal))
                        _carries.Add(parameter.Identifier.ValueText);

                // Followed until nothing new turns up: a helper's helper, and a
                // name filled from a name.
                int before;
                do
                {
                    before = _carries.Count + _set.Count + _called.Count + _tells.Count;
                    foreach (var node in _root.DescendantNodes())
                    {
                        Follow(node, _carries);
                        FollowFlag(node);
                        HandsBack(node);
                    }
                }
                while (_carries.Count + _set.Count + _called.Count + _tells.Count > before);
            }

            /// <summary>
            /// A flag under another name: `var stop = broke;`, `ok = ok &amp;&amp; !broke;`.
            /// Not a value worked out from one - a count a catch added to, a
            /// list it filled - which goes on being the tool's own business.
            /// </summary>
            private void FollowFlag(SyntaxNode node)
            {
                var declared = node as VariableDeclaratorSyntax;
                var assigned = node as AssignmentExpressionSyntax;
                var value = declared != null ? (declared.Initializer == null ? null : declared.Initializer.Value)
                          : assigned != null ? assigned.Right : null;
                if (value == null || !Names(value, _set)) return;
                if (value.DescendantNodesAndSelf().Any(n => n is InvocationExpressionSyntax
                        || n is ObjectCreationExpressionSyntax || n is AnonymousFunctionExpressionSyntax)) return;
                if (declared != null) _set.Add(declared.Identifier.ValueText);
                else Filled(assigned, _set);
            }

            /// <summary>
            /// A helper that answers from its catch with what it caught, or
            /// with the answer of such a helper: its name stands for that.
            /// </summary>
            private void HandsBack(SyntaxNode node)
            {
                var back = node as ReturnStatementSyntax;
                var arrow = node as ArrowExpressionClauseSyntax;
                var lambda = node as LambdaExpressionSyntax;
                SyntaxNode value = back != null ? back.Expression : arrow != null ? arrow.Expression
                                 : lambda != null ? lambda.Body as ExpressionSyntax : null;
                if (value == null) return;

                var function = node.AncestorsAndSelf().FirstOrDefault(IsFunction);
                var helper = function == null ? null : NameOf(function);
                if (helper == null) return;
                var caught = node.Ancestors().TakeWhile(above => above != function).Any(above => above is CatchClauseSyntax);
                if (!Names(value, _tells) && !(caught && Names(value, _carries))) return;
                _tells.Add(helper);
                _carries.Add(helper);
            }

            private void Follow(SyntaxNode node, HashSet<string> names)
            {
                var declared = node as VariableDeclaratorSyntax;
                if (declared != null)
                {
                    if (declared.Initializer != null && !(declared.Initializer.Value is AnonymousFunctionExpressionSyntax)
                        && Names(declared.Initializer, names))
                        names.Add(declared.Identifier.ValueText);
                    return;
                }
                var each = node as ForEachStatementSyntax;
                if (each != null)
                {
                    if (Names(each.Expression, names)) names.Add(each.Identifier.ValueText);
                    return;
                }
                var assigned = node as AssignmentExpressionSyntax;
                if (assigned != null)
                {
                    if (!(assigned.Right is AnonymousFunctionExpressionSyntax) && Names(assigned.Right, names))
                        Filled(assigned, names);
                    return;
                }

                var call = node as InvocationExpressionSyntax;
                if (call == null) return;
                if (Names(call.ArgumentList, names)) Filled(call, names);
                var name = call.Expression as IdentifierNameSyntax;
                if (name == null) return;

                var helper = name.Identifier.ValueText;
                if (call.Ancestors().Any(a => { var f = NameOf(a); return f != null && _called.Contains(f); }))
                    _called.Add(helper);
                for (var i = 0; i < call.ArgumentList.Arguments.Count; i++)
                    if (Names(call.ArgumentList.Arguments[i], names))
                        foreach (var function in _root.DescendantNodes().Where(f => NameOf(f) == helper))
                        {
                            var parameters = ParametersOf(function);
                            if (i < parameters.Count) names.Add(parameters[i]);
                        }
            }

            /// <summary>The name a node puts something into, if it does.</summary>
            private static void Filled(SyntaxNode node, HashSet<string> into)
            {
                ExpressionSyntax target = null;
                var assigned = node as AssignmentExpressionSyntax;
                var before = node as PrefixUnaryExpressionSyntax;
                var after = node as PostfixUnaryExpressionSyntax;
                var argument = node as ArgumentSyntax;
                var call = node as InvocationExpressionSyntax;
                if (assigned != null) target = assigned.Left;
                else if (before != null && (before.IsKind(SyntaxKind.PreIncrementExpression)
                                            || before.IsKind(SyntaxKind.PreDecrementExpression)))
                    target = before.Operand;
                else if (after != null && (after.IsKind(SyntaxKind.PostIncrementExpression)
                                           || after.IsKind(SyntaxKind.PostDecrementExpression)))
                    target = after.Operand;
                else if (argument != null && !argument.RefKindKeyword.IsKind(SyntaxKind.None))
                    target = argument.Expression;
                else if (call != null)
                {
                    var on = call.Expression as MemberAccessExpressionSyntax;
                    if (on != null && Fills.Contains(on.Name.Identifier.ValueText)) target = on.Expression;
                }

                var tuple = target as TupleExpressionSyntax;
                if (tuple != null)
                {
                    foreach (var part in tuple.Arguments) Add(part.Expression, into);
                    return;
                }
                Add(target, into);
            }

            private static void Add(ExpressionSyntax target, HashSet<string> into)
            {
                while (target != null)
                {
                    var name = target as IdentifierNameSyntax;
                    if (name != null) { into.Add(name.Identifier.ValueText); return; }
                    var member = target as MemberAccessExpressionSyntax;
                    var item = target as ElementAccessExpressionSyntax;
                    target = member != null ? member.Expression : item != null ? item.Expression : null;
                }
            }

            /// <summary>Whether a node reads one of these names - as a name, not as a member of another.</summary>
            private static bool Names(SyntaxNode node, HashSet<string> names)
            {
                return names.Count > 0 && node.DescendantNodesAndSelf().OfType<IdentifierNameSyntax>().Any(name =>
                {
                    var member = name.Parent as MemberAccessExpressionSyntax;
                    return (member == null || member.Name != name) && names.Contains(name.Identifier.ValueText);
                });
            }

            /// <summary>The name a function goes by - a local function, a method, or a lambda kept in a variable.</summary>
            private static string NameOf(SyntaxNode node)
            {
                var local = node as LocalFunctionStatementSyntax;
                if (local != null) return local.Identifier.ValueText;
                var method = node as MethodDeclarationSyntax;
                if (method != null) return method.Identifier.ValueText;
                if (!(node is AnonymousFunctionExpressionSyntax)) return null;

                var holder = node.Parent;
                while (holder is ParenthesizedExpressionSyntax || holder is CastExpressionSyntax)
                    holder = holder.Parent;
                var assigned = holder as AssignmentExpressionSyntax;
                var name = assigned == null ? null : assigned.Left as IdentifierNameSyntax;
                if (name != null) return name.Identifier.ValueText;
                var declared = holder is EqualsValueClauseSyntax ? holder.Parent as VariableDeclaratorSyntax : null;
                return declared == null ? null : declared.Identifier.ValueText;
            }

            private static List<string> ParametersOf(SyntaxNode function)
            {
                var local = function as LocalFunctionStatementSyntax;
                var method = function as MethodDeclarationSyntax;
                var many = function as ParenthesizedLambdaExpressionSyntax;
                var one = function as SimpleLambdaExpressionSyntax;
                var old = function as AnonymousMethodExpressionSyntax;
                if (one != null) return new List<string> { one.Parameter.Identifier.ValueText };
                var list = local != null ? local.ParameterList : method != null ? method.ParameterList
                         : many != null ? many.ParameterList : old != null ? old.ParameterList : null;
                return list == null ? new List<string>()
                     : list.Parameters.Select(p => p.Identifier.ValueText).ToList();
            }
        }
    }
}
