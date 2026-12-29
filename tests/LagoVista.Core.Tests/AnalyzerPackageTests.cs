using NUnit.Framework;
using System;
using System.Diagnostics;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Threading.Tasks;

namespace LagoVista.Core.Tests
{
    public class AnalyzerPackageTests
    {
        private static string Project([CallerFilePath] string file = "") =>
            Path.GetFullPath(Path.Combine(Path.GetDirectoryName(file)!, "../../src/LagoVista.Core/LagoVista.Core.csproj"));

        [Test]
        public async Task CorePackageEnforcesIntelligenceBoundary()
        {
            var root = Directory.CreateTempSubdirectory("core-probe-").FullName;
            var version = "0.0.0-probe" + Guid.NewGuid().ToString("N");
            async Task<string> Run(params string[] args)
            {
                var start = new ProcessStartInfo("dotnet") { WorkingDirectory = root, RedirectStandardOutput = true, RedirectStandardError = true, UseShellExecute = false };
                foreach (var arg in args) start.ArgumentList.Add(arg);
                using var process = Process.Start(start)!;
                var stdout = process.StandardOutput.ReadToEndAsync();
                var stderr = process.StandardError.ReadToEndAsync();
                await process.WaitForExitAsync();
                return process.ExitCode + ":" + await stdout + await stderr;
            }
            try
            {
                var config = new DirectoryInfo(TestContext.CurrentContext.TestDirectory).Parent!.Name;
                // Forge packs the explicit manifest, not the SDK's inferred file list.
                var projectDir = Path.GetDirectoryName(Project())!;
                var spec = System.Xml.Linq.XDocument.Load(Path.Combine(projectDir, "Package.nuspec"));
                spec.Descendants("version").Single().Value = version;
                foreach (var file in spec.Descendants("file"))
                {
                    var src = file.Attribute("src")!;
                    src.Value = src.Value.Replace("/Release/", "/" + config + "/");
                }
                var manifest = Path.Combine(root, "Core.nuspec");
                spec.Save(manifest);
                var log = await Run("pack", Project(), "--no-build", "-c", config, "-o", root,
                    "-p:NuspecFile=" + manifest, "-p:NuspecBasePath=" + projectDir);
                var package = Path.Combine(root, "LagoVista.Core." + version + ".nupkg");
                Assert.That(File.Exists(package), Is.True, log);
                using (var zip = ZipFile.OpenRead(package))
                {
                    Assert.That(zip.GetEntry("buildTransitive/LagoVista.Core.targets"), Is.Not.Null);
                    Assert.That(zip.GetEntry("analyzers/dotnet/cs/LagoVista.Core.Analyzers.dll"), Is.Not.Null);
                }
                void Write(string name, string reference, string body)
                {
                    var folder = Directory.CreateDirectory(Path.Combine(root, name)).FullName;
                    File.WriteAllText(Path.Combine(folder, name + ".csproj"), $"<Project Sdk='Microsoft.NET.Sdk'><PropertyGroup><TargetFramework>{(name == "LagoVista.MediaServices" ? "netstandard2.1" : "net9.0")}</TargetFramework><NuGetAudit>false</NuGetAudit></PropertyGroup><ItemGroup>{reference}</ItemGroup></Project>");
                    File.WriteAllText(Path.Combine(folder, "Probe.cs"), body);
                }
                var direct = $"<PackageReference Include='LagoVista.Core' Version='{version}' />";
                var call = "class Probe { void Run() => new System.Net.Http.HttpClient().GetAsync(\"https://api.openai.com/v1/models\"); }";
                var local = "class Probe { void Run(System.Net.Http.HttpClient c) { var url = \"https://api.openai.com/v1\"; c.GetAsync(url + \"/responses\"); } }";
                var assigned = "class Probe { void Run(System.Net.Http.HttpClient c) { string url; url = \"https://api.x.ai/v1\"; c.GetAsync(url); } }";
                var address = "class Probe { void Run(System.Net.Http.HttpClient c) { c.BaseAddress = new System.Uri(\"https://api.heygen.com/\"); } }";
                Write("Bridge", direct, "public class Bridge {}");
                foreach (var name in new[] { "Direct", "Indirect", "LagoVista.AI", "LagoVista.MediaServices" })
                {
                    Write(name, name == "Indirect" ? "<ProjectReference Include='../Bridge/Bridge.csproj' />" : direct,
                        name == "Indirect" ? assigned : name == "LagoVista.AI" ? local : name == "LagoVista.MediaServices" ? address : call);
                    var output = await Run("build", name + "/" + name + ".csproj", "--source", root);
                    Assert.That(output, Does.Contain(name.StartsWith("LagoVista.") ? "error APTIX005" : "error APTIX004"), output);
                }
                Write("OpenAI", "", "namespace OpenAI.Images { public class ImageClient { public void GenerateImageAsync() {} } }");
                var sdk = "<ProjectReference Include='../OpenAI/OpenAI.csproj' />";
                var configCall = "using System.Net.Http; class Probe { public string OpenAIUrl { get; set; } void Run(Probe _settings) { var request = new HttpRequestMessage(HttpMethod.Post, $\"{_settings.OpenAIUrl}/v1/responses\"); } }";
                foreach (var probe in new[] {
                    ("LagoVista.AI", configCall, direct),
                    ("LagoVista.AI", configCall.Replace("$\"{_settings.OpenAIUrl}/v1/responses\"", "new System.Uri(new System.Uri(_settings.OpenAIUrl), \"/v1/responses\")"), direct),
                    ("LagoVista.MediaServices", configCall.Replace("OpenAIUrl", "HeyGenUrl"), direct),
                    ("Indirect", "class Probe { void Run(System.Net.Http.HttpClient c, System.Collections.Generic.IDictionary<string,string> config) { var url = config[\"Grok:BaseUrl\"].TrimEnd('/'); c.GetAsync(url); } }", "<ProjectReference Include='../Bridge/Bridge.csproj' />"),
                    ("Direct", "class Probe { void Run(OpenAI.Images.ImageClient c) => c.GenerateImageAsync(); }", direct + sdk)
                })
                {
                    Write(probe.Item1, probe.Item3, probe.Item2);
                    var output = await Run("build", probe.Item1 + "/" + probe.Item1 + ".csproj", "--source", root);
                    Assert.That(output, Does.Contain(probe.Item1.StartsWith("LagoVista.") ? "error APTIX005" : "error APTIX004"), output);
                }
                Write("LagoVista.AI", direct, "namespace LagoVista.AI.Services { interface IGrokAISettings { string BaseUrl { get; } } class GrokConnectionProviderConnector { void ExecuteAsync(System.Net.Http.HttpClient client, IGrokAISettings settings) { client.BaseAddress = new System.Uri(settings.BaseUrl); } } }");
                var grok = await Run("build", "LagoVista.AI/LagoVista.AI.csproj", "--source", root);
                Assert.That(grok, Does.StartWith("0:"), grok);
                Write("LagoVista.AI", direct, "namespace LagoVista.AI.Services.OpenAI { " +
                    call.Replace("class Probe", "class OpenAIEmbeddingConnector") + " }");
                Write("Direct", direct, configCall.Replace("OpenAIUrl", "InventoryUrl") + local.Replace("class Probe", "class Other").Replace("api.openai.com", "api.openai.com.example.org"));
                Write("LagoVista.MediaServices", direct, "namespace LagoVista.MediaServices.Services { " +
                    address.Replace("class Probe", "class HeyGenConnectionProviderConnector") + " }");
                foreach (var name in new[] { "LagoVista.AI", "Direct", "LagoVista.MediaServices" })
                {
                    var output = await Run("build", name + "/" + name + ".csproj", "--source", root);
                    Assert.That(output, Does.StartWith("0:"), output);
                    Assert.That(File.Exists(Path.Combine(root, name, "bin", "Debug", name == "LagoVista.MediaServices" ? "netstandard2.1" : "net9.0", "LagoVista.Core.Analyzers.dll")), Is.False);
                }
            }
            finally { Directory.Delete(root, true); }
        }
    }
}