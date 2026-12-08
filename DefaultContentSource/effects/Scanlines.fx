#include "NezCompat.fxh"

#ifdef NEZ_NATIVE
Texture2D _nezMainTexture : register(t0);
SamplerState s0 : register(s0);
#else
sampler s0;
#endif

float _attenuation; // 800.0
float _linesFactor; // 0.04


float4 mainPS( float2 texCoord:TEXCOORD0, NEZ_SCREEN_POSITION ) : NEZ_TARGET0
{
	float4 color = NEZ_SAMPLE(_nezMainTexture, s0, texCoord );
	float scanline = sin( texCoord.y * _linesFactor ) * _attenuation;
	color.rgb -= scanline;

	return color;
}



#ifdef NEZ_NATIVE
float4 NezNative_mainPS(NezSpriteVertexOutput input) : NEZ_TARGET0
{
    return mainPS(input.texCoord, input.position);
}
#endif

technique Scanlines
{
	pass P0
	{
		NEZ_SPRITE_VERTEX_SHADER
#ifdef NEZ_NATIVE
        PixelShader = compile NEZ_PS3 NezNative_mainPS();
#else
        PixelShader = compile NEZ_PS3 mainPS();
#endif
	}
};
