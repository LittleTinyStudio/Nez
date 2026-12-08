#include "NezCompat.fxh"

#ifdef NEZ_NATIVE
Texture2D _nezMainTexture : register(t0);
SamplerState s0 : register(s0);
#else
sampler s0;
#endif

#ifdef NEZ_NATIVE
Texture2D _lightTexture : register(t1);
#else
texture _lightTexture;
#endif
#ifdef NEZ_NATIVE
SamplerState _lightTextureSampler : register(s1) { Texture = <_lightTexture>; };
#else
sampler _lightTextureSampler = sampler_state { Texture = <_lightTexture>; };
#endif

float _multiplicativeFactor; // 1


float4 PixelShaderFunction( float2 coords:TEXCOORD0 ) : NEZ_TARGET0
{
    float4 base = NEZ_SAMPLE(_nezMainTexture, s0, coords );
	float4 lights = NEZ_SAMPLE(_lightTexture, _lightTextureSampler, coords );

    return float4(base.rgb * lights.rgb * _multiplicativeFactor, base.a);
}


#ifdef NEZ_NATIVE
float4 NezNative_PixelShaderFunction(NezSpriteVertexOutput input) : NEZ_TARGET0
{
    return PixelShaderFunction(input.texCoord);
}
#endif

technique Technique1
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
