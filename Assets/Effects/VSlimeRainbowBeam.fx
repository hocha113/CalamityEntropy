//虚空史莱姆的彩虹射线与彩虹预警线,SpriteBatch 立即模式里画三角条,两个 pass 都是 ps-only
//条带的 u 沿线从起点 0 到末端 1,v 跨线 0..1;顶点色只用 a,当强度
//射线:白热芯、向远端奔涌的棱镜色带、边缘高频波动、末端消散;预警线:细彩虹线上一串流光脉冲朝远端推进
//输出预乘色且 alpha 为 0,在 AlphaBlend 里等于加色;没有分支与循环,只含 uniform 的运算在 C# 里算好
sampler uImage0 : register(s0);//批次的白图,不取样

float4 uBeam;//x 时间(秒),y 条带全长(像素),z 边缘波动幅度 0..1,w 色相偏移

float3 Hue(float h)
{
    return saturate(abs(frac(h + float3(0.0, 0.6667, 0.3333)) * 6.0 - 3.0) - 1.0);
}

float4 BeamFunc(float4 color : COLOR0, float2 uv : TEXCOORD0) : COLOR0
{
    float t = uBeam.x;
    float px = uv.x * uBeam.y;
    float across = abs(uv.y * 2.0 - 1.0);
    //边缘高频波动:两层细密的正弦沿线推进,只动外沿,芯不抖
    float wob = 1.0 - uBeam.z * (0.05 + 0.035 * sin(px * 0.09 - t * 22.0) + 0.025 * sin(px * 0.21 + t * 31.0));
    float d = across / wob;
    float body = saturate(1.0 - d);
    //白热芯占中间四成,外侧是棱镜色的光晕
    float core = smoothstep(0.56, 0.97, body);
    float fringe = smoothstep(0.0, 0.62, body) * (1.0 - core * 0.85);
    //棱镜色带:长色带沿线朝远端奔涌,色相跨线只错开一点;掺白压饱和度,读成光而不是色条
    float3 prism = lerp(float3(1.0, 1.0, 1.0), Hue(px * 0.0018 - t * 1.2 + across * 0.08 + uBeam.w), 0.86);
    float flow = 0.8 + 0.2 * sin(px * 0.012 - t * 10.0);
    float3 rgb = prism * (fringe * 0.95 * flow) + float3(1.0, 1.0, 1.0) * (core * 1.1);
    //起点 30 像素内渐入,末端最后 8% 消散
    float along = saturate(px / 30.0) * (1.0 - smoothstep(0.92, 1.0, uv.x));
    return float4(rgb * (color.a * along), 0.0);
}

float4 WarnFunc(float4 color : COLOR0, float2 uv : TEXCOORD0) : COLOR0
{
    float t = uBeam.x;
    float px = uv.x * uBeam.y;
    float across = abs(uv.y * 2.0 - 1.0);
    float ln = saturate(1.0 - across);
    ln = ln * ln * ln;
    float3 prism = Hue(px * 0.003 - t * 0.8 + uBeam.w);
    //流光脉冲:约每 260 像素一颗,朝远端推进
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
