# ReactiveGit.Library

Runs git commands and exposes the results as `IObservable<T>` sequences.

The library starts the git command line as a child process. It works on Linux, macOS and Windows wherever git is installed.

## Packages

| Package | Contents |
| --- | --- |
| `ReactiveGITLibrary.Core` | Models (`GitBranch`, `GitCommit`, `GitTag`, `GitRefLog`), manager interfaces and Rx helpers. |
| `ReactiveGITLibrary.GitProcess` | Managers that run git: branches, commits, tags, reflog, rebase, squash, reset and checkout. |

Both packages target .NET 10 and .NET 11 and support Native AOT.

## Usage

```csharp
using System.Reactive.Linq;
using System.Reactive.Threading.Tasks;
using ReactiveGit.Library.Core.Model;
using ReactiveGit.Library.GitProcess.Managers;

using var git = new GitProcessManager("/path/to/repository");
using var branches = new BranchManager(git);

var current = await branches.CurrentBranch.FirstAsync().ToTask();
var commits = await branches.GetCommitsForBranch(current, 0, 50, GitLogOptions.None).ToList().ToTask();
```

Each sequence is cold. Git runs when you subscribe, and disposing the subscription kills the git process. Commands for one repository run one at a time so they do not compete for git's index lock.

A command that exits with a non-zero code fails its sequence with a `GitProcessException`. The exception carries the command, its output and the exit code.

`GitProcessManager` finds git on `PATH`. On Windows it also checks the standard Git for Windows install folders. To use a particular git, pass its path to the constructor.

## Building

```bash
cd src
dotnet build ReactiveGit.Library.slnx
dotnet test --project tests/ReactiveGit.Library.Tests/ReactiveGit.Library.Tests.csproj
```

The tests create temporary git repositories, so git must be installed.

## License

MIT. See [LICENSE](LICENSE).
