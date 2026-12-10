//彩虹射线与预警线(ps-only),u 沿线 0-1,v 跨宽 0-1,顶点色 a 为强度
//输出预乘色配 AlphaBlend
sampler uImage0 : register(s0);//占位白图,不取样

float4 uBeam;//x 时间(秒),y 全长(px),z 边缘波动 0-1,w 色相偏移

float3 Hue(float h)
{
    return saturate(abs(frac(h + float3(0.0, 0.6667, 0.3333)) * 6.0 - 3.0) - 1.0);
}

float4 BeamFunc(float4 color : COLOR0, float2 uv : TEXCOORD0) : COLOR0
{
    float t = uBeam.x;
    float px = uv.x * uBeam.y;
    float across = abs(uv.y * 2.0 - 1.0);
    //外沿高频波动
    float wob = 1.0 - uBeam.z * (0.05 + 0.035 * sin(px * 0.09 - t * 22.0) + 0.025 * sin(px * 0.21 + t * 31.0));
    float d = across / wob;
    float body = saturate(1.0 - d);
    float core = smoothstep(0.56, 0.97, body);
    float fringe = smoothstep(0.0, 0.62, body) * (1.0 - core * 0.85);
    //沿线棱镜色带
    float3 prism = lerp(float3(1.0, 1.0, 1.0), Hue(px * 0.0018 - t * 1.2 + across * 0.08 + uBeam.w), 0.86);
    float flow = 0.8 + 0.2 * sin(px * 0.012 - t * 10.0);
    float3 rgb = prism * (fringe * 0.95 * flow) + float3(1.0, 1.0, 1.0) * (core * 1.1);
    float along = saturate(px / 30.0) * (1.0 - smoothstep(0.92, 1.0, uv.x));
    //柔边暗紫底鞘
    float sheath = smoothstep(0.06, 0.58, body);
    float sheathA = sheath * sheath * 0.45 * along * color.a;
    float3 sheathRgb = float3(0.05, 0.015, 0.11) * sheathA;
    return float4(rgb * (color.a * along) + sheathRgb, sheathA);
}

float4 WarnFunc(float4 color : COLOR0, float2 uv : TEXCOORD0) : COLOR0
{
    float t = uBeam.x;
    float px = uv.x * uBeam.y;
    float across = abs(uv.y * 2.0 - 1.0);
    float ln = saturate(1.0 - across);
    ln = ln * ln * ln;
    float3 prism = Hue(px * 0.003 - t * 0.8 + uBeam.w);
    //流光脉冲(约每 260px)
    float pulse = pow(0.5 + 0.5 * sin(px * 0.024 - t * 12.0), 10.0);
    float along = saturate(px / 40.0) * (1.0 - smoothstep(0.85, 1.0, uv.x));
    float3 rgb = prism * ln * (0.55 + 1.2 * pulse) + float3(1.0, 1.0, 1.0) * (ln * ln * pulse * 0.7);
    return float4(rgb * (color.a * along), 0.0);
}

technique Beam
{
    pass BeamPass
    {
        PixelShader = compile ps_3_0 BeamFunc();
    }
}

technique Warn
{
    pass WarnPass
    {
        PixelShader = compile ps_3_0 WarnFunc();
    }
}
