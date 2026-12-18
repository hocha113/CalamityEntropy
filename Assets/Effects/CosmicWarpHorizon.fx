//寰宇折跃分裂中心视觉黑洞,UV 0..1 中心 0.5,输出预乘 alpha 配 AlphaBlend,s1 为 TurbulentNoise(LinearWrap),全零分支
sampler uImage0 : register(s0);
sampler uImage1 : register(s1);

float4 uLook; //x时间(秒),y开度0..1,z波动幅度0..0.15,w可见度0..1
float3 uRed; //红移边缘色
float3 uBlue; //蓝移边缘色
float3 uCoreTint; //内部深渊底色

float4 PixelFunc(float4 baseColor : COLOR0, float2 uv : TEXCOORD0) : COLOR0
{
    float2 p = (uv - 0.5) * 2.0;
    float r = length(p) + 0.0001;
    float2 dir = p / r;
    float theta = atan2(p.y, p.x);

    float t = uLook.x;
    float open = max(uLook.y, 0.001);
    float amp = uLook.z;
    float opacity = uLook.w * baseColor.a;

    //低频方向采样提供平缓起伏,二维旋流采样供外晕使用(避免纯径向条纹)
    float nEdge = tex2D(uImage1, dir * 0.22 + float2(t * 0.09, -t * 0.07)).r;
    float nEdge2 = tex2D(uImage1, dir * 0.34 + float2(-t * 0.06, t * 0.11)).r;
    float2 swirlUv = p * 0.85 + float2(cos(theta * 2.0 - t * 1.4), sin(theta * 2.0 - t * 1.4)) * (0.14 * r);
    float nSwirl = tex2D(uImage1, swirlUv + float2(t * 0.14, -t * 0.10)).r;
    float nFine = tex2D(uImage1, p * 1.6 - float2(t * 0.20, t * 0.16)).r;

    //平缓整数倍谐波叠加低频噪声,形成流体状引力边界波动
    float wave1 = sin(theta * 4.0 + t * 3.6) * 0.44;
    float wave2 = sin(theta * 7.0 - t * 5.2 + 1.2) * 0.24;
    float wave3 = sin(theta * 2.0 + t * 2.1 - 0.7) * 0.22;
    float wave4 = sin(theta * 10.0 + t * 6.8) * 0.08;
    float noiseWave = ((nEdge * 0.65 + nEdge2 * 0.35) - 0.5) * 0.38;
    float edgeRadius = (0.49 + (wave1 + wave2 + wave3 + wave4 + noiseWave) * amp) * open;

    //暗黑视界内部与微弱深渊旋流
    float dist = r - edgeRadius;
    float inside = 1.0 - smoothstep(-0.020, 0.006, dist);
    float swirl = 0.5 + 0.5 * sin(theta * 3.0 + log(r + 0.04) * 6.5 - t * 2.8);
    float deepDepth = saturate(r / max(edgeRadius, 0.01));
    float3 innerCol = uCoreTint * (pow(deepDepth, 2.6) * (0.28 + 0.72 * swirl * nSwirl));

    //沿波动边界平滑交替流转的红移与蓝移色带
    float colorPhase = 0.5 + 0.5 * sin(theta * 2.0 - t * 2.2 + (nEdge - 0.5) * 1.6);
    float3 rimTone = lerp(uBlue, uRed, colorPhase);
    float3 hotTone = lerp(rimTone, float3(1.0, 0.94, 0.97), 0.42);

    //纤细锐利边界丝带 + 柔顺色散晕 + 同心外扩引力涟漪
    float rimSharp = exp2(-dist * dist * 11000.0);
    float rimGlow = exp2(-dist * dist * 680.0) * (0.72 + 0.38 * nSwirl);
    float outerDist = max(dist, 0.0);
    float rippleWave = 0.5 + 0.5 * sin(outerDist * 40.0 - t * 7.8 + sin(theta * 4.0 + t * 2.8) * 0.45);
    float ripple = pow(rippleWave, 3.5) * exp2(-outerDist * 8.5) * saturate(outerDist * 26.0) * (0.65 + 0.35 * nFine);
    float outerAura = exp2(-outerDist * 6.2) * (0.26 + 0.30 * nSwirl);

    //方形边界前完全衰减为零防硬边
    float window = saturate((0.96 - r) * 5.0);
    float3 glowRgb = (rimTone * (rimGlow * 1.05 + outerAura * 0.62 + ripple * 0.72) + hotTone * rimSharp * 1.15) * window * open;
    float glowAlpha = saturate((rimGlow * 0.46 + outerAura * 0.28 + ripple * 0.32 + rimSharp * 0.78) * window * open);

    float3 rgb = lerp(glowRgb, innerCol, inside) + hotTone * rimSharp * 0.62 * window * open;
    float alpha = saturate(max(inside * 0.96, glowAlpha)) * opacity;
    return float4(rgb * opacity, alpha);
}

technique Technique1
{
    pass HorizonPass
    {
        PixelShader = compile ps_3_0 PixelFunc();
    }
}
