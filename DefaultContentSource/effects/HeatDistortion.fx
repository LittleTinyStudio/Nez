#include "NezCompat.fxh"

#ifdef NEZ_NATIVE
Texture2D _nezMainTexture : register(t0);
SamplerState s0 : register(s0);
#else
sampler s0;
#endif

#ifdef NEZ_NATIVE
Texture2D _distortionTexture : register(t1);
#else
texture _distortionTexture;
#endif
#ifdef NEZ_NATIVE
SamplerState _distortionTextureSampler : register(s1) {
    Texture = <_distortionTexture>;
    AddressU = Wrap;
    AddressV = Wrap;
};
#else
sampler2D _distortionTextureSampler = sampler_state
{
    Texture = <_distortionTexture>;
    AddressU = Wrap;
    AddressV = Wrap;
};
#endif


float _time; // Time used to scroll the distortion map
float _distortionFactor; // default 0.005. Factor used to control severity of the effect
float _riseFactor; // default 0.15. Factor used to control how fast air rises


float4 mainPS( float2 coords:TEXCOORD0 ) : NEZ_TARGET0
{
    float2 distortionUV = coords;
    distortionUV.y -= _time * -_riseFactor;

    // Compute the distortion by reading the distortion map
    float2 distortionMapValue = NEZ_SAMPLE(_distortionTexture, _distortionTextureSampler, distortionUV ).xy;

	// bring it into the -1 to 1 range
    float2 distortionPositionOffset = distortionMapValue;
    distortionMapValue = ( ( distortionMapValue * 2.0 ) - 1.0 );

    // The _distortionFactor scales the offset and thus controls the severity
    distortionMapValue *= _distortionFactor;

    // The latter 2 channels of the texture are unused... be creative
    //float2 distortionUnused = distortionMapValue.zw;

    // Since we all know that hot air rises and cools, the effect loses its severity the higher up we get
    // We use the y texture coordinate of the original texture to tell us how "high up" we are and damp accordingly
    distortionMapValue *= ( coords.y ); // 1.0 - coords.y for actual OpenGL due to coords x at the bottom

	return NEZ_SAMPLE(_nezMainTexture, s0, distortionMapValue + coords );
}


#ifdef NEZ_NATIVE
float4 NezNative_mainPS(NezSpriteVertexOutput input) : NEZ_TARGET0
{
    return mainPS(input.texCoord);
}
#endif

technique Technique1
{
    pass Pass1
    {
        NEZ_SPRITE_VERTEX_SHADER
#ifdef NEZ_NATIVE
        PixelShader = compile NEZ_PS NezNative_mainPS();
#else
        PixelShader = compile NEZ_PS mainPS();
#endif
    }
}
