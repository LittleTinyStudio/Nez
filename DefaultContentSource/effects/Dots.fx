#include "NezCompat.fxh"

#ifdef NEZ_NATIVE
Texture2D _nezMainTexture : register(t0);
SamplerState s0 : register(s0);
#else
sampler s0;
#endif

float angle; // 0.5
float scale; // 0.5


float pattern( float angle, float2 uv, float scale, float2 screenPos )
{
   float s = sin( angle );
   float c = cos( angle );
   float2 tex = uv * screenPos.xy;
   float2 pt = float2( c * tex.x - s * tex.y, s * tex.x + c * tex.y ) * scale;
   return ( sin( pt.x ) * sin( pt.y ) ) * 4.0;
}


float4 PixelShaderFunction( float2 coords:TEXCOORD0, NEZ_SCREEN_POSITION ) : NEZ_TARGET0
{
    float4 color = NEZ_SAMPLE(_nezMainTexture, s0, coords );
    float average = ( color.r + color.g + color.b ) / 3.0;
    float val = average * 10.0 - 5.0 + pattern( angle, coords, scale, screenPos.xy );
    return float4( val, val, val, color.a );
}


#ifdef NEZ_NATIVE
float4 NezNative_PixelShaderFunction(NezSpriteVertexOutput input) : NEZ_TARGET0
{
    return PixelShaderFunction(input.texCoord, input.position);
}
#endif

technique Technique1
{
    pass Pass1
    {
        NEZ_SPRITE_VERTEX_SHADER
#ifdef NEZ_NATIVE
        PixelShader = compile NEZ_PS3 NezNative_PixelShaderFunction();
#else
        PixelShader = compile NEZ_PS3 PixelShaderFunction();
#endif
    }
}
