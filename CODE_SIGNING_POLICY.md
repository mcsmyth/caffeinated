# Code Signing Policy

Free code signing provided by [SignPath.io](https://signpath.io/), certificate by [SignPath Foundation](https://signpath.org/).

## Scope

This policy applies to official Windows release binaries (`Caffeinated.exe` and `CaffeinatedSetup.exe`) built exclusively from this repository via GitHub Actions on GitHub-hosted runners ([`.github/workflows/build-installer.yml`](.github/workflows/build-installer.yml)).

## Team Roles

* **Authors / Committers**: Repository maintainers (`@mcsmyth`) who author and maintain the source code and build scripts.
* **Reviewers**: Repository maintainers (`@mcsmyth`) who review pull requests and changes prior to release.
* **Approvers**: Repository maintainers (`@mcsmyth`) who manually review and approve signing requests in SignPath.io before release artifacts are signed.

## Privacy Policy

This program will not transfer any information to other networked systems unless specifically requested by the user or the person installing or operating it.

Caffeinated operates entirely offline on the local Windows machine, storing only user preferences in `%APPDATA%\Caffeinated\settings.json` and optionally registering itself under `HKCU\Software\Microsoft\Windows\CurrentVersion\Run`.
