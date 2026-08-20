Shader "LionStudios/GradientColorWithTexture" {
	Properties {
		_TopColor ("Top Color", Vector) = (1,1,1,1)
		_BottomColor ("Bottom Color", Vector) = (0,0,0,1)
		_MainTex ("Texture", 2D) = "white" {}
		_GradientOffset ("Gradient Offset", Range(0, 1)) = 0
		_GradientSpread ("Gradient Spread", Range(0, 2)) = 1
	}
	//DummyShaderTextExporter
	SubShader{
		Tags { "RenderType"="Opaque" }
		LOD 200
		CGPROGRAM
#pragma surface surf Standard
#pragma target 3.0

		sampler2D _MainTex;
		struct Input
		{
			float2 uv_MainTex;
		};

		void surf(Input IN, inout SurfaceOutputStandard o)
		{
			fixed4 c = tex2D(_MainTex, IN.uv_MainTex);
			o.Albedo = c.rgb;
			o.Alpha = c.a;
		}
		ENDCG
	}
}