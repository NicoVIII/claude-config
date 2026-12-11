/// Entry point: check the settings of the current repository or of all of them,
/// and with `--fix` change what is safe to change and check again.
module Program

open Domain

type private Scope =
    | Current
    | All

let private parallelism = 8

let private inScope scope =
    match scope with
    | All -> Facts.allRepos ()
    | Current ->
        match Facts.currentRepo () with
        | repo when repo.isFork -> Gh.fail $"{repo.nameWithOwner} is a fork; the standard is for repositories of your own"
        | repo when repo.isArchived -> Gh.fail $"{repo.nameWithOwner} is archived; its settings cannot change"
        | repo -> [ repo ]

let private check scope =
    inScope scope
    |> List.map (fun repo ->
        async {
            do! Async.SwitchToNewThread()
            let facts = Facts.read repo
            return facts, Judge.gaps facts
        })
    |> fun work -> Async.Parallel(work, maxDegreeOfParallelism = parallelism)
    |> Async.RunSynchronously
    |> Array.toList

/// Each fix is printed as soon as it is made: when a later one fails, the
/// output still says what has changed.
let private fix judged =
    for repo, gaps in judged do
        for fix in List.choose fixFor gaps do
            Fixes.apply repo fix
            Render.fixApplied repo fix

let private run scope fixing =
    try
        let judged = check scope

        if fixing && judged |> List.exists (fun (_, gaps) -> List.exists (fixFor >> Option.isSome) gaps) then
            fix judged
            printfn ""
            Render.report (check scope)
        else
            Render.report judged

        0
    with Gh.GhFailure message ->
        eprintfn $"repo-settings: {message}"
        1

[<EntryPoint>]
let main args =
    match List.sort (List.ofArray args) with
    | [] -> run Current false
    | [ "--all" ] -> run All false
    | [ "--fix" ] -> run Current true
    | [ "--all"; "--fix" ] -> run All true
    | _ ->
        eprintfn "usage: repo-settings.sh [--all] [--fix]"
        2
