/// Entry point: dispatch, and turn any failure into a non-zero exit.
///
/// The vocabulary is argv, not a quoted string the writer re-parses: a typo in
/// it is then a usage error naming the forms that exist, and there is only one
/// place — Domain.fs — where what a verdict means is decided.
module Program

open Domain

let private binaryName = "skill-refiner"

let private commands = [ "log"; "maturity"; "ratio" ]

let private changeEvent (args: string list) =
    match args with
    | [ "retro"; "clean" ] -> Retro Clean
    | [ "retro"; "minor"; text ] -> Retro(Minor(clause text))
    | [ "retro"; "major"; text ] -> Retro(Major(clause text))
    | "retro" :: _ ->
        usage
            $"{binaryName} <skill> log retro <clean | minor <clause> | major <clause>>\n  e.g. {binaryName} file-issue log retro minor 'footer placement guessed'"
    | [ "run" ] -> Run
    | "run" :: _ -> usage $"{binaryName} <skill> log run"
    | [ "fix"; "small"; text ] -> Fix(Small, clause text)
    | [ "fix"; "big"; text ] -> Fix(Big, clause text)
    | "fix" :: _ ->
        usage
            $"{binaryName} <skill> log fix <small|big> <clause>\n  e.g. {binaryName} file-issue log fix small 'footer placement pinned down'"
    | [ "compacted"; text ] -> Compacted(clause text)
    | "compacted" :: _ ->
        usage
            $"{binaryName} <skill> log compacted <clause>\n  e.g. {binaryName} file-issue log compacted 'merged the two scope-check rules'"
    | _ -> usage $"{binaryName} <skill> log <creation | run | retro … | fix … | compacted <clause>>"

/// A fix is the one event logged after the SKILL.md changed size, so the
/// accretion report follows it here rather than costing the caller a second
/// invocation — and a number that can only arrive after the edit is a number
/// nobody projects before one. A compaction reports its own result through the
/// baseline it sets, and a retro or an unreviewed run is logged with no edit
/// behind it.
let private log (skill: string) (args: string list) =
    match args with
    | [ "creation" ] -> Log.creation skill
    | "creation" :: _ -> usage $"{binaryName} <skill> log creation"
    | args ->
        let event = changeEvent args
        Log.change skill event

        match event with
        | Fix _ -> Ratio.summary skill
        | Retro _
        | Run
        | Compacted _ -> ()

/// Rejects a typo'd skill name before anything else runs, so the failure names
/// the real mistake rather than surfacing as "not inside a git repo".
let private withSkill (skill: string) (body: string -> unit) =
    Layout.skillDir skill |> ignore
    body skill

[<EntryPoint>]
let main argv =
    try
        match List.ofArray argv with
        | [ skill; "maturity" ] -> withSkill skill Maturity.run
        | [ skill; "ratio" ] -> withSkill skill Ratio.run
        | skill :: "log" :: rest -> withSkill skill (fun skill -> log skill rest)
        | _ :: command :: _ when not (List.contains command commands) ->
            fail $"unknown command '{command}' (expected log, maturity or ratio)"
        | _ ->
            usage $"{binaryName} <skill | path/to/skill> <log|maturity|ratio> [args]\n  e.g. {binaryName} file-issue maturity"

        0
    with
    | SkillRefinerFailure message ->
        eprintfn $"{binaryName}: {message}"
        1
    | UsageError message ->
        eprintfn $"usage: {message}"
        1
