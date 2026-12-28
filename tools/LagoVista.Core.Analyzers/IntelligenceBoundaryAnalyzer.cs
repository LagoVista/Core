using System;
using System.Collections.Immutable;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Diagnostics;
using Microsoft.CodeAnalysis.Operations;

namespace Aptix.CodeAnalysis
{
    [DiagnosticAnalyzer(LanguageNames.CSharp)]
    public sealed class IntelligenceBoundaryAnalyzer : DiagnosticAnalyzer
    {
        private static readonly DiagnosticDescriptor Owner = new DiagnosticDescriptor(
            "APTIX004", "External intelligence project boundary",
            "Route external intelligence through LagoVista.AI or LagoVista.MediaServices",
            "Architecture", DiagnosticSeverity.Error, true);
        private static readonly DiagnosticDescriptor Path = new DiagnosticDescriptor(
            "APTIX005", "Intelligence provider execution boundary",
            "Use the approved IntelligenceProvider adapter with usage publication",
            "Architecture", DiagnosticSeverity.Error, true);

        public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics => ImmutableArray.Create(Owner, Path);

        public override void Initialize(AnalysisContext context)
        {
            context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);
            context.EnableConcurrentExecution();
            context.RegisterOperationAction(Analyze, OperationKind.Invocation, OperationKind.ObjectCreation);
        }

        private static void Analyze(OperationAnalysisContext context)
        {
            var call = context.Operation as IInvocationOperation;
            var creation = context.Operation as IObjectCreationOperation;
            var method = call?.TargetMethod ?? creation?.Constructor;
            if (method == null) return;
            var type = method.ContainingType.ToDisplayString();
            var sdk = method.ContainingAssembly.Name == "OpenAI" &&
                (method.Name.StartsWith("Generate", StringComparison.Ordinal) ||
                 method.Name.StartsWith("Complete", StringComparison.Ordinal) ||
                 method.Name.StartsWith("CreateResponse", StringComparison.Ordinal));
            if (!sdk)
            {
                if (type != "System.Net.Http.HttpClient" && type != "System.Net.Http.HttpRequestMessage") return;
                var found = false;
                foreach (var argument in call != null ? call.Arguments : creation!.Arguments)
                {
                    if (argument.Parameter?.Name != "requestUri" && method.Name != "set_BaseAddress") continue;
                    var target = argument.Value;
                    if (target is IObjectCreationOperation uriCreation && uriCreation.Type?.ToDisplayString() == "System.Uri" &&
                        uriCreation.Arguments.Length > 0) target = uriCreation.Arguments[0].Value;
                    while (target is IBinaryOperation binary && binary.OperatorKind == BinaryOperatorKind.Add)
                        target = binary.LeftOperand;
                    if (target is IInterpolatedStringOperation interpolation && interpolation.Parts.Length > 0 &&
                        interpolation.Parts[0] is IInterpolatedStringTextOperation literal) target = literal.Text;
                    if (target.ConstantValue.HasValue && target.ConstantValue.Value is string url &&
                        Uri.TryCreate(url, UriKind.Absolute, out var uri) &&
                        (uri.Host == "api.openai.com" || uri.Host == "api.x.ai" || uri.Host == "api.heygen.com"))
                        found = true;
                }
                if (!found) return;
            }
            var assembly = context.Compilation.AssemblyName;
            var owner = assembly == "LagoVista.AI" || assembly == "LagoVista.MediaServices";
            var caller = context.ContainingSymbol.ContainingType;
            if (!sdk && assembly == "LagoVista.AI" && caller?.ToDisplayString() == "LagoVista.AI.Services.OpenAI.OpenAIEmbeddingConnector")
                return;
            context.ReportDiagnostic(Diagnostic.Create(owner ? Path : Owner, context.Operation.Syntax.GetLocation()));
        }
    }
}
