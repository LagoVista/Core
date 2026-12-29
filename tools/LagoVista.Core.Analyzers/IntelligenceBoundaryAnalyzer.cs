using System;
using System.Linq;
using Microsoft.CodeAnalysis.CSharp.Syntax;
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
            context.RegisterOperationAction(Analyze, OperationKind.Invocation, OperationKind.ObjectCreation, OperationKind.SimpleAssignment);
        }

        private static bool ProviderSetting(string key, string? owner = null)
        {
            var name = key.Replace(":", "").Replace("_", "").ToLowerInvariant();
            foreach (var suffix in new[] { "baseaddress", "baseurl", "apiurl", "endpoint", "url", "uri" })
            {
                if (!name.EndsWith(suffix, StringComparison.Ordinal)) continue;
                var prefix = name.Substring(0, name.Length - suffix.Length);
                if (prefix.Length == 0) prefix = (owner ?? "").ToLowerInvariant();
                switch (prefix)
                {
                    case "openai": case "azureopenai": case "xai": case "grok": case "heygen":
                    case "anthropic": case "gemini": case "elevenlabs":
                    case "iopenaisettings": case "igrokaisettings": case "iheygensettings":
                    case "openaisettings": case "grokaisettings": case "heygensettings":
                        return true;
                }
            }
            return false;
        }

        private static bool ProviderUrl(IOperation? value, OperationAnalysisContext context, int depth = 0)
        {
            if (value == null || depth > 12) return false;
            bool Check(IOperation? next) => ProviderUrl(next, context, depth + 1);
            if (value.ConstantValue.HasValue && value.ConstantValue.Value is string url)
                return Uri.TryCreate(url, UriKind.Absolute, out var uri) &&
                    (uri.Host == "api.openai.com" || uri.Host == "api.x.ai" || uri.Host == "api.heygen.com" ||
                     uri.Host == "api.anthropic.com" || uri.Host == "generativelanguage.googleapis.com" ||
                     uri.Host == "api.elevenlabs.io" || uri.Host.EndsWith(".openai.azure.com", StringComparison.Ordinal));
            switch (value)
            {
                case IPropertyReferenceOperation property:
                    return ProviderSetting(property.Property.Name, property.Property.ContainingType.Name) ||
                        (property.Property.IsIndexer && property.Arguments.Any(a =>
                            a.Value.ConstantValue.HasValue && a.Value.ConstantValue.Value is string key && ProviderSetting(key)));
                case IInvocationOperation invocation when invocation.TargetMethod.Name == "TrimEnd" ||
                    invocation.TargetMethod.Name == "Trim" || invocation.TargetMethod.Name == "ToString":
                    return Check(invocation.Instance);
                case IInvocationOperation getter when getter.TargetMethod.Name == "GetValue":
                    return getter.Arguments.Any(a => a.Value.ConstantValue.HasValue &&
                        a.Value.ConstantValue.Value is string key && ProviderSetting(key));
                case IParameterReferenceOperation parameter: return ProviderSetting(parameter.Parameter.Name);
                case IFieldReferenceOperation member when ProviderSetting(member.Field.Name): return true;
                case IConversionOperation conversion: return Check(conversion.Operand);
                case IObjectCreationOperation creation when creation.Type?.ToDisplayString() == "System.Uri" && creation.Arguments.Length > 0:
                    return creation.Arguments.Any(a => Check(a.Value));
                case IBinaryOperation binary when binary.OperatorKind == BinaryOperatorKind.Add:
                    return Check(binary.LeftOperand);
                case IInterpolatedStringOperation text when text.Parts.Length > 0:
                    return Check(text.Parts[0] is IInterpolationOperation head ? head.Expression : text.Parts[0]);
                case IInterpolatedStringTextOperation literal: return Check(literal.Text);
                case IConditionalOperation conditional: return Check(conditional.WhenTrue) || Check(conditional.WhenFalse);
                case ICoalesceOperation fallback: return Check(fallback.Value) || Check(fallback.WhenNull);
            }
            var local = (value as ILocalReferenceOperation)?.Local;
            var field = (value as IFieldReferenceOperation)?.Field;
            if (local == null && field?.IsReadOnly != true) return false;
            var token = context.CancellationToken;
            var symbol = (ISymbol?)local ?? field!;
            if (symbol.DeclaringSyntaxReferences.FirstOrDefault()?.GetSyntax(token) is not VariableDeclaratorSyntax declaration)
                return false;
            var model = context.Compilation.GetSemanticModel(declaration.SyntaxTree);
            if (local != null && value.Syntax.FirstAncestorOrSelf<BlockSyntax>() is BlockSyntax block)
            {
                foreach (var statement in block.Statements.Reverse())
                {
                    if (statement.Span.End > value.Syntax.SpanStart) continue;
                    if (statement is ExpressionStatementSyntax expression &&
                        expression.Expression is AssignmentExpressionSyntax assignment &&
                        assignment.Left is IdentifierNameSyntax id && id.Identifier.ValueText == local.Name &&
                        SymbolEqualityComparer.Default.Equals(model.GetSymbolInfo(id, token).Symbol, local))
                        return Check(model.GetOperation(assignment.Right, token));
                }
            }
            return declaration.Initializer != null && Check(model.GetOperation(declaration.Initializer.Value, token));
        }

        private static void Analyze(OperationAnalysisContext context)
        {
            var sdk = false;
            if (context.Operation is ISimpleAssignmentOperation assignment)
            {
                if (assignment.Target is not IPropertyReferenceOperation property) return;
                var name = property.Property.Name;
                if (name != "BaseAddress" && name != "RequestUri") return;
                var ownerType = property.Property.ContainingType.ToDisplayString();
                if (ownerType != "System.Net.Http.HttpClient" && ownerType != "System.Net.Http.HttpRequestMessage") return;
                if (!ProviderUrl(assignment.Value, context)) return;
            }
            else
            {
                var call = context.Operation as IInvocationOperation;
                var creation = context.Operation as IObjectCreationOperation;
                var method = call?.TargetMethod ?? creation?.Constructor;
                if (method == null) return;
                var library = method.ContainingAssembly?.Name;
                sdk = call != null && (library == "OpenAI" || library == "Azure.AI.OpenAI" ||
                    library == "Anthropic" || library == "Google.GenAI" || library == "HeyGen" ||
                    library == "ElevenLabs" || library == "xAI") &&
                    (method.Name.StartsWith("Generate", StringComparison.Ordinal) ||
                     method.Name.StartsWith("Complete", StringComparison.Ordinal) ||
                     method.Name.StartsWith("Create", StringComparison.Ordinal) ||
                     method.Name.StartsWith("Embed", StringComparison.Ordinal) ||
                     method.Name.StartsWith("Transcribe", StringComparison.Ordinal) ||
                     method.Name.StartsWith("EditImage", StringComparison.Ordinal) ||
                     method.Name.StartsWith("Speak", StringComparison.Ordinal));
                if (!sdk)
                {
                    if (method.ContainingType.Name != "HttpClient" && method.ContainingType.Name != "HttpRequestMessage" && method.ContainingType.Name != "HttpClientJsonExtensions") return;
                    var type = method.ContainingType.ToDisplayString();
                    if (type != "System.Net.Http.HttpClient" && type != "System.Net.Http.HttpRequestMessage" && type != "System.Net.Http.Json.HttpClientJsonExtensions") return;
                    var args = call != null ? call.Arguments : creation!.Arguments;
                    if (!args.Any(a => a.Parameter?.Name == "requestUri" && ProviderUrl(a.Value, context))) return;
                }
            }
            var assembly = context.Compilation.AssemblyName;
            var owner = assembly == "LagoVista.AI" || assembly == "LagoVista.MediaServices";
            var caller = context.ContainingSymbol.ContainingType;
            if (!sdk && assembly == "LagoVista.AI" && caller?.ToDisplayString() == "LagoVista.AI.Services.OpenAI.OpenAIEmbeddingConnector")
                return;
            if (!sdk && assembly == "LagoVista.AI" && caller?.ToDisplayString() == "LagoVista.AI.Services.GrokConnectionProviderConnector" &&
                (context.ContainingSymbol.Name == "TestAsync" || context.ContainingSymbol.Name == "ExecuteAsync"))
                return;
            if (!sdk && assembly == "LagoVista.MediaServices" && caller?.ToDisplayString() == "LagoVista.MediaServices.Services.HeyGenConnectionProviderConnector")
                return;
            context.ReportDiagnostic(Diagnostic.Create(owner ? Path : Owner, context.Operation.Syntax.GetLocation()));
        }
    }
}
