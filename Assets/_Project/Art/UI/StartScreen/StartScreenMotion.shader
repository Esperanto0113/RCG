Shader "CleaningStart/Motion" {
 Properties { _MainTex("Artwork",2D)="white"{} _ClosedTex("Closed eyes",2D)="white"{} }
 SubShader { Tags { "Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True" } Cull Off ZWrite Off ZTest Always Blend SrcAlpha OneMinusSrcAlpha
 Pass { CGPROGRAM
 #pragma vertex vert
 #pragma fragment frag
 #include "UnityCG.cginc"
 struct appdata {float4 vertex:POSITION;float2 uv:TEXCOORD0;};
 struct v2f {float4 vertex:SV_POSITION;float2 uv:TEXCOORD0;};
 v2f vert(appdata v){v2f o;o.vertex=UnityObjectToClipPos(v.vertex);o.uv=v.uv;return o;}
 sampler2D _MainTex,_ClosedTex;float _Phase,_Mop,_Blink;float3 _Strength;
 float mask(float2 p,float2 c,float2 r){float d=length((p-c)/r);return 1.-smoothstep(0.40,1.,d);}
 fixed4 frag(v2f i):SV_Target {float2 uv=i.uv;float2 p=float2(uv.x,1.-uv.y)*float2(941.,1672.);float2 d=float2(0.,0.);float s=sin(_Phase),c=cos(_Phase);
 // A coherent head/shoulder sway, with gentle breathing through the chest.
 float head=mask(p,float2(462.,230.),float2(193.,168.));
 float torso=mask(p,float2(495.,468.),float2(191.,249.));
 d+=_Strength.x*(head*float2(2.6*s,1.8*c)+torso*float2(1.2*s,2.2*c));
 // Hair tips follow with a slight _Phase delay.
 d+=_Strength.y*mask(p,float2(290.,448.),float2(91.,167.))*float2(3.4*sin(_Phase-.5),1.6*cos(_Phase-.5));
 d+=_Strength.y*mask(p,float2(664.,405.),float2(93.,160.))*float2(3.*sin(_Phase-.7),1.5*cos(_Phase-.7));
 // Dust creatures move independently. Their displacement feathers to zero at their edges.
 d+=_Strength.z*mask(p,float2(157.,674.),float2(104.,88.))*float2(1.8*sin(_Phase*2.),3.3*cos(_Phase*2.));
 d+=_Strength.z*mask(p,float2(783.,678.),float2(78.,97.))*float2(2.*sin(_Phase*2.+1.5),3.1*cos(_Phase*2.+1.5));
 d+=_Strength.z*mask(p,float2(855.,978.),float2(91.,80.))*float2(2.2*sin(_Phase*2.+3.),3.2*cos(_Phase*2.+3.));
 d+=_Strength.z*mask(p,float2(713.,1055.),float2(61.,67.))*float2(1.6*sin(_Phase*2.+4.4),2.7*cos(_Phase*2.+4.4));
 // Coherent hand + shaft motion, anchored near the shoulder; title region excluded.
 float sweep=sin(_Phase*2.)*_Mop;
 float shaftX=453.-(p.y-350.)*.27;
 float shaft=(1.-smoothstep(22.,64.,abs(p.x-shaftX)))*smoothstep(320.,390.,p.y)*(1.-smoothstep(1020.,1120.,p.y));
 float hand=max(mask(p,float2(407.,452.),float2(70.,78.)),mask(p,float2(397.,608.),float2(82.,76.)));
 float arm=mask(p,float2(503.,557.),float2(132.,72.));
 float brush=mask(p,float2(159.,1150.),float2(123.,160.))*(1.-smoothstep(183.,228.,p.x));
 d+=float2((max(shaft,hand)*5.+arm*2.8+brush*7.5)*sweep,(-max(shaft,hand)*1.5-brush*1.8)*sweep);
 float2 q=(p-d)/float2(941.,1672.);float4 base=tex2D(_MainTex,float2(q.x,1.-q.y));
 float eye=max(mask(p-d,float2(397.,241.),float2(37.,23.)),mask(p-d,float2(476.,216.),float2(39.,23.)));
 return lerp(base,tex2D(_ClosedTex,float2(q.x,1.-q.y)),eye*_Blink);}
ENDCG
}
}
}