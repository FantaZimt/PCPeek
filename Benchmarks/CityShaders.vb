Namespace Benchmarks
    ''' <summary>The programs that run on the graphics card and draw the city. Written in GLSL.</summary>
    Friend Module CityShaders
        ''' <summary>Houses per side of the visible square. The square moves along with the camera.</summary>
        Public Const GridSize As Integer = 84
        ''' <summary>Every house is built from three blocks on top of each other.</summary>
        Public Const BlocksPerHouse As Integer = 3
        Public Const CubePoints As Integer = 36
        Public Const SpherePoints As Integer = 16 * 8 * 6
        Public Const VehicleCount As Integer = 9000
        Public Const LampCount As Integer = 40

        Private Const Shared_ As String = "
const float PITCH = 15.0;
const int GRID = 84;
const int LAMPS = 40;
uniform vec3 uCamera;
uniform float uTime;
uniform vec3 uSun;
float hash(vec2 p) { vec3 q = fract(vec3(p.xyx) * 0.1031); q += dot(q, q.yzx + 33.33); return fract((q.x + q.y) * q.z); }
float noise(vec2 p) { vec2 i = floor(p), f = fract(p); f = f * f * (3.0 - 2.0 * f);
  return mix(mix(hash(i), hash(i + vec2(1, 0)), f.x), mix(hash(i + vec2(0, 1)), hash(i + vec2(1, 1)), f.x), f.y); }
vec3 haze(vec3 d) {
  float h = max(d.y, 0.0);
  vec3 c = mix(vec3(0.62, 0.23, 0.10), vec3(0.10, 0.07, 0.17), smoothstep(0.0, 0.22, h));
  c = mix(c, vec3(0.012, 0.018, 0.05), smoothstep(0.15, 0.7, h));
  float s = max(dot(d, uSun), 0.0);
  return c + vec3(1.0, 0.45, 0.16) * pow(s, 10.0) * 0.5;
}
vec3 sky(vec3 d) { return haze(d) + vec3(1.0, 0.45, 0.16) * pow(max(dot(d, uSun), 0.0), 700.0) * 14.0; }
vec3 lampPlace(int i) {
  float z = (floor(-uCamera.z / 16.0) + float(i / 2) - 2.0) * 16.0;
  return vec3((i % 2 == 0) ? -6.2 : 6.2, 5.2, -z);
}
vec3 lampColor(int i) {
  int n = int(floor(-uCamera.z / 16.0)) + i / 2;
  return ((n + i) % 2 == 0) ? vec3(1.0, 0.42, 0.12) : vec3(0.15, 0.62, 1.0);
}
"

        Public Const HouseVertex As String = Shared_ & "
uniform mat4 uView;
out vec3 vPlace; flat out vec3 vNormal; flat out vec4 vHouse; out vec3 vLocal; flat out vec3 vSize;
void main() {
  int block = gl_InstanceID % 3, n = gl_InstanceID / 3;
  vec2 cell = vec2(n % GRID, n / GRID) - float(GRID / 2) + floor(uCamera.xz / PITCH + 0.5);
  float a = hash(cell), b = hash(cell + 17.3), c = hash(cell + 91.7);
  bool isStreet = mod(cell.x, 6.0) == 0.0 || mod(cell.y, 7.0) == 0.0;
  float total = 9.0 + 26.0 * b + 75.0 * pow(c, 6.0) * smoothstep(1.0, 4.0, abs(cell.x));
  float from = (block == 0) ? 0.0 : total * (0.45 + 0.27 * float(block - 1));
  float to = total * (0.45 + 0.27 * float(block));
  float width = (5.6 + 1.2 * a) * (1.0 - 0.2 * float(block));
  if (isStreet) { from = -2.0; to = -1.0; width = 0.0; }
  int face = gl_VertexID / 6, corner = gl_VertexID % 6;
  vec2 q = vec2((corner == 1 || corner == 2 || corner == 4) ? 1.0 : -1.0, (corner == 2 || corner == 4 || corner == 5) ? 1.0 : -1.0);
  float side = (face % 2 == 0) ? 1.0 : -1.0;
  vec3 p, normal;
  if (face < 2) { normal = vec3(side, 0, 0); p = vec3(side, q.y, q.x); }
  else if (face < 4) { normal = vec3(0, side, 0); p = vec3(q.x, side, q.y); }
  else { normal = vec3(0, 0, side); p = vec3(q.x, q.y, side); }
  vSize = vec3(width, (to - from) * 0.5, width * (0.8 + 0.2 * b));
  vLocal = p * vSize;
  vPlace = vLocal + vec3(cell.x * PITCH, (to + from) * 0.5, cell.y * PITCH);
  vNormal = normal; vHouse = vec4(a, b, c, float(block));
  gl_Position = uView * vec4(vPlace, 1.0);
}"

        Public Const VehicleVertex As String = Shared_ & "
uniform mat4 uView;
out vec3 vPlace; out vec3 vNormal; flat out vec3 vGlow;
void main() {
  int cellId = gl_VertexID / 6, corner = gl_VertexID % 6;
  vec2 q = vec2(cellId % 16, cellId / 16) + vec2((corner == 1 || corner == 2 || corner == 4) ? 1.0 : 0.0, (corner == 2 || corner == 4 || corner == 5) ? 1.0 : 0.0);
  float around = q.x / 16.0 * 6.2831853, up = q.y / 8.0 * 3.1415927;
  vec3 n = vec3(sin(up) * cos(around), cos(up), sin(up) * sin(around));
  vec3 size, center;
  if (gl_InstanceID < LAMPS) {
    center = lampPlace(gl_InstanceID); size = vec3(0.17); vGlow = lampColor(gl_InstanceID) * 14.0;
  } else {
    float id = float(gl_InstanceID);
    float a = hash(vec2(id, 1.0)), b = hash(vec2(id, 7.0)), c = hash(vec2(id, 19.0)), d = hash(vec2(id, 31.0));
    float way = (b < 0.5) ? -1.0 : 1.0, speed = (9.0 + 16.0 * c) * way;
    float lane = way * (1.3 + 3.6 * d), height = 1.2 + floor(a * 6.0) * 3.4;
    vGlow = (way > 0.0) ? vec3(5.0, 4.3, 3.2) : vec3(6.5, 0.9, 0.25);
    if (gl_InstanceID % 3 != 0) {
      float street = (floor(hash(vec2(id, 43.0)) * 7.0) - 3.0 + floor(uCamera.x / (6.0 * PITCH) + 0.5)) * 6.0 * PITCH;
      float z = mod(hash(vec2(id, 53.0)) * 700.0 + uTime * speed - uCamera.z, 700.0) - 350.0 + uCamera.z;
      center = vec3(street + lane, height, z); size = vec3(0.07, 0.045, 0.9);
    } else {
      float street = (floor(hash(vec2(id, 43.0)) * 7.0) - 3.0 + floor(uCamera.z / (7.0 * PITCH) + 0.5)) * 7.0 * PITCH;
      float x = mod(hash(vec2(id, 53.0)) * 700.0 + uTime * speed - uCamera.x, 700.0) - 350.0 + uCamera.x;
      center = vec3(x, height + 1.7, street + lane); size = vec3(0.9, 0.045, 0.07);
    }
    if (distance(center, uCamera) < 7.0) size = vec3(0.0);
  }
  vPlace = center + n * size; vNormal = normalize(n / max(size, vec3(0.001)));
  gl_Position = uView * vec4(vPlace, 1.0);
}"

        Public Const GroundVertex As String = Shared_ & "
uniform mat4 uView;
out vec3 vPlace;
void main() {
  vec2 q = vec2((gl_VertexID == 1 || gl_VertexID == 2 || gl_VertexID == 4) ? 1.0 : -1.0, (gl_VertexID == 2 || gl_VertexID == 4 || gl_VertexID == 5) ? 1.0 : -1.0);
  vPlace = vec3(uCamera.x + q.x * 700.0, 0.0, uCamera.z + q.y * 700.0);
  gl_Position = uView * vec4(vPlace, 1.0);
}"

        Public Const ShadowFragment As String = "void main() { }"

        ' Light from the low sun with soft shadows, and from every street lamp.
        Private Const Lighting As String = "
uniform sampler2DShadow uShadow;
uniform mat4 uSunView;
float sunlight(vec3 p, vec3 n) {
  vec4 s = uSunView * vec4(p + n * 0.12, 1.0);
  vec3 c = s.xyz * 0.5 + 0.5;
  if (c.x < 0.0 || c.y < 0.0 || c.x > 1.0 || c.y > 1.0) return 1.0;
  float turn = hash(gl_FragCoord.xy) * 6.2831853, sum = 0.0;
  for (int i = 0; i < 16; i++) {
    float r = sqrt((float(i) + 0.5) / 16.0) * 0.0011, a = float(i) * 2.3999632 + turn;
    sum += texture(uShadow, vec3(c.xy + vec2(cos(a), sin(a)) * r, c.z - 0.0006));
  }
  return sum / 16.0;
}
vec3 shade(vec3 p, vec3 n, vec3 albedo, float gloss) {
  vec3 view = normalize(uCamera - p);
  vec3 light = albedo * mix(vec3(0.05, 0.035, 0.04), vec3(0.06, 0.07, 0.14), n.y * 0.5 + 0.5);
  float facing = max(dot(n, uSun), 0.0);
  if (facing > 0.0) light += albedo * vec3(3.2, 1.45, 0.62) * facing * sunlight(p, n);
  for (int i = 0; i < LAMPS; i++) {
    vec3 to = lampPlace(i) - p; float d2 = dot(to, to);
    vec3 l = to / sqrt(d2), h = normalize(l + view);
    float fall = 26.0 / (1.0 + d2) * smoothstep(1600.0, 200.0, d2);
    light += lampColor(i) * fall * max(dot(n, l), 0.0) * (albedo + gloss * pow(max(dot(n, h), 0.0), 60.0) * 2.0);
  }
  return light;
}
"

        Public Const HouseFragment As String = Shared_ & Lighting & "
in vec3 vPlace; flat in vec3 vNormal; flat in vec4 vHouse; in vec3 vLocal; flat in vec3 vSize;
layout(location = 0) out vec4 oColor; layout(location = 1) out vec4 oSurface;
void main() {
  vec3 albedo = mix(vec3(0.10, 0.11, 0.13), vec3(0.20, 0.17, 0.15), vHouse.x);
  vec3 glow = vec3(0.0); float mirror = 0.06;
  float edge = vSize.y - vLocal.y;
  if (abs(vNormal.y) < 0.5) {
    vec2 uv = vec2(abs(vNormal.x) > 0.5 ? vLocal.z : vLocal.x, vPlace.y) / vec2(0.95, 1.25);
    vec2 cell = floor(uv), f = fract(uv), w = fwidth(uv);
    float far = smoothstep(0.35, 1.1, max(w.x, w.y));
    vec2 frame = smoothstep(vec2(0.10) - w, vec2(0.10) + w, f) * smoothstep(vec2(0.90) + w, vec2(0.90) - w, f);
    float window = mix(frame.x * frame.y, 0.64, far);
    float r = hash(cell + vHouse.xy * 311.0 + vNormal.xz * 7.0 + vHouse.w * 13.0);
    float floorOn = step(0.35, hash(vec2(cell.y, vHouse.y * 97.0)));
    float on = mix(step(0.62, r) * floorOn, 0.25, far);
    vec3 tone = (r > 0.93) ? vec3(0.35, 0.65, 1.0) : vec3(1.0, 0.62, 0.28);
    float room = (0.35 + 0.65 * f.y) * (0.75 + 0.25 * step(0.5, fract(f.x * 2.0 + r * 9.0)));
    glow = tone * window * on * mix((0.12 + 0.95 * pow(fract(r * 57.0), 2.0)) * room, 0.45, far);
    albedo = mix(albedo, vec3(0.02, 0.025, 0.035), window);
    mirror = mix(0.06, 0.5, window * (1.0 - on * 0.6));
    if (vHouse.z > 0.55 && edge < 0.28) { glow = ((vHouse.x < 0.55) ? vec3(1.0, 0.36, 0.09) : vec3(0.10, 0.60, 1.0)) * 5.0; }
  }
  oColor = vec4(shade(vPlace, vNormal, albedo, mirror) + glow, 1.0);
  oSurface = vec4(vNormal, mirror);
}"

        Public Const VehicleFragment As String = Shared_ & "
in vec3 vPlace; in vec3 vNormal; flat in vec3 vGlow;
layout(location = 0) out vec4 oColor; layout(location = 1) out vec4 oSurface;
void main() { oColor = vec4(vGlow, 1.0); oSurface = vec4(normalize(vNormal), 0.0); }"

        Public Const GroundFragment As String = Shared_ & Lighting & "
in vec3 vPlace;
layout(location = 0) out vec4 oColor; layout(location = 1) out vec4 oSurface;
void main() {
  vec2 p = vPlace.xz;
  float grain = noise(p * 9.0) * 0.5 + noise(p * 23.0) * 0.5;
  float wet = smoothstep(0.38, 0.62, noise(p * 0.22) * 0.65 + noise(p * 0.9) * 0.35);
  vec3 albedo = vec3(0.045, 0.047, 0.055) * (0.7 + 0.6 * grain) * mix(1.0, 0.5, wet);
  float street = abs(mod(p.x + 3.0 * PITCH, 6.0 * PITCH) - 3.0 * PITCH);
  float wide = fwidth(street) + 0.01;
  float line = smoothstep(0.09 + wide, 0.09, abs(street - 0.25)) + smoothstep(0.08 + wide, 0.08, abs(street - 5.0)) ;
  if (street < 7.0) albedo = mix(albedo, vec3(0.5, 0.42, 0.3), clamp(line, 0.0, 1.0) * 0.7 * exp(-distance(vPlace, uCamera) * 0.01));
  vec2 slope = vec2(noise(p * 3.0 + uTime * 0.6), noise(p * 3.0 + 40.0 - uTime * 0.5)) - 0.5;
  vec3 n = normalize(vec3(slope.x * 0.03, 1.0, slope.y * 0.03) + vec3(grain - 0.5, 0.0, 0.5 - grain) * 0.12 * (1.0 - wet));
  float mirror = mix(0.25, 0.9, wet);
  oColor = vec4(shade(vPlace, n, albedo, mirror), 1.0);
  oSurface = vec4(n, mirror);
}"

        Public Const ScreenVertex As String = "
out vec2 vUv;
void main() { vUv = vec2((gl_VertexID == 1) ? 2.0 : 0.0, (gl_VertexID == 2) ? 2.0 : 0.0); gl_Position = vec4(vUv * 2.0 - 1.0, 0.0, 1.0); }"

        ' Reflections, darker corners, and sunlight that becomes visible in the haze.
        Public Const EffectsFragment As String = Shared_ & "
in vec2 vUv; out vec4 oColor;
uniform sampler2D uColor, uSurface, uDepth;
uniform sampler2DShadow uShadow;
uniform mat4 uView, uInverse, uSunView;
vec3 placeAt(vec2 uv) { vec4 p = uInverse * vec4(vec3(uv, textureLod(uDepth, uv, 0.0).r) * 2.0 - 1.0, 1.0); return p.xyz / p.w; }
float depthOf(vec3 p) { return dot(p - uCamera, p - uCamera); }
vec3 reflection(vec3 p, vec3 d, float jitter) {
  float t = 0.25 + 0.3 * jitter, last = 0.0;
  for (int i = 0; i < 72; i++) {
    vec3 q = p + d * t; vec4 s = uView * vec4(q, 1.0);
    if (s.w <= 0.0) break;
    vec2 uv = s.xy / s.w * 0.5 + 0.5;
    if (uv.x < 0.0 || uv.y < 0.0 || uv.x > 1.0 || uv.y > 1.0) break;
    float seen = length(placeAt(uv) - uCamera), own = length(q - uCamera);
    if (own > seen && own - seen < 0.6 + t * 0.12) {
      float a = last, b = t;
      for (int k = 0; k < 6; k++) { float m = (a + b) * 0.5; vec3 r = p + d * m; vec4 e = uView * vec4(r, 1.0); uv = e.xy / e.w * 0.5 + 0.5;
        if (length(r - uCamera) > length(placeAt(uv) - uCamera)) b = m; else a = m; }
      vec2 rim = smoothstep(vec2(0.0), vec2(0.08), uv) * smoothstep(vec2(1.0), vec2(0.92), uv);
      return mix(sky(d) * 0.5, min(textureLod(uColor, uv, 0.0).rgb, vec3(9.0)), rim.x * rim.y);
    }
    last = t; t += 0.22 + t * 0.07;
  }
  return sky(d) * 0.5;
}
void main() {
  float depth = textureLod(uDepth, vUv, 0.0).r;
  float jitter = hash(gl_FragCoord.xy + fract(uTime) * 61.0);
  vec3 p = placeAt(vUv), to = p - uCamera; float far = length(to); vec3 d = to / far;
  vec3 color;
  if (depth >= 1.0) { color = sky(d); far = 420.0; }
  else {
    color = textureLod(uColor, vUv, 0.0).rgb;
    vec4 surface = textureLod(uSurface, vUv, 0.0); vec3 n = normalize(surface.xyz);
    float open = 0.0;
    for (int i = 0; i < 20; i++) {
      float a = (float(i) + jitter) * 2.3999632, z = 1.0 - (float(i) + 0.5) / 20.0, r = sqrt(1.0 - z * z);
      vec3 s = vec3(cos(a) * r, sin(a) * r, z); s *= sign(dot(s, n)) * 1.6 * (0.15 + 0.85 * fract(float(i) * 0.618 + jitter));
      vec4 e = uView * vec4(p + n * 0.05 + s, 1.0);
      vec3 seen = placeAt(e.xy / e.w * 0.5 + 0.5);
      float gap = length(p + s - uCamera) - length(seen - uCamera);
      open += (gap > 0.04 && gap < 2.5) ? 0.0 : 1.0;
    }
    color *= mix(0.35, 1.0, open / 20.0);
    if (surface.w > 0.03) {
      float fresnel = surface.w * (0.06 + 0.94 * pow(1.0 - max(dot(-d, n), 0.0), 5.0)) + surface.w * 0.10;
      color += reflection(p + n * 0.03, reflect(d, n), jitter) * fresnel;
    }
  }
  float shafts = 0.0, reach = min(far, 220.0);
  for (int i = 0; i < 40; i++) {
    vec3 q = uCamera + d * reach * (float(i) + jitter) / 40.0;
    vec3 c = (uSunView * vec4(q, 1.0)).xyz * 0.5 + 0.5;
    shafts += texture(uShadow, vec3(c.xy, c.z - 0.0006)) * exp(-max(q.y, 0.0) * 0.03);
  }
  float toSun = max(dot(d, uSun), 0.0);
  float fog = 1.0 - exp(-far * 0.0042 * exp(-max(uCamera.y + d.y * far * 0.4, 0.0) * 0.012));
  color = mix(color, haze(normalize(vec3(d.x, max(d.y, 0.02), d.z))) * 0.55, fog * step(depth, 0.9999999));
  color += vec3(1.0, 0.42, 0.15) * shafts / 40.0 * reach / 220.0 * (0.05 + 0.55 * pow(toSun, 5.0));
  for (int i = 0; i < LAMPS; i++) {
    vec3 l = lampPlace(i) - uCamera; float along = clamp(dot(l, d), 0.0, far); vec3 off = l - d * along;
    color += lampColor(i) * 0.035 / (0.35 + dot(off, off)) * smoothstep(260.0, 60.0, along);
  }
  oColor = vec4(max(color, vec3(0.0)), 1.0);
}"

        ' Glow around bright spots, and brightness that fits a screen.
        Public Const FinalFragment As String = "
in vec2 vUv; out vec4 oColor;
uniform sampler2D uColor;
vec3 blurred(float level) {
  vec2 s = exp2(level) / vec2(textureSize(uColor, 0)); vec3 c = vec3(0.0);
  for (int y = -1; y <= 1; y++) for (int x = -1; x <= 1; x++)
    c += textureLod(uColor, vUv + vec2(x, y) * s, level).rgb * float((2 - abs(x)) * (2 - abs(y))) / 16.0;
  return c;
}
void main() {
  vec3 c = textureLod(uColor, vUv, 0.0).rgb;
  vec3 glow = blurred(2.0) * 0.3 + blurred(3.0) * 0.25 + blurred(4.0) * 0.2 + blurred(5.0) * 0.15 + blurred(6.0) * 0.1;
  c = mix(c, glow, 0.16) * 1.15;
  vec2 q = vUv - 0.5; c *= 1.0 - dot(q, q) * 0.7;
  c = c * (2.51 * c + 0.03) / (c * (2.43 * c + 0.59) + 0.14);
  oColor = vec4(pow(clamp(c, 0.0, 1.0), vec3(1.0 / 2.2)), 1.0);
}"
    End Module
End Namespace
