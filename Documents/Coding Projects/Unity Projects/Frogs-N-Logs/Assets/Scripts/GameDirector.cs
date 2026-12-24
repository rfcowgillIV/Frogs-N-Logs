using System.Collections.Generic;
using UnityEngine;

// GameDirector (added Nov 2026): ties each round together.
//  - frog speed = shop upgrades x speed-boost power-up
//  - shield bubble, fly magnet, laser eyes, skins and hats (see Shop.cs)
//  - fly wallet: every fly you eat is also added to your shop money
//  - achievements, screen shake and a "ribbit" (the first-time tutorial is in FrogsUITutorial.cs)
// Lives next to the menus (FrogsUI) and the level, hazard and power-up spawners.
public class GameDirector : MonoBehaviour
{
    public static GameDirector Instance { get; private set; }

    private readonly GameObject[] bubbles = new GameObject[FrogState.Most];
    // (The frog whose turn it is: FrogState.cs.)
    private static Transform frog { get { return Frogs.Now.Object != null ? Frogs.Now.Object.transform : null; } }
    private int lastScore;
    private float roundTime;

    // ---- laser ----
    public static float LaserCooldown { get { return Cheats.SuperFrog ? Cheats.SuperLaserCooldown : 20f; } }
    public const float LaserRange = 18f;
    public float LaserReadyAt { get; private set; }
    public bool LaserReady { get { return Shop.HasLaser && Time.time >= LaserReadyAt; } }
    private LineRenderer beam;
    private float beamUntil;

    // ---- effects ----
    private AudioSource voice;
    private static AudioClip ribbit;
    private float shakeUntil;
    private Transform shakeCamera;
    private Vector3 shakeOffset;

    void Awake()
    {
        Instance = this;
        GameState.RoundStarted += OnRoundStarted;
        GameState.RoundEnded += OnRoundEnded;
        LevelManager.LevelChanged += OnLevelChanged;
        Shop.Changed += ApplyLooks;
        Achievements.Unlocked += OnAchievement;
        Shop.Changed += HelperBuddy.Refresh;          // a new buddy from the shop
        GameSettings.Changed += HelperBuddy.Refresh;  // Pause > Extras > Helper buddy
        StrikeZone.Striking += OnStrike;
    }

    void OnDestroy()
    {
        if (Instance == this) Instance = null;
        GameState.RoundStarted -= OnRoundStarted;
        GameState.RoundEnded -= OnRoundEnded;
        LevelManager.LevelChanged -= OnLevelChanged;
        Shop.Changed -= ApplyLooks;
        Achievements.Unlocked -= OnAchievement;
        Shop.Changed -= HelperBuddy.Refresh;
        GameSettings.Changed -= HelperBuddy.Refresh;
        StrikeZone.Striking -= OnStrike;
        Controllers.StopRumble();
    }

    // A pike leaps or the owl dives: a thump through the controller.
    private void OnStrike(StrikeZone zone)
    {
        if (GameState.Current != null && GameState.Current.IsPlaying && !ClockMode.Active) Controllers.Rumble(0.6f, 0.3f, 0.25f);
    }

    void Start()
    {
        lastScore = ScoreCounter.score;
        voice = gameObject.AddComponent<AudioSource>();
        voice.playOnAwake = false;
        voice.spatialBlend = 0f;
        AudioManager.Register(gameObject);
        ApplyLooks();
        HelperBuddy.Refresh(); // the buddy waits beside the frog on the title screen too
    }

    // ---------------------------------------------------------------- round events

    private void OnRoundStarted()
    {
        roundTime = 0f;
        lastScore = ScoreCounter.score;
        combo = 0;
        DailyChallenge.ResetRound();
        HelperBuddy.Refresh();
        HelperBuddy.ResetRound();
        PlayRibbit(1f);
        // Dec 2026: the first-time tutorial is now step by step (FrogsUITutorial.cs).
    }

    private void OnRoundEnded(int score, bool newBest)
    {
        if (Party.Active) return; // (nobody lost: Party.cs)
        AudioDirector.Play("Croak", 0.8f);
        AudioDirector.Play("GameOver", 0.7f);
        Shake(0.45f);
        Controllers.Rumble(0.9f, 0.7f, 0.5f); // caught: a big heavy buzz
    }

    private void OnLevelChanged(int level, string name)
    {
        if (Party.Versus || Party.AtFair || Endless.Running) return; // (they can go anywhere, so it's no achievement)
        if (level >= 2) Achievements.Unlock("swamp");
        if (level >= 3) Achievements.Unlock("night");
        if (level >= 4) Achievements.Unlock("lake");
        if (level >= 6) Achievements.Unlock("winter");
        if (level >= WorldStyles.River) Achievements.Unlock("river");
        if (level >= WorldStyles.Cave) Achievements.Unlock("cave");
        if (level >= WorldStyles.Fair) Achievements.Unlock("turtle");
    }

    private void OnAchievement(string name)
    {
        // Dec 2026: every achievement unlocks a reward (Rewards.cs).
        string reward = null;
        foreach (string[] a in Achievements.All)
        {
            if (a[1] != name) continue;
            Shop.Item item = Rewards.ForAchievement(a[0]);
            if (item != null) reward = item.name;
        }
        using (Online.Hush()) FrogEffects.Say("Achievement: " + name + "!" + (reward != null ? "\nUnlocked: " + reward + " (Shop > Rewards)" : ""));
    }

    // ---------------------------------------------------------------- per frame

    void Update()
    {
        foreach (FrogState f in Frogs.All)
            using (Frogs.TurnOf(f))
            {
                PlayerMovement.SpeedMultiplier = Shop.SpeedMultiplier * (FrogEffects.Boosted ? FrogEffects.BoostMultiplier : 1f)
                    * Biome.SpeedFactor * World.SpeedFactor * (FlyKind.StungUntil > Time.time ? 0.6f : 1f) * Heroes.SpeedScale;
                UpdateBubble(f);
            }

        GameState game = GameState.Current;
        bool playing = game != null && game.IsPlaying && !Online.Guest; // (online, the host keeps the score)
        if (playing)
        {
            roundTime += Time.deltaTime;
            if (roundTime >= 60f && !Party.Active) Achievements.Unlock("survivor");
            if (roundTime > 0.5f) World.MeasureFooting();

            // Wallet + achievements follow the score.
            int score = ScoreCounter.score;
            if (score > lastScore)
            {
                if (!ClockMode.Active) Shop.Earn(score - lastScore);
                if (!ClockMode.Active && !Party.Active) Controllers.Rumble(0f, 0.35f, 0.07f); // a fly: a tiny tick
                lastScore = score;
                if (score >= 1) Achievements.Unlock("first");
                if (score >= 25 && !Party.Active) Achievements.Unlock("fiend");
                if (!Party.Versus) CountCombo();
            }
            if (combo > 0 && Time.time - lastFlyTime > ComboWindow) combo = 0;
            LevelManager levels = LevelManager.Instance;
            if (!ClockMode.Active && !Party.Active) DailyChallenge.Check(ScoreCounter.score, roundTime, levels != null ? levels.Level : 1, HelperBuddy.ChasesThisRound);

            foreach (FrogState f in Frogs.All)
                using (Frogs.TurnOf(f))
                {
                    if (!f.Bubbled) UpdateMagnet();
                    Heroes.Tick(f);
                }
            UpdateSwoopRumble();
            if (!Party.Active && (KeyBindings.LaserPressed() || AutoZapDue())) FireLaser();
        }

        if (beam != null && beam.enabled && Time.time > beamUntil) beam.enabled = false;
    }

    // ---------------------------------------------------------------- fly combos

    // Eat flies quickly one after another for a combo: x3 = +1 bonus fly, x5 = +2, x8 and
    // every few after that = +3. The bonus counts towards your score and your wallet.
    public static float ComboWindow { get { return Rewards.ComboWindow; } } // 2.5 s (Combo keeper reward: 4 s)
    private int combo;
    private float lastFlyTime = -10f;
    public int Combo { get { return combo; } }

    private void CountCombo()
    {
        combo = Time.time - lastFlyTime <= ComboWindow ? combo + 1 : 1;
        lastFlyTime = Time.time;
        DailyChallenge.BestComboThisRound = Mathf.Max(DailyChallenge.BestComboThisRound, combo);
        LevelProgress.ComboThisLevel = Mathf.Max(LevelProgress.ComboThisLevel, combo);
        int bonus = combo == 3 ? 1 : combo == 5 ? 2 : (combo >= 8 && (combo - 8) % 4 == 0) ? 3 : 0;
        if (combo >= 8) Achievements.Unlock("combo");
        if (bonus <= 0) return;
        ScoreCounter.score += bonus;
        lastScore += bonus;
        if (!ClockMode.Active) Shop.Earn(bonus);
        FrogEffects.Say("Combo x" + combo + "! +" + bonus);
        AudioDirector.Play("PowerUp", 0.5f);
    }

    void LateUpdate()
    {
        // Screen shake runs after the follow camera has moved.
        if (shakeCamera != null)
        {
            shakeCamera.position -= shakeOffset;
            shakeOffset = Vector3.zero;
            if (Time.time < shakeUntil)
            {
                float strength = (shakeUntil - Time.time) * 0.8f;
                shakeOffset = Random.insideUnitSphere * strength;
                shakeCamera.position += shakeOffset;
            }
            else
            {
                shakeCamera = null;
            }
        }
    }

    // The bird swooping close: a short low rumble each time it comes in (not every frame).
    public const float SwoopRumbleRange = 4.5f;
    private bool birdWasClose;
    private float swoopCheckAt;

    private void UpdateSwoopRumble()
    {
        if (ClockMode.Active || Party.Active || frog == null || Time.time < swoopCheckAt) return;
        swoopCheckAt = Time.time + 0.1f;
        BirdMovement bird = BirdMovement.IsStunned || World.EagleAway ? null : SceneRefs.Bird;
        bool close = bird != null && Vector3.Distance(bird.transform.position, frog.position) < SwoopRumbleRange;
        if (close && !birdWasClose) Controllers.Rumble(0.45f, 0.15f, 0.3f);
        birdWasClose = close;
    }

    public void Shake(float seconds)
    {
        Online.Shake(seconds);
        if (GameSettings.ReduceMotion) return; // Settings > Accessibility: a calmer screen
        if (Camera.main == null) return;
        shakeCamera = Camera.main.transform;
        shakeUntil = Time.time + seconds;
    }

    // ---------------------------------------------------------------- shield bubble

    private void UpdateBubble(FrogState f)
    {
        GameObject bubble = bubbles[f.Index];
        bool show = frog != null && frog.gameObject.activeInHierarchy && !f.Bubbled
                    && (FrogEffects.ShieldActive || Time.time < FrogEffects.InvulnerableUntil);
        if (show && bubble == null)
        {
            bubble = bubbles[f.Index] = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            bubble.name = "Shield Bubble";
            Destroy(bubble.GetComponent<Collider>());
            bubble.GetComponent<Renderer>().sharedMaterial = PowerUpSpawner.Glow(new Color(0.4f, 1f, 0.5f, 0.18f), 1.8f);
            bubble.transform.localScale = Vector3.one * 2.2f;
        }
        if (bubble != null)
        {
            bubble.SetActive(show);
            if (show)
            {
                bubble.transform.position = frog.position + Vector3.up * (0.4f + World.Perch);
                // Flicker during the short safe time after the shield pops.
                if (!FrogEffects.ShieldActive)
                {
                    bubble.SetActive(Mathf.Repeat(Time.time * 8f, 1f) > 0.4f);
                }
            }
        }
    }

    // ---------------------------------------------------------------- fly magnet

    private void UpdateMagnet()
    {
        float radius = Shop.MagnetRadius;
        if (radius <= 0f || frog == null || !frog.gameObject.activeInHierarchy) return;
        Vector3 target = frog.position;
        foreach (GameObject fly in FlySpawner.ActiveFlies)
        {
            if (fly == null || !fly.activeInHierarchy) continue;
            Vector3 p = fly.transform.position;
            Vector3 flat = new Vector3(target.x - p.x, 0f, target.z - p.z);
            float d = flat.magnitude;
            if (d < radius && d > 0.05f)
            {
                // Pull harder the closer it gets.
                float pull = Mathf.Lerp(6f, 2f, d / radius) * Time.deltaTime;
                fly.transform.position = p + flat / d * Mathf.Min(pull, d);
            }
        }
    }

    // ---------------------------------------------------------------- laser eyes

    // Apple TV (Nov 2026): the Siri Remote has no spare button for laser eyes, so they zap
    // the bird by themselves when it swoops close. A full controller (it has a Y button) fires
    // them by hand instead.
    public const float AutoZapRange = LaserRange * 0.6f;
    private float autoZapCheckAt;

    private bool AutoZapDue()
    {
        if (!KeyBindings.IsTV || KeyBindings.FullControllerSeen || ClockMode.Active || !LaserReady || frog == null) return false;
        if (Time.time < autoZapCheckAt) return false;
        autoZapCheckAt = Time.time + 0.25f;
        if (BirdMovement.IsStunned) return false;
        BirdMovement bird = SceneRefs.Bird;
        return bird != null && Vector3.Distance(bird.transform.position, frog.position) < AutoZapRange;
    }

    // Zap the bird (or the snake, whichever is closer and in range). Returns true if it hit.
    public bool FireLaser()
    {
        if (!Shop.HasLaser || frog == null || !frog.gameObject.activeInHierarchy) return false;
        if (!LaserReady)
        {
            FrogEffects.Say("Laser recharging... " + Mathf.CeilToInt(LaserReadyAt - Time.time) + "s");
            return false;
        }

        Transform target = null;
        float best = LaserRange;
        BirdMovement bird = SceneRefs.Bird;
        if (bird != null)
        {
            float d = Vector3.Distance(bird.transform.position, frog.position);
            if (d < best) { best = d; target = bird.transform; }
        }
        SnakeHazard snake = FindFirstObjectByType<SnakeHazard>();
        if (snake != null)
        {
            float d = Vector3.Distance(snake.transform.position, frog.position);
            if (d < best) { best = d; target = snake.transform; }
        }
        if (GroundHunter.Active != null)
        {
            float d = Vector3.Distance(GroundHunter.Active.transform.position, frog.position);
            if (d < best) { best = d; target = GroundHunter.Active.transform; }
        }
        if (target == null)
        {
            FrogEffects.Say("Nothing in laser range");
            return false;
        }

        LaserReadyAt = Time.time + LaserCooldown;
        AudioDirector.Play("Zap", 0.8f);
        if (target.GetComponent<BirdMovement>() != null)
        {
            BirdMovement.Stun(4f);
            Achievements.CountStun();
        }
        else if (target.GetComponent<GroundHunter>() != null)
        {
            target.GetComponent<GroundHunter>().Stun(4f);
        }
        else
        {
            target.GetComponent<SnakeHazard>().Stun(4f);
        }
        DrawBeam(frog.position + Vector3.up * 0.6f, target.position + Vector3.up * 0.8f);
        FrogEffects.Say("ZAP!");
        return true;
    }

    private void DrawBeam(Vector3 from, Vector3 to)
    {
        if (beam == null)
        {
            var go = new GameObject("Laser Beam");
            go.transform.SetParent(transform, false);
            beam = go.AddComponent<LineRenderer>();
            beam.positionCount = 2;
            beam.startWidth = 0.18f;
            beam.endWidth = 0.08f;
            beam.sharedMaterial = PowerUpSpawner.Glow(new Color(1f, 0.15f, 0.2f, 0.9f), 0.5f);
            beam.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            beam.receiveShadows = false;
        }
        beam.SetPosition(0, from);
        beam.SetPosition(1, to);
        beam.enabled = true;
        beamUntil = Time.time + 0.35f;
    }

    // ---------------------------------------------------------------- skins & hats

    private void ApplyLooks()
    {
        if (Party.Active) return; // (everyone's picked their own: Party.cs)
        Shop.Item skin = Shop.Find(Shop.EquippedSkin);
        Dress(Frogs.One, Heroes.Picked, skin != null ? skin.tint : Color.white, skin != null && skin.id == "skin.gold", Shop.EquippedHat, skin != null ? skin.coat : null);
        SpecialCoat.On(Frogs.One, Shop.EquippedSkin);
        HelperBuddy.Refresh();
    }

    // Dec 2026: who a frog is, what colour, and what's on his head.
    // coat: a patterned one (Shop.cs), or null for a frog who's all one colour.
    public void Dress(FrogState f, Hero hero, Color tint, bool golden, string hatId, string coat = null)
    {
        using (Frogs.TurnOf(f)) DressUp(f, hero, tint, golden, hatId, coat);
    }

    // The colour of a frog's skin, on one of his parts.
    public static void Tint(Renderer r, Color tint, bool golden)
    {
        var block = new MaterialPropertyBlock();
        r.GetPropertyBlock(block);
        if (tint == Color.white) block.Clear();
        else
        {
            // Nov 2026: the cartoon frog's texture is dark green, so multiplying it by a
            // colour couldn't make it pink or gold. Recolour it instead (FrogsToon _Recolor).
            block.SetColor("_Color", tint);                                   // 2017 shader
            block.SetColor("_Recolor", new Color(tint.r, tint.g, tint.b, 1f)); // cartoon frog
            block.SetFloat("_Shine", golden ? 1f : 0.2f);                      // gold shines
            block.SetFloat("_RimStrength", golden ? 0.6f : 0.25f);
        }
        r.SetPropertyBlock(block);
    }

    private void DressUp(FrogState f, Hero hero, Color tint, bool golden, string hatId, string coat)
    {
        if (frog == null) return;
        CharacterVisual visual = frog.GetComponent<CharacterVisual>();
        if (visual != null && visual.Wearing != hero)
        {
            if (f.Hat != null) Destroy(f.Hat);
            f.Hat = null;
            f.HatOn = null;
            visual.Wear(hero);
        }
        f.Hero = hero;

        // (A patterned coat has its own colours. The 2017 frog can't wear one, so he gets the nearest plain one.)
        StorybookFrog storybookFrog = frog.GetComponentInChildren<StorybookFrog>(true);
        if (storybookFrog != null) storybookFrog.Paint(coat ?? (tint == Color.white ? null : "Plain"));
        bool animal = Heroes.Of(hero).model != null;
        foreach (Renderer r in frog.GetComponentsInChildren<Renderer>(true))
        {
            if (f.Hat != null && r.transform.IsChildOf(f.Hat.transform)) continue;
            if (r is LineRenderer || r is ParticleSystemRenderer) continue;
            if (animal && r.GetComponentInParent<StorybookDog>() != null) continue; // (they have their own coats)
            bool patterned = coat != null && storybookFrog != null && r.transform.IsChildOf(storybookFrog.transform);
            Tint(r, patterned ? Color.white : tint, golden);
        }

        if (hatId == f.HatOn && f.Hat != null) return; // (a new round starts with a new frog, and no hat)
        f.HatOn = hatId;
        if (f.Hat != null) Destroy(f.Hat);
        f.Hat = null;
        if (hatId == "hat.none") return;
        f.Hat = BuildHat(hatId);
    }

    private GameObject BuildHat(string id)
    {
        // Sit the hat on top of the frog's head, and let it ride along with the head bone.
        // Prefer the new cartoon model's head bone (names vary in case), then the old one.
        Transform head = FindChild(frog, "head");
        Bounds bounds = new Bounds(frog.position, Vector3.one);
        bool first = true;
        foreach (Renderer r in frog.GetComponentsInChildren<Renderer>())
        {
            if (!r.enabled) continue;
            if (first) { bounds = r.bounds; first = false; }
            else bounds.Encapsulate(r.bounds);
        }
        float size = Mathf.Clamp(bounds.size.x * 0.45f, 0.25f, 1.2f);
        Vector3 top = head != null ? new Vector3(head.position.x, bounds.max.y, head.position.z) : new Vector3(bounds.center.x, bounds.max.y, bounds.center.z);

        // Dec 2026: the storybook frog has a spot for hats, just behind his eyes.
        StorybookFrog storybook = frog.GetComponentInChildren<StorybookFrog>();
        if (storybook != null)
        {
            head = storybook.HatSpot;
            top = head.position;
            size = 0.47f * head.lossyScale.x;
            top += head.rotation * new Vector3(0f, id == "hat.halo" ? 0.02f : -0.03f, -0.17f) * head.lossyScale.x; // behind his eyes
        }

        // ...and so have his friends.
        StorybookDog animal = frog.GetComponentInChildren<StorybookDog>();
        if (animal != null)
        {
            head = animal.HatSpot;
            top = head.position + head.rotation * new Vector3(0f, -0.03f, 0f) * head.lossyScale.x;
            size = animal.Brim * 0.62f * head.lossyScale.x;
        }

        var root = new GameObject("Frog Hat");
        root.transform.position = top;
        if (storybook != null || animal != null) root.transform.rotation = head.rotation;
        if (id == "hat.acorn")
        {
            GameObject cap = StoryModel.Build("AcornCap", root.transform, 0.15f);
            float grown = storybook == null ? size / 0.47f : head.lossyScale.x;
            if (cap != null) cap.transform.localScale = Vector3.one * grown;
            if (cap != null)
            {
                // Pushed back on his head, clear of his eyes.
                cap.transform.localPosition = new Vector3(0f, -0.015f, -0.03f) * grown;
                cap.transform.localScale *= 0.86f;
                cap.transform.localRotation = Quaternion.Euler(-12f, 0f, 0f);
            }
        }
        else if (ModelHat(id) != null)
        {
            // Dec 2026: the party update's hats are little models of their own (tools/storybook/critters.py).
            GameObject hat = StoryModel.Build(ModelHat(id), root.transform, 0.3f);
            float grown = storybook == null ? size / 0.47f : head.lossyScale.x;
            if (hat != null)
            {
                hat.transform.localPosition = new Vector3(0f, -0.01f, -0.02f) * grown;
                hat.transform.localScale = Vector3.one * grown * (id == "hat.ringmaster" ? 0.84f : id == "hat.party" ? 0.96f : 0.92f);
                hat.transform.localRotation = Quaternion.Euler(-8f, 0f, 0f);
                Transform prop = FindChild(hat.transform, "Prop");
                if (prop != null) prop.gameObject.AddComponent<Propeller>();
            }
        }
        else if (id == "hat.top")
        {
            Color black = new Color(0.08f, 0.08f, 0.1f);
            Piece(root, PrimitiveType.Cylinder, new Vector3(0f, 0.02f, 0f), new Vector3(1.4f, 0.04f, 1.4f) * size, black);
            Piece(root, PrimitiveType.Cylinder, new Vector3(0f, 0.45f * size, 0f), new Vector3(0.85f, 0.45f, 0.85f) * size, black);
            Piece(root, PrimitiveType.Cylinder, new Vector3(0f, 0.12f * size, 0f), new Vector3(0.87f, 0.08f, 0.87f) * size, new Color(0.75f, 0.1f, 0.15f));
        }
        else if (id == "hat.beanie")
        {
            // Dec 2026 rewards (Rewards.cs): a knit beanie with a pom-pom.
            Color knit = new Color(0.85f, 0.25f, 0.3f);
            Piece(root, PrimitiveType.Sphere, new Vector3(0f, 0.1f * size, 0f), new Vector3(1.05f, 0.7f, 1.05f) * size, knit);
            Piece(root, PrimitiveType.Cylinder, new Vector3(0f, 0.03f * size, 0f), new Vector3(1.1f, 0.1f, 1.1f) * size, new Color(0.95f, 0.92f, 0.85f));
            Piece(root, PrimitiveType.Sphere, new Vector3(0f, 0.48f * size, 0f), Vector3.one * 0.32f * size, new Color(0.95f, 0.92f, 0.85f));
        }
        else if (id == "hat.flowers")
        {
            Color leaf = new Color(0.3f, 0.65f, 0.25f);
            Color[] petals = { new Color(1f, 0.55f, 0.75f), new Color(1f, 0.95f, 0.5f), new Color(0.75f, 0.6f, 1f), Color.white };
            Piece(root, PrimitiveType.Cylinder, new Vector3(0f, 0.06f * size, 0f), new Vector3(1f, 0.05f, 1f) * size, leaf);
            for (int i = 0; i < 8; i++)
            {
                float a = i * Mathf.PI * 2f / 8f;
                Vector3 p = new Vector3(Mathf.Cos(a) * 0.48f, 0.12f, Mathf.Sin(a) * 0.48f) * size;
                Piece(root, PrimitiveType.Sphere, p, new Vector3(0.24f, 0.14f, 0.24f) * size, petals[i % petals.Length]);
                Piece(root, PrimitiveType.Sphere, p + Vector3.up * 0.05f * size, Vector3.one * 0.08f * size, new Color(1f, 0.8f, 0.2f));
            }
        }
        else if (id == "hat.halo")
        {
            // A ring of glowing beads floating above the head.
            Color glow = new Color(1f, 0.85f, 0.35f);
            for (int i = 0; i < 14; i++)
            {
                float a = i * Mathf.PI * 2f / 14f;
                Vector3 p = new Vector3(Mathf.Cos(a) * 0.42f, 0.55f, Mathf.Sin(a) * 0.42f) * size;
                Piece(root, PrimitiveType.Sphere, p, Vector3.one * 0.16f * size, glow);
            }
            foreach (Renderer r in root.GetComponentsInChildren<Renderer>())
                r.sharedMaterial = PowerUpSpawner.Glow(new Color(1f, 0.85f, 0.35f, 1f), 1.2f);
        }
        else if (id == "hat.lamp")
        {
            // Dec 2026, Chapter 2: a yellow hard hat with a lamp on the front.
            Color yellow = new Color(1f, 0.76f, 0.12f);
            Piece(root, PrimitiveType.Sphere, new Vector3(0f, 0.08f * size, 0f), new Vector3(1.08f, 0.82f, 1.08f) * size, yellow);
            Piece(root, PrimitiveType.Cylinder, new Vector3(0f, 0.04f * size, 0.06f * size), new Vector3(1.3f, 0.03f, 1.36f) * size, yellow);
            Piece(root, PrimitiveType.Cube, new Vector3(0f, 0.34f * size, 0f), new Vector3(0.14f, 0.24f, 0.86f) * size, new Color(0.9f, 0.62f, 0.08f));
            Piece(root, PrimitiveType.Sphere, new Vector3(0f, 0.24f * size, 0.5f * size), Vector3.one * 0.34f * size, new Color(0.3f, 0.3f, 0.34f));
            GameObject bulb = PieceObject(root, PrimitiveType.Sphere, new Vector3(0f, 0.24f * size, 0.58f * size), Vector3.one * 0.28f * size, Color.white);
            bulb.GetComponent<Renderer>().sharedMaterial = PowerUpSpawner.Glow(new Color(1f, 0.96f, 0.72f, 1f), 1.2f);
        }
        else if (id == "hat.shell")
        {
            // A little turtle shell, plates and all.
            Color shell = new Color(0.36f, 0.50f, 0.22f), plate = new Color(0.56f, 0.70f, 0.32f);
            Piece(root, PrimitiveType.Sphere, new Vector3(0f, 0.06f * size, 0f), new Vector3(1.16f, 0.9f, 1.2f) * size, shell);
            Piece(root, PrimitiveType.Cylinder, new Vector3(0f, 0.03f * size, 0f), new Vector3(1.24f, 0.05f, 1.28f) * size, new Color(0.86f, 0.78f, 0.48f));
            Piece(root, PrimitiveType.Sphere, new Vector3(0f, 0.45f * size, 0f), new Vector3(0.42f, 0.16f, 0.42f) * size, plate);
            for (int i = 0; i < 6; i++)
            {
                float a = i * Mathf.PI / 3f;
                Piece(root, PrimitiveType.Sphere, new Vector3(Mathf.Cos(a) * 0.40f, 0.30f, Mathf.Sin(a) * 0.42f) * size, new Vector3(0.32f, 0.26f, 0.32f) * size, plate);
            }
        }
        else if (id == "hat.stars")
        {
            // A silver band with five gold star points.
            Color silver = new Color(0.8f, 0.85f, 0.95f);
            Color gold = new Color(1f, 0.8f, 0.2f);
            Piece(root, PrimitiveType.Cylinder, new Vector3(0f, 0.1f * size, 0f), new Vector3(1f, 0.12f, 1f) * size, silver);
            for (int i = 0; i < 5; i++)
            {
                float a = i * Mathf.PI * 2f / 5f;
                Vector3 p = new Vector3(Mathf.Cos(a) * 0.45f, 0.36f, Mathf.Sin(a) * 0.45f) * size;
                GameObject point = PieceObject(root, PrimitiveType.Cube, p, new Vector3(0.2f, 0.2f, 0.06f) * size, gold);
                point.transform.localRotation = Quaternion.Euler(0f, -a * Mathf.Rad2Deg + 90f, 45f);
                Piece(root, PrimitiveType.Sphere, p + Vector3.up * 0.16f * size, Vector3.one * 0.1f * size, gold);
            }
        }
        else
        {
            Color gold = new Color(1f, 0.78f, 0.2f);
            Piece(root, PrimitiveType.Cylinder, new Vector3(0f, 0.12f * size, 0f), new Vector3(1f, 0.14f, 1f) * size, gold);
            for (int i = 0; i < 5; i++)
            {
                float a = i * Mathf.PI * 2f / 5f;
                Vector3 p = new Vector3(Mathf.Cos(a) * 0.45f, 0.38f, Mathf.Sin(a) * 0.45f) * size;
                Piece(root, PrimitiveType.Sphere, p, Vector3.one * 0.2f * size, i % 2 == 0 ? gold : new Color(0.9f, 0.15f, 0.3f));
            }
        }
        root.transform.SetParent(head != null ? head : frog, true);
        return root;
    }

    private static string ModelHat(string id)
    {
        switch (id)
        {
            case "hat.party": return "HatParty";
            case "hat.ringmaster": return "HatRingmaster";
            case "hat.captain": return "HatCaptain";
            case "hat.propeller": return "HatPropeller";
            case "hat.explorer": return "HatExplorer";
        }
        return null;
    }

    private static void Piece(GameObject parent, PrimitiveType type, Vector3 localPos, Vector3 scale, Color color)
    {
        PieceObject(parent, type, localPos, scale, color);
    }

    private static GameObject PieceObject(GameObject parent, PrimitiveType type, Vector3 localPos, Vector3 scale, Color color)
    {
        var go = GameObject.CreatePrimitive(type);
        Destroy(go.GetComponent<Collider>());
        go.transform.SetParent(parent.transform, false);
        go.transform.localPosition = localPos;
        go.transform.localScale = scale;
        go.GetComponent<Renderer>().sharedMaterial = StoryModel.Inked(color, 0.5f); // (with an ink outline, like the frog)
        go.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        return go;
    }

    private static Transform FindChild(Transform root, string nameEndsWith)
    {
        foreach (Transform t in root.GetComponentsInChildren<Transform>(true))
        {
            if (t.name.EndsWith(nameEndsWith, System.StringComparison.OrdinalIgnoreCase) && IsNewModel(t)) return t;
        }
        foreach (Transform t in root.GetComponentsInChildren<Transform>(true))
        {
            if (t.name.EndsWith(nameEndsWith, System.StringComparison.OrdinalIgnoreCase)) return t;
        }
        return null;
    }

    // ---------------------------------------------------------------- ribbit

    private static bool IsNewModel(Transform t)
    {
        for (Transform p = t; p != null; p = p.parent)
        {
            if (p.name.EndsWith("(new model)")) return true;
        }
        return false;
    }

    // A real recorded ribbit (CC0, see Credits); falls back to the home-made one below.
    private void PlayRibbit(float pitch)
    {
        if (AudioDirector.Instance != null && Resources.Load<AudioClip>("Audio/Ribbit1") != null)
        {
            AudioDirector.PlayRandom(0.6f, "Ribbit1", "Ribbit2", "Ribbit3");
            return;
        }
        if (voice == null) return;
        if (ribbit == null) ribbit = MakeRibbit();
        voice.pitch = pitch;
        voice.PlayOneShot(ribbit, 0.55f);
    }

    private static AudioClip MakeRibbit()
    {
        const int rate = 22050;
        int length = (int)(rate * 0.42f);
        var samples = new float[length];
        float phase = 0f;
        for (int i = 0; i < length; i++)
        {
            float t = i / (float)rate;
            // two pulses: 0.00-0.14 s and 0.20-0.38 s
            float local = t < 0.17f ? t / 0.14f : (t - 0.2f) / 0.18f;
            bool on = (t < 0.14f) || (t >= 0.2f && t < 0.38f);
            if (!on) { samples[i] = 0f; continue; }
            float envelope = Mathf.Sin(Mathf.Clamp01(local) * Mathf.PI);
            float freq = Mathf.Lerp(t < 0.17f ? 210f : 240f, 130f, Mathf.Clamp01(local));
            phase += freq / rate;
            // a buzzy, throaty tone: a few harmonics plus a 40 Hz flutter
            float tone = Mathf.Sin(phase * 2f * Mathf.PI) + 0.5f * Mathf.Sin(phase * 4f * Mathf.PI) + 0.25f * Mathf.Sin(phase * 6f * Mathf.PI);
            float flutter = 0.6f + 0.4f * Mathf.Sin(t * 2f * Mathf.PI * 40f);
            samples[i] = tone * flutter * envelope * 0.35f;
        }
        AudioClip clip = AudioClip.Create("Ribbit", length, 1, rate, false);
        clip.SetData(samples, 0);
        return clip;
    }
}
