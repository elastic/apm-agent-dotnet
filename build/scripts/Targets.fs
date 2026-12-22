// Licensed to Elasticsearch B.V under one or more agreements.
// Elasticsearch B.V licenses this file to you under the Apache 2.0 License.
// See the LICENSE file in the project root for more information

namespace Scripts

open System
open System.Threading.Tasks
open System.CommandLine
open Bullseye
open Fake.IO
open ProcNet
open Fake.Core
open Fake.IO.Globbing.Operators
open Scripts.TestEnvironment
open TestEnvironment

module Main =  
    let excludeBullsEyeOptions = Set.ofList [
        "--verbose"
        "--clear"
        "--parallel"
        "--clear"
        "--list-tree"
    ]
    
    // Command line options for Bullseye, excluding ones where we want to use the name
    // TODO: investigate using sub commands for targets 
    type private BullsEyeOption = { ShortName: string; LongName: string; Description: string }

    let private bullsEyeOptions =
        Options.Definitions
        |> Seq.map (fun (struct (aliases, description)) ->
            let isLong (a: string) = a.StartsWith "--"
            { ShortName = aliases |> Seq.tryFind (isLong >> not) |> Option.toObj
              LongName = aliases |> Seq.find isLong
              Description = description })
        |> Seq.filter (fun d -> excludeBullsEyeOptions |> Set.contains d.LongName |> not)
        
    // Command line options for Targets
    let private versionOption =
        Option<string>("--version", [| "-v" |], Description = "The version to use for the build")
    let private frameworkOption =
        Option<string>("--framework", [| "-f" |], Description = "The framework version to use for diffs. Used by diff")
    let private packageIdsOption =
        Option<string[]>("--packageids", [| "-p" |], Description = "The ids of nuget packages to diff. Used by diff")
    let private testSuiteOption =
        Option<TestSuite>("--test-suite", [| "-t" |], Description = "The test suite to run", DefaultValueFactory = (fun _ -> TestSuite.Unit))
    let private cleanOption =
        Option<bool>("--clean", [| "-c" |], Description = "The version to use for the build", DefaultValueFactory = (fun _ -> true))

    let private options : Option list = [ versionOption; frameworkOption; packageIdsOption; testSuiteOption; cleanOption ]

    /// Exception relating to passed options/arguments. Used by Bullseye to only include the message if this
    /// type of exception is raised/thrown.
    type OptionException(msg : string) =
        inherit Exception(msg)

    [<EntryPoint>]
    let main args =
        let cmd = RootCommand()
        cmd.TreatUnmatchedTokensAsErrors <- true
        cmd.Description <- "Runs tasks for the APM .NET agent"
        // Remove the built-in "--version" option, which would clash with the "--version" option for the build version
        cmd.Options
        |> Seq.filter (fun o -> o :? VersionOption)
        |> Seq.toList
        |> Seq.iter (cmd.Options.Remove >> ignore)
        options |> Seq.iter cmd.Options.Add

        let targetsArgument = Argument<string[]>("targets", Arity = ArgumentArity.ZeroOrMore, Description = "The target(s) to run or list")
        cmd.Arguments.Add(targetsArgument)

        // Add the Bullseye options as CommandLine options, keyed by their long name
        let bullsEyeCommandOptions =
            bullsEyeOptions
            |> Seq.map (fun d ->
                let aliases = if String.isNotNullOrEmpty d.ShortName then [| d.ShortName |] else Array.empty
                d, Option<bool>(d.LongName, aliases, Description = d.Description))
            |> Seq.toList
        bullsEyeCommandOptions |> Seq.iter (fun (_, o) -> cmd.Options.Add o)

        cmd.SetAction(Action<ParseResult>(fun (cmdLine: ParseResult) ->
            let bullseye = Targets()
            let target (name: string) (action: unit -> unit) = bullseye.Add(name, Action(action))
            let targetWith (name: string) (dependsOn: string list) (action: unit -> unit) =
                bullseye.Add(name, dependsOn, Action(action))

            // parse bullseye targets from commandline targets
            let targets = cmdLine.GetValue(targetsArgument) |> Seq.ofArray
                
            // Parse the values for Bullseye options from the arguments           
            let parsedBullsEyeOptions =
                let definitions =
                    bullsEyeCommandOptions
                    |> Seq.map (fun (d, o) -> struct (d.LongName, cmdLine.GetValue(o)))
                Options(definitions)

            target "version" <| fun _ -> Versioning.CurrentVersion |> ignore
            
            target "clean" <| fun _ ->
                let clean = cmdLine.GetValue(cleanOption)
                match (clean, isCI) with
                | _, true -> printfn "skipping clean as running on CI"
                | false, _ -> printfn "skip clean because --clean false was provided"
                | _ -> Build.Clean()
            
            target "clean-profiler" <| fun _ ->
                if isCI then
                    printfn "skipping clean-profiler as running on CI"
                else
                    Build.CleanProfiler()
            
            target "restore" Build.Restore
            
            target "print-diagnostics-version" <| fun _ -> printfn $"%s{Build.getCurrentApmDiagnosticSourceVersion.ToString()}"
            
            target "format" Build.Format
           
            targetWith "build" ["restore"; "clean"; "version"] Build.Build
            
            target "profiler-integrations" Build.ProfilerIntegrations
            
            targetWith "build-profiler" ["build"; "profiler-integrations"; "clean-profiler" ] Build.BuildProfiler
            
            let profilerZip () =
                printfn "Running profiler-zip..."
                let projs = !! (Paths.ProfilerProjFile "Elastic.Apm.Profiler.Managed")
                Build.Publish(Some projs)
                Build.ProfilerZip()
                
            targetWith "profiler-zip" ["build-profiler"] profilerZip
            
            targetWith "publish" ["restore"; "clean"; "version"] <| fun _ -> Build.Publish None
                  
            targetWith "pack" ["agent-zip"; "profiler-zip"] <| fun _ -> Build.Pack()

            target "verify-platform-packages" <| fun _ -> Build.VerifyPlatformPackageParity()

            let startupHookZip () = 
                printfn "Running startup hooks zip..."
                let projs = !! (Paths.SrcProjFile "Elastic.Apm")
                            ++ (Paths.StartupHookProjFile "Elastic.Apm.StartupHook.Loader")
                
                Build.Publish(Some projs)
                Build.AgentZip()
            targetWith "agent-zip" ["build"] startupHookZip
            
            targetWith "test" ["build"] <| fun _ ->
                let suite = cmdLine.GetValue(testSuiteOption)
                let clean = cmdLine.GetValue(cleanOption)
                
                match (clean, suite) with
                | false, TestSuite.StartupHooks 
                | false, TestSuite.Profiler ->
                    printfn "Skip building dependent startup hooks zip or profilers because --clean false was specified"
                | _, TestSuite.Profiler ->
                    Build.ProfilerIntegrations()
                    if not isCI then Build.CleanProfiler()
                    Build.BuildProfiler()
                    profilerZip()
                | _, TestSuite.StartupHooks -> startupHookZip()
                | _ -> ignore()
                
                printfn $"Running test suite: %s{Enum.GetName(typeof<TestSuite>, suite)}";
                Build.Test suite
            
            
            
            target "release-notes" <| fun _ ->
                let version = cmdLine.GetValue(versionOption)
                let currentVersion = Versioning.CurrentVersion.AssemblyVersion
                
                if String.IsNullOrEmpty version then
                    raise (sprintf "version greater than '%O' is required" currentVersion |> OptionException)
                if SemVer.isValid version = false then
                    raise (OptionException "version must be a valid semantic version")   
                
                let version = SemVer.parse version
                if version <= currentVersion then
                    raise (sprintf "version '%O' must be greater than '%O'" version currentVersion |> OptionException)
              
                ReleaseNotes.GenerateNotes Versioning.CurrentVersion.AssemblyVersion version
            
            targetWith "diff" ["build"] <| fun _ ->
                let version =
                    let v = cmdLine.GetValue(versionOption)
                    match v with
                    | null ->
                        // the current version may not have yet been incremented since the last release
                        // so create a patch version from the current version, which will work for both
                        // an incremented and non-incremented cases
                        let c = { Versioning.CurrentVersion.AssemblyVersion with
                                    Patch = Versioning.CurrentVersion.AssemblyVersion.Patch + 1u
                                    Original = None }         
                        c.ToString()
                    | _ -> v
                    
                let framework =
                    let f = cmdLine.GetValue(frameworkOption)
                    match f with
                    | null -> "netstandard2.0"
                    | _ -> f
                
                let packageDirectories =
                    let p = cmdLine.GetValue(packageIdsOption)
                    match p with
                    | null | [||] -> IO.Directory.GetDirectories (Paths.BuildOutputFolder, "Elastic.*")
                    | _ -> p |> Array.map Paths.BuildOutput
                    
                packageDirectories
                |> Array.filter(fun id -> IO.Directory.Exists(Path.combine id framework))
                |> Array.iter(fun dir ->
                    let packageId = IO.Path.GetFileName dir
                    
                    let command = [ sprintf "previous-nuget|%s|%s|%s" packageId version framework
                                    sprintf "directory|%s/%s" dir framework
                                    "-a"; "-f"; "xml"; "--output"; (IO.Path.GetFullPath Paths.BuildOutputFolder)]
                    
                    Tooling.Diff command
                )
            
            // default target if none is specified
            targetWith "default" ["build"] ignore

            bullseye.RunAndExitAsync(
                targets,
                parsedBullsEyeOptions,
                Seq.empty<string>,
                false,
                Func<exn, bool>(fun e -> e.GetType() = typeof<ProcExecException> || e.GetType() = typeof<OptionException>),
                Func<string>(fun () -> ":"))
            |> fun t -> t.GetAwaiter().GetResult()
        ))

        cmd.Parse(args).Invoke()
