// Spielerfarbe: tauscht in den blauen Bildern (_blau) die Teamfarbe gegen die eines anderen Spielers.
// Kräftiges Blau (Farbton 190 bis 260 Grad) bekommt den neuen Farbton; Schatten, Falten, Haut, Holz und Stein
// bleiben - dieselbe Regel wie blau_zu_rot in tools/bilder/uebernehmen.py, mit der die roten Bilder entstanden.

#if OPENGL
	#define SV_POSITION POSITION
	#define PS_SHADERMODEL ps_3_0
#else
	#define PS_SHADERMODEL ps_4_0
#endif

float3 Recolour;   // Farbton in Grad, Faktor der Sättigung, Faktor der Helligkeit (PlayerColours.Recolour)

Texture2D SpriteTexture;
sampler2D SpriteSampler = sampler_state
{
	Texture = <SpriteTexture>;
};

struct VertexShaderOutput
{
	float4 Position : SV_POSITION;
	float4 Color : COLOR0;
	float2 TextureCoordinates : TEXCOORD0;
};

float4 MainPS(VertexShaderOutput input) : COLOR
{
	float4 tex = tex2D(SpriteSampler, input.TextureCoordinates);
	// Vormultipliziertes Alpha: die Farbe selbst
	float3 rgb = tex.rgb / max(tex.a, 0.004);
	float high = max(rgb.r, max(rgb.g, rgb.b));
	float chroma = high - min(rgb.r, min(rgb.g, rgb.b));
	float sat = chroma / max(high, 0.004);
	// Farbton im blauen Sechstel und seinen Nachbarn; ist Blau nicht der stärkste Kanal, ist es keine Teamfarbe
	float hue = 240.0 + 60.0 * (rgb.r - rgb.g) / max(chroma, 0.004);
	// Kräftig gesättigt, oder blasser, aber farbstark: verkleinert mischt sich der Rand einer Fahne mit Holz und
	// Putz. Bläulicher Stein ist blass und dunkel, er bleibt.
	float strong = max(smoothstep(0.5, 0.6, sat), smoothstep(0.12, 0.2, chroma) * smoothstep(0.25, 0.35, sat));
	float team = step(rgb.r, rgb.b) * step(rgb.g, rgb.b) * step(190.0, hue) * step(hue, 260.0)
	           * step(0.15, high) * strong;

	float h = frac((Recolour.x + (hue - 225.0) * 0.4) / 360.0 + 1.0) * 6.0;
	float s = saturate(sat * Recolour.y);
	float v = saturate(high * Recolour.z);
	float3 pure = saturate(float3(abs(h - 3.0) - 1.0, 2.0 - abs(h - 2.0), 2.0 - abs(h - 4.0)));
	float3 dyed = v * lerp(float3(1.0, 1.0, 1.0), pure, s);

	return float4(lerp(rgb, dyed, team) * tex.a, tex.a) * input.Color;
}

technique Spielerfarbe
{
	pass P0
	{
		PixelShader = compile PS_SHADERMODEL MainPS();
	}
};
