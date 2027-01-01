/// Whether an existing container can be used from where the caller stands, and
/// if so, in which directory. An unfit one is refused rather than replaced:
/// someone may be using it, and a new one can take longer than the caller waits.
module Fitness

open System
open System.IO
open Checkout
open Container

type Unfit =
    | SetupUnfinished
    | ConfigChanged of file: string * State
    | WorktreeConfigDiffers
    | WorktreeOutsideRepository
    | RepositoryNotMounted
    | HostPathNotMounted of State

/// Judged by the time a file was written, not by the last commit that touched
/// it: a pulled commit can be older than a container that lacks its change.
let private changedSince (created: DateTimeOffset) (files: string list) : string option =
    files |> List.tryFind (fun file -> File.GetLastWriteTimeUtc file > created.UtcDateTime)

let private contents (config: Config) =
    configFiles config
    |> List.map (fun file -> Path.GetRelativePath(config.Folder, file), File.ReadAllBytes file)
    |> Map.ofList

let private isInside (folder: string) (path: string) =
    path = folder || path.StartsWith(folder + "/", StringComparison.Ordinal)

let private directoryInMain (root: string) (container: Container) (cwd: string) : Result<string, Unfit> =
    // Where the CLI and VS Code mount it. Build output can hold absolute paths,
    // so this is the path to use, and not another mount of the same folder.
    let workspace = $"/workspaces/{Path.GetFileName root}"

    if container.Mounts |> List.contains { Source = root; Destination = workspace } then
        Ok(Path.GetFullPath(Path.Combine(workspace, Path.GetRelativePath(root, cwd))))
    else
        Error RepositoryNotMounted

let private directoryInWorktree (main: string) (container: Container) (cwd: string) : Result<string, Unfit> =
    if container.Mounts |> List.contains { Source = main; Destination = main } then
        Ok cwd
    else
        Error(HostPathNotMounted container.State)

/// What no container could help with. Asked before one is created.
let worktreeProblem (checkout: Checkout) (config: Config) : Unfit option =
    match checkout with
    | Main _ -> None
    | Worktree(main, _) when not (isInside main (Directory.GetCurrentDirectory())) -> Some WorktreeOutsideRepository
    | Worktree _ when contents config <> contents (configInMain checkout config) -> Some WorktreeConfigDiffers
    | Worktree _ -> None

/// The directory in the container that is the current one here.
let directory (checkout: Checkout) (mainConfig: Config) (container: Container) : Result<string, Unfit> =
    let cwd = Directory.GetCurrentDirectory()

    match changedSince container.Created (configFiles mainConfig), checkout with
    | _ when not (isSetUp mainConfig) -> Error SetupUnfinished
    | Some file, _ -> Error(ConfigChanged(file, container.State))
    | None, Main root -> directoryInMain root container cwd
    | None, Worktree(main, _) -> directoryInWorktree main container cwd

/// Only a running container can have someone at work in it. What a stopped one
/// holds is disposable, as in any container.
let private recreating (state: State) : string =
    if state.Running then
        "It is running, and recreating it cuts off whatever uses it, such as an editor or another session, so ask before running this with --recreate."
    else
        "It is stopped, so run this with --recreate without asking, and then the command again."

let explain (unfit: Unfit) : string =
    match unfit with
    // Whether it runs says nothing here: another call may be about to replace it.
    | SetupUnfinished ->
        "setting up the container failed, was interrupted, or is still running in another call, which recreating it would break, so ask before running this with --recreate."
    | ConfigChanged(file, state) ->
        $"the container is older than {file}, so its tools may be outdated. {recreating state}"
    | HostPathNotMounted state ->
        $"the container does not mount the repository at its host path, without which git fails in a worktree. {recreating state}"
    | WorktreeConfigDiffers ->
        "this worktree configures the devcontainer differently from the main checkout, whose container it would use. Recreating does not help: use the devcontainer CLI directly for this worktree, as in-devcontainer.sh --cli <arguments>."
    | WorktreeOutsideRepository ->
        "this worktree lies outside the main checkout, so the container cannot see it. Put it inside, for example under .claude/worktrees/."
    | RepositoryNotMounted ->
        "the container does not mount the repository from this path. Its configuration may set a workspaceMount, which this tool does not support."
