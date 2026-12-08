#include "NezCompat.fxh"

#ifdef NEZ_NATIVE
Texture2D _nezMainTexture : register(t0);
SamplerState s0 : register(s0);
#else
sampler s0;
#endif

#ifdef NEZ_NATIVE
Texture2D _dissolveTex : register(t1);
#else
texture _dissolveTex;
#endif
#ifdef NEZ_NATIVE
SamplerState _dissolveTexSampler : register(s1) { Texture = <_dissolveTex>; };
#else
sampler _dissolveTexSampler = sampler_state { Texture = <_dissolveTex>; };
#endif

float _progress; // 0 - 1 where 0 is no change to s0 and 1 will discard all of s0 where _dissolveTex.r < value
float _dissolveThreshold; // 0.04
float4 _dissolveThresholdColor; // the color that will be used when _dissolveTex is between _progress +- _dissolveThreshold


float4 mainPixel( float2 texCoord:TEXCOORD0 ) : NEZ_TARGET0
{
	float progress = _progress + _dissolveThreshold;

	float4 color = NEZ_SAMPLE(_nezMainTexture, s0, texCoord );
	// get dissolve from 0 - 1 where 0 is pure white and 1 is pure black
	float dissolveAmount = 1 - NEZ_SAMPLE(_dissolveTex, _dissolveTexSampler, texCoord ).r;

	// when our dissolve.r (dissolveAmount) is less than progress we discard
	if( dissolveAmount < progress - _dissolveThreshold )
		discard;

	bool b = dissolveAmount < progress;
	float colorAmount = lerp( 1, 0, 1 - saturate( abs( progress - _dissolveThreshold - dissolveAmount ) / _dissolveThreshold ) );
	float4 thresholdColor = lerp( float4( 0, 0, 0, 1 ), _dissolveThresholdColor, colorAmount );
	return lerp( color, color * thresholdColor, b );
}


#ifdef NEZ_NATIVE
float4 NezNative_mainPixel(NezSpriteVertexOutput input) : NEZ_TARGET0
{
    return mainPixel(input.texCoord);
}
#endif

technique Dissolve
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
