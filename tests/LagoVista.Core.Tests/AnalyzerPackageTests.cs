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
                void Write(string name, string reference, string body)
                {
                    var folder = Directory.CreateDirectory(Path.Combine(root, name)).FullName;
                    File.WriteAllText(Path.Combine(folder, name + ".csproj"), $"<Project Sdk='Microsoft.NET.Sdk'><PropertyGroup><TargetFramework>netstandard2.1</TargetFramework><NuGetAudit>false</NuGetAudit></PropertyGroup><ItemGroup>{reference}</ItemGroup></Project>");
                    File.WriteAllText(Path.Combine(folder, "Probe.cs"), body);
                }
                var direct = $"<PackageReference Include='LagoVista.Core' Version='{version}' />";
                var cache = (await Run("nuget","locals","global-packages","--list")).Split("global-packages: ").Last().Trim();
                var published = Path.Combine(cache,"lagovista.core","7.1.17");
                var dll = Path.Combine(published,"analyzers/dotnet/cs/LagoVista.Core.Analyzers.dll");
                Assert.That(File.Exists(dll), Is.True, "Package entries: " + string.Join(",", ZipFile.OpenRead(Path.Combine(published,"lagovista.core.7.1.17.nupkg")).Entries.Select(x=>x.FullName).Take(20)));
                Write("LagoVista.MediaServices", "<PackageReference Include='LagoVista.Core' Version='7.1.17' />",
                    "namespace LagoVista.MediaServices.Services { class HeyGenVideoService { readonly System.Net.Http.HttpClient _httpClient; public HeyGenVideoService(System.Net.Http.HttpClient client) { _httpClient=client; _httpClient.BaseAddress = new System.Uri(\"https://api.heygen.com/\"); } } }");
                var result = await Run("build","LagoVista.MediaServices/LagoVista.MediaServices.csproj","-c","Release","--source",root,"-v:normal");
                Assert.That(result, Does.Contain("error APTIX005"), "DLL bytes: "+new FileInfo(dll).Length+" passed to csc: "+result.Contains("LagoVista.Core.Analyzers.dll")+" "+result.Substring(Math.Max(0,result.Length-850)));
            }
            finally { Directory.Delete(root,true); }
        }
    }
}