using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace StrikeZone
{
    public sealed class ArenaPresentation : IDisposable
    {
        sealed class Avatar
        {
            public Transform root, torso, head, leftLeg, rightLeg, leftArm, rightArm;
            public readonly GameObject[] weapons = new GameObject[WeaponSpec.Count];
            public FighterFrame previous;
            public AudioSource audio, fireAudio, weaponAudio;
            public AnimatedRig rig;
            public float nextStep;
            public float deathAt;
            public Vector3 corpsePosition;
            public Quaternion corpseRotation;
            public Renderer[] renderers;
            public int[] originalLayers;
            int hiddenLayer = -1;

            public void HideFrom(int layer)
            {
                if (hiddenLayer == layer) return;
                if (renderers == null)
                {
                    renderers = root.GetComponentsInChildren<Renderer>(true);
                    originalLayers = Array.ConvertAll(renderers,renderer => renderer.gameObject.layer);
                }
                hiddenLayer = layer;
                for (int i = 0; i < renderers.Length; i++)
                    renderers[i].gameObject.layer = layer >= 0 ? layer : originalLayers[i];
            }
        }

        sealed class CameraRig
        {
            public Camera camera;
            public Transform root;
            public AnimatedRig arms;
            public readonly GameObject[] held = new GameObject[WeaponSpec.Count];
            public FighterFrame previous;
            public int slot = -1;
            public bool first;
            public Vector3 feet;
            public float eyeHeight = 1.58f, recoil, stride;
        }

        static readonly Rect FullView = new(0,0,1,1), LeftView = new(0,0,.5f,1), RightView = new(.5f,0,.5f,1);
        static readonly int FirstViewLayer = LayerMask.NameToLayer("FirstPersonView"),
            RightViewLayer = LayerMask.NameToLayer("SpectatorViewRight"),
            LeftAvatarLayer = LayerMask.NameToLayer("SpectatorAvatarLeft"),
            RightAvatarLayer = LayerMask.NameToLayer("SpectatorAvatarRight");
        readonly ArenaLayout arena;
        readonly WeaponSpec[] specs;
        readonly Avatar[] avatars = new Avatar[DuelFrame.MaxPlayers];
        readonly CameraRig primary;
        CameraRig secondary;
        readonly int worldMask;
        readonly AudioSource localAudio, localFire, localWeapon, ambience;
        public WeaponAudio WeaponAudio { get; }
        public AudioSource LocalWeaponEffects => localWeapon;
        public AudioSource LocalWeaponAttack => localFire;
        readonly int[] presentedShots = new int[DuelFrame.MaxPlayers];
        readonly AudioClip tap, hurt, step, pickup, elimination, tick, start, jump;
        readonly OperatorVisual art;
        readonly ArenaLighting lighting;
        TacticalMap tacticalMap;
        public TacticalMap Map => tacticalMap ??= new TacticalMap(arena);
        public bool VisualReady { get; private set; }
        readonly List<AudioClip> generated = new();
        readonly ShotEffects effects;
        readonly Material[] weaponMaterials = new Material[WeaponSpec.Count];
        readonly Material supplySign;
        readonly Light directional;
        float nextStep;
        int countdown = -1;
        public float HitUntil { get; private set; }
        public float HeadshotUntil { get; private set; }
        public float HurtUntil { get; private set; }
        public float KillUntil { get; private set; }
        public float ShotUntil { get; private set; }
        public bool TargetVisible { get; private set; }
        int lastImpact;

        public ArenaPresentation(ArenaLayout arena, WeaponSpec[] specs, int localSlot, OperatorVisual art = null)
        {
            this.arena = arena;
            this.specs = specs;
            this.art = art;
            directional = Array.Find(arena.GetComponentsInChildren<Light>(), light => light.type == LightType.Directional);
            var camera = arena.playerCamera;
            camera.enabled = false;
            worldMask = camera.cullingMask & ~(LayerBit(FirstViewLayer) | LayerBit(RightViewLayer));
            lighting = new ArenaLighting(camera);
            localAudio = camera.gameObject.AddComponent<AudioSource>();
            localAudio.playOnAwake = false;
            localFire = WeaponSource(Child(camera.transform, "Audio de disparo local").gameObject, false, true);
            localWeapon = WeaponSource(Child(camera.transform, "Audio de manejo local").gameObject, false);
            WeaponAudio = new WeaponAudio(specs, art);
            ambience = Child(camera.transform, "Ambiente").gameObject.AddComponent<AudioSource>();
            ambience.outputAudioMixerGroup = art != null ? art.ambienceGroup : null;
            localAudio.outputAudioMixerGroup = art != null ? art.effects : null;
            ambience.clip = Resources.Load<AudioClip>("Exhibition/Industrial");
            if (ambience.clip == null && art != null) ambience.clip = art.ambience;
            if (ambience.clip == null) ambience.clip = Tone("Ventilación industrial", 1, 55, .12f, true);
            ambience.loop = true;
            ambience.volume = 0;
            ambience.Play();

            if (art == null)
                for (int i = 0; i < WeaponSpec.Count; i++)
                    weaponMaterials[i] = ArenaLayout.MaterialFor(specs[i].color, .38f);
            tap = Tone("Impacto confirmado", .09f, 760, .05f);
            hurt = Tone("Daño", .19f, 130, .5f);
            step = art?.step ?? Tone("Paso", .095f, 85, .68f);
            pickup = (art != null ? art.pickup : null) ?? Tone("Suministro", .2f, 600, .1f);
            jump = art != null ? art.jump : null;
            elimination = Tone("Confirmación de eliminación", .34f, 500, .06f);
            tick = Tone("Cuenta regresiva", .12f, 470, .015f);
            start = Tone("Inicio", .26f, 880, .05f);

            primary = BuildView(camera,FirstViewLayer);
            effects = new ShotEffects(arena.transform, art?.characterImpact, art?.impact);
            if (arena.pickupModels is { Length: > 0 })
            {
                supplySign = ArenaLayout.MaterialFor(new Color(.91f, .96f, .93f));
                for (int index = 0; index < arena.pickupModels.Length; index++) DecorateSupply(arena.pickupModels[index], index);
            }
        }

        CameraRig BuildView(Camera camera, int viewLayer)
        {
            var view = new CameraRig { camera = camera, root = Child(camera.transform,"Brazos y arma") };
            if (art != null)
            {
                view.arms = UnityEngine.Object.Instantiate(art.arms, view.root, false).GetComponent<AnimatedRig>();
                ApplyLayer(view.arms.transform, viewLayer);
                view.arms.WarmAppearances();
            }
            else for (int i = 0; i < WeaponSpec.Count; i++)
            {
                var grip = Child(view.root, specs[i].title);
                view.held[i] = grip.gameObject;
                Limb(grip, "Guante derecho", new(.01f,-.035f,.02f), new(.12f,.13f,.32f), arena.dark, new(11,-9,0));
                Limb(grip, "Guante izquierdo", new(-.12f,-.07f,.31f), new(.12f,.13f,.34f), arena.steel, new(-13,-28,0));
                BuildWeapon(grip, i, true);
                ApplyLayer(grip, viewLayer);
            }

            return view;
        }

        static int LayerBit(int layer) => layer < 0 ? 0 : 1 << layer;

        CameraRig CreateSecondary()
        {
            var camera = Child(arena.transform,"Espectador · derecha").gameObject.AddComponent<Camera>();
            camera.CopyFrom(primary.camera);
            camera.enabled = false;
            camera.depth = primary.camera.depth + 1;
            return BuildView(camera,RightViewLayer);
        }

        void DecorateSupply(Transform root, int index)
        {
            root.localScale = Vector3.one;
            if (root.TryGetComponent<Renderer>(out var placeholder)) placeholder.enabled = false;
            if (SupplyPoints.Health(index))
            {
                if (art != null && art.healthSupplyMesh != null)
                {
                    var model = Child(root, "Botiquín");
                    var bounds = art.healthSupplyMesh.bounds;
                    float size = Mathf.Max(bounds.size.x, bounds.size.y, bounds.size.z);
                    model.localScale = Vector3.one * (.55f / size);
                    model.localPosition = -bounds.center * model.localScale.x;
                    model.gameObject.AddComponent<MeshFilter>().sharedMesh = art.healthSupplyMesh;
                    model.gameObject.AddComponent<MeshRenderer>().sharedMaterials = art.healthSupplyMaterials;
                }
                else Limb(root, "Botiquín", Vector3.zero, new(.48f,.25f,.35f), arena.teal, Vector3.zero);
                Limb(root, "Cruz médica", new(0,.27f,0), new(.30f,.04f,.09f), supplySign, Vector3.zero);
                Limb(root, "Cruz médica", new(0,.27f,0), new(.09f,.04f,.30f), supplySign, Vector3.zero);
                return;
            }
            Limb(root, "Caja de munición", Vector3.zero, new(.55f,.23f,.37f), arena.orange, Vector3.zero);
            for (int cartridge = -1; cartridge <= 1; cartridge++)
                Limb(root, "Cartucho", new(cartridge * .12f,.14f,0), new(.07f,.065f,.23f), supplySign, Vector3.zero);
        }

        Avatar BuildAvatar(int index)
        {
            if (art != null)
            {
                var rig = UnityEngine.Object.Instantiate(art.opponent, arena.transform, false).GetComponent<AnimatedRig>();
                OperatorPalette.Apply(rig, index);
                return new Avatar { root = rig.transform, rig = rig, audio = SpatialSource(rig.gameObject, art.effects),
                    fireAudio = WeaponSource(Child(rig.transform, "Disparo remoto").gameObject, true, true),
                    weaponAudio = WeaponSource(Child(rig.transform, "Manejo remoto").gameObject, true) };
            }
            var avatar = new Avatar { root = Child(arena.transform, "Operador " + (index + 1)) };
            var armor = arena.bodyColors[index % arena.bodyColors.Length];
            avatar.torso = Limb(avatar.root, "Chaleco", new(0,1.24f,0), new(.51f,.55f,.28f), armor, Vector3.zero);
            avatar.head = Limb(avatar.root, "Casco", new(0,1.65f,0), new(.29f,.29f,.27f), arena.steel, Vector3.zero);
            Limb(avatar.head, "Visor", new(0,.02f,.53f), new(.88f,.29f,.12f), armor, Vector3.zero);
            avatar.leftArm = Joint(avatar.root, "Brazo izquierdo", new(-.29f,1.39f,0), .48f, .14f, armor);
            avatar.rightArm = Joint(avatar.root, "Brazo derecho", new(.29f,1.39f,0), .48f, .14f, armor);
            avatar.leftLeg = Joint(avatar.root, "Pierna izquierda", new(-.15f,.94f,0), .87f, .19f, arena.dark);
            avatar.rightLeg = Joint(avatar.root, "Pierna derecha", new(.15f,.94f,0), .87f, .19f, arena.dark);
            var colors = new MaterialPropertyBlock();
            colors.SetColor("_BaseColor", OperatorPalette.ForSlot(index));
            foreach (var panel in avatar.root.GetComponentsInChildren<Renderer>())
                if (panel.sharedMaterial == armor) panel.SetPropertyBlock(colors);
            for (int i = 0; i < WeaponSpec.Count; i++)
            {
                var weapon = Child(avatar.rightArm, specs[i].title, new(0,-.43f,0));
                weapon.localRotation = Quaternion.Euler(65,0,0);
                BuildWeapon(weapon, i, false);
                avatar.weapons[i] = weapon.gameObject;
            }
            avatar.fireAudio = WeaponSource(Child(avatar.root, "Disparo remoto").gameObject, true, true);
            avatar.weaponAudio = WeaponSource(Child(avatar.root, "Manejo remoto").gameObject, true);
            avatar.audio = avatar.root.gameObject.AddComponent<AudioSource>();
            avatar.audio.spatialBlend = 1;
            avatar.audio.minDistance = 2;
            avatar.audio.maxDistance = 35;
            avatar.audio.rolloffMode = AudioRolloffMode.Linear;
            return avatar;
        }

        Transform Joint(Transform parent, string title, Vector3 origin, float length, float width, Material material)
        {
            var joint = Child(parent, title, origin);
            Limb(joint, title, Vector3.down * (length * .5f), new(width,length,width), material, Vector3.zero);
            return joint;
        }

        void BuildWeapon(Transform parent, int index, bool firstPerson)
        {
            float length = index == 0 ? .28f : index == 1 ? .54f : .65f;
            Limb(parent, "Cuerpo del arma", new(0,.02f,length * .38f), new(.118f,.107f,length), weaponMaterials[index], Vector3.zero);
            Limb(parent, "Cañón", new(0,.022f,length * .92f), new(.057f,.057f,length * .36f), arena.dark, Vector3.zero);
            Limb(parent, "Empuñadura", new(0,-.095f,.025f), new(.08f,.17f,.092f), arena.dark, new(-15,0,0));
            Limb(parent, "Punto de mira", new(0,.083f,length * .77f), new(.025f,.024f,.032f), arena.orange, Vector3.zero);
            if (index == 1) Limb(parent, "Cargador", new(0,-.105f,.19f), new(.075f,.18f,.085f), arena.dark, new(14,0,0));
            if (index == 2) Limb(parent, "Guardamanos", new(0,-.035f,.39f), new(.14f,.071f,.27f), weaponMaterials[index], Vector3.zero);
        }

        public void Render(DuelFrame state, int slot, float yaw, float pitch, GameOptions options, float delta,SpectatorDirector spectator = null)
        {
            TargetVisible = false;
            bool dual = spectator?.Dual == true;
            float time = Time.unscaledTime;
            var local = state.Fighter(slot);
            if (local.spawn == 0) { HideViews(); return; }
            bool firstView = spectator == null || dual && spectator.LeftFirst && local.health > 0;
            var camera = primary.camera;
            camera.rect = dual ? LeftView : FullView;
            camera.cullingMask = worldMask | (firstView ? LayerBit(FirstViewLayer) : 0);
            if (dual && firstView) camera.cullingMask &= ~LayerBit(LeftAvatarLayer);
            lighting.Apply(options);
            ambience.volume = Mathf.MoveTowards(ambience.volume,options.ambience * .62f,delta * .29f);
            if (directional != null)
            {
                directional.shadows = options.shadows ? LightShadows.Soft : LightShadows.None;
                directional.shadowResolution = (UnityEngine.Rendering.LightShadowResolution)options.shadowQuality;
            }

            effects.Update(delta,options.effects);
            bool targetChanged = primary.slot != slot || primary.previous.spawn != local.spawn;
            bool switched = primary.slot != slot || primary.first != firstView;
            var old = switched || primary.previous.spawn == 0 ? local : primary.previous;
            if (switched || targetChanged)
            {
                primary.recoil = 0;
                HitUntil = HeadshotUntil = HurtUntil = KillUntil = ShotUntil = 0;
            }
            primary.slot = slot;
            primary.first = firstView;
            if (!firstView && avatars[slot] == null)
            {
                avatars[slot] = BuildAvatar(slot);
                avatars[slot].previous = local;
            }
            bool localShot = firstView && local.shotEvent > old.shotEvent;
            if (localShot)
            {
                PlayWeaponAttack(slot, local, localFire, options.effects, false);
                if (!dual) Flash(slot, local);
                primary.recoil = Mathf.Min(4, primary.recoil + specs[local.shotWeapon].recoil);
                ShotUntil = time + .11f;
            }
            if (firstView && local.hitEvent > old.hitEvent)
            {
                HitUntil = time + .15f;
                HeadshotUntil = local.headshotEvent > old.headshotEvent ? time + .65f : 0;
                localAudio.PlayOneShot(tap, options.effects * .7f);
            }
            if (firstView && old.spawn == local.spawn && local.health < old.health) { HurtUntil = time + .25f; localAudio.PlayOneShot(hurt, options.effects * .55f); }
            if (firstView && local.kills > old.kills) { KillUntil = time + 1.45f; localAudio.PlayOneShot(elimination, options.effects * .55f); }

            if (firstView && old.grounded && !local.grounded && jump != null && local.position.y > old.position.y)
                localAudio.PlayOneShot(jump, options.effects * .4f);
            if (firstView && !old.grounded && local.grounded && old.spawn == local.spawn) localAudio.PlayOneShot(step, options.effects * .32f);
            if (firstView && local.pickupEvent > old.pickupEvent) localAudio.PlayOneShot(pickup, options.effects * .55f);
            if (firstView && local.health > 0)
                PlayHandling(local, old, localWeapon, options.effects, false, !VisualReady || local.spawn != old.spawn);
            if (firstView && local.speed > 1.25f && local.grounded && time >= nextStep && state.InCombat)
            {
                localAudio.PlayOneShot(step, options.effects * (local.crouch ? .14f : .34f));
                nextStep = time + (local.sprint ? .27f : .41f);
            }
            if (state.phase == MatchPhase.Countdown)
            {
                int second = Mathf.CeilToInt(state.remaining);
                if (countdown != second) localAudio.PlayOneShot(tick, options.ui * .45f);
                countdown = second;
            }
            else if (countdown != -1)
            {
                countdown = -1;
                if (state.InCombat) localAudio.PlayOneShot(start, options.ui * .48f);
            }
            float blend = VisualReady ? 1 - Mathf.Exp(-delta * 22) : 1;
            RenderView(primary,local,old,yaw,pitch,options,delta,blend,switched,targetChanged,state.InCombat,dual,spectator);
            int rightSlot = dual ? spectator.RightTarget : -1;
            bool rightFirst = dual && spectator.RightFirst && state.Fighter(rightSlot).health > 0;
            if (dual) RenderSecondary(state,rightSlot,slot,rightFirst,options,delta,blend);
            else if (secondary != null)
            {
                secondary.camera.enabled = false;
                secondary.root.gameObject.SetActive(false);
                secondary.slot = -1;
            }
            var equipped = specs[local.weapon];
            VisualReady = true;
            camera.enabled = true;
            for (int opponent = 0; opponent < avatars.Length; opponent++)
                {
                    if (arena.training && opponent != DuelSimulation.PracticeSlot) continue;
                    bool primaryFirst = opponent == slot && firstView;
                    if (primaryFirst && !dual)
                    {
                        if (avatars[opponent] != null)
                        {
                            avatars[opponent].root.gameObject.SetActive(false);
                            avatars[opponent].previous = local;
                        }
                        continue;
                    }
                    if (!state.players[opponent].connected || state.players[opponent].spectator || state.players[opponent].fighter.spawn == 0)
                    {
                        presentedShots[opponent] = 0;
                        if (avatars[opponent] != null)
                        {
                            avatars[opponent].root.gameObject.SetActive(false);
                            avatars[opponent].previous = default;
                        }
                        continue;
                    }
                    avatars[opponent] ??= BuildAvatar(opponent);
                    var avatar = avatars[opponent];
                    avatar.HideFrom(primaryFirst ? LeftAvatarLayer : opponent == rightSlot && rightFirst ? RightAvatarLayer : -1);
                    avatar.root.gameObject.SetActive(true);
                    RenderAvatar(opponent,state.Fighter(opponent),blend,time,options.effects,delta,!primaryFirst);
                }
            if (dual && localShot) Flash(slot,local,true);
            PresentConfirmedImpacts(state, options.blood);
            if (spectator == null && state.InCombat && local.health > 0)
                TargetVisible = CheckAim(camera.ViewportPointToRay(new Vector3(.5f, .5f)), state, slot, equipped.range);

            for (int i = 0; i < arena.pickupModels.Length; i++)
            {
                var model = arena.pickupModels[i];
                model.gameObject.SetActive(SupplyPoints.Available(state.pickups, i));
                model.localRotation = Quaternion.Euler(0, time * 42 + i * 26, 0);
                model.localPosition = arena.pickupPositions[i] + Vector3.up * (Mathf.Sin(time * 2.6f + i) * .085f);
            }
        }

        public void HideViews()
        {
            if (primary.camera != null) primary.camera.enabled = false;
            if (secondary?.camera != null) secondary.camera.enabled = false;
        }

        void RenderSecondary(DuelFrame state,int slot,int leftSlot,bool first,GameOptions options,float delta,float blend)
        {
            secondary ??= CreateSecondary();
            var view = secondary;
            var camera = view.camera;
            camera.rect = RightView;
            camera.targetDisplay = primary.camera.targetDisplay;
            camera.enabled = true;
            camera.clearFlags = slot >= 0 ? primary.camera.clearFlags : CameraClearFlags.SolidColor;
            camera.backgroundColor = slot >= 0 ? primary.camera.backgroundColor : new Color(.025f,.039f,.043f);
            camera.GetUniversalAdditionalCameraData().renderPostProcessing = slot >= 0 && options.postProcessing;
            if (slot < 0)
            {
                camera.cullingMask = 0;
                view.slot = -1;
                view.root.gameObject.SetActive(false);
                return;
            }
            camera.cullingMask = worldMask | (first ? LayerBit(RightViewLayer) : 0);
            if (first) camera.cullingMask &= ~LayerBit(slot == leftSlot && primary.first ? LeftAvatarLayer : RightAvatarLayer);
            var actor = state.Fighter(slot);
            bool switched = view.slot != slot || view.first != first;
            bool snap = view.slot != slot || actor.spawn != view.previous.spawn;
            var old = switched || snap ? actor : view.previous;
            if (switched || snap) view.recoil = 0;
            if (first && actor.shotEvent > old.shotEvent) view.recoil = Mathf.Min(4, view.recoil + specs[actor.shotWeapon].recoil);
            view.slot = slot;
            view.first = first;
            RenderView(view,actor,old,actor.yaw,actor.pitch,options,delta,blend,switched,snap,state.InCombat,true);
        }

        void RenderView(CameraRig view,FighterFrame actor,FighterFrame old,float yaw,float pitch,GameOptions options,
            float delta,float blend,bool switched,bool snap,bool playing,bool split,SpectatorDirector director = null)
        {
            var camera = view.camera;
            if (snap || switched) view.feet = actor.position;
            view.feet = Vector3.Lerp(view.feet,actor.position,blend);
            view.eyeHeight = Mathf.Lerp(view.eyeHeight, actor.health == 0 ? .58f : actor.crouch ? .98f : 1.58f, blend);
            view.stride += actor.speed * delta * 2.8f;
            float bob = playing && actor.grounded && options.bob ? Mathf.Sin(view.stride) * .006f * actor.speed : 0;
            view.recoil = Mathf.MoveTowards(view.recoil,0,delta * 12f);
            if (view.first)
            {
                camera.orthographic = false;
                camera.transform.SetPositionAndRotation(view.feet + Vector3.up * (view.eyeHeight + bob),
                    Quaternion.Euler(pitch - view.recoil,yaw,0));
            }
            else if (director != null) director.Place(camera,actor,delta,split && director.LeftFirst,snap);
            else SpectatorDirector.PlaceThirdPerson(camera,actor,delta,split && (actor.health == 0),snap);

            bool showArms = view.first && actor.health > 0;
            view.root.gameObject.SetActive(view.first);
            float fov = actor.aiming && view.first ? options.fov * .77f : options.fov;
            // A half-width viewport keeps the horizontal framing of the original first-person rig.
            if (split && view.first) fov = 2 * Mathf.Rad2Deg * Mathf.Atan(2 * Mathf.Tan(fov * Mathf.Deg2Rad * .5f));
            camera.fieldOfView = !view.first || actor.health == 0 || switched || actor.weapon != old.weapon || snap
                ? fov : Mathf.Lerp(camera.fieldOfView,fov,blend);
            if (view.arms != null)
            {
                view.arms.gameObject.SetActive(showArms);
                if (showArms) view.arms.UpdateFrame(actor,old,delta);
            }
            else for (int i = 0; i < view.held.Length; i++) view.held[i].SetActive(i == actor.weapon && showArms);
            var offset = view.arms != null
                ? actor.aiming ? new Vector3(-.085f,.025f,.045f) : Vector3.zero
                : actor.aiming ? new Vector3(.005f,-.18f,.29f) : new Vector3(.225f,-.235f,.31f);
            offset.y += bob * options.sway;
            offset.z -= view.recoil * .019f * options.sway;
            if (view.arms == null && actor.reload > 0)
                offset.y -= .21f * Mathf.Sin(Mathf.PI * actor.reload / specs[actor.weapon].reload);
            view.root.localPosition = Vector3.Lerp(view.root.localPosition,offset,blend);
            view.root.localRotation = Quaternion.Euler(actor.sprint ? 15 : 0,0,Mathf.Sin(view.stride) * actor.speed * .2f * options.sway);
            view.previous = actor;
        }

        void PresentConfirmedImpacts(DuelFrame state, bool blood)
        {
            effects.SetBloodEnabled(blood);
            int first = Mathf.Max(lastImpact + 1, state.impactSequence - DuelFrame.ImpactCapacity + 1);
            for (int seq = first; seq <= state.impactSequence; seq++)
            {
                var contact = state.impacts[(seq - 1) % DuelFrame.ImpactCapacity];
                if (contact.sequence != seq || state.elapsed - contact.at > .30f) continue;
                effects.CharacterContact(contact);
                if (state.Fighter(contact.victim).spawn == contact.spawn)
                    avatars[contact.victim]?.rig?.React();
            }
            lastImpact = state.impactSequence;
        }

        bool CheckAim(Ray ray, DuelFrame state, int localSlot, float range)
        {
            float closest = AimVisibility.Obstruction(ray, range);
            int target = -1;
            for (int slot = 0; slot < avatars.Length; slot++)
            {
                if (slot == localSlot || !AimVisibility.Eligible(state.players[slot])) continue;
                var pose = state.Fighter(slot);
                Vector3 feet = avatars[slot]?.root.position ?? pose.position;
                float distance = AimVisibility.CapsuleDistance(ray, feet, pose.crouch);
                if (distance >= closest) continue;
                closest = distance;
                target = slot;
            }
            return target >= 0 && state.Fighter(target).protection <= 0;
        }

        void RenderAvatar(int index, FighterFrame frame, float blend, float time, float volume, float delta, bool cues)
        {
            var actor = avatars[index];
            bool respawn = actor.previous.spawn != frame.spawn;
            if (frame.health <= 0)
            {
                if (respawn || actor.previous.health > 0 || actor.deathAt <= 0)
                    BeginDeath(actor, frame, time);
                float age = Mathf.Max(0, time - actor.deathAt);
                Vector3 anchor = actor.corpsePosition;
                float descent = Mathf.SmoothStep(0, 1, Mathf.Clamp01(age / .42f));
                anchor.y = Mathf.Lerp(frame.position.y, anchor.y, descent);
                var turn = Quaternion.Slerp(Quaternion.Euler(0, frame.yaw, 0), actor.corpseRotation,
                    Mathf.SmoothStep(0, 1, age / .20f));
                actor.root.SetPositionAndRotation(anchor, turn);
                float visible = frame.respawn <= 0 ? 1 : Mathf.SmoothStep(.02f, 1, frame.respawn / .23f);
                float uncrouch = frame.crouch ? Mathf.Lerp(.68f, 1, Mathf.Clamp01(age / .16f)) : 1;
                actor.root.localScale = new Vector3(visible, visible * uncrouch, visible);
                if (actor.rig == null)
                {
                    actor.root.rotation *= Quaternion.Euler(0, 0, 87 * Mathf.SmoothStep(0, 1, age / .5f));
                    actor.root.position += Vector3.up * .23f;
                    foreach (var item in actor.weapons) item.SetActive(false);
                }
            }
            else
            {
                actor.deathAt = 0;
                actor.root.position = respawn ? frame.position : Vector3.Lerp(actor.root.position, frame.position, blend);
                var facing = Quaternion.Euler(0, frame.yaw, 0);
                actor.root.rotation = respawn ? facing : Quaternion.Slerp(actor.root.rotation, facing, blend);
                actor.root.localScale = respawn ? Vector3.one : Vector3.Lerp(actor.root.localScale, new Vector3(1, frame.crouch ? .68f : 1, 1), blend);
            }
            if (actor.rig != null)
            {
                bool fired = !respawn && frame.shotEvent > actor.previous.shotEvent;
                if (fired && cues) PlayWeaponAttack(index, frame, actor.fireAudio, volume, true);
                actor.rig.UpdateFrame(frame, actor.previous, delta);
                if (fired && cues) Flash(index, frame);
                if (cues && frame.health > 0) PlayHandling(frame, actor.previous, actor.weaponAudio, volume, true, respawn);
                if (cues && frame.grounded && frame.speed > 1.25f && time >= actor.nextStep)
                {
                    actor.nextStep = time + (frame.sprint ? .27f : .41f);
                    actor.audio.PlayOneShot(step, volume * .28f);
                }
                if (cues && actor.previous.grounded && !frame.grounded && jump != null && frame.position.y > actor.previous.position.y)
                    actor.audio.PlayOneShot(jump, volume * .4f);
                actor.previous = frame;
                return;
            }
            if (frame.health <= 0) { actor.previous = frame; return; }
            float pace = Mathf.Sin(time * (frame.sprint ? 15 : 10)) * frame.speed * 5;
            actor.leftLeg.localRotation = Quaternion.Euler(frame.grounded ? pace : 22, 0, 0);
            actor.rightLeg.localRotation = Quaternion.Euler(frame.grounded ? -pace : -16, 0, 0);
            actor.head.localRotation = Quaternion.Euler(frame.pitch * .55f,0,0);
            actor.leftArm.localRotation = Quaternion.Euler(-70 + frame.pitch * .45f,0,12);
            actor.rightArm.localRotation = Quaternion.Euler((frame.reload > 0 ? -37 : -77) + frame.pitch * .6f,0,-4);
            for (int i = 0; i < actor.weapons.Length; i++) actor.weapons[i].SetActive(i == frame.weapon);
            if (!respawn && frame.shotEvent > actor.previous.shotEvent)
            {
                if (cues) { PlayWeaponAttack(index, frame, actor.fireAudio, volume, true); Flash(index, frame); }
                actor.rightArm.localRotation *= Quaternion.Euler(-8,0,0);
            }
            if (cues && frame.health > 0) PlayHandling(frame, actor.previous, actor.weaponAudio, volume, true, respawn);
            actor.previous = frame;
        }

        void PlayHandling(FighterFrame frame, FighterFrame old, AudioSource source, float volume, bool spatial, bool newSpawn)
        {
            int weapon = frame.weapon;
            if (newSpawn || weapon != old.weapon) WeaponAudio.Play(source, weapon, WeaponSound.Equip, volume, spatial);
            if (frame.reload > old.reload + .1f) WeaponAudio.Play(source, weapon, WeaponSound.Reload, volume, spatial);
            if (!newSpawn && frame.emptyEvent > old.emptyEvent) WeaponAudio.Play(source, weapon, WeaponSound.Empty, volume, spatial);
        }

        void PlayWeaponAttack(int slot, FighterFrame frame, AudioSource source, float effectsVolume, bool spatial)
        {
            if (frame.shotEvent <= presentedShots[slot]) return;
            presentedShots[slot] = frame.shotEvent;
            WeaponAudio.Play(source, frame.shotWeapon, WeaponSound.Fire, effectsVolume, spatial);
        }

        void Flash(int index, FighterFrame fighter, bool body = false)
        {
            int weapon = fighter.shotWeapon;
            var muzzle = DuelSimulation.Eye(fighter) + Quaternion.Euler(fighter.pitch,fighter.yaw,0) * new Vector3(.16f,-.1f,.6f);
            var rig = !body && index == primary.slot && primary.first ? primary.arms : avatars[index]?.rig;
            if (rig != null && fighter.weapon == weapon && rig.muzzles[weapon] != null) muzzle = rig.muzzles[weapon].position;
            effects.Emit(muzzle,fighter);
        }

        static void BeginDeath(Avatar actor, FighterFrame frame, float time)
        {
            actor.deathAt = Mathf.Max(.0001f, time);
            actor.corpsePosition = frame.position;
            if (Physics.Raycast(frame.position + Vector3.up * .25f, Vector3.down, out var floor, 4f,
                SpawnPlacement.EnvironmentMask, QueryTriggerInteraction.Ignore))
                actor.corpsePosition.y = floor.point.y + .02f;
            // The imported clips fall backwards. Favor a direction that has room for the body.
            float yaw = frame.yaw;
            foreach (int turn in DeathTurns)
            {
                var behind = Quaternion.Euler(0, frame.yaw + turn, 0) * Vector3.back;
                if (Physics.SphereCast(frame.position + Vector3.up * .57f, .23f, behind, out _,
                    .98f, SpawnPlacement.EnvironmentMask, QueryTriggerInteraction.Ignore)) continue;
                yaw = frame.yaw + turn;
                break;
            }
            actor.corpseRotation = Quaternion.Euler(0, yaw, 0);
        }

        static readonly int[] DeathTurns = { 0, 45, -45, 90, -90, 180 };

        AudioSource WeaponSource(GameObject owner, bool spatial, bool attack = false)
        {
            // Keep the original Effects route while combat cues retain their dedicated sources.
            var source = spatial ? SpatialSource(owner, art?.effects) : owner.AddComponent<AudioSource>();
            source.outputAudioMixerGroup = art?.effects;
            source.playOnAwake = false;
            source.priority = attack ? (spatial ? 60 : 24) : (spatial ? 98 : 54);
            source.pitch = 1;
            source.spatialBlend = spatial ? 1 : 0;
            return source;
        }

        public AudioSource RemoteWeaponSource(bool attack)
        {
            foreach (var actor in avatars)
                if (actor?.root.gameObject.activeInHierarchy == true) return attack ? actor.fireAudio : actor.weaponAudio;
            return null;
        }

        static AudioSource SpatialSource(GameObject owner, UnityEngine.Audio.AudioMixerGroup mixer)
        {
            var source = owner.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.spatialBlend = 1;
            source.dopplerLevel = 0;
            source.minDistance = 2;
            source.maxDistance = 35;
            source.rolloffMode = AudioRolloffMode.Linear;
            source.outputAudioMixerGroup = mixer;
            return source;
        }

        static Transform Child(Transform parent, string title, Vector3 position = default)
        {
            var child = new GameObject(title).transform;
            child.SetParent(parent, false);
            child.localPosition = position;
            return child;
        }

        static Transform Limb(Transform parent, string title, Vector3 position, Vector3 scale, Material material, Vector3 rotation)
        {
            var limb = ArenaLayout.Shape(parent, title, PrimitiveType.Cube, position, scale, material, false).transform;
            limb.localRotation = Quaternion.Euler(rotation);
            return limb;
        }

        static void ApplyLayer(Transform root, int layer)
        {
            if (layer < 0) return;
            root.gameObject.layer = layer;
            foreach (Transform child in root) ApplyLayer(child, layer);
        }

        AudioClip Tone(string title, float duration, float frequency, float noise, bool loop = false)
        {
            const int rate = 22050;
            var data = new float[(int)(rate * duration)];
            var random = new System.Random((int)frequency);
            for (int i = 0; i < data.Length; i++)
            {
                float t = i / (float)rate;
                float envelope = loop ? 1 : Mathf.Exp(-t / duration * 6) * Mathf.Min(1,t * 950);
                data[i] = (Mathf.Sin(2 * Mathf.PI * frequency * t) * (1 - noise) + (float)(random.NextDouble()*2-1) * noise) * envelope * .52f;
            }
            var clip = AudioClip.Create(title, data.Length, 1, rate, false);
            clip.SetData(data, 0);
            generated.Add(clip);
            return clip;
        }

        public void Dispose()
        {
            HideViews();
            if (primary.camera != null) primary.camera.rect = FullView;
            if (secondary?.camera != null) UnityEngine.Object.Destroy(secondary.camera.gameObject);
            lighting.Dispose();
            UnityEngine.Object.Destroy(localFire.gameObject);
            UnityEngine.Object.Destroy(localWeapon.gameObject);
            foreach (var clip in generated) UnityEngine.Object.Destroy(clip);
            foreach (var material in weaponMaterials) UnityEngine.Object.Destroy(material);
            if (supplySign != null) UnityEngine.Object.Destroy(supplySign);
            tacticalMap?.Dispose();
            effects.Dispose();
        }
    }
}
