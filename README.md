# ImGui Template

A blank, reusable Dear ImGui desktop-app template for
.NET, using the Hexa.NET.ImGui bindings with an
SDL2 window and the `SDL_Renderer` backend. Clone it, rename it, and start building your UI —
the window, render loop, docking, styling and window-geometry persistence are already wired up.

## What you get

- An SDL2 window + Dear ImGui context with **docking** enabled.
- A full-window **dockspace** with a menu bar, so panels dock anywhere (or float).
- Panels **docked by default**, filling the window: the app reads as one native window rather
  than a small ImGui window floating inside the OS window.
- A compact **dark theme** with rounded windows/frames (`App.ApplyGlobalStyle`).
- An **example panel** with a few widgets, plus a toggle for the built-in Dear ImGui demo
  window — the best live reference for everything the library can do.
- **Window size/position** persisted to `%LOCALAPPDATA%/ImGuiTemplate/settings.json`.

## Requirements

- [.NET 8 SDK](https://dotnet.microsoft.com/download) (or newer)
- Windows (`win-x64`) — the project targets the SDL2 native libraries for that RID.

## Run

```bash
dotnet run --project ImGuiTemplate/ImGuiTemplate.csproj
```

or, from the repo root, `run.cmd`.

## Build a self-contained release

```powershell
./build-release.ps1
```

This publishes a single-file, self-contained `win-x64` build and zips it under
`artifacts/release/`.

## Where to start editing

| File | Purpose |
| --- | --- |
| `ImGuiTemplate/App.cs` | Your UI. `Render(ref bool running)` runs every frame; replace the example panel with your own. New panels dock themselves by calling `ImGui.SetNextWindowDockID(dockId, ImGuiCond.FirstUseEver)` before `Begin` — see `DrawExamplePanel`. `ApplyGlobalStyle()` is the one place to reskin the whole app. |
| `ImGuiTemplate/Program.cs` | The host: SDL2 window, ImGui context, the frame loop, cleanup. Rarely needs changing. |
| `ImGuiTemplate/Settings.cs` | Persisted state (JSON). Add fields here to save/restore them across runs. |

## Renaming

The assembly, namespace and folder are all `ImGuiTemplate`. To rename, change `AssemblyName`
and `RootNamespace` in the `.csproj`, the `namespace` in the `.cs` files, `App.Title`, and the
project/folder names (and the paths in `ImGuiTemplate.slnx`, `run.cmd`, and `build-release.ps1`).
