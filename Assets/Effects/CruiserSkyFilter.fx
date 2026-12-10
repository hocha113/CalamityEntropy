//噪声推动画面 UV,强度沿竖向带衰减
sampler uImage0 : register(s0);   //捕获画面
sampler uImage1 : register(s1);   //噪声 VoidBack

float uTime;          //GlobalTimeWrappedHourly
float uOpacity;       //强度乘滤镜淡入 0-1
float2 uScreenOffCE;  //镜头视差
float2 uCoordMultCE;  //1 / GameViewMatrix.Zoom
float uBandCenterCE;  //扭曲带中心(屏高比例,反重力翻转)

float4 PixelFunc(float2 uv : TEXCOORD0) : COLOR0
{
    float strengthMult = 0.28 * uOpacity;
    //竖向软带衰减
    float dy = (uv.y - uBandCenterCE) * 1.6;
    float band = exp2(-dy * dy);
    float strength = strengthMult * band;

    float t = uTime * 0.03;
    float n1 = tex2D(uImage1, frac(uv * uCoordMultCE + float2(t + 0.4, t + 0.7) + uScreenOffCE)).r;
    float n2 = tex2D(uImage1, frac(uv * uCoordMultCE + float2(-t + 0.3, -t + 0.5) + uScreenOffCE)).r;
    float2 offset = float2(n1 - 0.5, n2 - 0.5) * strength * 0.2;

    float4 color = tex2D(uImage0, uv + offset);
    float cc = (color.r + color.g + color.b - 1.12) * 3.2;//对比度增益
    color.rgb *= 1 + cc * strengthMult;
    return color;
}

technique Technique1
{
    pass CruiserSkyPass
    {
        PixelShader = compile ps_3_0 PixelFunc();
    }
}
