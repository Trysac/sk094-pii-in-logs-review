# Stack

## Used

| Tool | Why |
|---|---|
| .NET 10 (`net10.0`) | Target framework of the library and the test project. |
| C# with nullable reference types | Enabled in the library; public members are documented with XML comments. |
| Base class library only | The library references no NuGet packages at run time; the scanner uses `System.Text.RegularExpressions` and `System.Text.Json`. |
| xUnit 2.9.3 | Example-based tests in `tests/`. |
| FsCheck.Xunit 3.6.0 | Property-based tests of `Text.Normalize`. |
| coverlet.collector 10.1.0 | Coverage collection for the test project. |
| Microsoft.NET.Test.Sdk 18.11.1 | Test host for the test project. |
| NuGet lock files | `packages.lock.json` per project pins the resolved versions. |

## Discarded

| Tool | Why not |
|---|---|
| Roslyn analyzers | The scanner works on text with regular expressions and does not need a compiler model; the library has no Roslyn dependency. |
| Serilog, NLog or Microsoft.Extensions.Logging packages | The scanner recognizes logging calls by name; it does not reference any logging framework. |
| Running the analysed code | Findings come from static text only; the scanner never executes the code it reads. |