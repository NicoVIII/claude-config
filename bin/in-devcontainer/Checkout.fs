/// Where the caller stands: which repository, which of its checkouts, and
/// which devcontainer configuration applies there.
module Checkout

open System.IO
open Shell

/// A linked worktree shares the main checkout's container, so the two are told
/// apart here: the container only ever belongs to the main one.
type Checkout =
    | Main of root: string
    | Worktree of main: string * root: string

let mainRoot checkout =
    match checkout with
    | Main root -> root
    | Worktree(main, _) -> main

let private root checkout =
    match checkout with
    | Main root
    | Worktree(_, root) -> root

let current () : Checkout =
    match
        lines "git" [ "rev-parse"; "--path-format=absolute"; "--show-toplevel"; "--git-dir"; "--git-common-dir" ]
    with
    | [ root; gitDir; commonDir ] when gitDir = commonDir -> Main root
    | [ root; _; commonDir ] when Path.GetFileName commonDir = ".git" -> Worktree(Path.GetDirectoryName commonDir, root)
    | _ -> fail "this worktree belongs to a repository without a main checkout, which a container could mount"

/// A devcontainer configuration. The folder is what the devcontainer CLI calls
/// the workspace folder, and is not always the root: a repository can hold
/// several.
type Config = { Folder: string; File: string }

let private configIn (folder: string) : Config option =
    [ Path.Combine(folder, ".devcontainer", "devcontainer.json")
      Path.Combine(folder, ".devcontainer.json") ]
    |> List.tryFind File.Exists
    |> Option.map (fun file -> { Folder = folder; File = file })

/// The nearest configuration at or above the current directory, within the
/// checkout.
let config (checkout: Checkout) : Config =
    let root = root checkout

    let rec search folder =
        match configIn folder with
        | Some config -> config
        | None when folder = root -> fail $"no devcontainer.json between here and {root}"
        | None -> search (Path.GetDirectoryName folder)

    search (Directory.GetCurrentDirectory())

/// Moves a path from the caller's checkout to the same place in the main one.
let private inMain (checkout: Checkout) (path: string) : string =
    Path.GetFullPath(Path.Combine(mainRoot checkout, Path.GetRelativePath(root checkout, path)))

/// The configuration the container is created from.
let configInMain (checkout: Checkout) (config: Config) : Config =
    let file = inMain checkout config.File

    if not (File.Exists file) then
        fail $"the container is created from the main checkout, which has no {file}"

    { Folder = inMain checkout config.Folder
      File = file }

/// What a container is configured from: the whole `.devcontainer` folder, since
/// setup scripts and Dockerfiles live beside the JSON, or the lone file.
/// Ignored files are left out: a worktree never has them, and a setup script
/// may write them. Files the JSON names elsewhere are not followed.
let configFiles (config: Config) : string list =
    let folder = Path.GetDirectoryName config.File

    if folder = config.Folder then
        [ config.File ]
    else
        lines
            "git"
            [ "-C"
              folder
              "-c"
              "core.quotePath=false"
              "ls-files"
              "--cached"
              "--others"
              "--exclude-standard" ]
        |> List.map (fun file -> Path.Combine(folder, file))
        |> List.filter File.Exists
