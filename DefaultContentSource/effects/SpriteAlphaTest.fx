#include "NezCompat.fxh"

#ifdef NEZ_NATIVE
Texture2D _nezMainTexture : register(t0);
SamplerState s0 : register(s0);
#else
sampler s0;
#endif
float3 _alphaTest; // alphaCutoff, less than result, greater than result. defaults: 127, -1, 1


struct VertexShaderOutput
{
	float4 Position : NEZ_POSITION;
	float4 Color : COLOR0;
	float2 TextureCoordinates : TEXCOORD0;
};


float4 MainPS( VertexShaderOutput input ) : NEZ_TARGET0
{
	float4 color = NEZ_SAMPLE(_nezMainTexture, s0, input.TextureCoordinates ) * input.Color;
	clip( ( color.a < _alphaTest.x ) ? _alphaTest.y : _alphaTest.z );

	return color;
}


#ifdef NEZ_NATIVE
float4 NezNative_MainPS(NezSpriteVertexOutput input) : NEZ_TARGET0
{
    VertexShaderOutput originalInput;
    originalInput.Position = input.position;
    originalInput.Color = input.color;
    originalInput.TextureCoordinates = input.texCoord;
    return MainPS(originalInput);
}
#endif

technique SpriteDrawing
{
	pass P0
	{
		NEZ_SPRITE_VERTEX_SHADER
#ifdef NEZ_NATIVE
        PixelShader = compile NEZ_PS3 NezNative_MainPS();
#else
        PixelShader = compile NEZ_PS3 MainPS();
#endif
	}
};
