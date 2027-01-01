/// The devcontainer CLI, at the version this repository pins with mise.
module Cli

open System
open System.IO
open Shell

/// The path of the pinned copy. Another one on `PATH` is never used.
type Cli = Cli of path: string

/// The folder of this tool's own mise.toml. The caller stands in some other
/// repository, whose mise.toml has no say in what runs on the host.
let private pinFolder () : string =
    let rec search (folder: string) =
        match folder with
        | null -> fail $"no mise.toml above {AppContext.BaseDirectory}, which pins the devcontainer CLI"
        | folder when File.Exists(Path.Combine(folder, "mise.toml")) -> folder
        | folder -> search (Path.GetDirectoryName folder)

    search (Path.TrimEndingDirectorySeparator AppContext.BaseDirectory)

/// Installs the pinned version if it is missing, as it is on a new machine and
/// after every update of the pin.
let pinned () : Cli =
    let folder = pinFolder ()
    let mise args = capture "mise" ([ "-C"; folder ] @ args)
    let locate () = mise [ "which"; "devcontainer" ]

    let found =
        match locate () with
        | found when found.Exit = 0 -> found
        | _ ->
            say "installing the pinned devcontainer CLI"
            let installed = mise [ "install"; "npm:@devcontainers/cli" ]

            if installed.Exit <> 0 then
                fail $"mise could not install the devcontainer CLI:\n{installed.Stderr.Trim()}"

            locate ()

    if found.Exit <> 0 then
        fail $"mise does not find the devcontainer CLI it installed:\n{found.Stderr.Trim()}"

    Cli(found.Stdout.Trim())
