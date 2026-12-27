/// The five queries that make up the digest.
///
/// Each decides what is worth a human's attention and what only needs counting.
/// Rows that only feed a count (self-authored issues, green bot PRs) are counted
/// here and never surfaced individually.
module Signals

open Domain

let private titleWidth = 64

let private day (timestamp: string) = timestamp.Substring(0, 10)

let private clip (width: int) (text: string) =
    if text.Length <= width then
        text
    else
        text.Substring(0, width - 1) + "…"

/// Counts every open PR but surfaces only those needing a decision: failing CI,
/// or a human author. Green bot PRs are cluster-line material.
let private pulls (repo: string) =
    let rows =
        Gh.decode<Wire.Pull list>
            [ "pr"
              "list"
              "-R"
              repo
              "--limit"
              string Gh.limit
              "--json"
              "number,title,author,statusCheckRollup,updatedAt,body" ]
        |> Gh.guardTruncation $"{repo} PRs"

    let attention =
        rows
        |> List.choose (fun pull ->
            let failing = Ci.pullFailing pull.statusCheckRollup

            match failing, pull.author.isBot with
            | false, true -> None
            | _ ->
                Some
                    { kind = PullRequest(if failing then FailingCi else HumanAuthored)
                      target = $"{repo}#{pull.number}"
                      who = pull.author.login
                      date = day pull.updatedAt
                      title = clip titleWidth pull.title })

    rows, attention

/// Only an issue another person opened can put me on the hook, and who spoke last
/// needs the thread — updatedAt does not show it, since a label edit bumps that
/// too. That costs one call per external issue, which is a handful.
let private issues (me: string) (repo: string) =
    let rows =
        Gh.decodeTolerating<Wire.Issue list>
            "has disabled issues"
            [ "issue"; "list"; "-R"; repo; "--limit"; string Gh.limit; "--json"; "number,author,labels" ]
        |> Option.defaultValue []
        |> Gh.guardTruncation $"{repo} issues"

    let attention =
        rows
        |> List.filter (fun issue -> issue.author.login <> me && not issue.author.isBot)
        |> List.map (fun issue ->
            let thread =
                Gh.decode<Wire.IssueDetail>
                    [ "issue"; "view"; string issue.number; "-R"; repo; "--json"; "title,author,createdAt,comments" ]

            let turn =
                match List.tryLast thread.comments with
                | None -> Unanswered
                | Some last when last.author.login = me -> MineLast
                | Some _ -> TheirsLast

            { kind = IssueThread(turn, List.length thread.comments)
              target = $"{repo}#{issue.number}"
              who = thread.author.login
              date = day thread.createdAt
              title = clip titleWidth thread.title })

    let foundation =
        rows
        |> List.choose (fun issue -> issue.labels |> List.map (fun label -> label.name) |> Foundation.classify)

    List.length rows, attention, foundation

/// How far back the default branch's runs are read. Wide enough that a
/// workflow which ran this month is still in it behind a week of unrelated
/// ones; a workflow whose last run is older than the window is not judged.
let private ciWindow = 50

/// The branch is resolved per repo because `gh run list` without one returns
/// runs on any branch, which reads healthy while main is red.
let private ci (repo: string) (branch: Wire.BranchRef option) =
    match branch with
    | None -> NoBranch
    | Some branch ->
        Gh.decode<Wire.Run list>
            [ "run"
              "list"
              "-R"
              repo
              "--branch"
              branch.name
              "--limit"
              string ciWindow
              "--json"
              "workflowName,conclusion" ]
        |> Ci.ofRuns

/// The open alerts, or None where they are disabled. A 403 carrying
/// "Dependabot alerts are disabled" is that repo's setting. gh appends a
/// boilerplate hint about admin:repo_hook scope to any 403 — noise, disproved
/// by the other repos in the same run answering with data.
///
/// `gh api` returns one page — 30 alerts by default — and says nothing about
/// the rest, so every page is followed. `--slurp` is what makes the pages one
/// JSON document, an array per page; without it they arrive as arrays laid end
/// to end, which no parser reads.
let private alerts (repo: string) =
    let path = $"repos/{repo}/dependabot/alerts?state=open&per_page=100"

    Gh.decodeTolerating<Wire.Alert list list> "Dependabot alerts are disabled" [ "api"; "--paginate"; "--slurp"; path ]
    |> Option.map List.concat

let gatherRepo (me: string) (repo: Wire.Repo) =
    let fullName = $"{repo.owner.login}/{repo.name}"
    let pullRows, pullAttention = pulls fullName
    let issueCount, issueAttention, foundation = issues me fullName
    let alertRows = alerts fullName

    let alertAttention =
        alertRows
        |> Option.bind (Alerts.attention fullName pullRows)
        |> Option.map (fun item -> { item with title = clip titleWidth item.title })
        |> Option.toList

    { row =
        { repo = fullName
          pulls = List.length pullRows
          issues = issueCount
          ci = ci fullName repo.defaultBranchRef
          alerts = alertRows |> Option.map Alerts.counts |> Option.defaultValue Disabled
          pushed = day repo.pushedAt }
      attention = pullAttention @ issueAttention @ alertAttention
      foundation = foundation }

/// `gh repo list` only enumerates repos I own, so a review request in someone
/// else's or an org's repo never reaches gatherRepo. Weight 1 by definition.
let reviewRequests () =
    Gh.decode<Wire.SearchPull list>
        [ "search"
          "prs"
          "--review-requested=@me"
          "--state=open"
          "--limit"
          string Gh.limit
          "--json"
          "number,title,repository,author,updatedAt" ]
    |> Gh.guardTruncation "review requests"
    |> List.map (fun pull ->
        { kind = Review
          target = $"{pull.repository.nameWithOwner}#{pull.number}"
          who = pull.author.login
          date = day pull.updatedAt
          title = clip titleWidth pull.title })
