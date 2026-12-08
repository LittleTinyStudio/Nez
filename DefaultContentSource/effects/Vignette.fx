#include "NezCompat.fxh"

#ifdef NEZ_NATIVE
Texture2D _nezMainTexture : register(t0);
SamplerState s0 : register(s0);
#else
sampler s0;
#endif

float _power; // 1.0
float _radius; // 1.25


float4 mainPS( float2 texCoord:TEXCOORD0 ) : NEZ_TARGET0
{
	float4 color = NEZ_SAMPLE(_nezMainTexture, s0, texCoord );
	float2 dist = ( texCoord - 0.5f ) * _radius;
	dist.x = 1 - dot( dist, dist ) * _power;
	color.rgb *= dist.x;

	return color;
}



#ifdef NEZ_NATIVE
float4 NezNative_mainPS(NezSpriteVertexOutput input) : NEZ_TARGET0
{
    return mainPS(input.texCoord);
}
#endif

technique Vignette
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
