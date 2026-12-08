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
If you intend to use any of the built in Effects or PostProcessors you should also copy or link the `DefaultContent/MG3.8.1Effects` folder into your projects `Content/nez/effects` folder and the `DefaultContent/textures` folder into `Content/nez/textures`. Be sure to set the Build Action to Content and enable the "Copy to output directory" property so they get copied into your compiled game. See the Nez.Samples csproj for an example on how to do this.

In dotnet core, you can link content files by adding the following into your project.csproj.
```xml
<ItemGroup>
    <Content Include="..\Nez\DefaultContent\MG3.8.1Effects\**">
        <Link>Content\nez\effects\%(RecursiveDir)%(Filename)%(Extension)</Link>
        <CopyToOutputDirectory>PreserveNewest</CopyToOutputDirectory>
    </Content>
    <Content Include="..\Nez\DefaultContent\textures\**">
        <Link>Content\nez\textures\%(RecursiveDir)%(Filename)%(Extension)</Link>
        <CopyToOutputDirectory>PreserveNewest</CopyToOutputDirectory>
    </Content>
    <Content Include="..\Nez\DefaultContent\NezDefaultBMFont.xnb">
        <Link>Content\nez\NezDefaultBMFont.xnb</Link>
        <CopyToOutputDirectory>PreserveNewest</CopyToOutputDirectory>
    </Content>
</ItemGroup>
```

Note: if you get compile errors referencing a missing `project.assets.json` file run `msbuild Nez.sln /t:restore` in the root Nez folder to restore them.

Requires .NET 8 SDK or newer and MonoGame DesktopGL 3.8.6.1. Build with `dotnet build Nez.sln`.

### Install through NuGet:

The published Nez NuGet packages are deprecated. Reference the Nez source projects instead; their MonoGame dependencies are restored from NuGet.

---

All Nez shaders are compiled for OpenGL so be sure to use the DesktopGL template, not DirectX! Nez only supports OpenGL out of the box to keep things compatible across Android/iOS/Mac/Linux/Windows.

If you are developing a mobile application you will need to enable touch input by calling `Input.Touch.EnableTouchSupport()`.
