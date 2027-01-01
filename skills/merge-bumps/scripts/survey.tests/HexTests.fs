/// Runs the real client against a fake handler, which answers only the one
/// address it is given: a changed URL fails the test.
module HexTests

open System
open System.Net
open System.Net.Http
open System.Threading.Tasks
open Expecto
open Domain

type private Handler(url: string, answer: unit -> HttpResponseMessage) =
    inherit HttpMessageHandler()

    override _.SendAsync(request, _) =
        if request.RequestUri.OriginalString = url && request.Headers.UserAgent.Count > 0 then
            Task.FromResult(answer ())
        else
            failwith $"unexpected request: {request.RequestUri.OriginalString}"

let private released answer =
    let url = "https://hex.pm/api/packages/gleam_time/releases/1.13.0"
    Hex.released (Hex.client (new Handler(url, answer))) "gleam_time" "1.13.0"

let private ok (body: string) () =
    new HttpResponseMessage(HttpStatusCode.OK, Content = new StringContent(body))

let private hasNoDate =
    function
    | NoDate _ -> true
    | ReleasedAt _ -> false

let tests =
    testList
        "Hex"
        [ test "reads when a version was published" {
              // Act
              let release =
                  released (ok """{"version":"1.13.0","inserted_at":"2026-12-25T19:19:10.694762Z"}""")

              // Assert
              Expect.equal
                  release
                  (ReleasedAt(DateTimeOffset.Parse "2026-12-25T19:19:10.694762Z"))
                  "inserted_at, not updated_at"
          }

          test "every failure is a version without a date" {
              // Arrange
              let cases =
                  [ "not found", (fun () -> new HttpResponseMessage(HttpStatusCode.NotFound))
                    "unreachable", (fun () -> raise (HttpRequestException "down"))
                    "no JSON", ok "<html>"
                    "no field", ok "{}"
                    "no date", ok """{"inserted_at":"soon"}"""
                    "null", ok """{"inserted_at":null}""" ]

              // Act & Assert
              for name, answer in cases do
                  Expect.isTrue (released answer |> hasNoDate) name
          } ]
