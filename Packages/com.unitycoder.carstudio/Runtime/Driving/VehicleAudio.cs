using UnityEngine;

namespace UnityCoder.CarStudio
{
    /// <summary>
    /// Fully procedural vehicle audio (no audio files): engine synthesis with gears, tire skid,
    /// road rumble, collision thuds, horn / bicycle bell, freewheel clicks, track clatter and cannon shots.
    /// Sound is generated in OnAudioFilterRead and multiplied onto a constant looping clip, so Unity's
    /// 3D spatialization, doppler and mixer routing still apply.
    /// </summary>
    [RequireComponent(typeof(AudioSource))]
    [AddComponentMenu("Car Studio/Vehicle Audio (Procedural)")]
    public class VehicleAudio : MonoBehaviour
    {
        public enum EngineSound { None, Petrol, Sport, Diesel, HeavyDiesel, TwoStroke, VTwin, Superbike }

        [Header("Engine")]
        public EngineSound engine = EngineSound.Petrol;
        [Range(0f, 1f)] public float volume = 0.7f;
        public float idleRpm = 850f;
        public float maxRpm = 6300f;
        [Range(1, 12)] public int cylinders = 4;
        [Tooltip("1 = continuously variable (scooters, karts)")]
        [Range(1, 10)] public int gears = 5;
        [Tooltip("Harmonic content / sharpness")]
        [Range(0f, 1f)] public float brightness = 0.45f;
        [Tooltip("Combustion noise and irregularity")]
        [Range(0f, 1f)] public float roughness = 0.2f;
        [Tooltip("Sub-harmonic rumble (diesels, V-twins)")]
        [Range(0f, 1f)] public float lope = 0.05f;

        [Header("Other sounds")]
        public bool tireSkids = true;
        public bool roadNoise = true;
        public bool impacts = true;
        public bool horn = true;
        public float hornPitch = 1f;
        [Tooltip("Horn plays a bicycle bell instead")]
        public bool bicycleBell;
        [Tooltip("Ratchet clicks when coasting (bicycles)")]
        public bool freewheelClicks;
        public bool trackClatter;

        [Header("Debug (read only)")]
        public float rpm;
        public int gear = 1;

        // ---- values shared with the audio thread
        float aRpm, aLoad, aSkid, aRoad, aClick, aTrack, aHorn, impactStrength;
        int shotCount, impactCount;

        // ---- audio thread state
        int sampleRate = 48000;
        uint rng = 2463534242u;
        double phase, subPhase, hornPh1, hornPh2, clickPh, trackPh, bellT;
        float pulse, lp1, lp2, skLo, skHi, roadLp, hornEnv, hornLp, bellEnv, clickEnv, trackEnv, trackLp, impactEnv, impactLp, shotEnv, shotLp, lastHorn;
        int seenShots, seenImpacts;

        AudioSource src;
        VehicleController vc;
        PlayerVehicleInput input;
        GeneratedVehicle gv;
        AudioClip dc;

        /// <summary>Sets engine character for a vehicle type (called by VehicleFactory).</summary>
        public void ConfigureFor(VehicleDefinition d)
        {
            void Set(EngineSound e, float idle, float max, int cyl, int g, float bright, float rough, float lp)
            { engine = e; idleRpm = idle; maxRpm = max; cylinders = cyl; gears = g; brightness = bright; roughness = rough; lope = lp; }

            horn = true; bicycleBell = false; freewheelClicks = false; trackClatter = false; hornPitch = 1f;
            switch (d.type)
            {
                case VehicleType.Bicycle:
                case VehicleType.Tricycle:
                    engine = EngineSound.None; bicycleBell = true; freewheelClicks = true; break;
                case VehicleType.SportsCar: Set(EngineSound.Sport, 1000f, 7800f, 8, 6, 0.7f, 0.25f, 0.15f); break;
                case VehicleType.Coupe: Set(EngineSound.Petrol, 900f, 7000f, 6, 6, 0.55f, 0.2f, 0.05f); break;
                case VehicleType.Buggy: Set(EngineSound.Petrol, 950f, 6000f, 4, 4, 0.6f, 0.45f, 0.15f); break;
                case VehicleType.BoxTruck:
                case VehicleType.Truck: Set(EngineSound.Diesel, 650f, 2500f, 6, 8, 0.3f, 0.45f, 0.3f); hornPitch = 0.55f; break;
                case VehicleType.Minibus: Set(EngineSound.Diesel, 700f, 3200f, 4, 6, 0.35f, 0.4f, 0.2f); hornPitch = 0.8f; break;
                case VehicleType.Tank: Set(EngineSound.HeavyDiesel, 600f, 2600f, 12, 4, 0.35f, 0.5f, 0.35f); trackClatter = true; horn = false; break;
                case VehicleType.Tractor: Set(EngineSound.Diesel, 750f, 2300f, 4, 6, 0.25f, 0.6f, 0.55f); hornPitch = 0.8f; break;
                case VehicleType.Kart: Set(EngineSound.TwoStroke, 1800f, 12000f, 1, 1, 0.8f, 0.3f, 0f); horn = false; break;
                case VehicleType.Moped: Set(EngineSound.TwoStroke, 1600f, 8500f, 1, 1, 0.75f, 0.35f, 0f); hornPitch = 1.3f; break;
                case VehicleType.TukTuk: Set(EngineSound.TwoStroke, 1300f, 6500f, 1, 4, 0.6f, 0.5f, 0.2f); hornPitch = 1.2f; break;
                case VehicleType.Motorcycle:
                    if (d.variant == 2) Set(EngineSound.VTwin, 900f, 5500f, 2, 5, 0.4f, 0.5f, 0.7f);
                    else if (d.variant == 1) Set(EngineSound.Superbike, 1300f, 13000f, 4, 6, 0.8f, 0.15f, 0f);
                    else if (d.variant == 3) Set(EngineSound.Petrol, 1500f, 10000f, 1, 5, 0.6f, 0.4f, 0.1f);
                    else Set(EngineSound.Petrol, 1100f, 9000f, 2, 5, 0.55f, 0.3f, 0.3f);
                    hornPitch = 1.3f; break;
                case VehicleType.SUV:
                case VehicleType.Pickup:
                    Set(EngineSound.Petrol, 750f, 5500f, 6, 6, 0.4f, 0.25f, 0.15f); hornPitch = 0.9f; break;
                case VehicleType.Van: Set(EngineSound.Diesel, 800f, 4200f, 4, 5, 0.35f, 0.35f, 0.15f); hornPitch = 0.9f; break;
                default: Set(EngineSound.Petrol, 850f, 6300f, 4, 5, 0.45f, 0.2f, 0.05f); break;
            }
        }

        void Awake()
        {
            src = GetComponent<AudioSource>();
            vc = GetComponent<VehicleController>();
            input = GetComponent<PlayerVehicleInput>();
            gv = GetComponent<GeneratedVehicle>();
            sampleRate = AudioSettings.outputSampleRate;
            rng ^= unchecked((uint)GetInstanceIDSafe() * 2654435761u);
            if (rng == 0u) rng = 2463534242u;
            rpm = idleRpm;

            // constant 1.0 clip: the synth output multiplies it, keeping 3D panning / attenuation intact
            int len = Mathf.Max(256, sampleRate / 10);
            dc = AudioClip.Create("CarStudioDC", len, 1, sampleRate, false);
            var ones = new float[len];
            for (int i = 0; i < len; i++) ones[i] = 1f;
            dc.SetData(ones, 0);
            src.clip = dc;
            src.loop = true;
            src.playOnAwake = true;
            src.spatialBlend = 1f;
            src.dopplerLevel = 0.4f;
            src.minDistance = 4f;
            src.maxDistance = 250f;
        }

        int GetInstanceIDSafe() => name.GetHashCode();

        void Start() { if (!src.isPlaying) src.Play(); }

        void OnDestroy() { if (dc != null) Destroy(dc); }

        void Update()
        {
            float dt = Time.deltaTime;
            src.volume = volume;
            if (vc == null) { aLoad = 0f; aRpm = idleRpm; return; }

            float speed = Mathf.Abs(vc.ForwardSpeed);
            float thr = Mathf.Abs(vc.throttle);
            float top = Mathf.Max(5f, vc.maxSpeedKmh / 3.6f);
            float target;
            if (gears <= 1)
            {
                target = Mathf.Lerp(idleRpm, maxRpm, Mathf.Clamp01(Mathf.Clamp01(speed / top) * 0.8f + thr * 0.25f));
                gear = 1;
            }
            else
            {
                gear = Mathf.Clamp(gear, 1, gears);
                float gTop = top * Mathf.Pow(gear / (float)gears, 0.85f);
                float gLow = gear > 1 ? top * Mathf.Pow((gear - 1) / (float)gears, 0.85f) : 0f;
                float ratio = Mathf.Clamp01(speed / gTop);
                if (ratio > 0.93f && gear < gears && thr > 0.1f) gear++;
                else if (gear > 1 && speed < gLow * 0.7f) gear--;
                target = Mathf.Lerp(idleRpm, maxRpm, ratio);
            }
            if (thr > 0.05f && speed < 1.5f) target = Mathf.Max(target, Mathf.Lerp(idleRpm, maxRpm * 0.55f, thr));
            rpm = Mathf.Lerp(rpm, target, 1f - Mathf.Exp(-7f * dt));
            aRpm = rpm;
            aLoad = Mathf.Lerp(aLoad, thr, 1f - Mathf.Exp(-10f * dt));
            aRoad = roadNoise ? Mathf.Clamp01(speed / 30f) : 0f;

            float skid = 0f, wheelRps = 0f;
            if (gv != null)
            {
                foreach (var w in gv.wheels)
                {
                    if (w.collider == null) continue;
                    if (w.drive) wheelRps = Mathf.Max(wheelRps, Mathf.Abs(w.collider.rpm) / 60f);
                    if (tireSkids && w.collider.GetGroundHit(out WheelHit hit))
                        skid = Mathf.Max(skid, Mathf.Max(Mathf.Abs(hit.sidewaysSlip), Mathf.Abs(hit.forwardSlip) * 0.8f));
                }
            }
            aSkid = Mathf.Lerp(aSkid, Mathf.Clamp01((skid - 0.3f) / 0.6f), 1f - Mathf.Exp(-15f * dt));
            aClick = freewheelClicks && vc.throttle < 0.05f && speed > 0.4f ? wheelRps * 24f : 0f;
            aTrack = trackClatter ? speed * 5f : 0f;
            bool hornNow = horn && input != null && input.inputEnabled && CarStudioInput.HornHeld;
            aHorn = hornNow ? 1f : 0f;
        }

        void OnCollisionEnter(Collision c)
        {
            if (!impacts) return;
            float s = Mathf.Clamp01(c.relativeVelocity.magnitude / 12f);
            if (s < 0.08f) return;
            impactStrength = s;
            impactCount++;
        }

        /// <summary>Plays a cannon shot (used by TankTurret).</summary>
        public void PlayShot() { shotCount++; }

        // ================================================================== synthesis (audio thread)
        float Rand()
        {
            rng ^= rng << 13; rng ^= rng >> 17; rng ^= rng << 5;
            return (rng & 0xFFFFFF) / 8388608f - 1f;
        }

        float Coef(float fc) => 1f - Mathf.Exp(-2f * Mathf.PI * Mathf.Min(fc, sampleRate * 0.45f) / sampleRate);

        void OnAudioFilterRead(float[] data, int channels)
        {
            float sr = sampleRate;
            float rpmNow = aRpm, load = aLoad;
            bool hasEngine = engine != EngineSound.None;
            bool twoStroke = engine == EngineSound.TwoStroke;
            float firing = rpmNow / 60f * (twoStroke ? cylinders : cylinders * 0.5f);
            float rpmN = Mathf.InverseLerp(idleRpm, maxRpm, rpmNow);
            float fc = 160f + (700f + 4200f * brightness) * (0.25f + 0.75f * rpmN) * (0.45f + 0.55f * load);
            float cE = Coef(fc);
            float engGain = (0.3f + 0.7f * (0.35f + 0.65f * load)) * (0.55f + 0.45f * rpmN);
            float pulseDecay = Mathf.Exp(-1f / (sr * 0.004f));
            float h2 = Mathf.Pow(0.5f, 2f - brightness * 1.4f), h3 = h2 * h2 * 1.1f, h4 = h3 * h2, h5 = h4 * h2 * 0.9f;
            float cSkLo = Coef(700f), cSkHi = Coef(3200f), cRoad = Coef(140f), cHorn = Coef(2500f), cTrack = Coef(900f);
            float cImp = Coef(260f);
            float clickDecay = Mathf.Exp(-1f / (sr * 0.0015f)), trackDecay = Mathf.Exp(-1f / (sr * 0.012f));
            float impactDecay = Mathf.Exp(-1f / (sr * 0.18f)), shotDecay = Mathf.Exp(-1f / (sr * 1.4f)), bellDecay = Mathf.Exp(-1f / (sr * 0.7f));
            float hornTarget = aHorn;
            float hornStep = 1f / (sr * 0.02f);
            if (seenImpacts != impactCount) { seenImpacts = impactCount; impactEnv = Mathf.Max(impactEnv, impactStrength); }
            if (seenShots != shotCount) { seenShots = shotCount; shotEnv = 1f; }
            if (bicycleBell && hornTarget > 0.5f && lastHorn < 0.5f) { bellEnv = 1f; bellT = 0; }
            lastHorn = hornTarget;
            float skidAmt = aSkid, road = aRoad, clickRate = aClick, trackRate = aTrack;
            const float TwoPi = 6.2831853f;

            int frames = data.Length / channels;
            for (int f = 0; f < frames; f++)
            {
                float o = 0f;

                // ---- engine
                if (hasEngine)
                {
                    phase += firing / sr;
                    if (phase >= 1.0) { phase -= 1.0; pulse = (0.7f + 0.3f * load) * (1f + Rand() * roughness * 0.6f); }
                    subPhase += firing * 0.5f / sr;
                    if (subPhase >= 1.0) subPhase -= 1.0;
                    float p = (float)phase * TwoPi;
                    float tone = Mathf.Sin(p) + h2 * Mathf.Sin(2f * p) + h3 * Mathf.Sin(3f * p) + h4 * Mathf.Sin(4f * p) + h5 * Mathf.Sin(5f * p);
                    pulse *= pulseDecay;
                    float comb = Rand() * pulse * (0.3f + roughness);
                    float sub = Mathf.Sin((float)subPhase * TwoPi) * lope;
                    float raw = tone * 0.35f + comb * 0.55f + sub * 0.5f + pulse * 0.25f;
                    lp1 += cE * (raw - lp1);
                    lp2 += cE * (lp1 - lp2);
                    o += lp2 * engGain * 0.8f;
                }

                float n = Rand();

                // ---- tires & road
                if (skidAmt > 0.001f)
                {
                    skLo += cSkLo * (n - skLo);
                    skHi += cSkHi * (n - skHi);
                    o += (skHi - skLo) * skidAmt * 0.9f;
                }
                if (road > 0.001f)
                {
                    roadLp += cRoad * (n - roadLp);
                    o += roadLp * road * 0.5f;
                }

                // ---- freewheel clicks (bicycles)
                if (clickRate > 0.01f)
                {
                    clickPh += clickRate / sr;
                    if (clickPh >= 1.0) { clickPh -= 1.0; clickEnv = 1f; }
                }
                if (clickEnv > 0.001f) { o += n * clickEnv * 0.3f; clickEnv *= clickDecay; }

                // ---- track clatter (tanks)
                if (trackRate > 0.01f)
                {
                    trackPh += trackRate / sr;
                    if (trackPh >= 1.0) { trackPh -= 1.0; trackEnv = 0.7f + 0.3f * Mathf.Abs(n); }
                }
                if (trackEnv > 0.001f)
                {
                    trackLp += cTrack * (n - trackLp);
                    o += trackLp * trackEnv * 0.6f;
                    trackEnv *= trackDecay;
                }

                // ---- horn / bell
                if (bicycleBell)
                {
                    if (bellEnv > 0.001f)
                    {
                        bellT += 1.0 / sr;
                        float t = (float)bellT;
                        o += (Mathf.Sin(TwoPi * 2350f * t) + 0.5f * Mathf.Sin(TwoPi * 3470f * t) + 0.3f * Mathf.Sin(TwoPi * 5600f * t)) * bellEnv * 0.18f;
                        bellEnv *= bellDecay;
                    }
                }
                else
                {
                    hornEnv = Mathf.MoveTowards(hornEnv, hornTarget, hornStep);
                    if (hornEnv > 0.001f)
                    {
                        hornPh1 += 415f * hornPitch / sr; if (hornPh1 >= 1.0) hornPh1 -= 1.0;
                        hornPh2 += 523f * hornPitch / sr; if (hornPh2 >= 1.0) hornPh2 -= 1.0;
                        float sq = (hornPh1 < 0.5 ? 1f : -1f) + (hornPh2 < 0.5 ? 1f : -1f);
                        hornLp += cHorn * (sq - hornLp);
                        o += hornLp * hornEnv * 0.22f;
                    }
                }

                // ---- impacts
                if (impactEnv > 0.001f)
                {
                    impactLp += cImp * (n - impactLp);
                    o += impactLp * impactEnv * 2.2f;
                    impactEnv *= impactDecay;
                }

                // ---- cannon shot
                if (shotEnv > 0.0005f)
                {
                    float cs = Coef(120f + 3500f * shotEnv * shotEnv);
                    shotLp += cs * (n - shotLp);
                    float crack = shotEnv > 0.97f ? n * 0.8f : 0f;
                    o += (shotLp * 3f + crack) * shotEnv;
                    shotEnv *= shotDecay;
                }

                // soft clip
                o = o / (1f + Mathf.Abs(o));
                int b = f * channels;
                for (int c = 0; c < channels; c++) data[b + c] *= o;
            }
        }
    }
}
