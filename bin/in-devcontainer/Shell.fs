/// Running the external programs: git, docker and the devcontainer CLI.
module Shell

open System.Diagnostics

exception InDevcontainerFailure of string

let fail message = raise (InDevcontainerFailure message)

let say message = eprintfn $"in-devcontainer: {message}"

type Finished =
    { Exit: int
      Stdout: string
      Stderr: string }

let private start (startInfo: ProcessStartInfo) (args: string list) : Process =
    args |> List.iter startInfo.ArgumentList.Add

    try
        Process.Start startInfo
    with e ->
        fail $"could not run {startInfo.FileName}: {e.Message}"

let capture (program: string) (args: string list) : Finished =
    use proc =
        start (ProcessStartInfo(program, RedirectStandardOutput = true, RedirectStandardError = true)) args

    // Both pipes must be drained concurrently: reading one to the end while the
    // other fills its buffer deadlocks the child.
    let stdout = proc.StandardOutput.ReadToEndAsync()
    let stderr = proc.StandardError.ReadToEndAsync()
    proc.WaitForExit()

    { Exit = proc.ExitCode
      Stdout = stdout.Result
      Stderr = stderr.Result }

/// The non-empty lines a program prints. Any failure aborts.
let lines (program: string) (args: string list) : string list =
    let finished = capture program args

    if finished.Exit <> 0 then
        fail $"{program} failed: {finished.Stderr.Trim()}"

    finished.Stdout.Split '\n' |> Array.toList |> List.filter (fun line -> line <> "")

/// Hands this process's own stdin, stdout and stderr to the program, and
/// yields its exit code.
let passThrough (program: string) (args: string list) : int =
    use proc = start (ProcessStartInfo program) args
    proc.WaitForExit()
    proc.ExitCode
