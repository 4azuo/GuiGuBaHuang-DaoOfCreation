# Known issues

Open issues of Dao of Creation. Fixed issues are removed from this file (their history is in git).

Status: `Open` (to check) · `Confirmed` · `Fixed` · `Won't fix`. Severity: High = wrong behaviour players will see, Medium = feature partly broken, Low = robustness / cosmetic.
`Test` = unit test reproducing the issue (`tests/UnitTests/KnownIssues.cs`, run with `GuiGuBaHuang-ModLib\scripts\run-unittests.ps1 -IncludeKnownIssues`); when an issue is fixed, move its test to the normal tests, remove it from the allow-lists in `KnownIssues` and remove the row here. Ids start at DOC-001.

| Id | Severity | Status | Where | Issue | Suggested fix | Test |
|---|---|---|---|---|---|---|

## Limitations (not bugs)

* Types using Il2Cpp game types (enums such as `GameLevelType`, `MartialType`) cannot be loaded outside the game
  (`TypeLoadException: Method in an Enum`): the scenario definitions (`Create()`) and the unit tests must not touch them;
  configs with such types are validated by structure in the unit tests and by the in-game autotest.
* ModLib / Taoist issues: [Taoist docs/Known-Issues.md](https://github.com/4azuo/GuiGuBaHuang-Taoist/blob/main/docs/Known-Issues.md).
