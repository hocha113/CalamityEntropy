//方形图的 coords 从 0 到 1,中心在 0.5,着色器做极坐标多带旋流与光子环,输出预乘 alpha 配 AlphaBlend,噪声放在 s1;全零分支
sampler uImage0 : register(s0);
sampler uImage1 : register(s1);

float uTime;
float3 uColor;//盘体主色
float3 uColor2;//热边与光子环色
float uCoreRadius;//视界半径,按归一半径取 0 到 1
float uOpacity;
float uSpin;//旋流角速度

float4 PixelFunc(float4 baseColor : COLOR0, float2 coords : TEXCOORD0) : COLOR0
{
    float2 p = coords - 0.5;
    float r = length(p) * 2.0;
    float ang = atan2(p.y, p.x);
    float inner = max(uCoreRadius, 0.02);

    //双尺度对数旋臂采样,避免随时间差速缠绕锯齿,同时拉出清晰的高对比等离子丝带
    float spinA = ang + uTime * uSpin + 5.6 / (r + 0.30);
    float spinB = ang + uTime * (uSpin * 1.45) + 9.0 / (r + 0.28);
    float2 uvA = float2(spinA / 6.2831853 + uTime * 0.04, r * 1.35 - uTime * 0.55);
    float2 uvB = float2(spinB / 6.2831853 - uTime * 0.03, r * 2.40 - uTime * 0.92);
    float n1 = tex2D(uImage1, frac(uvA)).r;
    float n2 = tex2D(uImage1, frac(uvA * float2(2.0, 0.5) + 0.37)).r;
    float n3 = tex2D(uImage1, frac(uvB + 0.19)).r;
    float baseSwirl = n1 * 0.55 + n2 * 0.45;
    //丝状等离子流:拉开明暗层次,保留丝缕感而非泥浆感
    float filaments = pow(saturate(n3 * 0.65 + n1 * 0.35), 1.85);
    float swirl = saturate(baseSwirl * 0.55 + filaments * 0.85);

    //最内稳态轨道暗缝(ISCO):光子环与吸积盘之间留清晰暗带,强化引力深渊层次
    float iscoGap = smoothstep(inner + 0.025, inner + 0.075, r);
    float diskEnv = iscoGap * (1.0 - smoothstep(0.58, 0.98, r));
    float innerHotBand = iscoGap * (1.0 - smoothstep(inner + 0.055, inner + 0.22, r));
    float disk = diskEnv * (0.16 + 0.94 * swirl);

    //相对论多普勒增亮:迎向侧偏热金高光,背离侧深暗红移,保留丝缕对比
    float dopplerWave = cos(ang - uTime * 0.55);
    float doppler = 0.62 + 0.52 * dopplerWave;
    float dopplerHot = saturate(dopplerWave * 0.5 + 0.5);

    //外围柔和引力晕与次级微弱透镜环,在方块边缘前彻底归零
    float outerHalo = smoothstep(inner + 0.03, inner + 0.10, r) * (1.0 - smoothstep(0.45, 0.98, r));
    float lensRing = pow(saturate(1.0 - abs(r - (inner + 0.20)) * 14.0), 2.8) * (0.4 + 0.6 * filaments);

    //黑视界与极细炽白光子环(不炸白吞掉ISCO暗缝)
    float horizon = 1.0 - smoothstep(inner - 0.012, inner + 0.004, r);
    float photonSharp = pow(saturate(1.0 - abs(r - (inner + 0.003)) * 58.0), 2.0);
    float photonGlow = pow(saturate(1.0 - abs(r - (inner + 0.006)) * 26.0), 2.6);

    float3 hotWhite = lerp(uColor2, float3(1.0, 0.97, 0.90), 0.5);
    float3 deepCol = uColor * 0.36;
    float3 diskCol = lerp(deepCol, uColor, saturate(swirl * 1.05)) * disk * doppler;
    diskCol += uColor2 * (innerHotBand * filaments * (0.38 + 0.45 * dopplerHot));
    diskCol += uColor2 * (pow(saturate(filaments * diskEnv), 2.4) * 0.65 + lensRing * 0.45);
    diskCol += uColor * outerHalo * 0.16;
    diskCol += uColor2 * photonGlow * 0.72 + hotWhite * photonSharp * 1.45;

    float a = saturate(disk * 0.92 + outerHalo * 0.28 + photonGlow * 0.75 + photonSharp) * uOpacity;
    float4 res = float4(diskCol * a, a * 0.68);
    res = lerp(res, float4(0.0, 0.0, 0.0, uOpacity), horizon);
    return res * baseColor;
}

technique Technique1
{
    pass SingularityPass
    {
        PixelShader = compile ps_3_0 PixelFunc();
    }
}
