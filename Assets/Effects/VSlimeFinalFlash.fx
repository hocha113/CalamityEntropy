//死兆星的最终闪光,画在一个从根部张开的扇形三角条上,两个 technique 都是 ps-only
//条带的 u 沿射线从根部 0 到远端 1,v 跨扇面 0..1;顶点色只用 a,当强度
//射线:白色主体,边框是一道参差的黑边,体内夹着朝远端奔流的黑色流光,根部收紧、远端散开
//预警:半透明的彩虹扇面,两条亮边,一串条纹朝远端推
//输出预乘色:白色部分加亮,黑色部分是真遮挡;没有分支与循环,只含 uniform 的运算在 C# 里算好
sampler uImage0 : register(s0);//批次的白图,不取样
sampler uImage1 : register(s1);//SageFogNoise:R 大团,G 中频,B 细丝,LinearWrap

float4 uFlash;//x 时间(秒),y 射线全长(像素),z 扇面张角(弧度),w 未用

float3 Hue(float h)
{
    return saturate(abs(frac(h + float3(0.0, 0.6667, 0.3333)) * 6.0 - 3.0) - 1.0);
}

float4 BeamFunc(float4 color : COLOR0, float2 uv : TEXCOORD0) : COLOR0
{
    float t = uFlash.x;
    float px = uv.x * uFlash.y;
    float across = abs(uv.y * 2.0 - 1.0);
    //扇面在离根部 px 处的弧长,按它取噪声,远处的花纹不会被拉得比近处粗
    float arc = px * uFlash.z;
    float2 q = float2(px * 0.0016 - t * 0.9, uv.y * max(arc, 60.0) * 0.0021);
    float jag = tex2D(uImage1, q).g;
    float edge = 0.86 + 0.08 * (jag - 0.5);
    float body = 1.0 - smoothstep(edge - 0.05, edge, across);
    //黑边:紧贴在主体外沿的一道暗带,外侧再柔一点
    float border = smoothstep(edge - 0.13, edge - 0.03, across) * (1.0 - smoothstep(edge + 0.06, edge + 0.12, across));
    //黑色流光:沿射线拉长的细丝朝远端奔流,只在主体靠外的七成里出现,正中保持纯白
    //沿射线方向的取样频率只有横向的十分之一,细丝被拉成顺着射线的长条
    float2 sq = float2(px * 0.00045 - t * 0.75, uv.y * max(arc, 60.0) * 0.0055 + 0.37);
    float fil = tex2D(uImage1, sq).b;
    float streak = smoothstep(0.86, 0.97, fil) * smoothstep(0.22, 0.55, across) * body;
    //根部 40 像素收紧,远端最后两成散开
    float root = saturate(px / 40.0);
    float far = 1.0 - smoothstep(0.78, 1.0, uv.x);
    float hot = 0.86 + 0.14 * (1.0 - across);
    float lightA = body * (1.0 - streak) * root * far;
    float darkA = saturate(border * 0.95 + streak * 0.9) * root * far;
    float3 rgb = float3(1.0, 1.0, 1.0) * (lightA * hot);
    float alpha = saturate(lightA * 0.85 + darkA);
    return float4(rgb, alpha) * color.a;
}

float4 WarnFunc(float4 color : COLOR0, float2 uv : TEXCOORD0) : COLOR0
{
    float t = uFlash.x;
    float px = uv.x * uFlash.y;
    float across = abs(uv.y * 2.0 - 1.0);
    float3 prism = Hue(uv.y * 0.9 + px * 0.0006 - t * 0.5);
    float fill = 0.16 * (1.0 - 0.35 * across);
    float rim = smoothstep(0.86, 0.97, across) * (1.0 - smoothstep(0.985, 1.0, across));
    float pulse = pow(0.5 + 0.5 * sin(px * 0.018 - t * 9.0), 6.0) * 0.22;
    float root = saturate(px / 60.0);
    float far = 1.0 - smoothstep(0.7, 1.0, uv.x);
    float3 rgb = (prism * (fill + pulse) + lerp(prism, float3(1.0, 1.0, 1.0), 0.5) * rim * 0.9) * (root * far);
    return float4(rgb * color.a, 0.0);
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
