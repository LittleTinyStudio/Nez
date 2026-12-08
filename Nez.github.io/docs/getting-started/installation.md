---
id: installation
title: Installation
---

### Install as a submodule:

- create a [`Monogame Cross Platform Desktop Project`](https://docs.monogame.net/articles/getting_started/2_creating_a_new_project_netcore.html)
- clone or download the Nez repository: `git clone https://github.com/prime31/Nez.git`
- add the `Nez.Portable/Nez.csproj` project to your solution and add a reference to it in your main project
- make your main Game class (`Game1.cs` in a default project) subclass `Nez.Core`

#### Linking default content
Nez automatically copies the selected backend's built-in effects to Content/nez/effects during build and publish. Remove older manual effect links. Auxiliary textures still need to be copied from DefaultContent/textures when needed.

Build Vulkan with `dotnet build Nez.sln -p:MonoGamePlatform=DesktopVK` or Direct3D 12 with `dotnet build Nez.sln -p:MonoGamePlatform=WindowsDX12`. Pass the same property when building or publishing your game. See [graphics backends](https://github.com/prime31/Nez/blob/master/FAQs/GraphicsBackends.md) for details.

Note: if you get compile errors referencing a missing `project.assets.json` file run `msbuild Nez.sln /t:restore` in the root Nez folder to restore them.

Requires .NET 8 SDK or newer and MonoGame DesktopGL 3.8.6.1. Build with `dotnet build Nez.sln`.

### Install through NuGet:

The published Nez NuGet packages are deprecated. Reference the Nez source projects instead; their MonoGame dependencies are restored from NuGet.

---

Nez includes OpenGL, Vulkan, and Direct3D 12 effects. Use matching framework packages and effect binaries for the selected backend.

If you are developing a mobile application you will need to enable touch input by calling `Input.Touch.EnableTouchSupport()`.
