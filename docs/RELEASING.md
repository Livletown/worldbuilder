# Making a release

1. Choose the new version number, e.g. `0.1.0`, and write it in
   `Directory.Build.props` (`<Version>`), then run
   `dotnet restore --force-evaluate` (the package lock files record the
   version too, and GitHub refuses lock files that are out of date). Write what
   it changes at the top of `docs/wiki/8-app/whats-new.md` (a test fails
   otherwise). Commit.
2. Create and push a tag with the same number and a `v` in front:
   `git tag v0.1.0` then `git push origin v0.1.0`.
3. GitHub Actions ("Release" workflow) runs all tests, builds the Windows
   installer, the light installer for updates and the Windows zip, and publishes them on the Releases page. It
   refuses to publish if the tag and `<Version>` differ. A Mac app is made only
   for the versions named in `release.yml`: see [mac-later.md](mac-later.md). Its
   files come later on the page, when GitHub has a free Mac. If the job `macos` is
   cancelled after 15 minutes, no Mac was free: run the failed jobs again.
   If it fails for another reason, correct the fault and publish a new version, named
   in `release.yml` too.

The installed apps announce a version by themselves (since 0.96.0), as soon as its
files are on the Releases page. **To take back a faulty version**, delete its
release or mark it "pre-release": it is not announced any more. People who already
have it need a new version with a higher number; the app never goes back.
What is new comes from that wiki page: the ten newest versions are copied on the
release page, and the app shows those of the ten that the person does not have yet.
Do not rename the files of a release: the app looks for their exact names.

To get test builds without publishing: GitHub > Actions > Release > **Run
workflow**. The files appear at the bottom of the run's page under "Artifacts".
