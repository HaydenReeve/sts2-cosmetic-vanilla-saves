# Leak guard

These hooks block commits and pushes that contain personal or machine-specific data. `pre-commit` scans the staged diff. `pre-push` scans every commit the push sends, including its message, so commits made with `git commit --no-verify` are still caught at push.

Each finding prints only its rule and location. A `credential` finding names the staged changes or the pushed ref. To find its file and line, rerun the scan with `--verbose`: `gitleaks git --pre-commit --staged --verbose` for a commit, or `gitleaks git --verbose --log-opts="<remote>/<branch>..HEAD"` for a push.

| Rule | Blocks |
| --- | --- |
| `profile-path` | User profile paths on Windows, macOS, and Linux |
| `drive-path` | Any drive-rooted path |
| `email` | Email addresses, except `noreply` addresses and the GitHub support address that Dependabot signs with |
| `identity` | The current username, computer name, git `user.name` and each word of three or more characters in it, and `user.email`, in any case |
| `denylist` | Terms from your private denylist file, in any case |
| `credential` | Secrets, through [gitleaks](https://github.com/gitleaks/gitleaks) |

## Setup

The guard needs PowerShell 7 (`pwsh`), Git 2.41 or later, and `gitleaks` on `PATH`. While `gitleaks` or the denylist is missing, it blocks every commit and push.

Run these once in each clone.

```sh
git config core.hooksPath .githooks
git config --local leakguard.denylist <path>
```

The denylist file holds one term per line. The guard skips blank lines and lines starting with `#`.

Optionally, point `leakguard.allowlist` at a file of exact strings, such as your public handle, in the denylist's file format.

```sh
git config --local leakguard.allowlist <path>
```

The guard removes each allowed string (case-sensitive) from a line before the `identity` and `denylist` rules test it, so the same term elsewhere still blocks. The other rules still test the allowed string.

A configured allowlist file that is missing blocks every commit and push.
