// Jahreszeiten auf dem Boden (JZ6): zwei Durchgänge über dem fertigen Bodenshader (Boden.fx),
// damit der nicht weiter wächst und im Sommer nichts kostet - RTSGameplayScreen zeichnet sie
// nur, wenn es etwas zu zeigen gibt (SeasonLook).
//
//   Toenung  Gras im Frühling frischer, im Herbst gelb bis braun, in der Wüste im Sommer
//            strohig. Mischung "doppelt multiplizieren" (Ziel * Quelle * 2): 0,5 lässt den
//            Boden, wie er ist - so bleiben Sand, Wasser und alles Muster im Gras erhalten.
//   Decke    Laub am Boden, Schnee (fleckig über Rauschen, auf ausgetretenen Pfaden Matsch,
//            unter Bäumen dünner) und Eis auf dem Wasser: kleine Seen frieren ganz zu, große
//            Gewässer und das Meer nur am Ufer. Vormultipliziertes Alpha (BlendState.AlphaBlend).
//
// Der SpriteBatch zeichnet dasselbe Steuerbild wie für Boden.fx über die ganze Karte; Ufer
// und Strand rechnet dieser Shader mit denselben Formeln und demselben Rauschen wie Boden.fx,
// damit Eis und Schnee genau an der Wasserlinie aneinanderstoßen.

#if OPENGL
	#define SV_POSITION POSITION
	#define PS_SHADERMODEL ps_3_0
#else
	#define PS_SHADERMODEL ps_4_0
#endif

float2 MapTiles;      // Kartengröße in Kacheln
float SnowScale;      // Schneebild-Koordinate je Kachel
float IceScale;       // Eisbild-Koordinate je Kachel
float LeafScale;      // Laubbild-Koordinate je Kachel
float SlushScale;     // Matschbild-Koordinate je Kachel

// Das Aussehen der Jahreszeit (SeasonLook im Spiel), je 0 bis 1
float Green;
float Autumn;
float Dry;
float Snow;
float Ice;
float Litter;

// Ob die Bilder da sind (1) - sonst stehen einfache Farben dafür
float HasIce;
float HasLeaves;
float HasSlush;

Texture2D SpriteTexture;   // das Steuerbild: r Sand, g Wasser, b Tiefe
sampler2D ControlSampler = sampler_state
{
	Texture = <SpriteTexture>;
};

Texture2D LiveTexture;     // r ausgetreten, g Wald (wie Boden.fx)
sampler2D LiveSampler = sampler_state
{
	Texture = <LiveTexture>;
	AddressU = Clamp;
	AddressV = Clamp;
	MagFilter = Linear;
	MinFilter = Linear;
	MipFilter = Point;
};

Texture2D LakeTexture;     // r: das Gewässer friert ganz zu (ein Texel je Kachel)
sampler2D LakeSampler = sampler_state
{
	Texture = <LakeTexture>;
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

Texture2D SnowTexture;
sampler2D SnowSampler = sampler_state
{
	Texture = <SnowTexture>;
	AddressU = Wrap;
	AddressV = Wrap;
	MagFilter = Linear;
	MinFilter = Linear;
	MipFilter = Linear;
};

Texture2D IceTexture;
sampler2D IceSampler = sampler_state
{
	Texture = <IceTexture>;
	AddressU = Wrap;
	AddressV = Wrap;
	MagFilter = Linear;
	MinFilter = Linear;
	MipFilter = Linear;
};

Texture2D LeafTexture;
sampler2D LeafSampler = sampler_state
{
	Texture = <LeafTexture>;
	AddressU = Wrap;
	AddressV = Wrap;
	MagFilter = Linear;
	MinFilter = Linear;
	MipFilter = Linear;
};

Texture2D SlushTexture;
sampler2D SlushSampler = sampler_state
{
	Texture = <SlushTexture>;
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

// Was Boden.fx an dieser Stelle zeichnet, soweit die Jahreszeit es braucht.
// VERTRAG (gleiche Formeln wie MainPS in Boden.fx):
// - nl, nm, nf: NoiseSampler bei tile * 0.0104, tile * 0.042 + 0.31, tile * 0.18 + 0.57;
// - forest = smoothstep(0.25, 0.75, live.g + (nm.a - 0.5) * 0.4);
// - wear = saturate(live.r * 1.3 + (nf.r - 0.5) * 0.6 * saturate(live.r * 4.0));
// - sand = smoothstep(0.45, 0.55, saturate(ctrl.r + ctrl.g) + (nm.b - 0.5) * 0.35 + (nf.b - 0.5) * 0.14);
// - wet = smoothstep(0.25, 0.47, ctrl.g + (nf.a - 0.5) * 0.08);
// - wv = ctrl.g + (nm.a - 0.5) * 0.22 + (nf.r - 0.5) * 0.06; water = smoothstep(0.49, 0.52, wv);
// - depth = saturate(ctrl.b * 1.2 + (wv - 0.5) * 1.6).
struct Ground
{
	float2 tile;
	float4 nl;
	float4 nm;
	float4 nf;
	float forest;
	float wear;
	float sand;
	float wet;
	float water;
	float depth;
};

Ground Read(float2 uv)
{
	Ground o;
	float4 ctrl = tex2D(ControlSampler, uv);
	float4 live = tex2D(LiveSampler, uv);
	o.tile = uv * MapTiles;
	o.nl = tex2D(NoiseSampler, o.tile * 0.0104);
	o.nm = tex2D(NoiseSampler, o.tile * 0.042 + 0.31);
	o.nf = tex2D(NoiseSampler, o.tile * 0.18 + 0.57);
	o.forest = smoothstep(0.25, 0.75, live.g + (o.nm.a - 0.5) * 0.4);
	o.wear = saturate(live.r * 1.3 + (o.nf.r - 0.5) * 0.6 * saturate(live.r * 4.0));
	o.sand = smoothstep(0.45, 0.55, saturate(ctrl.r + ctrl.g) + (o.nm.b - 0.5) * 0.35 + (o.nf.b - 0.5) * 0.14);
	o.wet = smoothstep(0.25, 0.47, ctrl.g + (o.nf.a - 0.5) * 0.08);
	float wv = ctrl.g + (o.nm.a - 0.5) * 0.22 + (o.nf.r - 0.5) * 0.06;
	o.water = smoothstep(0.49, 0.52, wv);
	o.depth = saturate(ctrl.b * 1.2 + (wv - 0.5) * 1.6);
	return o;
}

// --- Tönung ---------------------------------------------------------------------------
// VERTRAG: Ergebnis rgb = 0,5 * Faktor, a = 1. Faktor 1 auf Sand und Wasser; auf der Wiese
// (Anteil (1 - sand) * (1 - water)) das Produkt aus
//   lerp(1, float3(1.07, 1.17, 0.86), Green),
//   lerp(1, herbst, Autumn * 0.85) mit herbst fleckig zwischen float3(1.16, 0.96, 0.66) und
//   float3(1.06, 0.86, 0.7) (nm.g), auf ausgetretenem Boden schwächer,
//   lerp(1, float3(1.17, 1.03, 0.7), Dry * 0.8),
// begrenzt auf 0 bis 2.
float4 TintPS(VertexShaderOutput input) : COLOR
{
	Ground o = Read(input.TextureCoordinates);
	float meadow = (1.0 - o.sand) * (1.0 - o.water);
	float3 herbst = lerp(float3(1.16, 0.96, 0.66), float3(1.06, 0.86, 0.7), smoothstep(0.3, 0.7, o.nm.g));
	float3 f = lerp(float3(1.0, 1.0, 1.0), float3(1.07, 1.17, 0.86), Green);
	f *= lerp(float3(1.0, 1.0, 1.0), herbst, Autumn * 0.85 * (1.0 - o.wear * 0.6));
	f *= lerp(float3(1.0, 1.0, 1.0), float3(1.17, 1.03, 0.7), Dry * 0.8);
	f = lerp(float3(1.0, 1.0, 1.0), clamp(f, 0.0, 2.0), meadow);
	return float4(f * 0.5, 1.0);
}

// --- Decke ----------------------------------------------------------------------------
// Laub: Farbe aus dem Laubbild oder warmen Brauntönen, im Wald dicht, sonst in Flecken.
float3 LeafColour(Ground o)
{
	float3 bild = tex2D(LeafSampler, o.tile * LeafScale).rgb;
	float3 einfach = lerp(lerp(float3(0.5, 0.3, 0.14), float3(0.68, 0.5, 0.22), o.nf.g),
	                      float3(0.4, 0.31, 0.2), smoothstep(0.6, 0.9, o.nf.a));
	return lerp(einfach, bild, HasLeaves);
}

float3 IceColour(Ground o)
{
	float3 bild = tex2D(IceSampler, o.tile * IceScale).rgb;
	float3 einfach = lerp(float3(0.62, 0.76, 0.84), float3(0.8, 0.88, 0.92), o.nf.g)
	               - (1.0 - smoothstep(0.0, 0.02, abs(o.nm.r - 0.5))) * 0.12;   // Risse
	float3 c = lerp(einfach, bild, HasIce);
	// Tiefes Eis dunkler, Schnee weht darüber
	c *= 1.0 - o.depth * 0.15;
	return c;
}

// VERTRAG: Ergebnis vormultipliziert (rgb * a, a), Schichten von unten: Laub, Schnee (an Land),
// Eis (im Wasser, Anteil water).
// - Laub: Menge = Litter * saturate(forest * 1.1 + smoothstep(0.45, 0.75, nm.g * 0.5 + nf.r * 0.5) * 0.55)
//   * (1 - sand * 0.8); Deckung = smoothstep(s - 0.1, s + 0.1, Menge) * 0.9 mit
//   s = nf.b * 0.75 + nm.r * 0.25 - fein verstreut, der Boden scheint durch.
// - Schnee: Flecken p = nl.b * 0.45 + nm.r * 0.35 + nf.g * 0.2; Deckung = smoothstep(p - 0.06,
//   p + 0.06, Snow * 1.15 - 0.075 - forest * 0.12 - wet * 0.3). Bei Snow 1 fast überall, bei
//   0 nirgends. Auf ausgetretenem Boden (smoothstep(0.15, 0.6, wear)) Matsch statt Schnee.
// - Eis: zu = lake + (1 - lake) * (1 - smoothstep(0.15, 0.5, depth + (nm.b - 0.5) * 0.3));
//   Menge = Ice * (1.7 - depth * 0.6) für Seen (das Flache friert zuerst und taut zuletzt; bei
//   Ice 1 überall mindestens 1.1, also ganz zu - sonst blieben tiefe Stellen als Löcher offen),
//   sonst Ice * zu; Deckung = smoothstep(q - 0.05, q + 0.05, Menge) mit q = nm.a * 0.5 + nf.r * 0.5,
//   bei Ice 0 nichts.
float4 CoverPS(VertexShaderOutput input) : COLOR
{
	float2 uv = input.TextureCoordinates;
	Ground o = Read(uv);

	// Laub
	float menge = Litter * saturate(o.forest * 1.1 + smoothstep(0.45, 0.75, o.nm.g * 0.5 + o.nf.r * 0.5) * 0.55)
	            * (1.0 - o.sand * 0.8);
	float s = o.nf.b * 0.75 + o.nm.r * 0.25;
	float aLeaf = Litter > 0.0 ? smoothstep(s - 0.1, s + 0.1, menge) * 0.9 : 0.0;
	float4 land = float4(LeafColour(o), 1.0) * aLeaf;

	// Schnee mit sanften Wellen (Licht von links oben wie im Boden)
	float p = o.nl.b * 0.45 + o.nm.r * 0.35 + o.nf.g * 0.2;
	float aSnow = Snow > 0.0
	            ? smoothstep(p - 0.06, p + 0.06, Snow * 1.15 - 0.075 - o.forest * 0.12 - o.wet * 0.3)
	            : 0.0;
	float3 schnee = tex2D(SnowSampler, o.tile * SnowScale).rgb;
	float hx = tex2D(NoiseSampler, (o.tile + float2(0.7, 0.0)) * 0.0104).r - o.nl.r;
	float hy = tex2D(NoiseSampler, (o.tile + float2(0.0, 0.7)) * 0.0104).r - o.nl.r;
	schnee *= clamp(1.0 - (hx + hy) * 1.5, 0.9, 1.08);
	// Unter den Kronen bläulicher Schatten
	schnee = lerp(schnee, schnee * float3(0.84, 0.89, 0.98), o.forest * 0.4);
	float3 matsch = lerp(schnee * float3(0.62, 0.58, 0.52) * (0.85 + o.nf.g * 0.2),
	                     tex2D(SlushSampler, o.tile * SlushScale).rgb, HasSlush);
	schnee = lerp(schnee, matsch, smoothstep(0.15, 0.6, o.wear));
	land = float4(schnee, 1.0) * aSnow + land * (1.0 - aSnow);

	// Eis
	float lake = tex2D(LakeSampler, uv).r;
	float zu = lake + (1.0 - lake) * (1.0 - smoothstep(0.15, 0.5, o.depth + (o.nm.b - 0.5) * 0.3));
	float eisMenge = lerp(Ice * zu, Ice * (1.7 - o.depth * 0.6), lake);
	float q = o.nm.a * 0.5 + o.nf.r * 0.5;
	float aIce = Ice > 0.0 ? smoothstep(q - 0.05, q + 0.05, eisMenge) : 0.0;
	float3 eis = IceColour(o);
	// Schnee weht in Flecken über das Eis
	eis = lerp(eis, schnee, Snow * 0.35 * smoothstep(0.45, 0.7, o.nm.g));
	float4 wasser = float4(eis, 1.0) * aIce;

	return lerp(land, wasser, o.water);
}

technique Toenung
{
	pass P0
	{
		PixelShader = compile PS_SHADERMODEL TintPS();
	}
};

technique Decke
{
	pass P0
	{
		PixelShader = compile PS_SHADERMODEL CoverPS();
	}
};
