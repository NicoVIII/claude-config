/// What a diff changes in Gleam's lockfiles.
///
/// Read line by line instead of as TOML: Gleam writes one package per line, and
/// the diff is what will be merged. A changed line that is no package is kept
/// as unread, so a change in that format cannot pass for "nothing new".
module GleamLock

open System.Text.RegularExpressions

let fileName = "manifest.toml"

type Package =
    { lockfile: string
      name: string
      version: string
      source: string }

type Changes =
    { removed: Package list
      added: Package list
      unread: string list }

let private packagePattern =
    Regex("""^\{ name = "(?<name>[^"]+)", version = "(?<version>[^"]+)",.* source = "(?<source>[^"]+)".*\},?$""")

let private package (lockfile: string) (line: string) =
    let hit = packagePattern.Match(line.Trim())

    if hit.Success then
        Some
            { lockfile = lockfile
              name = hit.Groups["name"].Value
              version = hit.Groups["version"].Value
              source = hit.Groups["source"].Value }
    else
        None

type private Position =
    | Elsewhere
    | Header of lockfile: string
    | Hunk of lockfile: string

/// Each changed line with its file, named by the whole `diff --git` line: the
/// name only has to tell files apart. `--- a/…` and `+++ b/…` are only told from content by standing above the
/// first hunk.
let private changedLines (diff: string) =
    let step (position, changed) (line: string) =
        match position with
        | _ when line.StartsWith "diff --git " ->
            (if line.EndsWith $"/{fileName}" then Header line else Elsewhere), changed
        | Header lockfile when line.StartsWith "@@" -> Hunk lockfile, changed
        | Hunk lockfile when line.StartsWith '+' || line.StartsWith '-' -> position, (lockfile, line) :: changed
        | _ -> position, changed

    diff.Split '\n' |> Array.fold step (Elsewhere, []) |> snd |> List.rev

let changes (diff: string) =
    let none = { removed = []; added = []; unread = [] }

    let add (lockfile, line: string) found =
        match line[0], package lockfile (line.Substring 1) with
        | '+', Some added -> { found with added = added :: found.added }
        | _, Some removed -> { found with removed = removed :: found.removed }
        | _, None when line.Substring(1).Trim() = "" -> found
        | _, None -> { found with unread = line :: found.unread }

    List.foldBack add (changedLines diff) none

/// A repository can hold several lockfiles that move the same package.
let arrivals (changes: Changes) =
    changes.added
    |> List.distinctBy (fun package -> package.name, package.version, package.source)

/// How many lockfiles in the diff took in a new version of a package.
let lockfilesMoving (name: string) (changes: Changes) =
    changes.added
    |> List.filter (fun package -> package.name = name)
    |> List.distinctBy (fun package -> package.lockfile)
    |> List.length

let private moved (removed: Package) (added: Package) : Domain.Bump =
    { name = added.name
      fromVersion = removed.version
      toVersion = added.version
      level = Bumps.level removed.version added.version
      home = None }

let bumps (changes: Changes) =
    [ for added in changes.added do
          for removed in changes.removed do
              if
                  removed.lockfile = added.lockfile
                  && removed.name = added.name
                  && removed.version <> added.version
              then
                  moved removed added ]
    |> List.distinct
