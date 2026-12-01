#version 330 core

in vec3 vColor;
in vec2 vUV;
in vec3 vLocalPos;

uniform bool uShowUV;
uniform float uTime;

uniform vec3 uSeed;            // samanta 3D pentru continente (tranzitie Tween)
uniform float uScale;          // scara continentelor (Param)
uniform float uSeaLevel;       // nivelul marii (Param)
uniform float uIceLatitude;    // latitudinea de la care incep calotele polare (Param)
uniform float uCloudDensity;   // densitatea norilor (Param)
uniform float uCloudOpacity;   // vizibilitatea norilor: 1.0 = vizibili, 0.0 = ascunsi (Tween cu Space)
uniform float uCloudSpeed;     // viteza de deplasare a norilor in timp

out vec4 FragColor;

// Hash 3D -> valoare pseudo-aleatoare in [0, 1)
float hash3(vec3 p)
{
    p = fract(p * 0.3183099 + vec3(0.11, 0.17, 0.23));
    p *= 17.0;
    return fract(p.x * p.y * p.z * (p.x + p.y + p.z));
}

// Zgomot 3D (8 colturi: interpolare pe x, apoi pe y, apoi pe z)
float valueNoise3D(vec3 p)
{
    vec3 i = floor(p);
    vec3 f = fract(p);
    vec3 u = f * f * (3.0 - 2.0 * f);

    float c000 = hash3(i + vec3(0.0, 0.0, 0.0));
    float c100 = hash3(i + vec3(1.0, 0.0, 0.0));
    float c010 = hash3(i + vec3(0.0, 1.0, 0.0));
    float c110 = hash3(i + vec3(1.0, 1.0, 0.0));

    float c001 = hash3(i + vec3(0.0, 0.0, 1.0));
    float c101 = hash3(i + vec3(1.0, 0.0, 1.0));
    float c011 = hash3(i + vec3(0.0, 1.0, 1.0));
    float c111 = hash3(i + vec3(1.0, 1.0, 1.0));

    // Interpolare pe x
    float x00 = mix(c000, c100, u.x);
    float x10 = mix(c010, c110, u.x);
    float x01 = mix(c001, c101, u.x);
    float x11 = mix(c011, c111, u.x);

    // Interpolare pe y
    float y0 = mix(x00, x10, u.y);
    float y1 = mix(x01, x11, u.y);

    // Interpolare pe z
    return mix(y0, y1, u.z);
}

// Fractal Brownian Motion 3D (5 octave)
float fbm3D(vec3 p)
{
    float sum = 0.0;
    float amplitude = 0.5;
    for (int i = 0; i < 5; i++)
    {
        sum += amplitude * valueNoise3D(p);
        p = p * 2.02 + vec3(13.1, 7.7, 5.3);
        amplitude *= 0.5;
    }
    return sum;
}

void main()
{
    if (uShowUV)
    {
        FragColor = vec4(vUV, 0.0, 1.0);
        return;
    }

    // Pozitia normalizata pe sfera unitate (evita deformarile de la polii UV)
    vec3 pos = normalize(vLocalPos);

    // Inaltimea reliefului calculata cu fbm 3D deplasat cu samanta uSeed
    float h = fbm3D(pos * uScale + uSeed);

    // Paleta de culori pentru relief
    vec3 deepOcean     = vec3(0.04, 0.16, 0.42);
    vec3 shallowOcean  = vec3(0.14, 0.48, 0.72);
    vec3 beachColor    = vec3(0.86, 0.79, 0.54);
    vec3 plainColor    = vec3(0.26, 0.62, 0.24);
    vec3 forestColor   = vec3(0.11, 0.36, 0.14);
    vec3 mountainColor = vec3(0.45, 0.42, 0.39);
    vec3 snowColor     = vec3(0.95, 0.97, 1.00);

    // 1. Ocean: mai deschis langa tarm, mai inchis in larg
    float shallowFactor = smoothstep(uSeaLevel - 0.16, uSeaLevel, h);
    vec3 oceanCol = mix(deepOcean, shallowOcean, shallowFactor);

    // 2. Uscat: plaja -> campie -> padure -> munte -> zapada (tranzitii netede cu smoothstep)
    float landBlend   = smoothstep(uSeaLevel - 0.006, uSeaLevel + 0.006, h);
    float plainBlend  = smoothstep(uSeaLevel + 0.015, uSeaLevel + 0.045, h);
    float forestBlend = smoothstep(uSeaLevel + 0.075, uSeaLevel + 0.130, h);
    float mountBlend  = smoothstep(uSeaLevel + 0.165, uSeaLevel + 0.225, h);
    float snowBlend   = smoothstep(uSeaLevel + 0.245, uSeaLevel + 0.305, h);

    vec3 landCol = beachColor;
    landCol = mix(landCol, plainColor, plainBlend);
    landCol = mix(landCol, forestColor, forestBlend);
    landCol = mix(landCol, mountainColor, mountBlend);
    landCol = mix(landCol, snowColor, snowBlend);

    vec3 surfaceColor = mix(oceanCol, landCol, landBlend);

    // 3. Calote de gheata peste latitudinea uIceLatitude, cu margine neregulata
    float latitude = abs(pos.y);
    float icePerturb = (fbm3D(pos * (uScale * 2.3) + uSeed * 1.7) - 0.5) * 0.16;
    float iceMask = smoothstep(uIceLatitude - 0.03, uIceLatitude + 0.03, latitude + icePerturb);
    vec3 iceColor = vec3(0.92, 0.96, 1.00);
    surfaceColor = mix(surfaceColor, iceColor, iceMask);

    // 4. Stratul de nori: un al doilea zgomot 3D care se misca in timp
    vec3 cloudPos = pos * (uScale * 1.35) + uSeed * 0.6 + vec3(uTime * uCloudSpeed, 0.0, -uTime * uCloudSpeed * 0.45);
    float cloudNoise = fbm3D(cloudPos);
    float threshold = 1.0 - uCloudDensity;
    float cloudMask = smoothstep(threshold - 0.08, threshold + 0.12, cloudNoise);
    vec3 cloudColor = vec3(0.98, 0.99, 1.00);

    vec3 finalColor = mix(surfaceColor, cloudColor, cloudMask * 0.85 * uCloudOpacity);

    // Inmultire cu vColor pentru umbrirea 3D a sferei
    FragColor = vec4(finalColor * vColor, 1.0);
}