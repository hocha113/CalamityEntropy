//星月贤者天幕的月全食,SpriteBatch 画一个方块,UV 0..1 对应月心两侧各 2.5 个月半径
//月面:暗铜红,临边昏暗,月海斑驳,左下一侧边缘透出地球大气折过来的橙光;盘外:沿径向的细日冕丝与贴边的暗红晕
//输出预乘色:月面不透明,遮住身后的星;日冕丝 alpha 为 0,只加光;顶点色的 alpha 是整体可见度
//没有分支与循环;日冕丝用单位方向向量当噪声坐标绕圈取样,不用 atan2,没有接缝;只含 uniform 的运算都在 C# 里算好
sampler uImage1 : register(s1);//SageFogNoise,LinearWrap;s0 是批次的白图,不取样

float4 uSpin;//xy 日冕丝取样环的旋转 cos / sin,zw 取样环圆心的漂移
float4 uLook;//x 月面边缘的抗锯齿系数(月半径像素 / 1.5),y 日冕强度,z 拍点闪光 0..1,w 月面亮度

float4 PixelFunc(float4 color : COLOR0, float2 uv : TEXCOORD0) : COLOR0
{
    float2 p = (uv - 0.5) * 5.0;
    float r = length(p) + 0.0001;
    float2 dir = p / r;

    //月面:一个纹素约一个屏幕像素;临边按 mu 压暗,月海按大团噪声斑驳
    float disk = saturate((1.0 - r) * uLook.x);
    float mu = sqrt(saturate(1.0 - r * r));
    float n = tex2D(uImage1, p * 0.18 + float2(0.37, 0.61)).r;
    float maria = lerp(0.68, 1.05, smoothstep(0.25, 0.75, n));
    float3 face = lerp(float3(0.09, 0.02, 0.02), float3(0.5, 0.15, 0.07), sqrt(mu)) * maria;
    float side = saturate(dot(dir, float2(-0.6, 0.8)) * 0.5 + 0.5);
    float limb = smoothstep(0.72, 1.0, r) * side * side;
    face = (face + float3(0.95, 0.45, 0.16) * (limb * 0.5)) * uLook.w;

    //日冕丝:方向向量转一个慢角度后绕圈取样,只依赖方向,所以是径向的细丝;取样环周长约一千纹素,贴边一圈约一纹素两像素
    //丝的长短由另一层大团决定,长的伸到一个月半径外,短的只贴着边;整体在方块边缘之前收到零
    float2 d = float2(dir.x * uSpin.x - dir.y * uSpin.y, dir.x * uSpin.y + dir.y * uSpin.x);
    //取中频层穿过 0.5 的等值线:中频没有成簇,一圈下来丝分布得匀,每一处穿越是一根细丝
    float g = tex2D(uImage1, d * 0.32 + uSpin.zw).g;
    float thread = saturate(1.0 - abs(g - 0.5) * 12.0);
    thread = thread * thread * thread;
    float bundle = tex2D(uImage1, d * 0.3 + uSpin.wz * 0.7 + 0.5).r;
    float outside = max(r - 1.0, 0.0);
    float window = saturate((2.4 - r) * 2.5);
    float fall = exp2(-outside * (2.8 + 4.5 * (1.0 - bundle)));
    float halo = exp2(-outside * 7.0);
    float haze = exp2(-outside * 2.2);
    float3 corona = float3(1.0, 0.56, 0.26) * (thread * (0.45 + 0.7 * bundle) * fall)
        + float3(0.72, 0.2, 0.09) * (halo * 0.42)
        + float3(0.22, 0.2, 0.55) * (haze * 0.05);
    corona = corona * (uLook.y * window * (1.0 - disk) * (1.0 + uLook.z));

    float3 rgb = face * disk + corona;
    return float4(rgb, disk) * color.a;
}

technique Technique1
{
    pass EclipsePass
    {
        PixelShader = compile ps_3_0 PixelFunc();
    }
}
