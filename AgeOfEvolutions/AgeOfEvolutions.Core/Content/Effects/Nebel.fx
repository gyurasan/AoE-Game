// Nebel des Krieges als ziehender Nebel (Nutzer 2026-12-13: „Der "Nebel des Krieges" oder halt
// der Teil der Grossen Karte der Schwarz ist, können wir den Teil als animierten Nebel
// darstellen?“): nie Gesehenes liegt unter dichtem Nebel, der langsam mit dem Wind zieht und
// dabei quillt, statt unter Schwarz; seine Kante franst aus und wandert mit. Einmal Gesehenes,
// das gerade niemand sieht, bleibt abgedunkelt wie bisher; darüber treiben dünne Fetzen.
// Volumen: die Dichte ist eine Höhe - Schwaden zum Licht (oben links) hell, abgewandt und in den
// Tälern dunkler; Fetzen und die ganze Nebelbank werfen Schatten nach unten rechts.
//
// Der SpriteBatch zeichnet die Nebelmaske (ein Texel je Kachel, weichgezeichnet) über die ganze
// Karte: r = nie entdeckt (0 bis 1), g = gerade nicht sichtbar (0 bis 1, auch wo nie entdeckt).
// Das Rauschbild ist ein eigenes, weiches (vier Kanäle, kachelbar, nur grobe Oktaven). Ausgabe mit
// vormultipliziertem Alpha (BlendState.AlphaBlend).
//
// VERTRAG (RTSGameplayScreen.DrawFog):
// - r = 0 und g = 0 (frei sichtbar): nichts, nur am Rand der Schatten der Nebelbank (bis 38 %);
// - r = 0, g = 1 (bekannt, nicht sichtbar): Schwarz mit Deckkraft Darken, darüber Fetzen mit
//   höchstens 22 % Deckkraft;
// - r = 1 (nie entdeckt): deckend Nebel (Alpha 1) - kein Bildpunkt der Karte scheint durch;
// - der Nebel hängt an der Karte (Kachelkoordinaten) und bewegt sich mit Time: er zieht mit
//   Drift (drei Schichten, rund 0,4 bis 0,8 Kacheln je Sekunde) und ändert dabei seine Form.

#if OPENGL
	#define SV_POSITION POSITION
	#define PS_SHADERMODEL ps_3_0
#else
	#define PS_SHADERMODEL ps_4_0
#endif

float2 MapTiles;   // Kartengröße in Kacheln
float Time;        // Sekunden (Animationszeit)
float2 Drift;      // Windrichtung, Einheitsvektor
float Darken;      // Deckkraft der Abdunklung des bekannten, nicht sichtbaren Lands

Texture2D SpriteTexture;   // die Nebelmaske
sampler2D MaskSampler = sampler_state
{
	Texture = <SpriteTexture>;
	AddressU = Clamp;
	AddressV = Clamp;
	MagFilter = Linear;
	MinFilter = Linear;
	MipFilter = Point;
};

Texture2D NoiseTexture;
sampler2D NoiseSampler = sampler_state
{
	Texture = <NoiseTexture>;
	AddressU = Wrap;
	AddressV = Wrap;
	MagFilter = Linear;
	MinFilter = Linear;
	MipFilter = Linear;
};

struct VertexShaderOutput
{
	float4 Position : SV_POSITION;
	float4 Color : COLOR0;
	float2 TextureCoordinates : TEXCOORD0;
};

// Tempo des Nebels: 30 % langsamer als die erste Fassung (Nutzer 2026-12-13: „der nebel sollte
// 30% langsamer sich bewegen“)
static const float TEMPO = 0.7;

// Größe der Schwaden: 1,7-mal so groß wie die erste Fassung (Nutzer 2026-12-13: „die "Wolken"
// etwas grösser sein etwas 40%“, dann „Nebel grösser und weicher“ (2,0), dann „Da der Nebel
// weicher ist kannst du wieder leicht verkleinern“) - das Muster wird gestreckt, das Tempo in
// Kacheln je Sekunde bleibt
static const float GROESSE = 1.7;

// Drei weiche Schichten, die verschieden schnell und leicht verschieden gerichtet mit dem Wind
// ziehen (rund 0,4, 0,6 und 0,8 Kacheln je Sekunde): weil sie übereinander weggleiten, ändern
// die Schwaden laufend ihre Form, bleiben aber von Bild zu Bild wiederzuerkennen.
// Rückgabe: x = Dichte des Grundnebels, y = helle Fetzen obenauf, je 0 bis 1
float2 Fog(float2 tile)
{
	tile /= GROESSE;
	float2 wind = Drift * Time * TEMPO / GROESSE;
	float2 quer = float2(-Drift.y, Drift.x) * Time * TEMPO / GROESSE;
	float a = tex2D(NoiseSampler, tile * 0.02 - wind * 0.012).r;
	float b = tex2D(NoiseSampler, tile * 0.035 - wind * 0.031 + quer * 0.008 + (a - 0.5) * 0.08).g;
	float c = tex2D(NoiseSampler, tile * 0.07 - wind * 0.084 - quer * 0.014).b;
	return float2(a * 0.6 + b * 0.4, smoothstep(0.4, 0.95, c * 0.6 + b * 0.4));
}

// Richtung zum Licht (oben links), in Kacheln
static const float2 LICHT = float2(-0.7071, -0.7071);

// Wölbung der Schwaden: aus der Dichte eine Höhe, rundlich wie Haufenwolken
float Puff(float d)
{
	return smoothstep(0.1, 0.95, d);
}

float4 FogPS(VertexShaderOutput input) : COLOR
{
	float2 uv = input.TextureCoordinates;
	float4 m = tex2D(MaskSampler, uv);
	float2 tile = uv * MapTiles;
	float2 f = Fog(tile);
	// Licht über dieselbe Strecke im Muster, wie groß die Schwaden auch sind
	float2 zumLicht = Fog(tile + LICHT * 0.8 * GROESSE);
	float2 vomLicht = Fog(tile - LICHT * 0.8 * GROESSE);
	float hoehe = Puff(f.x);
	// Volumen: die dem Licht zugewandte Seite einer Schwade hell, die abgewandte und die Täler
	// dazwischen im Schatten
	float licht = saturate(0.5 + (vomLicht.x - zumLicht.x) * 1.1);
	float3 tal = float3(0.58, 0.61, 0.67);
	float3 kuppe = float3(0.95, 0.96, 0.97);
	float3 farbe = lerp(tal, kuppe, saturate(hoehe * 0.7 + licht * 0.3)) * (0.93 + 0.12 * licht);
	// die Fetzen obenauf werfen einen weichen Schatten nach unten rechts auf den Grundnebel
	farbe *= 1.0 - 0.08 * zumLicht.y;
	float3 fetzen = float3(0.97, 0.97, 0.98);
	farbe = saturate(lerp(farbe, fetzen, f.y * 0.3));
	// die Grenze franst aus und zieht mit dem Nebel
	float nebel = smoothstep(0.3, 0.85, m.r + (f.x - 0.5) * 0.5 + f.y * 0.12);
	// die Nebelbank wirft ihren Schatten nach unten rechts auf das sichtbare Land
	float mLicht = tex2D(MaskSampler, uv + LICHT * 1.6 / MapTiles).r;
	float wurf = 0.38 * smoothstep(0.3, 0.85, mLicht + (zumLicht.x - 0.5) * 0.5);
	// von unten nach oben, vormultipliziert: Abdunklung des bekannten Lands und Schatten der
	// Nebelbank, darüber dünne Fetzen, die über das Bekannte treiben, zuoberst der Nebel
	float dunkel = 1.0 - (1.0 - Darken * m.g) * (1.0 - wurf);
	float dunst = 0.22 * f.y * m.g;
	float3 c = fetzen * dunst;
	float a = dunst + dunkel * (1.0 - dunst);
	c = farbe * nebel + c * (1.0 - nebel);
	a = nebel + a * (1.0 - nebel);
	return float4(c, a);
}

technique Nebel
{
	pass P0
	{
		PixelShader = compile PS_SHADERMODEL FogPS();
	}
};
