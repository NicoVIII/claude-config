/// Finding, creating and entering the container of a configuration.
module Container

open System
open System.IO
open System.Text.Json
open Shell
open Cli
open Checkout

type State = { Running: bool }

type Mount =
    { Source: string; Destination: string }

type Container =
    { Id: string
      Created: DateTimeOffset
      State: State
      Mounts: Mount list }

/// Requires every field to be present, so one that docker or the CLI renames
/// is a parse error naming it instead of a null.
let private jsonOptions =
    JsonSerializerOptions(RespectRequiredConstructorParameters = true)

let private parse<'T> (source: string) (raw: string) : 'T =
    try
        JsonSerializer.Deserialize<'T>(raw, jsonOptions)
    with :? JsonException as e ->
        fail $"{source} returned JSON this tool cannot read: {e.Message}"

/// Finds the container by the labels the devcontainer CLI and VS Code both set,
/// so all three agree on which one it is. Docker lists the newest first, which
/// is also the one the CLI takes.
let find (config: Config) : Container option =
    lines
        "docker"
        [ "ps"
          "--all"
          "--quiet"
          "--no-trunc"
          "--filter"
          $"label=devcontainer.local_folder={config.Folder}"
          "--filter"
          $"label=devcontainer.config_file={config.File}" ]
    |> List.tryHead
    |> Option.map (fun id ->
        lines "docker" [ "inspect"; "--type"; "container"; id ]
        |> String.concat "\n"
        |> parse<Container list> "docker inspect"
        |> List.exactlyOne)

/// Mounts the repository at its host path as well. A linked worktree names its
/// repository by that path, so git works in one only where the path exists.
let private hostPathMount (checkout: Checkout) =
    let root = mainRoot checkout
    [ "--mount"; $"type=bind,source={root},target={root}" ]

let private up (Cli cli) (config: Config) (options: string list) : unit =
    let finished =
        capture cli ([ "up"; "--workspace-folder"; config.Folder ] @ options)

    if finished.Exit <> 0 then
        let output = $"{finished.Stderr.Trim()}\n{finished.Stdout.Trim()}"
        fail $"devcontainer up failed for {config.Folder}:\n{output.Trim()}"

/// Stops the container again when its start commands fail. Left running, it
/// would look ready to the next call.
let start (cli: Cli) (config: Config) (container: Container) : unit =
    try
        up cli config [ "--expect-existing-container" ]
    with InDevcontainerFailure _ ->
        capture "docker" [ "stop"; container.Id ] |> ignore
        reraise ()

/// Exists while a container is being set up, and stays when that fails or is
/// killed. Nothing else tells: such a container runs, and is newer than its
/// configuration.
let private setupMarker (config: Config) : string =
    let state =
        match Environment.GetEnvironmentVariable "XDG_STATE_HOME" with
        | null
        | "" -> Path.Combine(Environment.GetFolderPath Environment.SpecialFolder.UserProfile, ".local", "state")
        | folder -> folder

    Path.Combine(state, "in-devcontainer", Uri.EscapeDataString config.Folder)

let isSetUp (config: Config) : bool = not (File.Exists(setupMarker config))

let private setUp (cli: Cli) (config: Config) (options: string list) : unit =
    let marker = setupMarker config
    Directory.CreateDirectory(Path.GetDirectoryName marker) |> ignore
    File.WriteAllText(marker, "")
    up cli config options
    File.Delete marker

let create (cli: Cli) (checkout: Checkout) (config: Config) : unit =
    setUp cli config (hostPathMount checkout)

let recreate (cli: Cli) (checkout: Checkout) (config: Config) : unit =
    setUp cli config ("--remove-existing-container" :: hostPathMount checkout)
