sampler2D image : register(s0);
float lift : register(c0);
float gain : register(c1);
float chroma : register(c2);

float4 main(float2 uv : TEXCOORD0) : COLOR0
{
    float4 sampleColor = tex2D(image, uv);
    float luma = dot(sampleColor.rgb, float3(0.2126, 0.7152, 0.0722));
    float3 adjusted = lerp(luma.xxx, sampleColor.rgb, chroma);
    adjusted = (adjusted - 0.5 * sampleColor.a) * gain + (0.5 + lift) * sampleColor.a;
    return float4(clamp(adjusted, 0, sampleColor.a), sampleColor.a);
}
