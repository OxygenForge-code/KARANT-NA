using System.Collections;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

public class GameManager : MonoBehaviour
{
    public enum GameState { Loading, Title, Playing, Paused, Dead, Won }

    public static GameManager I;

    public GameState Current { get; private set; } = GameState.Loading;

    public LevelGenerator Level;
    public PlayerController Player;
    public EnemyAI Enemy;
    public UIManager UI;
    public AudioDirector Audio;
    public PostFX PostFX;
    public Atmosphere Atmosphere;

    public int FusesCollected;
    public int FusesNeeded = 3;
    public bool PowerRestored;
    public float RunTime;
    public System.Random Rng;
    public int Seed = 20251129;

    bool built;

    public PlayerStats Stats { get { return Player != null ? Player.Stats : null; } }

    void Awake()
    {
        I = this;
        Rng = new System.Random(Seed);
        Application.targetFrameRate = 60;
        QualitySettings.vSyncCount = 0;
    }

    void Start()
    {
        StartCoroutine(BuildRoutine());
    }

    IEnumerator BuildRoutine()
    {
        Debug.Log("BUILD step 1: UI " + Time.realtimeSinceStartup);
        UI = UIManager.Create();
        UI.ShowHud(false);
        UI.ShowSubtitle("Yükleniyor...", 30f);

        yield return null;

        Audio = AudioDirector.Create();
        GameObject fx = new GameObject("PostFX");
        PostFX = fx.AddComponent<PostFX>();
        PostFX.Setup();

        Debug.Log("BUILD step 2: level " + Time.realtimeSinceStartup);
        GameObject levelGo = new GameObject("Level");
        Level = levelGo.AddComponent<LevelGenerator>();
        Level.Generate(Seed);
        Debug.Log("BUILD step 3: level done " + Time.realtimeSinceStartup);

        Atmosphere = Atmosphere.Create();

        Player = CreatePlayer(Level.SpawnPoint);
        Debug.Log("BUILD step 4: player " + Time.realtimeSinceStartup);
        Enemy = EnemyAI.Create(Level.FarthestFloorPoint(Player.transform.position));
        SpawnObjectives();

        Debug.Log("BUILD step 5: objectives " + Time.realtimeSinceStartup);
        built = true;
        Current = GameState.Title;
        UI.ShowSubtitle("", 0.1f);
        UI.ShowTitle(true);
        UI.SetHint("WASD hareket · SHIFT koş · CTRL çömel · E etkileşim · F fener");
        UI.FadeIn(2f);

        if (Application.isMobilePlatform)
            MobileControls.Create(UI.transform.Find("Canvas"));

        if (HasArg("-autoplay")) StartGame();
        ScreenshotRunner.MaybeCreate();
    }

    PlayerController CreatePlayer(Vector3 spawn)
    {
        GameObject go = new GameObject("Player");
        go.transform.position = spawn;
        go.transform.rotation = Quaternion.LookRotation(Level.SpawnForward.sqrMagnitude > 0.1f ? Level.SpawnForward : Vector3.forward);

        CharacterController cc = go.AddComponent<CharacterController>();
        cc.height = 1.8f;
        cc.radius = 0.35f;
        cc.center = new Vector3(0f, 0.9f, 0f);
        cc.slopeLimit = 48f;
        cc.stepOffset = 0.42f;
        cc.skinWidth = 0.03f;

        PlayerStats stats = go.AddComponent<PlayerStats>();

        GameObject camGo = new GameObject("MainCamera");
        camGo.tag = "MainCamera";
        camGo.transform.SetParent(go.transform, false);
        camGo.transform.localPosition = new Vector3(0f, 1.62f, 0f);
        Camera cam = camGo.AddComponent<Camera>();
        cam.nearClipPlane = 0.04f;
        cam.farClipPlane = 140f;
        cam.fieldOfView = 70f;
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = Color.black;
        cam.allowHDR = true;
        cam.allowMSAA = false;
        camGo.AddComponent<AudioListener>();

        UniversalAdditionalCameraData data = cam.GetUniversalAdditionalCameraData();
        data.renderPostProcessing = true;
        data.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing;
        data.antialiasingQuality = AntialiasingQuality.High;
        data.renderShadows = true;
        data.volumeLayerMask = ~0;

        PlayerController pc = go.AddComponent<PlayerController>();
        pc.Controller = cc;
        pc.Cam = cam;
        pc.CamPivot = camGo.transform;
        pc.Stats = stats;

        Flashlight torch = Flashlight.Create(camGo.transform, stats);
        pc.Torch = torch;
        pc.Setup();
        return pc;
    }

    void SpawnObjectives()
    {
        for (int i = 0; i < Level.FusePoints.Count && i < FusesNeeded; i++)
            FusePickup.Create(Level.FusePoints[i]);

        Vector3 breakerPos = Level.BreakerPoint;
        float breakerRot = Mathf.Atan2(Level.Center.x - breakerPos.x, Level.Center.z - breakerPos.z) * Mathf.Rad2Deg;
        BreakerBox.Create(breakerPos, breakerRot);

        Vector3 exitPos = Level.ExitPoint;
        float exitRot = Mathf.Atan2(Level.Center.x - exitPos.x, Level.Center.z - exitPos.z) * Mathf.Rad2Deg;
        ExitDoor.Create(exitPos, exitRot);

        for (int i = 0; i < 4; i++)
            BatteryPickup.Create(Level.RandomFloorPoint() + Vector3.up * 0.15f);

        string[] notes =
        {
            "12 Mart.\n\nGece vardiyasında koridorlardan sesler geliyor.\nBaş hemşire 'borulardan' dedi. Borular böyle\nnefes almaz.",
            "Hastalar 3. koğuştan çıkarılmıyor.\nDoktor K. onları 'sakinleştirici' ile uyutuyor.\nAma uyandıklarında gözleri... farklı.",
            "Elektriği kesmeyin.\nNe olursa olsun, elektriği kesmeyin.\nKaranlıkta o da uyanıyor.",
            "Kaçış planı:\n3 sigorta — jeneratör paneli — arka çıkış.\nSigortaları koridorlara sakladım.\nBeni bulursa, koşmayı bırakma."
        };
        for (int i = 0; i < 4; i++)
        {
            Vector3 p = Level.RandomFloorPoint() + Vector3.up * 0.03f;
            NoteItem.Create(p, notes[i], Rng.Next(4) * 90f);
        }
    }

    public void StartGame()
    {
        if (!built) return;
        Current = GameState.Playing;
        Time.timeScale = 1f;
        UI.ShowTitle(false);
        UI.ShowHud(true);
        UI.ShowPause(false);
        Player.LockCursor(true);
        UpdateObjective();
        StartCoroutine(IntroSequence());
    }

    IEnumerator IntroSequence()
    {
        UI.ShowSubtitle("Nefesini tut. O duyuyor.", 4f);
        yield return new WaitForSeconds(4.2f);
        UI.ShowSubtitle("3 sigortayı bul ve jeneratörü çalıştır.", 5f);
    }

    public void TogglePause()
    {
        if (Current == GameState.Playing)
        {
            Current = GameState.Paused;
            Time.timeScale = 0f;
            UI.ShowPause(true);
            Player.LockCursor(false);
        }
        else if (Current == GameState.Paused)
        {
            Resume();
        }
    }

    public void Resume()
    {
        if (Current != GameState.Paused) return;
        Current = GameState.Playing;
        Time.timeScale = 1f;
        UI.ShowPause(false);
        Player.LockCursor(true);
    }

    public void Restart()
    {
        Time.timeScale = 1f;
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }

    public void Quit()
    {
        Application.Quit();
    }

    public void CollectFuse(Vector3 position)
    {
        FusesCollected++;
        Audio.PlayPickup();
        Audio.PlayStinger(0.6f);
        if (Enemy != null) Enemy.SetAggression(1f + FusesCollected * 0.28f);
        UI.ShowSubtitle("Sigorta alındı (" + FusesCollected + "/" + FusesNeeded + ")", 3f);
        UpdateObjective();
    }

    public void RestorePower()
    {
        PowerRestored = true;
        Audio.PlayPowerOn();
        Audio.PlayDoorCreak();
        UI.ShowSubtitle("Elektrik geldi. Çıkış kapısı açıldı.", 5f);
        if (Enemy != null) Enemy.SetAggression(1.85f);
        UpdateObjective();

        for (int i = 0; i < Level.Lights.Count; i++)
        {
            Light l = Level.Lights[i];
            if (l != null && l.intensity > 0.5f) l.intensity *= 1.35f;
        }
    }

    void UpdateObjective()
    {
        if (UI == null) return;
        if (PowerRestored)
            UI.SetObjective("HEDEF: Çıkış kapısından kaç");
        else
            UI.SetObjective("HEDEF: Sigortaları bul  " + FusesCollected + " / " + FusesNeeded + "\nSonra jeneratör panelini çalıştır");
    }

    public void OnPlayerDamaged(float amount)
    {
        UI.FlashDamage(0.55f);
        if (PostFX != null) PostFX.FlashDamage(0.6f);
        if (Player != null) Player.AddShake(1.2f);
        Audio.PlayStinger(1.2f);
        UI.ShowSubtitle("Yaralandın!", 2f);
    }

    public void KillPlayer(string cause)
    {
        if (Current == GameState.Dead || Current == GameState.Won) return;
        Current = GameState.Dead;
        UI.ShowDeath(cause);
        UI.ShowHud(false);
        Player.LockCursor(false);
        Audio.PlayStinger(1.6f);
        if (Player.Torch != null) Player.Torch.ForceOff();
        Time.timeScale = 0f;
    }

    public void Win()
    {
        if (Current == GameState.Won) return;
        Current = GameState.Won;
        Audio.PlayPowerOn();
        UI.ShowWin(RunTime);
        UI.ShowHud(false);
        Player.LockCursor(false);
        Time.timeScale = 0f;
    }

    void Update()
    {
        if (Current == GameState.Playing)
        {
            RunTime += Time.deltaTime;

            if (Input.GetKeyDown(KeyCode.Escape))
            {
                TogglePause();
                return;
            }

            if (Stats != null)
            {
                float fear01 = Stats.Fear / 100f;
                if (PostFX != null) PostFX.SetFear(fear01);
                Audio.SetFear(Stats.Fear);
            }

            if (RunTime > 18f) UI.SetHint("");
        }
        else if (Current == GameState.Paused)
        {
            if (Input.GetKeyDown(KeyCode.Escape)) Resume();
        }
        else if (Current == GameState.Title)
        {
            if (Input.GetKeyDown(KeyCode.Escape)) Quit();
            if (Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.Space)) StartGame();
        }
        else if (Current == GameState.Dead || Current == GameState.Won)
        {
            if (Input.GetKeyDown(KeyCode.R)) Restart();
        }
    }

    public static bool HasArg(string name)
    {
        string[] args = System.Environment.GetCommandLineArgs();
        for (int i = 0; i < args.Length; i++)
            if (args[i] == name) return true;
        return false;
    }

    public static string ArgValue(string name)
    {
        string[] args = System.Environment.GetCommandLineArgs();
        for (int i = 0; i < args.Length - 1; i++)
            if (args[i] == name) return args[i + 1];
        return null;
    }
}
