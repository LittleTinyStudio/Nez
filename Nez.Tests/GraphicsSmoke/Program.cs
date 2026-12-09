using System;
using System.IO;
using System.Linq;
using System.Reflection;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Nez;
using Nez.BitmapFonts;

using var game = new GraphicsSmokeGame();
game.Run();

sealed class GraphicsSmokeGame : Core
{
    public GraphicsSmokeGame() : base(64, 64, false) { }

    protected override void Initialize()
    {
        base.Initialize(); // Exercises the embedded font and backend-specific stock SpriteEffect.
        var platform = Assembly.GetExecutingAssembly().GetCustomAttributes<AssemblyMetadataAttribute>()
            .Single(attribute => attribute.Key == "MonoGamePlatform").Value;
        Core.Content.Load<BitmapFont>("SmokeTestFont");
        var files = ContentFiles.GetFiles("Content/nez/effects", "*.mgfxo", recursive: true);
        if (files.Length != 34)
            throw new Exception($"Expected 34 effects, found {files.Length}");
        foreach (var file in files)
        {
            using var effect = new Effect(Core.GraphicsDevice, EffectResource.GetFileResourceBytes(file));
        }

        using var texture = new Texture2D(Core.GraphicsDevice, 1, 1);
        texture.SetData(new[] { Color.Red });
        using var target = new RenderTarget2D(Core.GraphicsDevice, 8, 8);
        using var secondTarget = new RenderTarget2D(Core.GraphicsDevice, 8, 8);
        ValidateTechniques(files, texture, target, secondTarget);
        using var invert = new InvertEffect();
        CheckDraw(texture, target, null, Color.Red);
        CheckDraw(texture, target, invert, Color.Cyan);
        using var secondTexture = new Texture2D(Core.GraphicsDevice, 1, 1);
        secondTexture.SetData(new[] { Color.Cyan });
        using var multiply = new Effect(Core.GraphicsDevice, EffectResource.GetFileResourceBytes("Content/nez/effects/MultiTexture.mgfxo"));
        multiply.Parameters["_secondTexture"].SetValue(secondTexture);
        CheckDraw(texture, target, multiply, Color.Black);
        using var spriteLight = new Effect(Core.GraphicsDevice,
            EffectResource.GetFileResourceBytes("Content/nez/effects/SpriteLightMultiply.mgfxo"));
        texture.SetData(new[] { new Color(128, 0, 0, 128) });
        secondTexture.SetData(new[] { new Color(255, 0, 0, 255) });
        spriteLight.Parameters["_lightTexture"].SetValue(secondTexture);
        spriteLight.Parameters["_multiplicativeFactor"].SetValue(0.5f);
        CheckDraw(texture, target, spriteLight, new Color(64, 0, 0, 128));
        CheckTransitions(texture, secondTexture, target);
        Clipboard.GetContents(); // Native backends must also resolve the clipboard library.
        Graphics.Instance.Unload();
        Console.WriteLine($"PASS {platform}: 34 effects, embedded and external XNB fonts, sprite and effect readback, multiple textures, disposal");
        Core.Exit();
    }

    static void ValidateTechniques(string[] files, Texture2D texture, RenderTarget2D target, RenderTarget2D secondTarget)
    {
        foreach (var file in files)
        {
            using var effect = new Effect(Core.GraphicsDevice, EffectResource.GetFileResourceBytes(file));
            foreach (var parameter in effect.Parameters)
            {
                if (parameter.ParameterType == EffectParameterType.Texture2D ||
                    parameter.ParameterType == EffectParameterType.Texture)
                    parameter.SetValue(texture);
            }
            foreach (var technique in effect.Techniques)
            {
                effect.CurrentTechnique = technique;
                Core.GraphicsDevice.SetRenderTargets(target, secondTarget);
                Console.WriteLine($"Draw {Path.GetFileName(file)} / {technique.Name}");
                var batcher = Graphics.Instance.Batcher;
                batcher.Begin(BlendState.Opaque, SamplerState.PointClamp, DepthStencilState.None,
                    RasterizerState.CullNone, effect, Matrix.Identity);
                batcher.Draw(texture, new Rectangle(0, 0, 8, 8), Color.White);
                batcher.End();
                Core.GraphicsDevice.SetRenderTarget(null);
            }
        }
    }

    static void CheckTransitions(Texture2D scene, Texture2D mask, RenderTarget2D target)
    {
        scene.SetData(new[] { Color.Red });
        mask.SetData(new[] { Color.White });

        using var wind = LoadTransition("Wind");
        wind.Parameters["_windSegments"].SetValue(100f);
        wind.Parameters["_size"].SetValue(0f);
        wind.Parameters["_progress"].SetValue(0f);
        CheckDraw(scene, target, wind, Color.Red, BlendState.AlphaBlend, Color.Blue);
        wind.Parameters["_progress"].SetValue(1f);
        CheckDraw(scene, target, wind, Color.Blue, BlendState.AlphaBlend, Color.Blue);

        using var squares = LoadTransition("Squares");
        squares.Parameters["_size"].SetValue(Vector2.One);
        squares.Parameters["_smoothness"].SetValue(0f);
        squares.Parameters["_color"].SetValue(new Color(255, 0, 0, 128).ToVector4());
        squares.Parameters["_progress"].SetValue(1f);
        CheckDraw(scene, target, squares, new Color(128, 0, 127), BlendState.AlphaBlend, Color.Blue);

        using var wipe = LoadTransition("TextureWipe");
        wipe.Parameters["_transitionTex"].SetValue(mask);
        wipe.Parameters["_opacity"].SetValue(1f);
        wipe.Parameters["_color"].SetValue(Color.Black.ToVector4());
        foreach (var technique in wipe.Techniques)
        {
            wipe.CurrentTechnique = technique;
            wipe.Parameters["_progress"].SetValue(0f);
            CheckDraw(scene, target, wipe, Color.Red, BlendState.AlphaBlend, Color.Blue);
            wipe.Parameters["_progress"].SetValue(1f);
            CheckDraw(scene, target, wipe, Color.Black, BlendState.AlphaBlend, Color.Blue);
        }

        Console.WriteLine("PASS transition endpoints, mask maximum, and premultiplied cover");
    }

    static Effect LoadTransition(string name) => new Effect(Core.GraphicsDevice,
        EffectResource.GetFileResourceBytes($"Content/nez/effects/transitions/{name}.mgfxo"));

    static void CheckDraw(Texture2D texture, RenderTarget2D target, Effect effect, Color expected,
        BlendState blendState = null, Color? clearColor = null)
    {
        Core.GraphicsDevice.SetRenderTarget(target);
        Core.GraphicsDevice.Clear(clearColor ?? Color.Black);
        var batcher = Graphics.Instance.Batcher;
        batcher.Begin(blendState ?? BlendState.Opaque, SamplerState.PointClamp, DepthStencilState.None,
            RasterizerState.CullNone, effect, Matrix.Identity);
        batcher.Draw(texture, new Rectangle(0, 0, 8, 8), Color.White);
        batcher.End();
        Core.GraphicsDevice.SetRenderTarget(null);
        var pixels = new Color[64];
        target.GetData(pixels);
        if (pixels.Any(pixel => pixel != expected))
            throw new Exception($"Unexpected render output: wanted {expected}, got {pixels[32]}");
    }
}
