#include "NezCompat.fxh"

#ifdef NEZ_NATIVE
Texture2D _nezMainTexture : register(t0);
SamplerState s0 : register(s0);
#else
sampler s0;
#endif

float4 _color; // 0,0,0,1
float _letterboxSize; // 0


float4 mainPS( float2 texCoord:TEXCOORD0, NEZ_SCREEN_POSITION ) : NEZ_TARGET0
{
	float4 color = NEZ_SAMPLE(_nezMainTexture, s0, texCoord );

	// get the position from the bottom of the screen in pixels. we can use the screenPos.xy along with the texCoord to calculate this since we are full screen
	// in a post processor.
	float positionFromBottom = screenPos.y / texCoord.y - screenPos.y;

	// we want to show the letterbox whenever we are at the top or bottom of the screen within _letterboxSize
	if( min( screenPos.y, positionFromBottom ) < _letterboxSize )
		color = _color;

	return color;
}



#ifdef NEZ_NATIVE
float4 NezNative_mainPS(NezSpriteVertexOutput input) : NEZ_TARGET0
{
    return mainPS(input.texCoord, input.position);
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
}
