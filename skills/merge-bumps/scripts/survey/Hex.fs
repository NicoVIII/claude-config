/// When hex.pm published a version.
module Hex

open System
open System.Net
open System.Net.Http
open System.Text.Json
open Domain

/// The handler is the seam the tests fake.
let client (handler: HttpMessageHandler) =
    let client = new HttpClient(handler, Timeout = TimeSpan.FromSeconds 20.0)
    // hex.pm refuses a request that names no client.
    client.DefaultRequestHeaders.UserAgent.ParseAdd "survey"
    client

let private insertedAt (body: string) =
    try
        use release = JsonDocument.Parse body

        match release.RootElement.TryGetProperty "inserted_at" with
        | true, value -> ReleasedAt(value.GetDateTimeOffset())
        | false, _ -> NoDate "hex.pm's answer has no inserted_at"
    with
    | :? JsonException
    | :? InvalidOperationException
    | :? FormatException -> NoDate "cannot read hex.pm's answer"

/// A failure is an answer without a date rather than an abort: it keeps this one
/// refresh from being merged and leaves the other PRs their survey.
let released (client: HttpClient) (name: string) (version: string) =
    let url =
        $"https://hex.pm/api/packages/{Uri.EscapeDataString name}/releases/{Uri.EscapeDataString version}"

    try
        use response = client.GetAsync(url).GetAwaiter().GetResult()

        if response.StatusCode = HttpStatusCode.OK then
            insertedAt (response.Content.ReadAsStringAsync().GetAwaiter().GetResult())
        else
            NoDate $"hex.pm answered {int response.StatusCode}"
    with
    | :? HttpRequestException as e -> NoDate $"hex.pm not reached: {e.Message}"
    | :? OperationCanceledException -> NoDate "hex.pm did not answer in time"
