# Nez Samples

Ported from [prime31/Nez-Samples](https://github.com/prime31/Nez-Samples) to this repository's Nez projects, .NET 8, and MonoGame 3.8.6.1. The sample source and assets are copied into this project; the original checkout is not required to build or run it.

## Run

From the repository root:

```powershell
dotnet run --project Nez.Samples/Nez.Samples.csproj
```

Or select `Nez.Samples` as the startup project in `Nez.sln`. The initial scene has a selector on the right for all 18 samples. Choose **UI Showcase** to edit a profile using text input, a dropdown, a slider, a checkbox, a scrollable list, and a confirmation dialog. Press the backtick key for the debug console. The `toggle-imgui` command toggles the ImGui inspector on scenes that support it.

The sample references the default Nez, Farseer, and ImGui projects. Framework packages and backend-specific effects are inherited from Nez; the project copies its own content and Nez's auxiliary textures during build and publish. It does not use the old MG37/MG38/FNA projects or bundled native libraries.

## Vulkan / Direct3D 12

```powershell
dotnet build Nez.Samples/Nez.Samples.csproj -p:MonoGamePlatform=DesktopVK
dotnet Nez.Samples/bin/Debug/DesktopVK/Nez.Samples.dll

dotnet build Nez.Samples/Nez.Samples.csproj -p:MonoGamePlatform=WindowsDX12
dotnet Nez.Samples/bin/Debug/WindowsDX12/Nez.Samples.dll
```

See [graphics backends](../FAQs/GraphicsBackends.md) for runtime requirements. The SVG-to-Farseer demo retains the original System.Drawing-based SVG path builder; platforms other than Windows may require additional support for System.Drawing.

## Scene smoke test

Add `--smoke-test` when starting the compiled application to cycle through all 18 scenes, render each for 12 frames, and exit. This needs a graphics device and an interactive desktop.

```powershell
dotnet Nez.Samples/bin/Debug/DesktopGL/Nez.Samples.dll --smoke-test
```

This checks loading, updating, drawing, and scene cleanup. It does not exercise every interactive control or prove that all visuals are correct.

## Publish with Content.pak

```powershell
dotnet publish Nez.Samples/Nez.Samples.csproj -c Release -p:NezPackContent=true -o .build/publish-pak
dotnet .build/publish-pak/Nez.Samples.dll --smoke-test
```

The publish step packs the files scheduled for publishing under `Content/` into `Content.pak` beside the application. PAK v2 compresses assets in independent 128 KiB LZ4 blocks and stores data verbatim when compression saves insufficient space. The loader can seek within an asset and decode only the blocks it reads. Uncompressed assets stream directly from the PAK.

The executable, dependencies, and files outside `Content/` are published as usual. Use the same `MonoGamePlatform` option as for regular builds.

Nez loads assets on demand from the PAK, with loose files as a fallback. Use `Scene.Content` or `Core.Content` for Nez loaders, and `ContentFiles.OpenStream` or `ContentFiles.GetFiles` for custom asset loading. If a library needs a physical path for an asset, declare that asset's publish-relative path in your game project:

```xml
<ItemGroup>
  <NezPakLooseFile Include="Content/Music/theme.ogg" />
</ItemGroup>
```

## Attribution and asset notice

Source code retains the original MIT license in [LICENSE](LICENSE).

The original project's asset notice is reproduced below. Copying these assets into this sample does not change their licensing:

> Unless otherwise noted, the assets in the Nez Samples repo project are not MIT licensed. They should not be used in any project. Most are of unknown copyright/origin so assume they are all off limits and use them only for your own personal amusement.
