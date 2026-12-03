# Testing

## Running

```sh
dotnet test tests/Library.Tests.csproj
```

## Policy

- Tests exercise the public API and assert returned values, thrown exceptions (`Assert.Throws`) and their messages.
- Property tests (FsCheck `[Property]`) check idempotence and the absence of surrounding whitespace in `Text.Normalize`.
- Every rule has at least one positive and one negative case in the unit tests and in the end-to-end tests.
- Tests are deterministic: they use temporary directories and do not depend on the network, the wall clock or test order.
- Samples inside tests and fixtures are inert data and are never executed.

## Test files

- `tests/ScannerTests.cs`: rule level tests of `Scanner.ScanSource` for SK094-R01 to SK094-R06, multi-line and CRLF statements, `Describe` and `RuleIds`, size limits, sorting and the exception constructors.
- `tests/CliTests.cs`: end-to-end tests of `Cli.Run` with temporary directories: positive and negative cases per rule, the rule that the detected value is never printed, byte-identical output across runs, skipped build folders, usage errors (exit 2), missing paths and oversized files, and report escaping.
- `tests/FixtureTests.cs`: copies `tests/fixtures` to a temporary folder, runs each rule's `positive.cs.txt` and `negative.cs.txt` through the CLI, runs the lite `scan.sh` for R01 and R03 when `sh` is available, and checks masking, null-conditional calls and block comments.
- `tests/TextTests.cs`: examples for `Text.Normalize` and `BlankInputException`.
- `tests/TextPropertiesTests.cs`: FsCheck properties of `Text.Normalize`.
- `tests/DocsTests.cs`: checks that the README has the required sections and length and that the usage and rules documents exist.

## Fixtures

`tests/fixtures/SK094-R01` to `tests/fixtures/SK094-R06` each hold a `positive.cs.txt` and a `negative.cs.txt`. The `.txt` suffix keeps them out of the test project compilation; the tests copy them and restore the `.cs` name in a temporary folder.

## Layout

Tests live in `tests/` in the namespace `Trysac.PiiInLogsReview.Tests`, one `*Tests.cs` class per area. Fixtures are copied next to the test assembly and read from `AppContext.BaseDirectory`.