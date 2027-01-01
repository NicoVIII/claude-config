/// Entry point. Covered are the pure modules, and Hex through a fake handler:
/// everything else in survey is a thin layer over gh, and Gh.run hardcodes
/// `Process.Start "gh"` with no seam to fake.
module Program

open Expecto

[<EntryPoint>]
let main argv =
    runTestsWithCLIArgs
        []
        argv
        (testList
            "survey"
            [ BumpsTests.tests
              ChecksTests.tests
              RenovateBodyTests.tests
              GleamLockTests.tests
              AgesTests.tests
              HexTests.tests ])
