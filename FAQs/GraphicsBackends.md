# Graphics backends

Nez uses MonoGame 3.8.6.1 and .NET 8. All backends use `Nez.sln` and the default project files.

| Build property | Graphics API | Runtime platforms |
| --- | --- | --- |
| `DesktopGL` (default) | OpenGL | Windows, Linux, macOS |
| `DesktopVK` | Vulkan | Windows, Linux, macOS via MonoGame's Vulkan runtime |
| `WindowsDX12` | Direct3D 12 | Windows |

```powershell
dotnet build Nez.sln -p:MonoGamePlatform=DesktopVK
dotnet build Nez.sln -p:MonoGamePlatform=WindowsDX12
dotnet build Nez.sln
```

Pass the same property when restoring, building, running, or publishing your game. Alternatively, set it in a shared `Directory.Build.props` that applies to both your game and Nez. A property set only inside the game's project is not automatically propagated to project references. Do not mix a DesktopGL framework package in the game with a Native Nez build: use the matching MonoGame implementation throughout the project graph. Nez's package references supply the framework and native runtime dependencies transitively.

Restore assets, intermediate files, and outputs are separated by backend. Binaries are placed in `bin/<Configuration>/<MonoGamePlatform>/`. These are build-time choices; switching APIs inside a running game is not supported.

## Effects

Nez copies the selected backend's precompiled effects to `Content/nez/effects` during build and publish, including through a game project reference. Remove older manual effect links to that destination to avoid overwriting the selected files. Set `NezIncludeDefaultEffects=false` as a build property if you manage those files yourself. Textures under `DefaultContent/textures` still need to be linked or copied when required by an effect.

OpenGL uses `DefaultContent/MG3.8.1Effects`. Native backends use `DefaultContent/DesktopVK/effects` or `DefaultContent/WindowsDX12/effects`. MGFX binaries are specific to their backend and cannot be interchanged.

To rebuild effects after changing their source, install PowerShell 7 and restore the pinned compiler from the repository root:

```powershell
dotnet tool restore
pwsh -File DefaultContentSource/CompileEffects.ps1 -Platform DesktopVK
pwsh -File DefaultContentSource/CompileEffects.ps1 -Platform WindowsDX12
```

For OpenGL source validation without replacing the supplied binaries:

```powershell
pwsh -File DefaultContentSource/CompileEffects.ps1 -Platform DesktopGL -OutputDirectory .build/effects/DesktopGL
```

Native effects target Shader Model 6 and use the `NEZ_NATIVE` define. `NezCompat.fxh` provides texture sampling, output semantics, and the sprite vertex stage for effects that previously supplied only a pixel shader. The native pixel entry points use the full matching vertex signature, as required by D3D12. Batcher updates `_nezMatrixTransform` for these effects. Custom effects must also be compiled for the selected backend; OpenGL MGFX files cannot be used directly.

## Graphics smoke test

This test requires a graphics device and an interactive desktop. It loads all 34 effects, draws every technique into render targets, initializes the default font, checks sprite/effect pixel readback and multiple texture bindings, reads the clipboard without modifying it, and disposes graphics resources.

```powershell
dotnet build Nez.Tests/GraphicsSmoke/GraphicsSmoke.csproj -p:MonoGamePlatform=DesktopVK
dotnet Nez.Tests/GraphicsSmoke/bin/Debug/DesktopVK/GraphicsSmoke.dll

dotnet build Nez.Tests/GraphicsSmoke/GraphicsSmoke.csproj -p:MonoGamePlatform=WindowsDX12
dotnet Nez.Tests/GraphicsSmoke/bin/Debug/WindowsDX12/GraphicsSmoke.dll
```

Vulkan needs a compatible driver; Direct3D 12 requires compatible Windows hardware and drivers. Successful compilation alone does not validate rendering on a target device.
