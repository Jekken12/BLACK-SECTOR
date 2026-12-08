using System;
using UnityEngine;

namespace StrikeZone
{
    public sealed class ShotEffects : IDisposable
    {
        const int PoolSize = 24;
        readonly ParticleSystem flashes, smoke, debris, characterDust, blood;
        readonly GameObject owner;
        readonly AudioSource[] worldSound = new AudioSource[8];
        readonly AudioClip[] contacts = new AudioClip[5];
        readonly AudioClip brassSound, characterSound;
        bool bloodEnabled;
        int soundCursor;
        float volume;
        readonly Material luminous, alpha, tracerMaterial, brass;
        readonly Texture2D flashTexture, smokeTexture;
        readonly Casing[] cases = new Casing[PoolSize];
        readonly Tracer[] traces = new Tracer[PoolSize];
        int cursor;
        struct Casing { public Transform body; public Vector3 velocity, spin; public float end; }
        struct Tracer { public LineRenderer line; public float end; }
        static readonly Color Spark = new(1,.68f,.31f,.88f);

        public ShotEffects(Transform parent, AudioClip bodyImpact = null,
            AudioClip hardImpact = null)
        {
            owner = new GameObject("Efectos de combate");
            owner.transform.SetParent(parent,false);
            flashTexture = SpriteMask(true);
            smokeTexture = SpriteMask(false);
            luminous = ParticleMaterial(flashTexture,true);
            alpha = ParticleMaterial(smokeTexture,false);
            tracerMaterial = ParticleMaterial(Texture2D.whiteTexture,true);
            brass = ArenaLayout.MaterialFor(new Color(.54f,.39f,.15f),.77f,.53f);
            flashes = Emitters("Fogonazos",luminous,128);
            smoke = Emitters("Humo",alpha,128);
            debris = Emitters("Impactos",alpha,240);
            characterDust = Emitters("Impactos de operador",alpha,96);
            blood = Emitters("Partículas de impacto",alpha,128);
            var bloodMain = blood.main;
            bloodMain.gravityModifier = .32f;
            var bloodRenderer = blood.GetComponent<ParticleSystemRenderer>();
            bloodRenderer.renderMode = ParticleSystemRenderMode.Stretch;
            bloodRenderer.lengthScale = 1.2f;
            bloodRenderer.velocityScale = .18f;
            characterSound = bodyImpact ?? ContactClip("Operator-Impact");
            brassSound = ContactClip("Surface-Brass");
            contacts[(int)ImpactSurface.Concrete] = hardImpact ?? ContactClip("Surface-Concrete");
            contacts[(int)ImpactSurface.Metal] = ContactClip("Surface-Metal") ?? contacts[(int)ImpactSurface.Concrete];
            contacts[(int)ImpactSurface.Earth] = ContactClip("Surface-Earth") ?? contacts[(int)ImpactSurface.Concrete];
            contacts[(int)ImpactSurface.Wood] = ContactClip("Surface-Wood") ?? contacts[(int)ImpactSurface.Concrete];
            for (int i = 0; i < worldSound.Length; i++)
            {
                var item = new GameObject("Audio de superficie");
                item.transform.SetParent(owner.transform,false);
                var source = item.AddComponent<AudioSource>();
                source.playOnAwake = false;
                source.spatialBlend = 1;
                source.minDistance = 1.7f;
                source.maxDistance = 25;
                source.dopplerLevel = 0;
                source.rolloffMode = AudioRolloffMode.Linear;
                source.priority = 96;
                worldSound[i] = source;
            }
            for (int i = 0; i < PoolSize; i++)
            {
                var node = new GameObject("Trazador breve");
                node.transform.SetParent(owner.transform,false);
                var line = node.AddComponent<LineRenderer>();
                line.sharedMaterial = tracerMaterial;
                line.positionCount = 2;
                line.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                line.receiveShadows = false;
                line.enabled = false;
                traces[i].line = line;
                var casing = ArenaLayout.Shape(owner.transform,"Casquillo",PrimitiveType.Cylinder,Vector3.zero,new(.018f,.024f,.018f),brass,false);
                casing.SetActive(false);
                cases[i].body = casing.transform;
            }
        }

        public void Emit(Vector3 muzzle,FighterFrame shot)
        {
            int weapon = shot.shotWeapon;
            int index = cursor++ % PoolSize;
            var orientation = Quaternion.Euler(shot.pitch,shot.yaw,0);
            var forward = orientation * Vector3.forward;
            var right = orientation * Vector3.right;
            var direction = shot.shotEnd - muzzle;
            float distance = direction.magnitude;
            direction = distance > .01f ? direction / distance : forward;
            float radius = weapon switch
            {
                WeaponSpec.Pistol => .13f, WeaponSpec.Rifle => .19f, WeaponSpec.Shotgun => .27f,
                _ => .25f
            };
            var emitter = new ParticleSystem.EmitParams { position = muzzle + forward * .045f, velocity = forward * 1.3f,
                startLifetime = .024f + weapon * .006f,startSize = radius,rotation = UnityEngine.Random.Range(0,360),
                startColor = new Color(1,.76f,.45f,.91f) };
            if (!flashes.isPlaying) flashes.Play(false);
            if (!smoke.isPlaying) smoke.Play(false);
            flashes.Emit(emitter,1);
            emitter.position += forward * .07f;
            emitter.startSize *= .74f;
            emitter.rotation += 46;
            emitter.startColor = new Color(1,.93f,.72f,.68f);
            flashes.Emit(emitter,1);
            emitter.velocity = forward * .42f + Vector3.up * .19f;
            emitter.startSize = radius * 1.3f;
            emitter.startLifetime = .29f + weapon * .08f;
            emitter.startColor = new Color(.53f,.55f,.52f,.18f);
            smoke.Emit(emitter,1);

            ref var trace = ref traces[index];
            float far = Mathf.Min(distance,12 + 2 * weapon);
            trace.line.SetPosition(0,muzzle + direction * Mathf.Min(.32f,far * .22f));
            trace.line.SetPosition(1,muzzle + direction * far);
            trace.line.startWidth = weapon == 2 ? .009f : .006f;
            trace.line.endWidth = .001f;
            trace.line.startColor = new Color(1,.83f,.63f,.59f);
            trace.line.endColor = new Color(1,.67f,.3f,.11f);
            trace.line.enabled = distance >= .1f;
            trace.end = Time.unscaledTime + .035f;

            ref var casing = ref cases[index];
            casing.body.localScale = weapon == 2 ? new(.025f,.031f,.025f) : weapon == 1 ? new(.015f,.024f,.015f) : new(.014f,.016f,.014f);
            casing.body.SetPositionAndRotation(muzzle - forward * .32f + right * .095f - Vector3.up * .032f,orientation);
            casing.velocity = right * (1.05f + weapon * .12f) - forward * .48f + Vector3.up * .76f;
            casing.spin = new Vector3(630,390,210) * UnityEngine.Random.Range(.7f,1.3f);
            casing.end = Time.unscaledTime + 1.15f;
            casing.body.gameObject.SetActive(true);

            if (shot.surface == ImpactSurface.Air || shot.surface == ImpactSurface.Player) return;
            PlayContact(contacts[(int)shot.surface],shot.shotEnd,.31f);
            bool metal = shot.surface == ImpactSurface.Metal;
            Color tint = shot.surface switch
            {
                ImpactSurface.Metal => Spark,
                ImpactSurface.Wood => new(.67f,.48f,.27f,.62f),
                ImpactSurface.Earth => new(.54f,.44f,.29f,.57f),
                _ => new(.66f,.66f,.64f,.59f)
            };
            if (!debris.isPlaying) debris.Play(false);
            const float push = 1.35f;
            for (int i = 0; i < (metal ? 8 : 5); i++)
            {
                var drift = UnityEngine.Random.insideUnitSphere;
                debris.Emit(new ParticleSystem.EmitParams { position = shot.shotEnd - direction * .035f,
                    velocity = (drift * .6f - direction * .38f + Vector3.up * .36f) * push,
                    startLifetime = metal ? .17f : .27f,startSize = metal ? .026f : .052f,
                    rotation = UnityEngine.Random.Range(0,360),startColor = tint },1);
            }
        }

        public void SetBloodEnabled(bool enabled)
        {
            if (bloodEnabled && !enabled) blood.Stop(false, ParticleSystemStopBehavior.StopEmittingAndClear);
            bloodEnabled = enabled;
        }

        public void CharacterContact(CharacterImpact impact)
        {
            PlayContact(characterSound, impact.point, .48f);
            if (!characterDust.isPlaying) characterDust.Play(false);
            if (bloodEnabled && !blood.isPlaying) blood.Play(false);
            for (int i = 0; i < 6; i++)
            {
                var emission = new ParticleSystem.EmitParams
                {
                    position = impact.point + impact.normal * .025f,
                    velocity = impact.normal * UnityEngine.Random.Range(.7f, 2.5f) +
                        UnityEngine.Random.insideUnitSphere * .6f,
                    startLifetime = UnityEngine.Random.Range(.10f, .24f),
                    startSize = UnityEngine.Random.Range(.013f, .031f),
                    startColor = Color.Lerp(new Color(.25f,.027f,.018f,.68f),
                        new Color(.53f,.086f,.065f,.62f), UnityEngine.Random.value),
                    rotation = UnityEngine.Random.Range(0, 360)
                };
                if (bloodEnabled) blood.Emit(emission, 1);
                if (i >= 3) continue;
                emission.startSize *= 2;
                emission.startColor = new Color(.58f,.58f,.51f,.32f);
                characterDust.Emit(emission, 1);
            }
        }

        public void Update(float delta,float effectsVolume)
        {
            volume = effectsVolume;
            float now = Time.unscaledTime;
            for (int i = 0; i < PoolSize; i++)
            {
                ref var casing = ref cases[i];
                if (traces[i].line.enabled && now >= traces[i].end) traces[i].line.enabled = false;
                if (!casing.body.gameObject.activeSelf) continue;
                if (now >= casing.end) { casing.body.gameObject.SetActive(false); continue; }
                var velocity = casing.velocity;
                if (velocity.sqrMagnitude < .005f) continue;
                if (Physics.Raycast(casing.body.position,velocity.normalized,out var floor,velocity.magnitude * delta,
                    SpawnPlacement.EnvironmentMask,QueryTriggerInteraction.Ignore))
                {
                    if (velocity.sqrMagnitude > 1.20f) PlayContact(brassSound,floor.point,.09f);
                    casing.body.position = floor.point + floor.normal * .018f;
                    casing.velocity = Vector3.Reflect(velocity,floor.normal) * .25f;
                }
                else { casing.body.position += velocity * delta; casing.velocity += Vector3.down * (7.5f * delta); }
                casing.body.Rotate(casing.spin * delta,Space.Self);
            }
        }

        void PlayContact(AudioClip clip,Vector3 point,float gain)
        {
            if (clip == null || volume <= 0) return;
            ContactSource(point).PlayOneShot(clip, gain * volume);
        }

        static AudioClip ContactClip(string name) => Resources.Load<AudioClip>("Combat/" + name);

        AudioSource ContactSource(Vector3 point)
        {
            var source = worldSound[soundCursor++ % worldSound.Length];
            source.Stop();
            source.transform.position = point;
            return source;
        }

        ParticleSystem Emitters(string label,Material material,int max)
        {
            var item = new GameObject(label);
            item.transform.SetParent(owner.transform,false);
            var system = item.AddComponent<ParticleSystem>();
            system.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = system.main;
            main.playOnAwake = false;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = max;
            main.loop = true;
            var emission = system.emission;
            emission.enabled = false;
            var shape = system.shape;
            shape.enabled = false;
            var colors = system.colorOverLifetime;
            colors.enabled = true;
            var gradient = new Gradient();
            gradient.SetKeys(new[] { new GradientColorKey(Color.white,0),new GradientColorKey(Color.white,1) },
                new[] { new GradientAlphaKey(1,0),new GradientAlphaKey(.65f,.35f),new GradientAlphaKey(0,1) });
            colors.color = gradient;
            var render = system.GetComponent<ParticleSystemRenderer>();
            render.sharedMaterial = material;
            render.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            render.receiveShadows = false;
            return system;
        }

        static Material ParticleMaterial(Texture texture,bool additive)
        {
            var shader = Resources.Load<Shader>("Exhibition/CombatParticles");
            var material = new Material(shader);
            material.SetTexture("_BaseMap",texture);
            
            material.SetFloat("_SrcBlend",(float)UnityEngine.Rendering.BlendMode.SrcAlpha);
            material.SetFloat("_DstBlend",(float)(additive ? UnityEngine.Rendering.BlendMode.One : UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha));
            
            return material;
        }

        static Texture2D SpriteMask(bool irregular)
        {
            const int n = 48;
            var sprite = new Texture2D(n,n,TextureFormat.RGBA32,false);
            sprite.wrapMode = TextureWrapMode.Clamp;
            var pixels = new Color32[n*n];
            for (int y = 0; y < n; y++)
            for (int x = 0; x < n; x++)
            {
                var v = new Vector2((x + .5f) * 2 / n - 1,(y + .5f) * 2 / n - 1);
                float angular = Mathf.Atan2(v.y,v.x);
                float edge = irregular ? .64f + .17f * Mathf.Sin(angular * 5 + 1) + .12f * Mathf.Cos(angular * 9) : .94f;
                float energy = Mathf.SmoothStep(0,1,Mathf.Clamp01(1 - v.magnitude / edge));
                if (irregular) energy = Mathf.Sqrt(energy);
                pixels[y*n+x] = new Color32(255,255,255,(byte)(energy * 255));
            }
            sprite.SetPixels32(pixels);
            sprite.Apply(false,true);
            return sprite;
        }

        public void Dispose()
        {
            UnityEngine.Object.Destroy(owner);
            UnityEngine.Object.Destroy(luminous);
            UnityEngine.Object.Destroy(alpha);
            UnityEngine.Object.Destroy(tracerMaterial);
            UnityEngine.Object.Destroy(brass);
            UnityEngine.Object.Destroy(flashTexture);
            UnityEngine.Object.Destroy(smokeTexture);
        }

        public static ImpactSurface Classify(Collider collider, Vector3 point)
        {
            if (collider is CharacterController) return ImpactSurface.Player;
            if (collider == null) return ImpactSurface.Concrete;

            var physicsMaterial = collider.sharedMaterial;
            if (physicsMaterial != null && TrySurface(physicsMaterial.name, out var physical)) return physical;

            var visual = SurfaceRenderer(collider, point);
            if (visual == null) return TrySurface(collider.name, out var proxy) ? proxy : ImpactSurface.Concrete;
            var material = visual.sharedMaterial;
            if (material != null && TrySurface(material.name, out var rendered)) return rendered;
            return TrySurface(visual.name + " " + collider.name, out var named) ? named : ImpactSurface.Concrete;
        }

        static Renderer SurfaceRenderer(Collider collider, Vector3 point)
        {
            if (collider.TryGetComponent<Renderer>(out var direct) && IsVisual(direct)) return direct;
            var mesh = collider is MeshCollider meshCollider ? meshCollider.sharedMesh : null;
            Renderer nearest = null;
            // Stay inside the struck object so a bare collision proxy cannot pick a distant decoration.
            float distance = .09f;
            foreach (var candidate in collider.GetComponentsInChildren<Renderer>())
            {
                if (!IsVisual(candidate)) continue;
                if (mesh != null && candidate.TryGetComponent<MeshFilter>(out var filter) && filter.sharedMesh == mesh)
                    return candidate;
                float separation = candidate.bounds.SqrDistance(point);
                if (separation > distance) continue;
                nearest = candidate;
                distance = separation;
            }
            if (nearest != null) return nearest;

            for (Transform parent = collider.transform.parent; parent != null; parent = parent.parent)
                if (parent.TryGetComponent<Renderer>(out var enclosing) && IsVisual(enclosing) &&
                    enclosing.bounds.SqrDistance(point) <= .09f) return enclosing;
            return null;
        }

        static bool IsVisual(Renderer renderer) => renderer != null && renderer.enabled &&
            (renderer is MeshRenderer || renderer is SkinnedMeshRenderer);

        static bool TrySurface(string name, out ImpactSurface surface)
        {
            if (Has(name,"steel") || Has(name,"metal") || Has(name,"acero") || Has(name,"container") || Has(name,"propane"))
                surface = ImpactSurface.Metal;
            else if (Has(name,"tierra") || Has(name,"dirt") || Has(name,"soil") || Has(name,"sand"))
                surface = ImpactSurface.Earth;
            else if (Has(name,"wood") || Has(name,"madera"))
                surface = ImpactSurface.Wood;
            else if (Has(name,"concrete") || Has(name,"concreto") || Has(name,"hormigón"))
                surface = ImpactSurface.Concrete;
            else
            {
                surface = default;
                return false;
            }
            return true;
        }

        static bool Has(string value,string part) => value.IndexOf(part,StringComparison.OrdinalIgnoreCase) >= 0;
    }
}
