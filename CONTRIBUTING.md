# Contributing

Thanks for helping! Issues and pull requests are welcome in English or Portuguese.

## Reporting a bug

Please include:

- the output of `HDL.exe --list-displays | more`;
- the lines of `%LOCALAPPDATA%\HydraDisplayLauncher\hdl.log` for the boot that went wrong (set `"logLevel": "debug"` in `config.json` for more detail);
- HDL, Hydra and Windows versions.

## Development

```bash
dotnet build -c Release
dotnet test
```

- Target stays **.NET Framework 4.8** with **no runtime NuGet packages**: the point is a single small exe.
- Keep Windows calls behind the existing seams (`IDisplaySource`, `IClock`, `IRegistry`) when the logic around them needs tests.
- Every user-facing text goes into `src/HDL/Core/Strings.cs` in both languages.
- Changes to detection, launching or focus must be tried on real hardware; [docs/TESTING.md](docs/TESTING.md) lists the scenarios.
- Small, focused pull requests are easier to review.

## Releasing

1. Update `CHANGELOG.md` and `<Version>` in `src/HDL/HDL.csproj`.
2. Tag and push: `git tag v1.2.3 && git push origin v1.2.3`.
3. The workflow builds, tests and publishes the release with the zip and its SHA-256.
