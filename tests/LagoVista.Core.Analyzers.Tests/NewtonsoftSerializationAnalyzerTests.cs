using System;
using System.Collections.Immutable;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using LagoVista.Core.Analyzers;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.Diagnostics;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace LagoVista.Core.Analyzers.Tests
{
    [TestClass]
    public class NewtonsoftSerializationAnalyzerTests
    {
        private const string Forbidden = "class C { string M() => System.Text.Json.JsonSerializer.Serialize(1); }";

        [TestMethod]
        public async Task DisabledByDefault()
        {
            Assert.IsFalse(new NewtonsoftSerializationAnalyzer().SupportedDiagnostics.Single().IsEnabledByDefault);
            Assert.AreEqual(0, (await Analyze(Forbidden)).Length);
        }

        [DataTestMethod]
        [DataRow(Forbidden)]
        [DataRow("using S = System.Text.Json.JsonSerializer; class C { string M() => S.Serialize(1); }")]
        [DataRow("using static System.Text.Json.JsonSerializer; class C { string M() => Serialize(1); }")]
        [DataRow("using System.Net.Http; using System.Net.Http.Json; class C { object M(HttpClient c) => c.GetFromJsonAsync<string>(\"https://example.test\"); }")]
        [DataRow("class C { [System.Text.Json.Serialization.JsonIgnore] public string P { get; set; } = \"\"; }")]
        public async Task ReportsResolvedForbiddenSymbolsWhenEnabled(string source)
        {
            var diagnostics = await Analyze(source, ReportDiagnostic.Warn);
            Assert.IsTrue(diagnostics.Any(d => d.Id == DiagnosticIds.NewtonsoftSerialization && d.Severity == DiagnosticSeverity.Warning));
        }

        [DataTestMethod]
        [DataRow("class C { string M() => Newtonsoft.Json.JsonConvert.SerializeObject(1); }")]
        [DataRow("class JsonSerializer { public static string Serialize(int x) => \"x\"; } class C { string M() => JsonSerializer.Serialize(1); }")]
        [DataRow("using System.Text.Json; class C { string M() => \"System.Text.Json\"; }")]
        public async Task AllowsNewtonsoftAndUnrelatedSymbols(string source)
        {
            Assert.AreEqual(0, (await Analyze(source, ReportDiagnostic.Warn)).Length);
        }

        [TestMethod]
        public async Task CanEscalateOrSuppress()
        {
            var errors = await Analyze(Forbidden, ReportDiagnostic.Error);
            Assert.IsTrue(errors.Any(d => d.Severity == DiagnosticSeverity.Error));
            Assert.AreEqual(0, (await Analyze(Forbidden, ReportDiagnostic.Suppress)).Length);
        }

        private static async Task<ImmutableArray<Diagnostic>> Analyze(string source, ReportDiagnostic? severity = null)
        {
            var paths = ((string)AppContext.GetData("TRUSTED_PLATFORM_ASSEMBLIES")!).Split(Path.PathSeparator);
            var references = paths.Select(path => MetadataReference.CreateFromFile(path));
            var options = new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary);
            if (severity.HasValue)
                options = options.WithSpecificDiagnosticOptions(ImmutableDictionary<string, ReportDiagnostic>.Empty.Add(DiagnosticIds.NewtonsoftSerialization, severity.Value));

            var compilation = CSharpCompilation.Create("AnalyzerTests", new[] { CSharpSyntaxTree.ParseText(source) }, references, options);
            Assert.IsFalse(compilation.GetDiagnostics().Any(d => d.Severity == DiagnosticSeverity.Error));
            return await compilation.WithAnalyzers(ImmutableArray.Create<DiagnosticAnalyzer>(new NewtonsoftSerializationAnalyzer())).GetAnalyzerDiagnosticsAsync();
        }
    }
}
