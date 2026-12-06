# How AI built UPDRAFT — workflow story

*Bonus prize entry (Best AI-Powered Workflow Story). Fill this in as you work through
[JUNIE_TASKS.md](JUNIE_TASKS.md): write each entry right after the session, while you still remember the details.*

## The setup

- Solo developer, ~6 weeks, Unity 6 + ASP.NET Core + vanilla web.
- IDE: **JetBrains Rider**: reviewing changes, fixing errors, writing code by hand, terminal for builds and tests.
- Agent: **Junie** inside Rider for scoped tasks (relay tests, CI + Qodana, Docker/Render deploy, booth report).
- Outside JetBrains: most of the code was written with **Claude Code**; Rider is where it was reviewed, fixed and run.

## How I work with an agent

*(3–5 bullets: how you write a task, what you let the agent decide, what you always review yourself, how
`.junie/guidelines.md` keeps it on the project's rules.)*

## Sessions

Copy this block per card.

### Card N · <title> — <Junie / Air>

| | |
|---|---|
| **Asked** | the prompt, or one line summarising it |
| **Agent's plan** | what it proposed before editing; what you changed in the plan |
| **What it built** | files, tests, commits (`git log --oneline` range) |
| **What I fixed** | where it was wrong or over-built, and how you caught it |
| **Time** | your estimate by hand vs. actual time with the agent |
| **Recording** | link or file name |

## What worked, what didn't

*(The honest part judges remember: where the agent saved hours, where it needed a tight leash, what you'd do
differently.)*

## Numbers

| | |
|---|---|
| Agent sessions | |
| Commits by agent sessions | |
| Tests added by agents | |
| Time saved (estimate) | |
