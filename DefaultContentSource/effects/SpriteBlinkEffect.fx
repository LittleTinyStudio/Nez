#include "NezCompat.fxh"

#ifdef NEZ_NATIVE
Texture2D _nezMainTexture : register(t0);
SamplerState s0 : register(s0);
#else
sampler s0;
#endif
float4 _blinkColor; // 1,1,1,1


struct VertexShaderOutput
{
	float4 Position : NEZ_POSITION;
	float4 Color : COLOR0;
	float2 TextureCoordinates : TEXCOORD0;
};


float4 mainPixel( VertexShaderOutput input ) : NEZ_TARGET0
{
	float4 color = NEZ_SAMPLE(_nezMainTexture, s0, input.TextureCoordinates ) * input.Color;
	color.rgb = lerp( color.rgb, _blinkColor.rgb, _blinkColor.a );

	return color;
}


#ifdef NEZ_NATIVE
float4 NezNative_mainPixel(NezSpriteVertexOutput input) : NEZ_TARGET0
{
    VertexShaderOutput originalInput;
    originalInput.Position = input.position;
    originalInput.Color = input.color;
    originalInput.TextureCoordinates = input.texCoord;
    return mainPixel(originalInput);
}
#endif

technique SpriteBlink
{
	pass P0
	{
		NEZ_SPRITE_VERTEX_SHADER
#ifdef NEZ_NATIVE
        PixelShader = compile NEZ_PS3 NezNative_mainPixel();
#else
        PixelShader = compile NEZ_PS3 mainPixel();
#endif
	}
};
