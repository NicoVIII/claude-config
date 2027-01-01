/// Whether a lockfile refresh has waited long enough to merge.
module Ages

open System
open Domain

/// The waiting time `standards/repo-setup.md` § Dependency updates sets.
let private waitingDays = 7

/// The youngest version decides, and one without a date leaves the whole refresh
/// undecided: it may be the youngest.
let verdict (now: DateTimeOffset) (refresh: Refresh) =
    match refresh with
    | Unread why -> Unknown why
    | Arrivals [] -> Unknown "no new version found in the diff"
    | Arrivals arrivals ->
        let undated =
            arrivals
            |> List.tryPick (fun arrival ->
                match arrival.release with
                | NoDate why -> Some $"{arrival.package} {arrival.version}: {why}"
                | ReleasedAt _ -> None)

        let days =
            arrivals
            |> List.choose (fun arrival ->
                match arrival.release with
                | ReleasedAt date -> Some (now - date).Days
                | NoDate _ -> None)

        match undated with
        | Some why -> Unknown why
        | None ->
            let youngest = List.min days
            if youngest < waitingDays then Young youngest else Ready youngest
