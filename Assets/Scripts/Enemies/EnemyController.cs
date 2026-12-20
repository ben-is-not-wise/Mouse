#nullable enable
using System.Diagnostics.CodeAnalysis;
using UnityEngine;
using UnityEngine.Events;

namespace HackedDesign
{
    [RequireComponent(typeof(CharController))]
    public class EnemyController : MonoBehaviour, IAi, IHackable
    {
        [Header("Actions")]
        [SerializeField, NotNull] private UnityAction hitBehaviour;
        [SerializeField, NotNull] private UnityAction deathBehaviour;
        [Header("Game Objects")]
        [SerializeField, NotNull] private CharController character;
        [SerializeField, NotNull] private StatusIcon characterStatusIcon;
        [SerializeField, NotNull] private Transform? aimPivot = null;
        [Header("Settings")]
        [SerializeField] private EnemyType enemyType;
        [SerializeField] private UtilityBrainSettings? brainSettings = null;
        [SerializeField] private LayerMask lineOfSightMask;
        [SerializeField] private LayerMask movementMask;
        [SerializeField, NotNull] private EnemySettings enemySettings;
        [Header("Debug")]
        [SerializeField, Range(0f, 1f)] private float awareness = 0f;

        private const float HearingPositionError = 2f;

        private const float AlertBroadcastInterval = 1f;
        private const int SenseInterval = 4;

        private static int senseCounter = 0;
        private readonly int senseOffset = senseCounter++ % SenseInterval;
        private int senseTick = 0;

        private UtilityBrain brain = null!;
        private bool isAlive = true;
        private bool wasHearingPlayer = false;
        private float lastPerceivedTime = 0f;
        private float nextAlertBroadcast = 0f;
        private float blindUntil = 0f;
        private float lastSenseTime = 0f;
        private bool detected = false;
        private bool suspicious = false;
        private Vector3 suspiciousPosition;
        private float lastGlimpseTime = 0f;

        public bool IsAlive => this.isAlive;

        public IUtilityAction? CurrentAction => this.brain?.Current;

        public StatusIcon Icon => characterStatusIcon;

        public bool HasSeenPlayer
        {
            get; private set;
        }

        public Vector3 LastKnownPlayerPosition { get; private set; }

        public bool CanSeePlayer { get; private set; }

        public float Awareness => awareness;

        public bool CanHearPlayer { get; private set; }

        public bool HasBeenAlerted { get; private set; }

        public bool HasSeenDeadEnemies { get; private set; } = false;

        public bool GetPlayerInFrontOfUs(IPlayerController player)
        {
            var facing = player != null ? player.Transform.position.x <= this.transform.position.x ? -1 : 1 : -1;

            return Mathf.Sign(facing) == Mathf.Sign(transform.right.x);
        }

        public EnemySettings EnemySettings { get => enemySettings; private set => enemySettings = value; }
        public CharController Character { get => character; private set => character = value; }

        private static readonly Collider2D[] probeOverlap = new Collider2D[1];
        private static readonly RaycastHit2D[] probeHits = new RaycastHit2D[1];

        /// <summary>Movement probes ignore trigger colliders (doors, exits, zones) so they never read as walls or ground.</summary>
        public static bool SolidOverlap(Vector2 a, Vector2 b, LayerMask mask)
        {
            var filter = new ContactFilter2D { useTriggers = false, useLayerMask = true, layerMask = mask };
            return Physics2D.OverlapArea(a, b, filter, probeOverlap) > 0;
        }

        public static RaycastHit2D SolidRaycast(Vector2 origin, Vector2 dir, float distance, LayerMask mask)
        {
            var filter = new ContactFilter2D { useTriggers = false, useLayerMask = true, layerMask = mask };
            return Physics2D.Raycast(origin, dir, filter, probeHits, distance) > 0 ? probeHits[0] : default;
        }

        public bool WallInFront
        {
            get
            {
                var boxA = new Vector2(transform.position.x + (transform.right.x * 0.25f), transform.position.y + 0.25f);
                var boxB = new Vector2(boxA.x + (transform.right.x * 0.5f), boxA.y + (2f - 0.5f));
#if UNITY_EDITOR
                if (Application.isPlaying && Application.isEditor)
                {
                    Debug.DrawLine(boxA, boxB, Color.green);
                }
#endif
                return SolidOverlap(boxA, boxB, movementMask);
            }
        }

        public bool DropInFront
        {
            get
            {
                if (character.Body == null || (character.Body != null && character.Body.Flying))
                {
                    return false;
                }

                var boxA = new Vector2(transform.position.x + (transform.right.x * 0.25f), transform.position.y);
                var boxB = new Vector2(boxA.x + (transform.right.x * 0.5f), boxA.y - 0.25f);
#if UNITY_EDITOR
                if (Application.isPlaying && Application.isEditor)
                {
                    Debug.DrawLine(boxA, boxB, Color.green);
                }
#endif
                return !SolidOverlap(boxA, boxB, movementMask);
            }
        }

        public float GroundDistance
        {
            get
            {
                var origin = (Vector2)transform.position;
                var distance = EnemySettings.GroundProbeDistance;
                var hit = SolidRaycast(origin, Vector2.down, distance, movementMask);
#if UNITY_EDITOR
                if (Application.isPlaying && Application.isEditor)
                {
                    Debug.DrawLine(origin, origin + Vector2.down * distance, Color.cyan);
                }
#endif
                return hit.collider != null ? hit.distance : float.PositiveInfinity;
            }
        }

        public UnityAction HitBehaviour { get => this.hitBehaviour; set => this.hitBehaviour = value; }
        public UnityAction DeathBehaviour { get => this.deathBehaviour; set => this.deathBehaviour = value; }
        public EnemyType EnemyType { get => this.enemyType; set => this.enemyType = value; }

        void Awake()
        {
            this.AutoBind(ref character);
            this.characterStatusIcon = GetComponentInChildren<StatusIcon>();
            Character.DieActions.AddListener(Die);
            Character.HitActions.AddListener(Hit);
            this.brain = brainSettings != null ? brainSettings.Build() : DefaultBrain.Create();
        }

        void OnDestroy()
        {
            if (EnemyManager.Instance != null)
            {
                EnemyManager.Instance.Remove(this);
            }
        }

        private void Start()
        {
            Reset();
        }

        public void Spawn(Vector3 position)
        {
            if (Character.Body != null && Character.Body.Flying)
            {
                position += Vector3.up * Random.Range(0, 5);
            }

            transform.position = position;
            gameObject.SetActive(true);
        }

        private void UpdateDetect(IPlayerController player)
        {
            if (player == null || !IsAlive)
            {
                return;
            }

            if (!aimPivot.EnsureNotNull(this, nameof(aimPivot)))
            {
                Debug.LogError("aimPivot is null");
                return;
            }

            CanHearPlayer = player.Character.CanHear(aimPivot.position);

            var hit = !IsBlind && InVisionCone(player.Transform.position)
                ? player.Character.CanSee(aimPivot.position, EnemySettings.MaxVisualRange, lineOfSightMask)
                : null;

            var inSight = hit.HasValue && hit.Value.transform != null && hit.Value.transform.CompareTag(Tags.Player);
            var sqrDistance = (player.Transform.position - aimPivot.position).sqrMagnitude;
            var inProximity = !IsBlind && sqrDistance <= EnemySettings.ProximityRange * EnemySettings.ProximityRange;
            var inTouch = sqrDistance <= EnemySettings.TouchRange * EnemySettings.TouchRange;

            UpdateAwareness(player, inSight, inProximity, inTouch);

            if (this.detected && (inSight || inProximity || inTouch))
            {
                CanSeePlayer = true;
                HasSeenPlayer = true;
                LastKnownPlayerPosition = inSight ? hit!.Value.point : player.Transform.position;
            }
            else
            {
                CanSeePlayer = false;
            }

            if (CanHearPlayer && !CanSeePlayer && !wasHearingPlayer)
            {
                LastKnownPlayerPosition = player.Transform.position + (Vector3)(Random.insideUnitCircle * HearingPositionError);
            }
            wasHearingPlayer = CanHearPlayer;

            if (!HasSeenDeadEnemies)
            {
                var hits = Physics2D.OverlapCircleAll(aimPivot.position, 5f, lineOfSightMask);
                foreach (var h in hits)
                {
                    if (h.CompareTag(Tags.Enemy) && h.TryGetComponent<IAi>(out var ai) && !ai.IsAlive)
                    {
                        Debug.Log("has seen dead enemies", this);
                        HasSeenDeadEnemies = true;
                        break;
                    }
                }
            }

            if ((inProximity || inTouch) && this.detected)
            {
                HasBeenAlerted = true;
                LastKnownPlayerPosition = player.Transform.position;
                lastPerceivedTime = Time.time;
            }

            if (CanSeePlayer && Time.time >= nextAlertBroadcast)
            {
                AlertNearbyAllies(LastKnownPlayerPosition);
                nextAlertBroadcast = Time.time + AlertBroadcastInterval;
            }

            if (CanSeePlayer || CanHearPlayer)
            {
                lastPerceivedTime = Time.time;
            }
            else if (Time.time > lastPerceivedTime + EnemySettings.MemoryTime)
            {
                HasSeenPlayer = false;
                HasBeenAlerted = false;
                HasSeenDeadEnemies = false;
                wasHearingPlayer = false;
            }
        }

        private void UpdateAwareness(IPlayerController player, bool inSight, bool inProximity, bool inTouch)
        {
            var elapsed = Time.time - this.lastSenseTime;
            this.lastSenseTime = Time.time;

            var visibility = player.Character.OperatingSystem.Visibility;
            var normalVisibility = player.Character.Settings != null ? player.Character.Settings.VisibilityNormal : 0.5f;
            var distance = (player.Transform.position - aimPivot!.position).magnitude;
            var distanceFactor = Mathf.Lerp(1f, EnemySettings.MinDistanceFactor, Mathf.InverseLerp(0f, EnemySettings.MaxVisualRange, distance));

            var inView = inSight || inProximity;
            var visible = visibility > 0f && normalVisibility > 0f;

            if (inTouch)
            {
                this.suspiciousPosition = player.Transform.position;
                this.lastGlimpseTime = Time.time;
                awareness = 1f;
            }
            else if (inView && visible)
            {
                this.suspiciousPosition = player.Transform.position;
                this.lastGlimpseTime = Time.time;
                var proximityFactor = inProximity ? EnemySettings.ProximityDetectionMultiplier : 1f;
                awareness += elapsed * (visibility / normalVisibility) * distanceFactor * proximityFactor / EnemySettings.DetectionTime;
            }
            else if (inView || this.detected || Time.time > this.lastGlimpseTime + EnemySettings.SuspicionGiveUpTime)
            {
                awareness -= elapsed / EnemySettings.AwarenessDecayTime;
            }

            awareness = Mathf.Clamp01(awareness);
            Icon.Fill = awareness;

            if (awareness >= 1f)
            {
                if (!this.detected)
                {
                    Spotting.Raise(this, player.Transform.position);
                }
                this.detected = true;
            }
            else if (awareness < EnemySettings.LoseThreshold)
            {
                this.detected = false;
            }

            UpdateSuspicionIcon();
        }

        private void UpdateSuspicionIcon()
        {
            var nowSuspicious = !this.detected && awareness > 0f;
            if (nowSuspicious && Icon.IsHidden)
            {
                Icon.Searching();
            }
            else if (!nowSuspicious && this.suspicious && !this.detected && !CanHearPlayer && !HasBeenAlerted && !HasSeenPlayer)
            {
                Icon.Hide();
            }

            this.suspicious = nowSuspicious;
        }

        private void AlertNearbyAllies(Vector3 position)
        {
            var hits = Physics2D.OverlapCircleAll(transform.position, EnemySettings.AlertRadius, lineOfSightMask);
            foreach (var h in hits)
            {
                if (h.gameObject == gameObject)
                {
                    continue;
                }

                if (h.CompareTag(Tags.Enemy) && h.TryGetComponent<IAi>(out var ai) && ai.IsAlive)
                {
                    ai.Alert(position);
                }
            }
        }

        private bool InVisionCone(Vector3 target)
        {
            var toTarget = target - aimPivot!.position;
            if (toTarget.sqrMagnitude < 0.0001f)
            {
                return true;
            }

            return Vector2.Angle(transform.right, toTarget) <= EnemySettings.FieldOfView * 0.5f;
        }

        public void Reset()
        {
            Character.Reset();
            Character.SetStateBattle();
            if (!this.isAlive)
            {
                // Respawned after death: drop the forced DeadAction with a fresh brain.
                this.isAlive = true;
                this.brain = brainSettings != null ? brainSettings.Build() : DefaultBrain.Create();
            }
            lastPerceivedTime = Time.time;
            this.lastSenseTime = Time.time;
            awareness = 0f;
            this.detected = false;
            this.suspicious = false;
        }

        public void UpdateBehaviour()
        {
            Character.OperatingSystem.UpdateBehaviour();
        }

        public void FixedUpdateBehaviour(IPlayerController player)
        {
            if (senseTick++ % SenseInterval == senseOffset)
            {
                UpdateDetect(player);
            }

            if (player.Character.IsDead)
            {
                Character.SetMovement(0, 0);
                return;
            }

            this.brain.Tick(this, new AiContext()
            {
                name = this.name,
                position = transform.position,
                playerPosition = player.Transform.position,
                playerIsDead = player.Character.IsDead,
                canHearPlayer = CanHearPlayer || HasBeenAlerted || (IsDistracted && !CanSeePlayer),
                canSeePlayer = CanSeePlayer,
                hasSeenPlayer = HasSeenPlayer,
                hasSeenDeadEnemies = HasSeenDeadEnemies,
                suspicious = this.suspicious,
                suspiciousPosition = this.suspiciousPosition,
                facing = Mathf.RoundToInt(Character.transform.right.x),
                settings = EnemySettings,
                playerInFrontOfUs = GetPlayerInFrontOfUs(player),
                lastKnownPlayerPosition = IsDistracted && !CanSeePlayer ? this.distractPosition : LastKnownPlayerPosition,
                wallInFront = WallInFront,
                dropInFront = DropInFront,
                groundDistance = (character.Body && character.Body.Flying) ? GroundDistance : float.PositiveInfinity,
                movementMask = movementMask,
                bullets = character.OperatingSystem.Ammo,
                flying = character.Body ? character.Body.Flying : false,
            });

            Character.Physics();
        }

        public void LateUpdateBehaviour() => Character.Animate();

        private float distractedUntil = 0f;
        private Vector3 distractPosition;

        public bool IsDistracted => Time.time < this.distractedUntil;

        /// <summary>Draws the guard to look at a position (e.g. a Decoy) unless it can see Mouse.</summary>
        public void Distract(Vector3 position, float duration)
        {
            this.distractPosition = position;
            this.distractedUntil = Mathf.Max(this.distractedUntil, Time.time + duration);
        }

        public void Alert(Vector3 position)
        {
            LastKnownPlayerPosition = position;
            HasBeenAlerted = true;
            lastPerceivedTime = Time.time;
        }

        public bool Stun(float duration)
        {
            if (!IsAlive)
            {
                return false;
            }
            this.brain.Force(new StunAction(), duration);
            return true;
        }

        public bool IsBlind => Time.time < this.blindUntil;

        public void Blind(float duration) => this.blindUntil = Mathf.Max(this.blindUntil, Time.time + duration);

        private void Hit()
        {
            //Debug.Log("took a hit", this);
        }

        private void Die()
        {
            this.isAlive = false;
            this.brain.Force(new DeadAction(), float.PositiveInfinity);
            awareness = 0f;
            this.detected = false;
            this.suspicious = false;
            CanSeePlayer = false;
            CanHearPlayer = false;
            Icon.Hide();
        }
    }
}
