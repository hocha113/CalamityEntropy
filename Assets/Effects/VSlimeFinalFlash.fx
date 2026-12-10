//黑洞射线(ps-only),u 沿射线 0-1,v 跨宽 0-1,顶点色 a 为强度
//输出预乘色配 AlphaBlend:亮部叠加,黑芯遮挡
sampler uImage0 : register(s0);
sampler uImage1 : register(s1);

float4 uFlash;//x 时间(秒),y 射线全长(px),z 主体半宽(px),w 种子偏移
float4 uOuterColor;//rgb 外晕主色,w 外晕强度
float4 uRimColor;//rgb 视界锋刃热色,w 锋刃强度

float4 BeamFunc(float4 color : COLOR0, float2 uv : TEXCOORD0) : COLOR0
{
    float t = uFlash.x;
    float px = uv.x * uFlash.y;
    float halfW = max(uFlash.z, 4.0);
    float seed = uFlash.w;
    float across = abs(uv.y * 2.0 - 1.0);

    //噪声 UV 按宽度折算
    float uTile = px / max(halfW * 9.0, 96.0);
    float2 q1 = float2(uTile - t * 2.4 + seed, uv.y * 1.65 + seed * 0.37);
    float2 q2 = float2(uTile * 1.9 - t * 4.1 - seed * 0.5, uv.y * 3.1 - t * 0.35 + seed);
    float n1 = tex2D(uImage1, q1).r;
    float n2 = tex2D(uImage1, q2).r;
    float turb = n1 * 0.62 + n2 * 0.38;

    //纵向高频流丝
    float2 qf = float2(uTile * 0.55 - t * 5.2 + seed * 1.3, uv.y * 5.0 + (n1 - 0.5) * 0.4);
    float fil = tex2D(uImage1, qf).r;

    //主宽占比约 0.36(四边形 2.8 倍主体半宽)
    float coreEdge = 0.19 + 0.055 * (turb - 0.5) + 0.025 * sin(px * 0.04 - t * 18.0 + seed * 6.283);
    float outerEdge = 0.78 + 0.14 * (turb - 0.5);

    //黑芯与视界锋刃
    float coreMask = 1.0 - smoothstep(coreEdge - 0.045, coreEdge + 0.018, across);
    float rimDist = abs(across - (coreEdge + 0.05));
    float rimCore = exp(-rimDist * rimDist * 210.0) * (0.78 + 0.45 * fil);
    float rimGlow = exp(-rimDist * rimDist * 38.0) * (0.65 + 0.55 * turb);

    //外焰与紫红光晕
    float coronaMask = smoothstep(coreEdge - 0.02, coreEdge + 0.13, across) * (1.0 - smoothstep(0.30, min(outerEdge, 0.86), across));
    float corona = coronaMask * (0.48 + 0.88 * turb) * (0.75 + 0.45 * fil);
    float outerFade = 1.0 - smoothstep(0.16, 0.84, across);
    float sheath = outerFade * outerFade * 0.36;

    //黑芯内部虚空流丝
    float innerVein = pow(saturate(fil), 4.0) * coreMask * smoothstep(0.02, coreEdge, across) * 0.42;

    //两端渐隐
    float root = smoothstep(0.0, 36.0, px);
    float farEnd = 1.0 - smoothstep(0.90, 1.0, uv.x);
    float along = root * farEnd;

    float3 violetGlow = float3(0.52, 0.16, 0.86);
    float3 plasmaRgb = uOuterColor.rgb * (corona * uOuterColor.w * 1.15)
        + violetGlow * (outerFade * outerFade * (0.28 + 0.35 * n2))
        + uRimColor.rgb * (rimGlow * uRimColor.w * 0.95)
        + float3(1.0, 0.98, 0.92) * (rimCore * 1.35);

    float3 finalRgb = plasmaRgb * (1.0 - coreMask * 0.92) + float3(0.75, 0.58, 1.0) * innerVein;
    float finalA = saturate(sheath + coreMask * 0.96 + rimGlow * 0.25) * along * color.a;
    return float4(finalRgb * (along * color.a), finalA);
}

float4 WarnFunc(float4 color : COLOR0, float2 uv : TEXCOORD0) : COLOR0
{
    float t = uFlash.x;
    float px = uv.x * uFlash.y;
    float across = abs(uv.y * 2.0 - 1.0);
    float ln = saturate(1.0 - across);
    float sharp = ln * ln * ln;
    float halo = ln * ln * 0.32;
    float pulse = pow(0.5 + 0.5 * sin(px * 0.022 - t * 14.0 + uFlash.w * 6.283), 8.0);
    float along = smoothstep(0.0, 32.0, px) * (1.0 - smoothstep(0.88, 1.0, uv.x));
    float3 rgb = uOuterColor.rgb * (halo + sharp * (0.7 + 0.9 * pulse))
        + uRimColor.rgb * (sharp * sharp * (0.85 + 1.1 * pulse));
    return float4(rgb * (along * color.a), 0.0);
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
