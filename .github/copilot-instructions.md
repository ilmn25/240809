# Project instructions

Unity 2022.3 project; gameplay code lives in `Assets/Script`.

- Never build or compile: no `dotnet build`, `msbuild`, `csc`, `Unity.exe -batchmode`, no
  `FrameworkPathOverride`, no retargeting the generated `.csproj`s, no polling `Editor.log`.
- Instead, **tell the user to recompile** and stop. They report any `error CS` output.
- No build, lint, or test tooling here.
- Research protocol (see `.github/skills/cheap-research/SKILL.md` and `.github/CODEBASE_MAP.md`):
  read the map first, then grep/symbol-search and view narrow ranges. Read base classes instead of
  many subclasses. Read whole files only when >70% is needed. Update the map when a durable flow,
  ownership, pitfall, or term is learned; prune stale lines.
 