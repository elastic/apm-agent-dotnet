// Licensed to Elasticsearch B.V under one or more agreements.
// Elasticsearch B.V licenses this file to you under the Apache 2.0 License.
// See the LICENSE file in the project root for more information

namespace Scripts

open System
open System.Collections.Generic
open System.IO
open System.IO.Compression
open System.Runtime.InteropServices
open System.Xml.Linq
open System.Xml.XPath
open Fake.Core
open Fake.DotNet
open Fake.IO
open Fake.IO.Globbing.Operators
open Scripts.TestEnvironment
open Tooling

module Build =
        
    let private oldDiagnosticSourceVersion = SemVer.parse "6.0.0"
    let mutable private currentDiagnosticSourceVersion = None

    let private aspNetFullFramework = Paths.IntegrationsProjFile "Elastic.Apm.AspNetFullFramework"
    
    let private allSrcProjects = !! "src/**/*.csproj"
        
    /// Gets all the Target Frameworks from a project file
    let private getAllTargetFrameworks (p: string) =
        let doc = XElement.Load p          
        let targetFrameworks =
            let targetFrameworks =
                doc.Descendants(XName.op_Implicit "TargetFrameworks")
                |> Seq.map (fun p -> String.split ';' p.Value)
                |> Seq.concat
        
            doc.Descendants(XName.op_Implicit "TargetFramework")
            |> Seq.map (fun p -> p.Value)
            |> Seq.append targetFrameworks
            |> Seq.distinct
            |> Seq.toArray
        
        (p, targetFrameworks)
    
    /// Copy all the bin release outputs to the build/output directory
    let private copyBinRelease () =     
        allSrcProjects
        |> Seq.iter(fun p ->
            let directory = Path.GetDirectoryName p
            let project = Path.GetFileNameWithoutExtension p          
            let bin = Path.combine directory "bin/Release"
            
            if Directory.Exists bin then
                let buildOutput = Paths.BuildOutput project          
                Shell.copyDir buildOutput bin (fun _ -> true)
        )
        
    let private dotnet target projectOrSln =
        DotNet.Exec [target; projectOrSln; "-c"; "Release"; "-v"; "q"; "--nologo"]
        
    let private msBuild target projectOrSln =
        MSBuild.build (fun (p: MSBuildParams) ->
                { p with
                    Verbosity = Some(Quiet)
                    Targets = [target]
                    Properties = [
                        "Configuration", "Release"
                        "Optimize", "True"
                        "dummy", "test" // See https://github.com/fsprojects/FAKE/issues/2738
                    ]
                    // current version of Fake MSBuild module does not support latest bin log file
                    // version of MSBuild in VS 16.8, so disable for now.
                    DisableInternalBinLog = true
                    NoLogo = true
                }) projectOrSln

    /// Gets the current version of System.Diagnostics.DiagnosticSource referenced by Elastic.Apm    
    let getCurrentApmDiagnosticSourceVersion =
        match currentDiagnosticSourceVersion with
        | Some v -> v
        | None ->
            let xml = XDocument.Load "Directory.Packages.props"
            let package = xml.XPathSelectElement "//PackageVersion[@Include='System.Diagnostics.DiagnosticSource']"
            let version = package.Attribute("Version").Value
            let version = SemVer.parse version
            currentDiagnosticSourceVersion <- Some(version)
            version

    /// Verifies the platform package rule documented in Directory.Packages.props against the packed Elastic.Apm nuspec.
    /// For each of the four .NET-versioned platform packages (DiagnosticSource, Reflection.Metadata,
    /// Tasks.Dataflow, PerformanceCounter):
    ///   * net8.0 and net10.0 must not reference a higher major version than their runtime,
    ///   * netstandard2.0 and netstandard2.1 must reference the same version,
    ///   * netstandard must not reference a higher version than net8.0 (and net8.0 not higher than net10.0),
    ///     because netstandard-only integration assets land on those runtimes and .NET cannot bind to a lower version,
    ///   * net462 and net472 must reference the same version, not lower than netstandard (redirects unify upward),
    ///   * all six TFM groups must be present (a missing group means the package was not built for that target).
    let VerifyPlatformPackageParity () =
        let isCorePackage (file: string) =
            let name = Path.GetFileName file
            let prefix = "Elastic.Apm."
            name.StartsWith(prefix) && name.Length > prefix.Length && Char.IsDigit name.[prefix.Length] && not (name.Contains ".symbols.")
        let nupkg =
            if Directory.Exists Paths.NugetOutput then
                let pkgs =
                    Directory.GetFiles(Paths.NugetOutput, "Elastic.Apm.*.nupkg")
                    |> Array.filter isCorePackage
                // Array.tryHead picks an arbitrary file when stale packages from earlier builds are present.
                // Fail loudly so callers know to clean the output directory before verifying.
                if pkgs.Length > 1 then
                    failwithf "Platform package parity check: %d core packages found in %s; clean the output directory first." pkgs.Length Paths.NugetOutput
                Array.tryHead pkgs
            else None
        match nupkg with
        | None -> failwithf "Platform package parity check: no Elastic.Apm nupkg found in %s" Paths.NugetOutput
        | Some path ->
            use zip = ZipFile.OpenRead path
            let entry = zip.Entries |> Seq.find (fun e -> e.FullName.EndsWith ".nuspec")
            use stream = entry.Open()
            let doc = XDocument.Load stream
            let ns = doc.Root.GetDefaultNamespace()
            let groupTfms =
                doc.Descendants(ns + "group")
                |> Seq.map (fun g -> g.Attribute(XName.Get "targetFramework").Value)
                |> Set.ofSeq
            // All six TFM groups must be present in the nuspec.
            let requiredTfms = [ ".NETStandard2.0"; ".NETStandard2.1"; "net8.0"; "net10.0"; ".NETFramework4.6.2"; ".NETFramework4.7.2" ]
            for tfm in requiredTfms do
                if not (Set.contains tfm groupTfms) then
                    failwithf "Platform package parity check: expected TFM group '%s' is absent from %s" tfm path
            let fail rule = failwithf "Platform package parity check failed (%s). See the rule in Directory.Packages.props." rule
            let checkPackage (packageId: string) =
                let versionByTfm =
                    doc.Descendants(ns + "group")
                    |> Seq.choose (fun g ->
                        let tfm = g.Attribute(XName.Get "targetFramework").Value
                        g.Elements(ns + "dependency")
                        |> Seq.tryFind (fun d -> d.Attribute(XName.Get "id").Value = packageId)
                        |> Option.map (fun d -> tfm, SemVer.parse (d.Attribute(XName.Get "version").Value)))
                    |> Map.ofSeq
                // netstandard and .NET Framework targets have no in-box copy, so the dependency must be explicit.
                let explicitVersion tfm =
                    match Map.tryFind tfm versionByTfm with
                    | Some v -> v
                    | None -> failwithf "Platform package parity check: no %s dependency for %s in %s" packageId tfm path
                // Runtime-specific targets: the SDK prunes references that the framework provides in-box, so a
                // missing dependency means the in-box line of that runtime. Runtime lines are compared by major
                // version only: a pruned group reads as x.0.0, while an explicit dependency carries a patch (e.g. 8.0.1).
                let inBoxVersion tfm (inBoxLine: string) =
                    defaultArg (Map.tryFind tfm versionByTfm) (SemVer.parse inBoxLine)
                groupTfms |> Set.iter (fun tfm ->
                    let shown = match Map.tryFind tfm versionByTfm with Some v -> string v | None -> "(in-box, pruned)"
                    printfn "%-48s %-18s %s" packageId tfm shown)
                let ns20, ns21 = explicitVersion ".NETStandard2.0", explicitVersion ".NETStandard2.1"
                let net462, net472 = explicitVersion ".NETFramework4.6.2", explicitVersion ".NETFramework4.7.2"
                let net8  = inBoxVersion "net8.0"  "8.0.0"
                let net10 = inBoxVersion "net10.0" "10.0.0"
                if net8.Major > 8u then fail $"{packageId}: net8.0 must not reference a version line higher than 8"
                if net10.Major > 10u then fail $"{packageId}: net10.0 must not reference a version line higher than 10"
                if ns20 <> ns21 then fail $"{packageId}: netstandard2.0 and netstandard2.1 must reference the same version"
                if ns20.Major > net8.Major then fail $"{packageId}: netstandard must not reference a higher version line than net8.0"
                if net8.Major > net10.Major then fail $"{packageId}: net8.0 must not reference a higher version line than net10.0"
                if net462 <> net472 then fail $"{packageId}: net462 and net472 must reference the same version"
                if net462.Major < ns20.Major then fail $"{packageId}: net462/net472 must not reference a lower version line than netstandard"
            let platformPackages = [
                "System.Diagnostics.DiagnosticSource"
                "System.Reflection.Metadata"
                "System.Threading.Tasks.Dataflow"
                "System.Diagnostics.PerformanceCounter"
            ]
            platformPackages |> List.iter checkPackage
            printfn "Platform package parity check passed for %s" (Path.GetFileName path)

    /// Publishes specific projects with specific DiagnosticSource versions
    let private publishProjectsWithDiagnosticSourceVersion projects version =
        projects
        |> Seq.map getAllTargetFrameworks
        |> Seq.iter (fun (proj, frameworks) ->
            frameworks
            |> Seq.iter(fun framework ->
                let output =
                    Path.GetFileNameWithoutExtension proj
                    |> (fun p -> sprintf "%s_%i.0.0/%s" p version.Major framework)
                    |> Paths.BuildOutput
                    |> Path.GetFullPath

                printfn "Publishing %s %s with System.Diagnostics.DiagnosticSource %O to %s..." proj framework version output
                DotNet.Exec ["publish" ; proj
                             sprintf "\"/p:DiagnosticSourceVersion=%O\"" version
                             "-c"; "Release"
                             "-f"; framework
                             "-v"; "q"
                             $"--property:PublishDir=%s{output}"
                             "--nologo"; "--force"]
            )
        )
    
    /// Publishes ElasticApmStartupHook against an older version of System.Diagnostics.DiagnosticSource
    let private publishElasticApmStartupHookWithDiagnosticSourceVersion () =                
        let projects =
            !! (Paths.SrcProjFile "Elastic.Apm")
            ++ Paths.StartupHookProjFile "Elastic.Apm.StartupHook.Loader"
    
        publishProjectsWithDiagnosticSourceVersion projects oldDiagnosticSourceVersion
                              
    /// Runs dotnet build on all .NET core projects in the solution.
    /// When running on Windows and not CI, also runs MSBuild Build on .NET Framework
    let Build () =
        // On Windows, pre-build this first to prevent a parallel build race condition: both
        // Elastic.Apm.Profiler.Managed (net462 and net472 TFMs) and AspNetFullFrameworkSampleApp reference
        // Elastic.Apm.AspNetFullFramework, so a parallel solution build can hit a file lock
        // on the obj DLL. Pre-building ensures the output exists and incremental build skips it.
        if isWindows then dotnet "build" aspNetFullFramework
        dotnet "build" Paths.Solution
        if isWindows && not isCI then msBuild "Build" aspNetFullFramework
        copyBinRelease()
        
    /// Runs dotnet build on all .NET core projects in the solution.
    /// When running on Windows and not CI, also runs MSBuild Build on .NET Framework
    let Test (suite: TestSuite) =
        let sln = 
            match suite with
            | TestSuite.Profiler -> "test/profiler/Elastic.Apm.Profiler.Managed.Tests/Elastic.Apm.Profiler.Managed.Tests.csproj"
            | TestSuite.StartupHooks -> "test/startuphook/Elastic.Apm.StartupHook.Tests/Elastic.Apm.StartupHook.Tests.csproj"
            | TestSuite.IIS -> "test/iis/Elastic.Apm.AspNetFullFramework.Tests"
            | TestSuite.Azure 
            | TestSuite.Integrations
            | TestSuite.Unit
            | _ -> "ElasticApmAgent.slnx"
            
        //ensure we test all listed frameworks on windows (net462 and latest .NET version we support).
        let framework = if isWindows then None else Some "net8.0"
        
        let logger =
            match BuildServer.isGitHubActionsBuild with
            | true -> Some "--logger:\"GitHubActions;summary.includePassedTests=false;summary.includeNotFoundTests=false\""
            | _ -> None 
            
        let filter = 
            match suite with
            | TestSuite.Azure -> Some "FullyQualifiedName~Elastic.Apm.Azure"
            | TestSuite.Unit ->
                Some "FullyQualifiedName~Elastic.Apm.Tests|FullyQualifiedName~Elastic.Apm.OpenTelemetry.Tests"
            | TestSuite.Integrations ->
                let testElseWhere = ["Tests"; "OpenTelemetry.Tests"; "StartupHook.Tests"; "Profiler.Managed.Tests"; "Azure"]
                let filter = testElseWhere |> List.map (fun s -> $"FullyQualifiedName!~Elastic.Apm.%s{s}") |> String.concat "&"
                Some filter
            | _ -> None

        let verbosity =
            match suite with
                | TestSuite.Integrations -> "detailed"
                | _ -> "minimal"

        let blame =
            match suite with
            | TestSuite.Integrations -> Some [
                "--blame-hang-timeout"; "15m";
                "--blame-crash-dump-type"; "mini";
                "--results-directory"; "build/output"]
            | _ -> None
        
        let command =
            ["test"; "-c"; "Release"; sln; "--no-build"; "--verbosity"; verbosity; "-s"; "test/.runsettings"]
            @ (match filter with None -> [] | Some f -> ["--filter"; f])
            @ (match framework with None -> [] | Some f -> ["-f"; f])
            @ (match logger with None -> [] | Some l -> [l])
            @ (match blame with None -> [] | Some l -> l)
            @ ["--"; "RunConfiguration.CollectSourceInformation=true"]
            
        DotNet.ExecWithTimeout command (TimeSpan.FromMinutes 30)

    /// Builds the CLR profiler and supporting .NET managed assemblies
    let BuildProfiler () =
        dotnet "build" (Paths.ProfilerProjFile "Elastic.Apm.Profiler.Managed")
        if isWindows then Cargo.Exec [ "make"; "build-release"; "--disable-check-for-update"]
        else Cargo.Exec [ "make"; "build-release-linux"; "--disable-check-for-update"]

    /// Publishes all projects with framework versions
    let Publish targets =
        let projs =
            match targets with
            | Some t -> t
            | None -> allSrcProjects

        projs
        |> Seq.map getAllTargetFrameworks
        |> Seq.iter (fun (proj, frameworks) ->
            frameworks
            |> Seq.iter(fun framework ->
                let output =
                    Path.GetFileNameWithoutExtension proj
                    |> (fun p -> sprintf "%s/%s" p framework) 
                    |> Paths.BuildOutput
                    |> Path.GetFullPath
                
                printfn "Publishing %s %s..." proj framework
                DotNet.Exec ["publish" ; proj; "-c"; "Release"; "-f"; framework; "-v"; "q"; "--nologo"; $"--property:PublishDir=%s{output}"]
            )
        )
    
    /// Packages projects into nuget packages
    let Pack () =
        DotNet.Exec ["pack" ; Paths.Solution; "-c"; "Release"; $"--property:PackageOutputPath=%s{Paths.NugetOutput}"]
        VerifyPlatformPackageParity()
          
    let Clean () =
        Shell.cleanDir Paths.BuildOutputFolder
        dotnet "clean" Paths.Solution       
        if isWindows && not isCI then msBuild "Clean" aspNetFullFramework
        
    let CleanProfiler () =
        Cargo.ExecWithTimeout ["make"; "clean"; "--disable-check-for-update"] (TimeSpan.FromMinutes 10)

    /// Restores all packages for the solution
    let ToolRestore () =
        DotNet.Exec ["tool" ; "restore"]
        
    /// Restores all packages for the solution
    let Restore () =
        ToolRestore()
        DotNet.Exec ["restore" ; Paths.Solution; "-v"; "q"]
        if isWindows then DotNet.Exec ["restore" ; aspNetFullFramework; "-v"; "q"]
    let Format () =
        DotNet.Exec ["format"; "--verbosity"; "quiet"; "--verify-no-changes"; "--exclude"; "src/Elastic.Apm/Libraries/"]
    let private copyDllsAndPdbs (destination: DirectoryInfo) (source: DirectoryInfo) =
        source.GetFiles()
        |> Seq.filter (fun file -> file.Extension = ".dll" || file.Extension = ".pdb")
        |> Seq.iter (fun file -> file.CopyTo(Path.combine destination.FullName file.Name, true) |> ignore)
        
    /// Creates versioned ElasticApmAgent.zip file
    let AgentZip () =   
        publishElasticApmStartupHookWithDiagnosticSourceVersion()
     
        let name = "ElasticApmAgent"      
        let currentAssemblyVersion = Versioning.CurrentVersion.FileVersion
        let versionedName =
            sprintf "%s_%s" name (currentAssemblyVersion.ToString())
                
        let agentDir = Paths.BuildOutput name |> DirectoryInfo
        agentDir.Create()

        // Copy startup hook to root of agent directory
        !! (Paths.BuildOutput "ElasticApmAgentStartupHook/netstandard2.0")
        |> Seq.filter Path.isDirectory
        |> Seq.map DirectoryInfo
        |> Seq.iter (copyDllsAndPdbs agentDir)
            
        // Copy assemblies compiled against latest target and "current" version of System.Diagnostics.DiagnosticSource    
        !! (Paths.BuildOutput "Elastic.Apm.StartupHook.Loader/netstandard2.1")
        ++ Paths.BuildOutput "Elastic.Apm/net8.0"
        |> Seq.filter Path.isDirectory
        |> Seq.map DirectoryInfo
        |> Seq.iter (copyDllsAndPdbs (agentDir.CreateSubdirectory(sprintf "%i.0.0" getCurrentApmDiagnosticSourceVersion.Major)))
  
        // Copy assemblies compiled against older version of System.Diagnostics.DiagnosticSource 
        !! (Paths.BuildOutput (sprintf "Elastic.Apm.StartupHook.Loader_%i.0.0/netstandard2.1" oldDiagnosticSourceVersion.Major))
        ++ Paths.BuildOutput (sprintf "Elastic.Apm_%i.0.0/netstandard2.1" oldDiagnosticSourceVersion.Major)
        |> Seq.filter Path.isDirectory
        |> Seq.map DirectoryInfo
        |> Seq.iter (copyDllsAndPdbs (agentDir.CreateSubdirectory(sprintf "%i.0.0" oldDiagnosticSourceVersion.Major)))

        // include version in the zip file name    
        ZipFile.CreateFromDirectory(agentDir.FullName, Paths.BuildOutput versionedName + ".zip")
      
    let ProfilerIntegrations () =
        DotNet.Exec ["run"; "--project"; Paths.ProfilerProjFile "Elastic.Apm.Profiler.IntegrationsGenerator"; "--"
                     "-i"; Paths.SrcProfiler "Elastic.Apm.Profiler.Managed/bin/Release/netstandard2.0/Elastic.Apm.Profiler.Managed.dll"
                     "-o"; Paths.SrcProfiler "Elastic.Apm.Profiler.Managed"; "-f"; "yml"]
        
    /// Creates versioned elastic_apm_profiler.zip file containing all components needed for profiler auto-instrumentation  
    let ProfilerZip () =
        let name = "elastic_apm_profiler"
        let directory = Paths.BuildOutput name

        if Directory.Exists(directory) then
            Directory.Delete(directory, true)

        let currentAssemblyVersion = Versioning.CurrentVersion.FileVersion
        let versionedName =
            let os =
                if RuntimeInformation.IsOSPlatform(OSPlatform.Windows) then "win-x64"
                else "linux-x64"
            sprintf "%s_%s-%s" name (currentAssemblyVersion.ToString()) os
                
        let profilerDir = directory |> DirectoryInfo
        profilerDir.Create()

        seq {
            Paths.SrcProfiler "Elastic.Apm.Profiler.Managed/integrations.yml"
            "target/release/elastic_apm_profiler.dll"
            "target/x86_64-unknown-linux-gnu/release/libelastic_apm_profiler.so"
            Paths.SrcProfiler "elastic_apm_profiler/NOTICE"
            Paths.SrcProfiler "elastic_apm_profiler/README"
            "LICENSE"
        }
        |> Seq.map FileInfo
        |> Seq.filter (fun file -> file.Exists)
        |> Seq.iter (fun file ->
            let destination = Path.combine profilerDir.FullName file.Name
            let newFile = file.CopyTo(destination, true)
            if newFile.Name = "README" then
                File.applyReplace (fun s -> s.Replace("${VERSION}", sprintf "%i.%i" currentAssemblyVersion.Major currentAssemblyVersion.Minor)) newFile.FullName
        )

        Directory.GetDirectories((Paths.BuildOutput "Elastic.Apm.Profiler.Managed"), "*", SearchOption.TopDirectoryOnly)
        |> Array.filter (fun dir -> isWindows || (not (dir.EndsWith("net462")) && not (dir.EndsWith("net472"))))
        |> Seq.map DirectoryInfo
        |> Seq.iter (fun sourceDir -> copyDllsAndPdbs (profilerDir.CreateSubdirectory(sourceDir.Name)) sourceDir)
        
        // include version in the zip file name and ensure the target zip is removed
        let zip = Paths.BuildOutput versionedName + ".zip"
        if File.exists zip  then
            printf $"%s{zip} already exists on disk"
            File.delete zip
        ZipFile.CreateFromDirectory(profilerDir.FullName, zip)
