#nullable enable

using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.Rendering.Universal;
using UnityEngine.TextCore.Text;
using UnityEngine.U2D;
using UnityEngine.U2D.Animation;

namespace HackedDesign
{

    public class CharController : MonoBehaviour, ICharacterExecute, IDamageable
    {
        [Header("Actions")]
        [SerializeField] private UnityEvent dieActions;
        [SerializeField] private UnityEvent hitActions;
        [Header("References")]
        [SerializeField] private AttackController attackController;
        [SerializeField] private OperatingSystem operatingSystem;
        [SerializeField] private PhysicsController? body = null;
        [SerializeField] private Animator? animator = null;
        [SerializeField] private Collider2D? collider = null;
        [SerializeField] private Transform head;
        [SerializeField] private Ghost ghost;
        [SerializeField] private SpriteLibrary? spriteLibrary = null;
        [Header("Settings")]
        [SerializeField] private CharacterSettings? settings = null;
        [SerializeField] private List<Outfit> wardrobe = new();

        private SpriteResolver[] spriteResolvers = System.Array.Empty<SpriteResolver>();
        private SpriteRenderer[] bodyRenderers = System.Array.Empty<SpriteRenderer>();
        private CharacterLitRim litRim;
        private readonly List<VisibilityZone> visibilityZones = new();
        private IndoorOutdoor? indoorOutdoor;

        private static readonly Color HiddenColor = new(0.5f, 0.5f, 0.5f, 1f);

        #region State
        private ICharacterState currentState;

        public ICharacterState CurrentState
        {
            get => currentState;
            set
            {
                currentState?.End();
                currentState = value;
                currentState?.Begin();
            }
        }

        public void SetStateIdle() => CurrentState = new CharacterIdleState(this, Animator);
        public void SetStateBattle() => CurrentState = new CharacterBattleState(this, attackController, Animator);
        public void SetStateSitting() => CurrentState = new CharacterSittingState(Animator);
        public void SetStateDead() => CurrentState = new CharacterDeadState(Animator);

        public void SetStateSleeping() => CurrentState = new CharacterSleepingState(Animator);
        #endregion State

        #region Properties

        public OperatingSystem OperatingSystem { get => operatingSystem; private set => operatingSystem = value; }
        public Animator? Animator { get => animator; set => animator = value; }
        public PhysicsController? Body { get => body; set => body = value; }
        public CharacterSettings? Settings { get => settings; set => settings = value; }

        //public ShadowCaster2D? Shadow => shadow;

        public Transform Head => head;

        public bool IsAnimatingAttack => this.attackController.IsAnimatingAttack;
        public bool IsCrouched { get; private set; }

        public bool JumpHoldFlag { get; set; }
        public bool IsWalking { get; private set; } = false;

        public bool CanRoll { get; private set; } = true;
        public bool GhostToggle { get; private set; } = false;

        public bool IsPlayer => this.gameObject.CompareTag(Tags.Player);

        public FXType HitFXType => settings != null ? settings.HitFX : FXType.EnvHit;

        public float MaxJumpReach => body != null ? body.EstimatedJumpDistance(settings != null ? settings.RunSpeed : 0f) : 0f;
        public float JumpApexHeight => body != null ? body.JumpApexHeight : 0f;
        public bool CanReachJump(float dx, float dy) => body != null && body.CanReach(dx, dy, settings != null ? settings.RunSpeed : 0f);

        #endregion Properties

        private bool jumpFlag = false;
        private bool knockback = false;
        private int aliveLayer;
        private int corpseLayer;

        private bool Aiming { get; set; } = false;
        private float DesiredMovement => InputDirection * Mathf.Max(
            CurrentState.CurrentSpeed(
                new CharacterSpeedContext() 
                { 
                    crouched = IsCrouched, 
                    crouchSpeed = Settings != null ? Settings.CrouchSpeed : 0, 
                    walk = IsWalking,
                    walkSpeed = Settings != null ? Settings.WalkSpeed : 0,
                    runSpeed = (Settings != null ? Settings.RunSpeed : 0) * OperatingSystem.SpeedMultiplier,
                    momentum = OperatingSystem.Momentum,
                    knockback = knockback
                }
            ),
            0f);
        private bool Jump
        {
            get => jumpFlag;
            set
            {
                if (Animator.EnsureNotNull(this, nameof(Animator)) && !IsDead && !jumpFlag && value)
                {
                    Animator.SetTrigger(AnimatorParams.Jump);
                }
                jumpFlag = value;
            }
        }
        private float InputDirection { get; set; }
        private float InputClimb { get; set; }

        void Awake()
        {
            this.AutoBind(ref operatingSystem);
            indoorOutdoor = GetComponent<IndoorOutdoor>();
            this.AutoBind(ref body);
            this.AutoBind(ref collider);
            this.AutoBind(ref spriteLibrary);
            spriteResolvers = GetComponentsInChildren<SpriteResolver>(includeInactive: true);
            bodyRenderers = System.Array.ConvertAll(spriteResolvers, r => r.GetComponent<SpriteRenderer>());
            if (TryGetComponent(out litRim))
            {
                litRim.Bind(bodyRenderers);
            }
            if (head == null)
            {
                head = transform;
            }
            this.corpseLayer = LayerMask.NameToLayer(Layers.Corpse);
            this.aliveLayer = collider != null ? collider.gameObject.layer : this.gameObject.layer;
            operatingSystem.hitActions += Hit;
            operatingSystem.dieActions += Die;
            SetStateIdle();
        }

        #region Commands
        public void SetCrouch(bool flag) => IsCrouched = flag;

        public void SetOutfit(string name)
        {
            Debug.Log("Setting outfit : " + name);

            if (!spriteLibrary.EnsureNotNull(this, nameof(spriteLibrary)))
            {
                return;
            }

            var entry = wardrobe.Find(c => c.Name == name);
            if (entry == null || entry.Library == null)
            {
                Debug.LogWarning($"No outfit named '{name}' in wardrobe", this);
                return;
            }

            spriteLibrary.spriteLibraryAsset = entry.Library;

            foreach (var resolver in spriteResolvers)
            {
                resolver.ResolveSpriteToSpriteRenderer();
            }
        }

        public void SetMovement(float inputDirection, float inputClimb)
        {
            InputDirection = inputDirection;
            InputClimb = inputClimb;
        }

        private float LocomotionBlend()
        {
            if (Mathf.Abs(InputDirection) < Mathf.Epsilon)
            {
                return 0f;
            }

            if (IsCrouched)
            {
                return 1f;
            }

            return IsWalking ? 3f : 7f;
        }

        public void SetJump() => Jump = true;
        public void ClearJump() => Jump = false;

        public void SetWalk(bool flag) => IsWalking = flag;
        public void WalkToggle() => IsWalking = !IsWalking;

        public void SetCanRoll(bool flag) => CanRoll = flag;
        public void SetAim(bool flag) => Aiming = flag;

        public void ApplyKnockback(Vector3 direction) => ApplyKnockback(direction, Settings.EnsureNotNull(this, nameof(Settings)) ? Settings.KnockbackAmount : 0);

        public void ApplyKnockback(Vector3 direction, float amount)
        {
            if (OperatingSystem.Health == 0)
            {
                return;
            }

            Debug.Log("Knockback start", this);

            this.knockback = true;
            if (body.EnsureNotNull(this, nameof(body)))
            {
                body.ApplyKnockback(direction, amount);
                body.CurrentlyKnockback = true;
            }
            if (Animator.EnsureNotNull(this, nameof(Animator)))
            {
                Animator.SetTrigger(AnimatorParams.Knockback);
            }

            if (IsPlayer)
            {
                CameraShake.Instance.Shake(0.5f, 0.3f);
            }

            StartCoroutine(KnockbackPause());
        }

        private IEnumerator KnockbackPause()
        {
            yield return new WaitForSeconds(Settings.EnsureNotNull(this, nameof(Settings)) ? Settings.KnockbackTime : 0);
            Debug.Log("Knockback pause over", this);
            StartCoroutine(KnockbackOver());
        }

        private IEnumerator KnockbackOver()
        {
            yield return new WaitForSeconds(Settings.EnsureNotNull(this, nameof(Settings)) ? Settings.KnockbackFreezeTime : 0);
            Debug.Log("Knockback over", this);
            Stop();
            knockback = false;
            if (body.EnsureNotNull(this, nameof(body)))
            {
                body.CurrentlyKnockback = false;
            }
        }

        public void TriggerInteract()
        {
            if (!Animator.EnsureNotNull(this, nameof(Animator)))
            {
                return;
            }
            Animator.SetTrigger(AnimatorParams.Interact);
        }

        public void Roll()
        {
            if (!Animator.EnsureNotNull(this, nameof(Animator)) || Mathf.Abs(InputDirection) < Mathf.Epsilon)
            {
                return;
            }
            Animator.SetTrigger(AnimatorParams.Roll);
        }

        public void Stop()
        {
            if (!Body.EnsureNotNull(this, nameof(Animator)))
            {
                return;
            }
            Body.Stop();
        }

        public void Freeze()
        {
            if (!Body.EnsureNotNull(this, nameof(Animator)))
            {
                return;
            }
            Body.Freeze();
        }

        public void ToggleGhost()
        {
            GhostToggle = !GhostToggle;

            if (ghost.OrNull() != null)
            {
                if (GhostToggle)
                {
                    ghost.StartTrail();
                }
                else
                {
                    ghost.StopTrail();
                }
            }
        }

        #endregion Commands

        #region Update

        public void Reset()
        {
            Stop();
            OperatingSystem.Reset();
            if (Animator.EnsureNotNull(this, nameof(Animator)))
            {
                Animator.SetBool(AnimatorParams.Grounded, true);
                //Animator.Play(AnimatorParams.Idle);
            }
            SetCrouch(false);
            SetFacingDirection(1f);
            InputDirection = 0f;
            InputClimb = 0f;
            if (collider != null)
            {
                collider.enabled = true;
            }
            SetCorpse(false);
        }

        public void Physics()
        {
            if (Body == null || Body.Static)
            {
                return;
            }

            if(IsDead)
            {
                Body.StopClimbingLadder();
                Body.FixedMovement(0, 0, false, false, 0);
                return;
            }

            if (!knockback)
            {
                if (Mathf.Abs(InputDirection) < Mathf.Epsilon || Body.CurrentlyClimbingLedge || Body.OnWall)
                {
                    OperatingSystem.Momentum -= Time.fixedDeltaTime * (Settings.EnsureNotNull(this, nameof(Settings)) ? Settings.MomentumLoss : 0);
                }
                else
                {
                    if (Body.OnGround)
                    {
                        OperatingSystem.Momentum += Time.fixedDeltaTime * (Settings.EnsureNotNull(this, nameof(Settings)) ? Settings.BaseMomentumFactor : 0);
                    }
                    //OperatingSystem.Momentum -= Time.fixedDeltaTime * Settings.MomentumAirLoss;

                }

                Body.FixedMovement(DesiredMovement, InputClimb, Jump, JumpHoldFlag, OperatingSystem.Momentum);
            }

            Jump = false;
            JumpHoldFlag = false;
        }

        public void Animate()
        {

            if (Body != null && Body.CurrentlyClimbingLedge && Animator != null)
            {
                Animator.ResetTrigger(AnimatorParams.Jump);
            }
            CurrentState.ResetAnimationTriggers();
            CurrentState.Animate(new CharacterAnimationContext()
            {
                crouched = IsCrouched,
                onGround = Body == null || Body.OnGround,
                onWall = Body != null && (Body.OnWall || Body.ClimbingLadder),
                velocityY = Body == null ? 0 : Body.VelocityY,
                movementMagnitude = LocomotionBlend(),
                rollOnLand = Body != null && CanRoll && Body.LastFallTime > 1f,
                aiming = Aiming,
                isClimbingLedge = Body != null && Body.CurrentlyClimbingLedge,
                knockback = knockback
            });

            var zoneVisibility = ZoneVisibility();
            OperatingSystem.UpdateVisibility(IsCrouched, Mathf.Abs(InputDirection) >= Mathf.Epsilon, InShadow(), zoneVisibility);
            if (litRim != null)
            {
                var rimZone = RimZone(litRim.LitThreshold, out var rimAmount);
                litRim.SetLit(rimZone, rimAmount);
            }
            UpdateHiddenTint();
        }

        private float? ZoneVisibility()
        {
            this.visibilityZones.RemoveAll(zone => zone == null);
            UpdateLightSamples();

            float? result = null;
            foreach (var zone in this.visibilityZones)
            {
                // Stealth: a light counts once at least half the body is in it and unblocked.
                if (!zone.IsShadow && AppliesToMe(zone) && LitFraction(zone) >= 0.5f)
                {
                    result = Mathf.Max(result ?? 0f, zone.Visibility);
                }
            }
            return result;
        }

        // Light zone at or above the threshold that covers the most of the body, for the light rim.
        private VisibilityZone? RimZone(float threshold, out float amount)
        {
            VisibilityZone? best = null;
            amount = 0f;
            foreach (var zone in this.visibilityZones)
            {
                if (zone == null || zone.IsShadow || !AppliesToMe(zone) || zone.Visibility < threshold) continue;
                float f = LitFraction(zone);
                if (f > amount) { best = zone; amount = f; }
            }
            return best;
        }

        // Light sampling: a grid of points over the body collider. A point is lit by a zone when the
        // zone covers it and no solid building/wall collider there sorts between the zone and the
        // character (outdoor zones only). The lit fraction blends the rim at zone and building edges.
        private const int LightSampleColumns = 3;
        private const int LightSampleRows = 4;
        private readonly Vector2[] lightSamples = new Vector2[LightSampleColumns * LightSampleRows];
        private readonly List<SpriteRenderer>[] lightSampleBlockers = InitBlockerLists();
        private readonly List<Collider2D> lightBlockerHits = new();
        private long mySortKey;

        private static List<SpriteRenderer>[] InitBlockerLists()
        {
            var lists = new List<SpriteRenderer>[LightSampleColumns * LightSampleRows];
            for (int i = 0; i < lists.Length; i++) lists[i] = new List<SpriteRenderer>();
            return lists;
        }

        private void UpdateLightSamples()
        {
            var bounds = this.collider != null ? this.collider.bounds : new Bounds(transform.position, Vector3.one);
            for (int y = 0; y < LightSampleRows; y++)
                for (int x = 0; x < LightSampleColumns; x++)
                {
                    // Cell centres, so samples sit inside the body rather than on its outline.
                    float u = (x + 0.5f) / LightSampleColumns, v = (y + 0.5f) / LightSampleRows;
                    lightSamples[y * LightSampleColumns + x] = new Vector2(
                        Mathf.Lerp(bounds.min.x, bounds.max.x, u), Mathf.Lerp(bounds.min.y, bounds.max.y, v));
                }

            mySortKey = long.MinValue;
            foreach (var r in bodyRenderers) if (r != null) mySortKey = System.Math.Max(mySortKey, SortKey(r));

            foreach (var list in lightSampleBlockers) list.Clear();
            var gameSettings = Game.Instance != null ? Game.Instance.GameSettings : null;
            if (gameSettings == null || gameSettings.LightBlockers.value == 0) return;

            // Triggers count too: background buildings carry trigger-only LightBlocker colliders.
            var filter = new ContactFilter2D { useTriggers = true, useLayerMask = true, layerMask = gameSettings.LightBlockers };
            for (int i = 0; i < lightSamples.Length; i++)
            {
                lightBlockerHits.Clear();
                Physics2D.OverlapPoint(lightSamples[i], filter, lightBlockerHits);
                foreach (var hit in lightBlockerHits)
                {
                    if (hit.isTrigger && hit.GetComponent<VisibilityZone>() != null) continue;
                    // No ?? here: Unity's fake-null objects would slip through it.
                    var r = hit.GetComponent<SpriteRenderer>();
                    if (r == null) r = hit.GetComponentInParent<SpriteRenderer>();
                    if (r == null) r = hit.GetComponentInChildren<SpriteRenderer>();
                    if (r != null) lightSampleBlockers[i].Add(r);
                }
            }
        }

        private float LitFraction(VisibilityZone zone)
        {
            var zoneCollider = zone.Collider;
            var zoneRenderer = zone.SortRenderer;
            bool canBlock = !zone.Indoors && zoneRenderer != null && bodyRenderers.Length > 0;
            long zoneKey = canBlock ? SortKey(zoneRenderer!) : 0;

            int lit = 0;
            for (int i = 0; i < lightSamples.Length; i++)
            {
                if (zoneCollider != null && !zoneCollider.OverlapPoint(lightSamples[i])) continue;
                bool blocked = false;
                if (canBlock)
                {
                    foreach (var r in lightSampleBlockers[i])
                    {
                        long k = SortKey(r);
                        if (k > zoneKey && k < mySortKey) { blocked = true; break; }
                    }
                }
                if (!blocked) lit++;
            }
            return (float)lit / lightSamples.Length;
        }

        private static long SortKey(Renderer r) =>
            ((long)SortingLayer.GetLayerValueFromID(r.sortingLayerID) << 17) + r.sortingOrder + 65536;

        private bool InShadow() => this.visibilityZones.Exists(zone => zone != null && zone.IsShadow && AppliesToMe(zone));

        // Indoor zones only affect indoor characters, outdoor zones only outdoor ones.
        // Characters without IndoorOutdoor count as outdoors.
        private bool AppliesToMe(VisibilityZone zone) => zone.Indoors == (indoorOutdoor != null && indoorOutdoor.Indoors);

        void OnTriggerEnter2D(Collider2D other)
        {
            if (other.TryGetComponent<VisibilityZone>(out var zone))
            {
                this.visibilityZones.Add(zone);
            }
        }

        void OnTriggerExit2D(Collider2D other)
        {
            if (other.TryGetComponent<VisibilityZone>(out var zone))
            {
                this.visibilityZones.Remove(zone);
            }
        }

        private void UpdateHiddenTint()
        {
            if (!IsPlayer || settings == null || settings.VisibilityNormal <= 0f)
            {
                return;
            }

            var color = Color.Lerp(HiddenColor, Color.white, OperatingSystem.Visibility / settings.VisibilityNormal);
            foreach (var bodyRenderer in bodyRenderers)
            {
                if (bodyRenderer != null)
                {
                    bodyRenderer.color = color;
                }
            }
        }

        public bool CanHear(Vector3 position)
        {
            if (settings == null)
            {
                return false;
            }

            var vectorToPlayer = Head.transform.position - position;
            var hearDistance = IsCrouched ? settings.HearDistanceCrouched : IsWalking ? settings.HearDistanceWalking :settings.HearDistanceRunning;

            return vectorToPlayer.magnitude < hearDistance;
        }

        public RaycastHit2D? CanSee(Vector3 position, float maxVisualRange, LayerMask lineOfSightMask)
        {
            var vectorToPlayer = Head.transform.position - position;

            return vectorToPlayer.sqrMagnitude > (maxVisualRange * maxVisualRange)
                ? null
                : Physics2D.Raycast(position, vectorToPlayer.normalized, maxVisualRange, lineOfSightMask);
        }

        #endregion Update

        #region Death
        public bool IsDead => !CurrentState.IsAlive;
        public bool CanAttack => CurrentState.CanAttack;
        public UnityEvent DieActions { get => this.dieActions; set => this.dieActions = value; }
        public UnityEvent HitActions { get => this.hitActions; set => this.hitActions = value; }
        public bool Knockback { get => this.knockback; set => this.knockback = value; }

        private void Die()
        {
            Debug.Log("die " + this.transform.name);
            if (IsDead)
            {
                return;
            }

            if(Animator.EnsureNotNull(this, nameof(Animator)))
            {
                Animator.SetBool(AnimatorParams.Dead, true);
                Animator.SetTrigger(AnimatorParams.Dying);
            }

            if (Body != null)
            {
                Body.Flying = false;
            }

            SetStateDead();
            SetCorpse(true);

            DieActions?.Invoke();
        }

        public void Splat()
        {
            if (Animator.EnsureNotNull(this, nameof(Animator)))
            {
                Animator.SetBool(AnimatorParams.Dead, true);
                Animator.SetTrigger(AnimatorParams.Splat);
            }
            SetStateDead();
            SetCorpse(true);

            StartCoroutine(EndFall());
        }

        private void SetCorpse(bool corpse)
        {
            if (collider == null || this.corpseLayer < 0)
            {
                return;
            }

            collider.gameObject.layer = corpse ? this.corpseLayer : this.aliveLayer;
        }

        private IEnumerator EndFall()
        {
            yield return new WaitUntil(() => IsDeadAnimation());
            DieActions?.Invoke();
        }

        private bool IsDeadAnimation() => Animator && Animator.GetCurrentAnimatorStateInfo(0).IsTag(AnimatorParams.IsDeadTag);
        #endregion Death

        #region Attack
        public void Attack(Vector3 target, bool aiming)
        {
            if (Body != null && Body.CurrentlyClimbingLedge)
            {
                return;
            }

            float sign = target.x - transform.position.x;

            if (Mathf.Abs(sign) >= Mathf.Epsilon)
            {
                SetFacingDirection(sign);
            }

            CurrentState.Attack(new CharacterAttackContext()
            {
                target = target,
                aiming = aiming,
                knockback = knockback
            });
        }

        #endregion Attack

        #region Health

        public void TakeDamage(int amount, Vector3 contact, Vector3 direction, bool applyKnockback)
        {
            Debug.Log($"take damage {amount}" , this);
            FXPool.Instance.Spawn(settings? settings.HitFX : FXType.EnvHit, contact, direction);
            OperatingSystem.Health -= OperatingSystem.ReduceDamage(amount);
            if(OperatingSystem.Health > 0 && applyKnockback)
            {
                ApplyKnockback(direction);
            }
        }

        public void TakeMomentumHit(int amount, Vector3 contact, Vector3 direction) => OperatingSystem.Momentum -= amount;

        private void Hit() => HitActions?.Invoke();

        #endregion Health

        #region Animation
        public void UpdateSpriteDirection(float movementDirection, float facingDirection)
        {
            if (Body != null && Body.CurrentlyClimbingLedge)
            {
                return;
            }

            if (Body != null && Body.OnWall)
            {
                SetFacingDirection(Body.ContactNormal.x < 0 ? 1f : -1f);
                return;
            }

            if (Mathf.Abs(movementDirection) >= Mathf.Epsilon)
            {
                SetFacingDirection(movementDirection);
            }
            else if (Mathf.Abs(facingDirection) >= Mathf.Epsilon)
            {
                SetFacingDirection(facingDirection);
            }
        }

        private void SetFacingDirection(float sign) => transform.rotation = Quaternion.Euler(0f, sign < 0f ? 180f : 0f, 0f);

        #endregion Animation

        #region Commands
        public void ExecuteCommand(ICharacterCommand cmd) => cmd.Execute(this);
        #endregion Commands
    }

    public struct CharacterAttackContext
    {
        public Vector3 target;
        public bool aiming;
        public bool knockback;
    }

    public struct CharacterSpeedContext
    {
        public bool crouched;
        public float crouchSpeed;
        public bool walk;
        public float walkSpeed;
        public float runSpeed;
        public float momentum;
        public bool knockback;
    }

    public struct CharacterAnimationContext
    {
        public bool crouched;
        public bool onGround;
        public bool onWall;
        public float velocityY;
        public float movementMagnitude;
        public bool rollOnLand;
        public bool aiming;
        public bool isClimbingLedge;
        public bool knockback;
    }
}