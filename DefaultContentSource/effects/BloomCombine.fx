#include "NezCompat.fxh"

// Pixel shader combines the bloom image with the original scene, using tweakable intensity levels and saturation.
// This is the final step in applying a bloom postprocess.

#ifdef NEZ_NATIVE
Texture2D _nezMainTexture : register(t0);
SamplerState s0 : register(s0);
#else
sampler s0;
#endif // from SpriteBatch

#ifdef NEZ_NATIVE
Texture2D _baseMap : register(t1);
#else
texture _baseMap;
#endif
#ifdef NEZ_NATIVE
SamplerState _baseMapSampler : register(s1) { Texture = <_baseMap>; };
#else
sampler _baseMapSampler = sampler_state { Texture = <_baseMap>; };
#endif

float _bloomIntensity;
float _baseIntensity;

float _bloomSaturation;
float _baseSaturation;


// helper for modifying the saturation of a color.
float4 adjustSaturation( float4 color, float saturation )
{
    // The constants 0.3, 0.59, and 0.11 are chosen because the human eye is more sensitive to green light, and less to blue.
    float grey = dot( color.rgb, float3( 0.3, 0.59, 0.11 ) );

    return lerp( grey, color, saturation );
}


float4 PixelShaderFunction( float2 texCoord : TEXCOORD0 ) : NEZ_TARGET0
{
    // Look up the bloom and original base image colors.
    float4 bloom = NEZ_SAMPLE(_nezMainTexture, s0, texCoord );
    float4 base = NEZ_SAMPLE(_baseMap, _baseMapSampler, texCoord );

    // Adjust color saturation and intensity.
    bloom = adjustSaturation( bloom, _bloomSaturation ) * _bloomIntensity;
    base = adjustSaturation( base, _baseSaturation ) * _baseIntensity;

    // Darken down the base image in areas where there is a lot of bloom, to prevent things looking excessively burned-out.
    base *= ( 1 - saturate( bloom ) );

    // Combine the two images.
    return base + bloom;
}


#ifdef NEZ_NATIVE
float4 NezNative_PixelShaderFunction(NezSpriteVertexOutput input) : NEZ_TARGET0
{
    return PixelShaderFunction(input.texCoord);
}
#endif

technique BloomCombine
{
    pass Pass1
    {
        NEZ_SPRITE_VERTEX_SHADER
#ifdef NEZ_NATIVE
        PixelShader = compile NEZ_PS NezNative_PixelShaderFunction();
#else
        PixelShader = compile NEZ_PS PixelShaderFunction();
#endif
    }
}
