# Contributing to uContract.NET

## Setup

Requires the .NET SDK 10 that `global.json` names (a later patch of its band is accepted), plus an 8.0 runtime, which the `net8.0` tests run on. The library builds for `net8.0` and `net10.0`; `dotnet test` runs both.

```bash
git clone https://github.com/cwouyang/uContract.NET.git
cd uContract.NET
dotnet test
dotnet test -c Release
```

## Development Setup

Rider configuration (one-time, per-developer):

1. Install the CSharpier plugin from the Rider marketplace; restart Rider.
2. Settings -> Tools -> CSharpier: enable "Run on save" and "Reformat code on save". Pin the plugin version to match the CLI version in `.config/dotnet-tools.json` (currently `1.3.0`).
3. Settings -> Keymap: rebind `Ctrl+Alt+L` (Reformat Code) to the CSharpier Format action so the IDE shortcut matches CI.
4. Settings -> Editor -> Code Cleanup: create a `uContract-safe` profile containing only "CSharpier Format". Do not run Full Cleanup on this codebase.
5. Settings -> Editor -> Code Style -> C#: enable "Load from EditorConfig" so `.editorconfig` governs per-project style. `tests/.editorconfig` lowers the auto-property preference to `silent`, because the reflection-test fixtures use hand-written fields on purpose.
6. Run once per clone:

   ```bash
   git config blame.ignoreRevsFile .git-blame-ignore-revs
   ```

To verify, introduce a whitespace error in any `.cs` file and trigger Rider Reformat. The result must be byte-identical to `dotnet csharpier format` output; if it differs, re-check the plugin version pin and the CSharpier-only cleanup profile.

## Code Quality Tools

### Daily Verification

Run before every commit:

```bash
dotnet tool restore
dotnet csharpier check .
dotnet build -p:ContinuousIntegrationBuild=true
dotnet test --no-build --verbosity normal
dotnet build -c Release -p:ContinuousIntegrationBuild=true
dotnet test -c Release --no-build --verbosity normal
```

### Reproducing CI Locally

The GitHub Actions workflow runs the same steps in this order:

```bash
dotnet tool restore
dotnet csharpier check .
dotnet restore
dotnet build -p:ContinuousIntegrationBuild=true --no-restore
dotnet test --no-build --verbosity normal
dotnet build -c Release -p:ContinuousIntegrationBuild=true --no-restore
dotnet test -c Release --no-build --verbosity normal
```

These seven cover everything CI runs except the Native AOT smoke test, which CI publishes and runs on Linux (`tests/uContract.AotSmoke`); reproducing it needs the platform's native toolchain. The smoke project has two target frameworks, so `dotnet run` and `dotnet publish` need `-f <tfm>` (`net8.0` or `net10.0`). An ordinary `dotnet run -f <tfm>` of that project must be given `--report` (or `-p:PublishAot=false`): a project with `PublishAot` reports no dynamic-code support even under the JIT, so it would otherwise assert.

On a win-x64 machine without a Visual Studio Developer prompt, Native AOT works from Git Bash when the shell can find the linker and the Windows SDK libraries. Put this prefix in the same command as `dotnet publish`; it changes only that shell process, and the Windows Kits version must be one that is installed:

```bash
export PATH="/c/Program Files (x86)/Microsoft Visual Studio/Installer:$PATH"; export LIB='C:\Program Files (x86)\Windows Kits\10\Lib\10.0.22621.0\um\x64;C:\Program Files (x86)\Windows Kits\10\Lib\10.0.22621.0\ucrt\x64'; dotnet publish tests/uContract.AotSmoke/uContract.AotSmoke.csproj -c Release -f net10.0 -r win-x64 -warnaserror -o <output dir>
```

Then run `<output dir>/uContract.AotSmoke.exe --assert`, and again with `DBC_POST=off`. Use one output folder per target. On `net10.0` the smoke check 89 is a known failure (#85); the run reports it as XFAIL.

### NuGet Advisories

A restore that fails with NU1901-NU1904 reports an advisory on a package that the build uses. Do not hide it with `WarningsNotAsErrors`, which stops the restore failing on every advisory of that code, for every package.

**The 8.0 Native AOT pack.** SDK 10 maps the `net8.0` Native AOT build to the 8.0 ILCompiler pack, which can carry an advisory that a newer SDK alone may not remove. If it fails the restore, add one `NuGetAuditSuppress` item per advisory, in `tests/uContract.AotSmoke/uContract.AotSmoke.csproj` only, as issue #82 describes. Copy the URL exactly as the message prints it, and name the advisory in a comment:

```xml
<ItemGroup>
  <!-- GHSA-xxxx-xxxx-xxxx: suppressed while the net8.0 target ships (issue #82). -->
  <NuGetAuditSuppress Include="https://github.com/advisories/GHSA-xxxx-xxxx-xxxx" />
</ItemGroup>
```

Remove the items when the `net8.0` target is dropped, or when a patched 8.0 pack exists.

**A transitive package.** First update the test-only dependency that brings it in. If no fixed version exists, add a `NuGetAuditSuppress` item for the advisory, with a comment, and open an issue to remove it.

### Upgrading CSharpier

Land each step as its own commit so the formatting-only commit can be added to `.git-blame-ignore-revs` cleanly:

1. Bump the version in `.config/dotnet-tools.json`.
   Commit: `chore(build): bump CSharpier to <new-version>`
2. `dotnet tool restore && dotnet csharpier format .`
   Commit: `style: apply CSharpier <new-version> reformat`
3. Append the SHA of the reformat commit to `.git-blame-ignore-revs`.
   Commit: `chore: add CSharpier <new-version> reformat to blame-ignore list`

### Upgrading Roslynator.Analyzers

1. Bump the `Version` attribute on the `Roslynator.Analyzers` `PackageReference` in `Directory.Build.props`.
   Commit: `chore(build): bump Roslynator.Analyzers to <new-version>`
2. Address any new diagnostics, one logical fix group per commit.
   Commit: `refactor: fix RCSxxxx <description>`

## Pull Requests

- One concern per PR -- do not mix refactoring with behavioral changes
- Tests are required for all changes
- For API changes, open an issue first

## Releasing

1. Update `<Version>`, `<AssemblyVersion>` and `<FileVersion>` in `src/uContract/uContract.csproj`
2. Promote the public API baseline (per [ADR-0019](docs/adr/0019-public-api-baseline-tracking.md)):
   - Move every entry from `src/uContract/PublicAPI.Unshipped.txt` to `src/uContract/PublicAPI.Shipped.txt`
   - Keep the `#nullable enable` header in both files; Unshipped retains only the header after promotion
   - This makes `PublicAPI.Shipped.txt` the canonical record of the APIs committed at `v{version}`
3. Update `CHANGELOG.md` -- move Unreleased items under the new version heading, add a new empty `## [Unreleased]` section, and update the link references at the bottom
4. Commit on a branch `chore/release-{version}` created from the current `master`: `chore: Prepare release {version}` (version bump, baseline promotion, and CHANGELOG in a single commit)
5. Open a pull request to `master` (it is protected; nothing is pushed to it directly) and merge it when all checks are green
6. When the `Build and Test` run on `master` for the merge has passed, tag that commit `v{version}` (annotated) and push the tag
7. On GitHub, create a Release from the tag `v{version}`
8. The publish workflow runs automatically:
   - Validates tag matches csproj version
   - Runs tests and packs the NuGet package
   - Waits for manual approval (check the Actions tab)
9. Approve the deployment in the Actions tab
10. Package is published to NuGet.org and attached to the GitHub Release

The full procedure, with the package checks to run before the pull request, is in [docs/RELEASE_CHECKLIST.md](docs/RELEASE_CHECKLIST.md).

### One-Time Setup

Before the first release, configure the GitHub Environment:

1. GitHub repo > Settings > Environments > create `nuget`
2. Enable "Required reviewers" > add yourself
3. Add `NUGET_API_KEY` as an environment secret (generate at https://www.nuget.org/account/apikeys)
