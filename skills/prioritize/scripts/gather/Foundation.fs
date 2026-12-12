/// How open `foundation` issues spread across repos by scope label.
///
/// Pure, so it has a suite. The FOUNDATION block shows the spread so it can be
/// judged whether anyone uses it (NicoVIII/standards#15) — it is not a weight.
module Foundation

open Domain

/// None for an issue that is not foundation work. A scope label without
/// `foundation` is not counted: the standard gives scopes to that type only.
let classify (labels: string list) =
    if not (List.contains "foundation" labels) then
        None
    else
        match Scope.all |> List.filter (fun scope -> List.contains (Scope.label scope) labels) with
        | [] -> Some Unscoped
        | [ scope ] -> Some(Scoped scope)
        | _ -> Some MultiScoped

/// Every bucket in block order, each with the repos behind it, most issues
/// first. Empty buckets stay in, so a scope nobody uses shows as a zero.
let spread (repos: (string * Foundation list) list) =
    Scope.all |> List.map Scoped
    |> fun buckets -> buckets @ [ Unscoped; MultiScoped ]
    |> List.map (fun bucket ->
        let counts =
            repos
            |> List.choose (fun (repo, issues) ->
                match issues |> List.filter ((=) bucket) |> List.length with
                | 0 -> None
                | count -> Some(repo, count))
            |> List.sortBy (fun (repo, count) -> -count, repo.ToLowerInvariant())

        bucket, counts)
