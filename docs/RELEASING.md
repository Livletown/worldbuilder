# Making a release

1. Choose the new version number, e.g. `0.1.0`, and write it in
   `Directory.Build.props` (`<Version>`), then run
   `dotnet restore --force-evaluate` (the package lock files record the
   version too, and GitHub refuses lock files that are out of date). Commit.
2. Create and push a tag with the same number and a `v` in front:
   `git tag v0.1.0` then `git push origin v0.1.0`.
3. GitHub Actions ("Release" workflow) runs all tests, builds the Windows
   installer, the Windows zip and the two macOS apps, and publishes them on
   the Releases page. It refuses to publish if the tag and `<Version>` differ.

To get test builds without publishing: GitHub > Actions > Release > **Run
workflow**. The files appear at the bottom of the run's page under "Artifacts".
