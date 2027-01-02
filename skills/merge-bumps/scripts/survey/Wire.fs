/// gh's wire shapes, mirroring exactly what the `--json` field lists ask for.
///
/// This file changes when GitHub changes; Domain.fs changes when the skill's
/// judgement changes. Field names match the JSON keys verbatim.
module Wire

open System.Text.Json
open System.Text.Json.Serialization

/// A rollup mixes two shapes: a CheckRun spells its fields as named here, a
/// commit status (Renovate's `renovate/stability-days`) carries `context`,
/// `state` and `targetUrl` instead. Either fills the same field. An entry with
/// neither spelling still aborts, which optional fields would have given up.
[<JsonConverter(typeof<CheckConverter>)>]
type Check =
    { name: string
      /// `""` while the check is still running — see Conclusion.classify.
      conclusion: string option
      detailsUrl: string option
      /// A commit status rather than a check run.
      isStatus: bool }

and CheckConverter() =
    inherit JsonConverter<Check>()

    override _.Read(reader, _, _) =
        use entry = JsonDocument.ParseValue &reader

        let field (name: string) =
            match entry.RootElement.TryGetProperty name with
            | true, value -> Some value
            | false, _ -> None

        let either (checkRun: string) (status: string) =
            match field checkRun |> Option.orElse (field status) with
            | Some value -> value.GetString() |> Option.ofObj
            | None -> raise (JsonException $"a check has neither '{checkRun}' nor '{status}'")

        match either "name" "context" with
        | Some name ->
            { name = name
              conclusion = either "conclusion" "state"
              detailsUrl = either "detailsUrl" "targetUrl"
              isStatus = (field "name").IsNone }
        | None -> raise (JsonException "a check's name is null")

    override _.Write(_, _, _) =
        raise (System.NotSupportedException "checks are only read")

type Pull =
    { number: int
      title: string
      headRefOid: string
      baseRefName: string
      statusCheckRollup: Check list option }

/// Separate from Body because mergeability has to be asked for repeatedly and
/// the body does not — see Signals.mergeState.
type Mergeability = { mergeStateStatus: string }

type Body = { body: string }

/// Asked only to learn whether a path exists.
type Content = { sha: string }

type MergeMethods =
    { squashMergeAllowed: bool
      mergeCommitAllowed: bool
      rebaseMergeAllowed: bool }
