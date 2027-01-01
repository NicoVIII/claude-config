/// Runs a command in the repository's devcontainer, from the host and in the
/// current directory. Creates or starts the container if needed.
module Program

open Shell
open Cli
open Checkout
open Container

/// Like `docker run`: a code of its own for a failure of this tool, so that it
/// is not read as the result of the command.
let private ownFailure = 125

let private usage =
    "in-devcontainer.sh <command> [args]\n       in-devcontainer.sh --recreate\n       in-devcontainer.sh --cli <devcontainer arguments>"

/// A container has no git identity unless an editor copied one in, so the one
/// that applies here goes along. Git reads these variables before its config.
let private gitIdentity () : string list =
    let configured key =
        let finished = capture "git" [ "config"; "--get"; key ]
        if finished.Exit = 0 then Some(finished.Stdout.TrimEnd '\n') else None

    [ "GIT_AUTHOR_NAME", "user.name"
      "GIT_COMMITTER_NAME", "user.name"
      "GIT_AUTHOR_EMAIL", "user.email"
      "GIT_COMMITTER_EMAIL", "user.email" ]
    |> List.collect (fun (variable, key) ->
        System.Environment.GetEnvironmentVariable variable
        |> Option.ofObj
        |> Option.orElseWith (fun () -> configured key)
        |> Option.map (fun value -> [ "--remote-env"; $"{variable}={value}" ])
        |> Option.defaultValue [])

/// `devcontainer exec` has no option for the directory, so a shell changes
/// into it and is then replaced by the command.
let private exec (Cli cli) (config: Config) (container: Container) (directory: string) (command: string list) : int =
    passThrough
        cli
        ([ "exec"
           "--workspace-folder"
           config.Folder
           "--container-id"
           container.Id ]
         @ gitIdentity ()
         @ [ "sh"; "-c"; "cd \"$1\" && shift && exec \"$@\""; "sh"; directory ]
         @ command)

/// Judged before a stopped container is started: starting runs its
/// configuration's start commands, one of them on the host.
let private run (command: string list) : int =
    let checkout = current ()
    let config = config checkout
    let mainConfig = configInMain checkout config
    Fitness.worktreeProblem checkout config |> Option.iter (Fitness.explain >> fail)
    let cli = pinned ()

    let container =
        match find mainConfig with
        | Some container -> container
        | None ->
            say $"creating the container for {mainConfig.Folder}, which can take minutes"
            create cli checkout mainConfig

            find mainConfig
            |> Option.defaultWith (fun () -> fail "devcontainer up succeeded, but docker lists no container for it")

    match Fitness.directory checkout mainConfig container with
    | Error unfit -> fail (Fitness.explain unfit)
    | Ok directory ->
        if not container.State.Running then
            start cli mainConfig container

        exec cli mainConfig container directory command

let private replace () : int =
    let checkout = current ()
    let mainConfig = configInMain checkout (config checkout)
    let cli = pinned ()
    say $"recreating the container for {mainConfig.Folder}, which can take minutes"
    recreate cli checkout mainConfig
    0

/// The pinned CLI itself, for what a shared container does not cover, such as
/// building an image to look at. It is not on anyone's `PATH`.
let private cli (args: string list) : int =
    let (Cli cli) = pinned ()
    passThrough cli args

[<EntryPoint>]
let main argv =
    try
        match List.ofArray argv with
        | [ "--recreate" ] -> replace ()
        | "--cli" :: args -> cli args
        | command :: _ when command.StartsWith '-' -> fail $"unknown option {command}\nusage: {usage}"
        | [] -> fail $"no command given\nusage: {usage}"
        | command -> run command
    with
    | InDevcontainerFailure message ->
        say message
        ownFailure
    | :? System.IO.IOException
    | :? System.UnauthorizedAccessException as e ->
        say $"could not read or write a file it needs: {e.Message}"
        ownFailure
