# Code signing policy

## Windows Preview 5

The [Windows release](https://github.com/AhmetYTK/che-winter-desktop/releases/tag/v0.11.0-preview.5) includes a detached Sigstore signature. It authenticates the EXE bytes signed by this repository's release workflow. It does not establish who compiled the EXE. The EXE has no embedded Authenticode signature, so Windows can still show an unknown publisher warning. Keep Windows security protections enabled.

## Verify a download

Save the EXE and its matching `.sigstore.json` file in one directory. Install [Cosign 3](https://docs.sigstore.dev/cosign/system_config/installation/) and run this command in that directory before opening the EXE.

```powershell
cosign verify-blob --bundle che-Winter-Windows.exe.sigstore.json --certificate-identity "https://github.com/AhmetYTK/che-winter-desktop/.github/workflows/sign-release.yml@refs/heads/main" --certificate-oidc-issuer "https://token.actions.githubusercontent.com" che-Winter-Windows.exe
```

If verification fails, do not run the file. The signature is separate from the SHA-256 checksum. The portable preview does not install updates automatically.

## Responsibilities

[AhmetYTK](https://github.com/AhmetYTK) owns the repository, reviews contributions and approves Windows releases. The maintainer selects a successful Windows validation run and a draft release. The [signing workflow](.github/workflows/sign-release.yml) requires a push to main in this repository and checks that the build, tag and signing run all point to the same commit. It downloads the preview from that run, signs with a short-lived GitHub Actions identity, verifies the signature and uploads the EXE, checksum and bundle to the draft without overwriting assets. Review the checksum against the validation log before publication.

[Privacy policy](PRIVACY.md#english)
