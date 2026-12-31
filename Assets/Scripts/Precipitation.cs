using UnityEngine;
using UnityEngine.Rendering;

/// <summary>
/// Camera-local draw volume, world-space trajectories. The scene supplies a
/// top-down roof texture for the shader. Only the audio listener uses raycasts.
/// </summary>
[DisallowMultipleComponent]
public class Precipitation : MonoBehaviour {
    public bool Sheltered { get; private set; }
    // Number of active seeds before visibility, frustum and roof clipping.
    public int ParticleCount { get; private set; }

    const int StructureMask = 1 << 15; // CampusBuilder's imported collision meshes.
    const int MaxSeeds = 8960;
    static readonly int WeatherID = Shader.PropertyToID("_WXParams");
    static readonly int GustID = Shader.PropertyToID("_WXGust");
    static readonly int VolumeID = Shader.PropertyToID("_WXVolume");
    Walk walk;
    CampusClimate climate;
    GameObject effect;
    Mesh mesh;
    MeshRenderer batch;
    Material material;
    int[] indices;
    AudioSource rain;
    AudioClip loop;
    AudioLowPassFilter muffle;
    float elapsed, soundLevel, shelterMix, probeDelay;
    Vector2 travel;
    Vector3 lastProbe;
    int lastMode = -1, lastQuality = -1;

    public void Setup(Walk walk, CampusClimate climate) {
        this.walk = walk;
        this.climate = climate;
        probeDelay = 0;
        if (!walk || !walk.eye || effect) return;
        Shader shader = Resources.Load<Shader>("WeatherParticle");
        if (!shader || !shader.isSupported) {
            Debug.LogError("请检查 Resources/WeatherParticle.shader 与当前渲染平台。", this);
            return;
        }
        // Layer 20 is visible to the eye but excluded by the lake reflection.
        effect = new GameObject("雨雪与风") { layer = 20, hideFlags = HideFlags.DontSave };
        effect.transform.SetParent(walk.eye.transform, false);
        material = new Material(shader) { name = "鹿鸣路 · 降水", hideFlags = HideFlags.DontSave };
        mesh = SeedCloud();
        effect.AddComponent<MeshFilter>().sharedMesh = mesh;
        batch = effect.AddComponent<MeshRenderer>();
        batch.enabled = false;
        batch.sharedMaterial = material;
        batch.receiveShadows = false;
        batch.shadowCastingMode = ShadowCastingMode.Off;
        batch.lightProbeUsage = LightProbeUsage.Off;
        batch.reflectionProbeUsage = ReflectionProbeUsage.Off;
        batch.motionVectorGenerationMode = MotionVectorGenerationMode.ForceNoMotion;
        batch.allowOcclusionWhenDynamic = false;
        rain = effect.AddComponent<AudioSource>();
        rain.playOnAwake = false;
        rain.spatialBlend = 0;
        rain.ignoreListenerPause = false; // Weather can be previewed while adjusting the clock.
        rain.loop = true;
        rain.volume = 0;
        rain.clip = loop = RainLoop();
        muffle = effect.AddComponent<AudioLowPassFilter>();
        muffle.cutoffFrequency = 13300f;
        muffle.lowpassResonanceQ = 1;
    }

    // Independent of the swans' random stream. Positions store phases in a unit
    // cube. All four corners of a flake share its phases and four random values.
    Mesh SeedCloud() {
        var points = new Vector3[MaxSeeds * 4];
        var uv = new Vector2[points.Length];
        var values = new Color32[points.Length];
        indices = new int[MaxSeeds * 6];
        uint seed = 0x51d30b7u;
        for (int i = 0; i < MaxSeeds; ++i) {
            int j = 4 * i, k = 6 * i;
            Vector3 p = new Vector3(Noise(ref seed), Noise(ref seed), Noise(ref seed));
            Color32 rgba = new Color32((byte)(Next(ref seed) >> 24), (byte)(Next(ref seed) >> 24),
                                       (byte)(Next(ref seed) >> 24), (byte)(Next(ref seed) >> 24));
            for (int q = 0; q < 4; ++q) {
                points[j+q] = p;
                values[j+q] = rgba;
                uv[j+q] = new Vector2((q & 1)*2 - 1, (q & 2) - 1);
            }
            indices[k] = j; indices[k+1] = j+2; indices[k+2] = j+1;
            indices[k+3] = j+1; indices[k+4] = j+2; indices[k+5] = j+3;
        }
        var result = new Mesh { name = "局部雨雪", hideFlags = HideFlags.DontSave };
        result.vertices = points;
        result.uv = uv;
        result.colors32 = values;
        result.bounds = new Bounds(Vector3.zero, Vector3.one * 56);
        return result;
    }

    static uint Next(ref uint state) {
        state ^= state << 13; state ^= state >> 17; state ^= state << 5;
        return state;
    }
    static float Noise(ref uint state) { return (Next(ref state) >> 8) * (1f / 16777216f); }

    // Finite, seamless stereo synth. Filtering uses a circular pre-roll. Short
    // spatially scattered taps sit above a correlated, softer canopy hiss.
    static float[] RainSamples(int rate, int frames) {
        var pcm = new float[frames * 2];
        uint seed = 0x961dc34u;
        for (int i = 0; i < frames; ++i) {
            float common = (Noise(ref seed) - .5f) * .365f;
            pcm[2*i] = common + (Noise(ref seed) - .5f) * .48f;
            pcm[2*i+1] = common + (Noise(ref seed) - .5f) * .48f;
        }
        for (int c = 0; c < 2; ++c) {
            float high = 0, middle = 0, bass = 0, dc = 0;
            for (int i = -1400; i < frames; ++i) {
                int j = 2 * (i < 0 ? frames + i : i) + c;
                float x = pcm[j];
                high += .67f * (x - high);
                middle += .143f * (x - middle);
                bass += .036f * (x - bass);
                dc += .009f * (x - dc);
                if (i >= 0) pcm[j] = .41f*high + .58f*middle + 1.25f*bass - 2.24f*dc;
            }
        }
        for (int tap = 0; tap < 1030; ++tap) {
            int start = (int)(Noise(ref seed) * frames);
            float pan = .08f + .84f * Noise(ref seed);
            float strength = Noise(ref seed);
            float amp = .053f + .261f * strength*strength*strength;
            float decay = .954f + .039f * Noise(ref seed);
            float theta = 6.2831853f * (830 + Noise(ref seed)*3550) / rate;
            float coeff = 2 * Mathf.Cos(theta);
            float a = 0, b = Mathf.Sin(theta);
            for (int i = 0; i < 425; ++i) {
                int f = start + i;
                if (f >= frames) f -= frames;
                float x = amp * (.47f*b + Noise(ref seed) - .5f);
                pcm[2*f] += (1-pan) * x;
                pcm[2*f+1] += pan * x;
                float t = coeff*b-a; a = b; b = t;
                amp *= decay;
            }
        }
        return pcm;
    }
    static AudioClip RainLoop() {
        const int rate = 22050, frames = rate * 7;
        var clip = AudioClip.Create("雨打树梢", frames, 2, rate, false);
        clip.hideFlags = HideFlags.DontSave;
        clip.SetData(RainSamples(rate, frames), 0);
        return clip;
    }

    static bool HasCover(Vector3 origin, float distance) {
        return Physics.Raycast(origin, Vector3.down, distance, StructureMask, QueryTriggerInteraction.Ignore);
    }
    void Probe(Vector3 at, float dt) {
        probeDelay -= dt;
        if (probeDelay > 0 && (at - lastProbe).sqrMagnitude < .0121f) return;
        probeDelay = .16f;
        lastProbe = at;
        // Cast from above the site, so single-sided roof meshes are tested on
        // their skyward face. Adjacent rays reject narrow rails and overhead wires.
        float top = Mathf.Max(94, at.y + 12);
        float distance = top - at.y - .038f;
        Vector3 p = new Vector3(at.x, top, at.z);
        var d = new Vector3(.205f, 0, .127f);
        Sheltered = HasCover(p, distance) && (HasCover(p + d, distance) || HasCover(p - d, distance));
    }
    void ApplyMode(int mode, int tier) {
        lastMode = mode; lastQuality = tier;
        bool snow = mode == 4;
        bool active = mode == 3 || snow;
        batch.enabled = active;
        ParticleCount = 0;
        if (!active) return;
        int seeds = tier == 0 ? 2368 : tier == 1 ? 5120 : MaxSeeds;
        ParticleCount = snow ? (seeds * 3) / 4 : seeds;
        mesh.SetTriangles(indices, 0, ParticleCount * 6, 0, false);
        float width = tier == 0 ? 20 : tier == 1 ? 26 : 32;
        float height = tier == 0 ? 14 : tier == 1 ? 17 : 20;
        material.SetVector(VolumeID, new Vector4(width, height, tier == 0 ? 1.14f : .91f, tier));
    }
    // Runs after Walk.Update, including pause and automated stills. The cloud
    // is fully populated at the first draw. No emission warmup or object pool.
    void LateUpdate() {
        if (!batch || !walk || !walk.eye || climate == null) return;
        int mode = climate.Weather;
        int tier = walk.Quality;
        bool change = mode != lastMode;
        if (change) probeDelay = 0;
        float step = Time.unscaledDeltaTime;
#if CAMPUS_QA
        bool lockedRain = Walk.HasArg("-fixed178");
        if (lockedRain) {
            // Paired captures must not depend on driver stalls or I/O between views.
            elapsed = 3.421f;
            travel = new Vector2(.711f, 1.937f);
            probeDelay = 0;
            step = 1f/30f;
        }
#endif
        Probe(walk.eye.transform.position, step);
        if (change || tier != lastQuality) ApplyMode(mode, tier);
        float dt = Mathf.Min(.075f, step);
        shelterMix = Mathf.MoveTowards(shelterMix, Sheltered ? 1 : 0, dt * 3.25f);
        if (ParticleCount == 0 && soundLevel <= 0) return;
        elapsed += dt;
        float gust = .53f + .27f * Mathf.Sin(.747f * elapsed) + .2f * Mathf.Sin(.293f * elapsed + 1.72f);
        float target = mode == 3 && !walk.Muted ? (.32f + .10f * gust) * (1 - .61f * shelterMix) : 0;
        soundLevel = Mathf.MoveTowards(soundLevel, target, dt * .86f);
        if (soundLevel > 0) {
            if (!rain.isPlaying) rain.Play();
            rain.volume = soundLevel;
            muffle.cutoffFrequency = Mathf.Lerp(13300f, 1410f, shelterMix);
        } else if (rain.isPlaying) rain.Stop();
        if (ParticleCount == 0) return;
        float speed = mode == 3 ? 1.13f + gust * 1.44f : .28f + gust * .65f;
        float angle = .41f + Mathf.Sin(.221f * elapsed) * .32f + .24f * climate.Season;
        Vector2 wind = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * speed;
        travel += dt * wind;
        material.SetVector(GustID, new Vector4(travel.x, travel.y, wind.x, wind.y));
        material.SetVector(WeatherID, new Vector4(elapsed, mode == 4 ? 1 : 0, Mathf.Clamp01(climate.Night), Sheltered ? 1 : 0));
    }
    void OnDisable() {
        if (batch) batch.enabled = false;
        if (rain) rain.Stop();
        soundLevel = 0; ParticleCount = 0; lastMode = -1;
    }
    void OnDestroy() {
        if (effect) Destroy(effect);
        if (mesh) Destroy(mesh);
        if (material) Destroy(material);
        if (loop) Destroy(loop);
    }
}
