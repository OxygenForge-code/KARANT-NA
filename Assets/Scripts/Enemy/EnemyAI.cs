using UnityEngine;
using UnityEngine.AI;

public class EnemyAI : MonoBehaviour
{
    public enum State { Dormant, Patrol, Investigate, Chase, Attack }

    public static EnemyAI Instance;

    NavMeshAgent agent;
    Transform torso;
    Transform head;
    Transform armL;
    Transform armR;
    Transform legL;
    Transform legR;
    AudioSource voice;

    State state = State.Dormant;
    Vector3 lastKnown;
    float stateTimer;
    float spawnTimer = 24f;
    float repathTimer;
    float growlTimer;
    float walkPhase;
    float attackCooldown;

    public float Aggression = 1f;
    public bool IsHunting { get { return state == State.Chase || state == State.Attack; } }
    public bool IsAwake { get { return state != State.Dormant; } }

    public static EnemyAI Create(Vector3 pos)
    {
        GameObject root = new GameObject("Stalker");
        root.transform.position = pos;

        NavMeshAgent a = root.AddComponent<NavMeshAgent>();
        a.radius = 0.38f;
        a.height = 2.05f;
        a.baseOffset = 0f;
        a.speed = 1.7f;
        a.angularSpeed = 260f;
        a.acceleration = 14f;
        a.stoppingDistance = 0.8f;
        a.autoBraking = false;
        a.obstacleAvoidanceType = ObstacleAvoidanceType.LowQualityObstacleAvoidance;

        EnemyAI e = root.AddComponent<EnemyAI>();
        e.agent = a;
        e.BuildBody();
        e.BuildVoice();
        e.WarpTo(pos);
        Instance = e;
        return e;
    }

    void BuildBody()
    {
        Material skin = Mat.Flat(new Color(0.055f, 0.05f, 0.055f), 0.12f);
        Material cloth = Mat.Flat(new Color(0.09f, 0.085f, 0.08f), 0.05f);

        GameObject t = new GameObject("Body");
        t.transform.SetParent(transform, false);
        torso = t.transform;

        PropBuilder.Prim(PrimitiveType.Cube, torso, new Vector3(0f, 1.25f, 0f), new Vector3(0.42f, 0.85f, 0.26f), cloth, null, false, "Chest");
        PropBuilder.Prim(PrimitiveType.Cube, torso, new Vector3(0f, 0.78f, 0f), new Vector3(0.34f, 0.3f, 0.22f), cloth, null, false, "Hips");

        GameObject h = new GameObject("Head");
        h.transform.SetParent(torso, false);
        h.transform.localPosition = new Vector3(0f, 1.78f, 0.02f);
        head = h.transform;
        PropBuilder.Prim(PrimitiveType.Sphere, head, Vector3.zero, new Vector3(0.24f, 0.28f, 0.24f), skin, null, false, "Skull");
        PropBuilder.Prim(PrimitiveType.Sphere, head, new Vector3(-0.055f, 0.02f, 0.115f), new Vector3(0.045f, 0.03f, 0.02f),
            Mat.Glow(new Color(1f, 0.12f, 0.1f), 6f), null, false, "EyeL");
        PropBuilder.Prim(PrimitiveType.Sphere, head, new Vector3(0.055f, 0.02f, 0.115f), new Vector3(0.045f, 0.03f, 0.02f),
            Mat.Glow(new Color(1f, 0.12f, 0.1f), 6f), null, false, "EyeR");
        PropBuilder.Prim(PrimitiveType.Cube, head, new Vector3(0f, -0.075f, 0.115f), new Vector3(0.09f, 0.012f, 0.01f),
            Mat.Glow(new Color(0.8f, 0.05f, 0.05f), 2.5f), null, false, "Mouth");

        armL = MakeLimb("ArmL", new Vector3(-0.29f, 1.62f, 0f), new Vector3(0.11f, 0.78f, 0.11f), skin);
        armR = MakeLimb("ArmR", new Vector3(0.29f, 1.62f, 0f), new Vector3(0.11f, 0.78f, 0.11f), skin);
        legL = MakeLimb("LegL", new Vector3(-0.12f, 0.62f, 0f), new Vector3(0.13f, 0.82f, 0.13f), cloth);
        legR = MakeLimb("LegR", new Vector3(0.12f, 0.62f, 0f), new Vector3(0.13f, 0.82f, 0.13f), cloth);
    }

    Transform MakeLimb(string name, Vector3 pos, Vector3 size, Material mat)
    {
        GameObject pivot = new GameObject(name);
        pivot.transform.SetParent(torso, false);
        pivot.transform.localPosition = pos;
        PropBuilder.Prim(PrimitiveType.Cube, pivot.transform, new Vector3(0f, -size.y * 0.5f, 0f), size, mat, null, false, name);
        return pivot.transform;
    }

    void BuildVoice()
    {
        voice = gameObject.AddComponent<AudioSource>();
        voice.spatialBlend = 1f;
        voice.rolloffMode = AudioRolloffMode.Linear;
        voice.minDistance = 2f;
        voice.maxDistance = 30f;
        voice.volume = 0.85f;
        voice.clip = AudioSynth.Growl();
        voice.loop = true;
        voice.dopplerLevel = 0.2f;
    }

    public void WarpTo(Vector3 pos)
    {
        if (agent == null) return;
        agent.enabled = false;
        transform.position = pos;
        agent.enabled = true;
        if (agent.isOnNavMesh) agent.Warp(pos);
    }

    public void SetAggression(float a)
    {
        Aggression = a;
        if (agent != null) agent.speed = 1.7f * Mathf.Lerp(1f, 1.65f, Mathf.Clamp01((a - 1f) / 1.2f));
    }

    public void Awaken(Vector3 pos)
    {
        WarpTo(pos);
        state = State.Patrol;
        spawnTimer = 0f;
        AudioDirector.I.PlayStinger(1f);
        voice.Play();
    }

    void Update()
    {
        if (GameManager.I == null || GameManager.I.Current != GameManager.GameState.Playing) return;

        float dt = Time.deltaTime;
        PlayerController player = GameManager.I.Player;
        if (player == null) return;

        if (state == State.Dormant)
        {
            spawnTimer -= dt;
            if (spawnTimer <= 0f) Awaken(GameManager.I.Level.FarthestFloorPoint(player.transform.position));
            return;
        }

        if (attackCooldown > 0f) attackCooldown -= dt;

        float dist = Vector3.Distance(player.transform.position, transform.position);
        bool sees = CanSeePlayer(player, dist);

        growlTimer -= dt;
        if (growlTimer <= 0f)
        {
            growlTimer = IsHunting ? Random.Range(1.5f, 3.5f) : Random.Range(5f, 11f);
            voice.volume = IsHunting ? 0.95f : 0.4f;
        }

        switch (state)
        {
            case State.Patrol:
                if (sees) { EnterChase(player); break; }
                if (!agent.pathPending && agent.remainingDistance < 1.2f) PickPatrolPoint();
                break;

            case State.Investigate:
                if (sees) { EnterChase(player); break; }
                stateTimer -= dt;
                if (stateTimer <= 0f || (!agent.pathPending && agent.remainingDistance < 1f))
                {
                    state = State.Patrol;
                    PickPatrolPoint();
                }
                break;

            case State.Chase:
                repathTimer -= dt;
                if (repathTimer <= 0f)
                {
                    repathTimer = 0.2f;
                    agent.SetDestination(player.transform.position);
                    lastKnown = player.transform.position;
                }
                if (dist < 1.6f) { state = State.Attack; }
                else if (!sees && dist > 16f)
                {
                    state = State.Investigate;
                    stateTimer = 7f;
                    agent.SetDestination(lastKnown);
                }
                break;

            case State.Attack:
                agent.isStopped = true;
                FaceTarget(player.transform.position);
                if (attackCooldown <= 0f)
                {
                    attackCooldown = 1.4f;
                    player.Stats.Damage(65f, "stalker");
                    AudioDirector.I.PlayStinger(1.4f);
                    player.AddShake(1.6f);
                }
                if (dist > 2.6f) { agent.isStopped = false; state = State.Chase; }
                break;
        }

        Animate(dt);
    }

    void EnterChase(PlayerController player)
    {
        if (state != State.Chase)
        {
            AudioDirector.I.PlayStinger(0.85f);
            GameManager.I.UI.ShowSubtitle("Peşinde...", 2f);
        }
        state = State.Chase;
        agent.isStopped = false;
        repathTimer = 0f;
        lastKnown = player.transform.position;
    }

    bool CanSeePlayer(PlayerController player, float dist)
    {
        float range = 13f * Aggression;
        bool torch = player.Torch != null && player.Torch.IsOn;
        if (torch) range *= 1.45f;
        if (player.Stats != null && player.Stats.Noise > 10f) range *= 1.15f;
        if (dist > range) return false;

        Vector3 eye = transform.position + Vector3.up * 1.75f;
        Vector3 target = player.transform.position + Vector3.up * 1.5f;
        Vector3 to = target - eye;
        if (Vector3.Angle(transform.forward, to) > 62f) return false;

        RaycastHit hit;
        if (Physics.Raycast(eye, to.normalized, out hit, to.magnitude + 0.2f, ~0, QueryTriggerInteraction.Ignore))
        {
            if (!hit.collider.transform.IsChildOf(player.transform)) return false;
        }
        return true;
    }

    void FaceTarget(Vector3 target)
    {
        Vector3 dir = target - transform.position;
        dir.y = 0f;
        if (dir.sqrMagnitude < 0.01f) return;
        transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(dir), Time.deltaTime * 7f);
    }

    void PickPatrolPoint()
    {
        Vector3 p = GameManager.I.Level.RandomFloorPoint();
        agent.isStopped = false;
        agent.SetDestination(p);
    }

    void Animate(float dt)
    {
        float speed = agent.velocity.magnitude;
        walkPhase += dt * (2.2f + speed * 1.6f);
        float swing = Mathf.Clamp01(speed / 1.6f) * 42f;

        legL.localRotation = Quaternion.Euler(Mathf.Sin(walkPhase) * swing, 0f, 0f);
        legR.localRotation = Quaternion.Euler(-Mathf.Sin(walkPhase) * swing, 0f, 0f);
        armL.localRotation = Quaternion.Euler(-Mathf.Sin(walkPhase) * swing * 0.8f, 0f, -6f);
        armR.localRotation = Quaternion.Euler(Mathf.Sin(walkPhase) * swing * 0.8f, 0f, 6f);

        float bob = Mathf.Abs(Mathf.Sin(walkPhase)) * 0.045f * Mathf.Clamp01(speed);
        torso.localPosition = new Vector3(0f, bob, 0f);
        head.localRotation = Quaternion.Euler(
            Mathf.Sin(walkPhase * 0.5f) * 5f,
            Mathf.Sin(walkPhase * 0.31f) * 9f,
            Mathf.Sin(walkPhase * 0.7f) * 4f);
    }

    public static void NotifyNoise(Vector3 pos, float radius)
    {
        EnemyAI e = Instance;
        if (e == null || e.state == State.Dormant || e.state == State.Chase || e.state == State.Attack) return;
        if (Vector3.Distance(e.transform.position, pos) > radius) return;

        e.lastKnown = pos;
        e.state = State.Investigate;
        e.stateTimer = 6f;
        e.agent.isStopped = false;
        e.agent.SetDestination(pos);
    }
}
