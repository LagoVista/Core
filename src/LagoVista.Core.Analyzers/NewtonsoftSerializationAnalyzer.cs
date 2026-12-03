using System;
using System.Collections.Immutable;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;

namespace LagoVista.Core.Analyzers
{
    [DiagnosticAnalyzer(LanguageNames.CSharp)]
    public sealed class NewtonsoftSerializationAnalyzer : DiagnosticAnalyzer
    {
        private static readonly DiagnosticDescriptor Rule = new DiagnosticDescriptor(
            DiagnosticIds.NewtonsoftSerialization,
            "Use Newtonsoft.Json for owned serialization",
            "Use Newtonsoft.Json instead of '{0}' for owned serialization",
            "Architecture",
            DiagnosticSeverity.Warning,
            isEnabledByDefault: false,
            description: "Use Newtonsoft.Json for LagoVista serialization contracts. Explicit interoperability boundaries may suppress this diagnostic.");

        public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics => ImmutableArray.Create(Rule);

        public override void Initialize(AnalysisContext context)
        {
            context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);
            context.EnableConcurrentExecution();
            context.RegisterSyntaxNodeAction(CheckName, SyntaxKind.IdentifierName, SyntaxKind.GenericName);
        }

        private static void CheckName(SyntaxNodeAnalysisContext context)
        {
            for (SyntaxNode? node = context.Node; node != null; node = node.Parent)
            {
                if (node is UsingDirectiveSyntax)
                    return;
            }

            var symbol = context.SemanticModel.GetSymbolInfo(context.Node, context.CancellationToken).Symbol;
            if (context.Node is IdentifierNameSyntax identifier)
                symbol = context.SemanticModel.GetAliasInfo(identifier, context.CancellationToken)?.Target ?? symbol;

            if (symbol is IAliasSymbol alias)
                symbol = alias.Target;
            if (symbol is IMethodSymbol method)
                symbol = method.ReducedFrom ?? method;
            if (symbol == null || symbol is INamespaceSymbol)
                return;

            var ns = symbol.ContainingNamespace?.ToDisplayString();
            if (ns == null || (!Within(ns, "System.Text.Json") && !Within(ns, "System.Net.Http.Json")))
                return;

            context.ReportDiagnostic(Diagnostic.Create(Rule, context.Node.GetLocation(), symbol.ToDisplayString()));
        }

        private static bool Within(string value, string root) =>
            value == root || value.StartsWith(root + ".", StringComparison.Ordinal);
    }
}
