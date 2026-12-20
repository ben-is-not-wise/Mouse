#nullable enable
using System.Collections;
using UnityEngine;
using UnityEngine.Events;

namespace HackedDesign
{
    [RequireComponent(typeof(Rigidbody2D), typeof(Collider2D))]
    public class PhysicsController : MonoBehaviour
    {
        [Header("Game Objects")]
        [SerializeField] private Rigidbody2D? body = null;
        [SerializeField] private Collider2D? ledgeDetect = null;
        [SerializeField] private Collider2D? airDetect = null;
        [SerializeField] private CapsuleCollider2D? bodyCollider = null;
        [Header("Settings")]
        [SerializeField] private PhysicsSettings? settings = null;
        [SerializeField] private LayerMask environmentMask;
        [SerializeField] private LayerMask ladderMask;

        [Header("Events")]
        [SerializeField] private UnityEvent fallDeathEvent = new();

        [SerializeField] private bool onGround;
        [SerializeField] private bool onWall;
        [SerializeField] private Vector2 contactNormal;

        [Header("Settings")]
        [SerializeField] private Transform? ledgeDetectionPoint;
        [SerializeField] private Vector3 ledgeOffsetEnd = Vector3.zero;
        [SerializeField] private float wallStickGraceTime = 1f;

        private bool wallStick = false;
        private float wallStickGraceTimer = 0f;

        public bool OnGround { get => onGround; private set => onGround = value; }
        public bool OnWall { get => onWall; private set => onWall = value; }
        public float Friction { get; private set; }
        public Vector2 ContactNormal { get => contactNormal; private set => contactNormal = value; }
        public bool WallJumping { get; private set; }
        public float VelocityY => body != null ? body.linearVelocityY : 0;
        public float LastFallTime { get; private set; }

        public bool Static => body != null && body.bodyType == RigidbodyType2D.Static;

        public bool CurrentlyClimbingLedge { get => this.currentlyClimbingLedge; set => this.currentlyClimbingLedge = value; }

        public bool ClimbingLadder => this.climbingLadder;

        private float fallingTime = 0;
        private float fallingStartY = 0;
        private int jumpPhase;
        private float coyoteCounter, jumpBufferCounter;
        private bool isJumping;
        private bool groundResetDone;
        private float wallDirectionX;
        private float movementSpeed = 0;

        private bool currentlyClimbingLedge = false;
        private bool climbingLadder = false;

        private readonly float jumpAnticipationTime = 0.10f;
        private float jumpAnticipationTimer = 0f;
        private bool queuedJump = false;

        private readonly RaycastHit2D[] hitBuffer = new RaycastHit2D[10];
        private PhysicsScene2D physicsScene = Physics2D.defaultPhysicsScene;

        void Awake()
        {
            this.AutoBind(ref body);
            this.AutoBind(ref bodyCollider);
            Physics2D.queriesStartInColliders = true;
            if(settings != null && settings.fly && body)
            {
                body.gravityScale = 0;
                SetFlying();
            }
        }

        public void Reset()
        {
            SetFlying();
        }

        #region Flying
        public bool Flying { get; set; }

        private void SetFlying() => Flying = settings != null && settings.fly;
        #endregion


        #region Freeze
        public void Stop()
        {
            if (body.EnsureNotNull(this, nameof(body)))
            {
                body.linearVelocity = Vector2.zero;
            }
        }

        public void Teleport(Vector2 position)
        {
            if (body.EnsureNotNull(this, nameof(body)))
            {
                body.linearVelocity = Vector2.zero;
                body.position = position;
                this.transform.position = position;
            }
        }

        public void Freeze()
        {
            Stop();
            if (body.EnsureNotNull(this, nameof(body)))
            {
                body.gravityScale = 0;
            }
        }

        public void Unfreeze()
        {
            if (body.EnsureNotNull(this, nameof(body)))
            {
                body.gravityScale = DefaultGravityScale();
            }
        }
        #endregion

        #region Knockback
        private bool currentlyKnockback = false;

        public bool CurrentlyKnockback { get => this.currentlyKnockback; set => this.currentlyKnockback = value; }

        public void ApplyKnockback(Vector3 direction, float amount)
        {
            Stop();
            if (body.EnsureNotNull(this, nameof(body)))
            {
                //Debug.Log($"knockback called - direction: {direction.normalized}, amount: {amount}");
                //Debug.Log($"velocity BEFORE: {body.linearVelocity}");
                body.AddForce(direction.normalized * amount, ForceMode2D.Impulse);
                //Debug.Log($"velocity AFTER AddForce: {body.linearVelocity}");
            }
        }
        #endregion Knockback

        #region LedgeGrab
        private bool canGrabLedge = true;

        private bool LedgeEdgeStart()
        {
            if (CurrentlyClimbingLedge)
            {
                return false;
            }

            //https://www.youtube.com/watch?v=Kh5n63A-YBw
            return DetectEnvForLedgeGrab() && DetectClearAirForLedgeGrab();
        }

        private bool DetectEnvForLedgeGrab() => ledgeDetect != null && ledgeDetect.IsTouchingLayers(environmentMask);

        private bool DetectClearAirForLedgeGrab() => airDetect != null && airDetect.IsTouchingLayers(environmentMask) == false;

        // This is called by an animation event
        void LedgeEdgeEnd()
        {
            if (body.EnsureNotNull(this, nameof(body)))
            {
                body.transform.position = transform.position + new Vector3(ledgeOffsetEnd.x * Mathf.Sign(transform.right.x), ledgeOffsetEnd.y, 0);
                Unfreeze();
            }
            CurrentlyClimbingLedge = false;
            StartCoroutine(ClearCanGrabLedge());
        }

        private IEnumerator ClearCanGrabLedge()
        {
            yield return new WaitForEndOfFrame();
            while (DetectEnvForLedgeGrab() && DetectClearAirForLedgeGrab())
            {
                yield return null;
            }
            this.canGrabLedge = true;
        }

        #endregion LedgeGrab

        #region Movement
        public void FixedMovement(float desiredVelocity, float climbVelocity, bool jumpFlag, bool jumpHoldFlag, float momentum)
        {
            if (momentum > 0.1f)
            {
                wallStickGraceTimer = wallStickGraceTime;
            }
            else
            {
                wallStickGraceTimer -= Time.fixedDeltaTime;
            }

            wallStick = wallStickGraceTimer > 0f || CurrentlyClimbingLedge;

            if (Static || !body.EnsureNotNull(this, nameof(body)))
            {
                return;
            }

            UpdateContacts(desiredVelocity);

            if (Flying)
            {
                body.linearVelocity = new Vector2(desiredVelocity, climbVelocity);
                return;
            }

            UpdateFalling();

            //if(CurrentlyKnockback)
            //{
            //    Debug.Log($"In knockback - velocity: {body.linearVelocity}, position: {body.position}");
            //}

            // If we're going through a currentlyKnockback, do nothing else
            // If we're climbing a ledge, do nothing else
            if (CurrentlyKnockback || (CurrentlyClimbingLedge && wallStick))
            {
                return;
            }

            if (UpdateLadder(desiredVelocity, climbVelocity, jumpFlag))
            {
                return;
            }

            // Check if we can start grabbing a ledge
            // This must be before the next check
            if (canGrabLedge && LedgeEdgeStart())
            {
                canGrabLedge = false;
                CurrentlyClimbingLedge = true;
                // FIXME: I think this causes popping inside the collider, so commented out for the moment
                //body.transform.position = ledgeDetectionPoint.position + new Vector3(ledgeOffsetStart.x * Mathf.Sign(transform.right.x), ledgeOffsetStart.y, 0);
                body.linearVelocity = Vector3.zero;
                body.gravityScale = 0;
                return;
            }

            desiredVelocity = ApplyFriction(desiredVelocity);

            var velocity = body.linearVelocity;

            if (velocity.sqrMagnitude < 1e-2f)
            {
                velocity = Vector2.zero;
            }

            if (OnWall && !OnGround && wallStick)
            {
                velocity.y = climbVelocity * (settings != null ? settings.wallClimbSpeed : 0);
            }

            if ((OnWall && velocity.x == 0) || OnGround)
            {
                WallJumping = false;
            }

            if (jumpFlag && OnWall && !OnGround)
            {
                if (-wallDirectionX == desiredVelocity)
                {
                    velocity = new Vector2((settings != null ? settings.wallJumpClimb.x : 0) * wallDirectionX, (settings != null ? settings.wallJumpClimb.y : 0));
                    WallJumping = true;
                    jumpFlag = false;
                }
                else if (desiredVelocity == 0)
                {
                    velocity = new Vector2((settings != null ? settings.wallJumpBounce.x : 0) * wallDirectionX, (settings != null ? settings.wallJumpBounce.y : 0));
                    WallJumping = true;
                    jumpFlag = false;
                }
                else
                {
                    velocity = new Vector2((settings != null ? settings.wallJumpLeap.x : 0) * wallDirectionX, (settings != null ? settings.wallJumpLeap.y : 0));
                    WallJumping = true;
                    jumpFlag = false;
                }
            }

            if (OnGround)
            {
                // Reset jump counters once when we settle on the ground
                if (!queuedJump && !groundResetDone)
                {
                    jumpPhase = 0;
                    coyoteCounter = (settings != null ? settings.coyoteTime : 0);
                    isJumping = false;
                    groundResetDone = true;
                }
            }
            else
            {
                groundResetDone = false;
                coyoteCounter -= Time.fixedDeltaTime;
            }

            if (jumpFlag)
            {
                // The jump buffer prevents the player from jumping too soon after jumping once
                // However, if they let go of the button, then mash it again before it hits 0, we don't want to reset the buffer to the full amount
                jumpBufferCounter = jumpBufferCounter > 0 ? jumpBufferCounter : (settings != null ? settings.jumpBufferTime : 0);
            }
            else if (!jumpFlag && jumpBufferCounter > 0)
            {
                jumpBufferCounter -= Time.fixedDeltaTime;
            }

            if (jumpBufferCounter > 0)
            {
                velocity = CalcJumpVelocity(velocity);
            }

            if (OnWall && !jumpHoldFlag && !DetectClearAirForLedgeGrab())
            {
                velocity.x = 0;
            }
            else if (jumpHoldFlag && body.linearVelocity.y > 0)
            {
                body.gravityScale = settings != null ? settings.risingGravityScale : 1;
            }
            else if (body.linearVelocity.y == 0)
            {
                body.gravityScale = DefaultGravityScale();
            }
            else if (OnGround && body.linearVelocity.y < 0)
            {
                body.gravityScale = DefaultGravityScale();
            }
            else if (!OnWall && (!jumpHoldFlag || body.linearVelocity.y < Mathf.Epsilon))
            {
                body.gravityScale = (settings != null ? settings.fallingGravityScale : 1);
            }

            //var acceleration = OnGround ? settings.maxAcceleration : settings.maxAirAcceleration;
            //movementSpeed = Mathf.MoveTowards(movementSpeed, desiredVelocity, acceleration * Time.fixedDeltaTime);

            movementSpeed = desiredVelocity;

            velocity.x = OnGround && !OnWall && !jumpFlag ? CalcContactPerp().x * movementSpeed : movementSpeed;

            body.linearVelocity = velocity;
        }

        private float ApplyFriction(float desiredVelocity) => desiredVelocity * Mathf.Clamp01(1.0f - Friction);

        private Vector2 CalcContactPerp() => -1 * Vector2.Perpendicular(ContactNormal).normalized;

        private float DefaultGravityScale() => (settings != null && settings.fly) ? 0 : (settings != null ? settings.defaultGravityScale : 0);

        private void UpdateContacts(float desiredVelocity)
        {
            Friction = 0;

            if(Flying)
            {
                ContactNormal = Vector2.zero;
                OnGround = true;
                OnWall = false;
                return;
            }

            Vector2 hitDirection = new Vector2(desiredVelocity, 0).normalized;
            if (hitDirection == Vector2.zero)
            {
                hitDirection = Vector2.down;
            }

            if (!bodyCollider.EnsureNotNull(this, nameof(bodyCollider)))
            {
                return;
            }

            var bounds = bodyCollider.bounds;
            var origin = (Vector2)bounds.center;
            var contactFilter = new ContactFilter2D
            {
                useLayerMask = true,
                layerMask = environmentMask,
                useTriggers = false
            };

            var hits = physicsScene.CapsuleCast(
                origin: origin,
                size: (Vector2)bounds.size + new Vector2(0.1f, 0.1f),
                capsuleDirection: bodyCollider.direction,
                angle: 0f,
                direction: hitDirection,
                contactFilter: contactFilter,
                results: this.hitBuffer,
                distance: 0.1f
             );

            Vector2 groundNormal = Vector2.zero;
            Vector2 wallNormal = Vector2.zero;

            for (int i = 0; i < hits; i++)
            {
                var hit = hitBuffer[i];
                if (hit.collider != null)
                {
                    if (hit.normal.y >= 0.5f)
                    {
                        groundNormal += hit.normal;
                    }
                    else if (Mathf.Abs(hit.normal.x) >= 0.75f)
                    {
                        wallNormal += hit.normal;
                    }

                    if (hit.rigidbody != null && hit.rigidbody.sharedMaterial != null)
                    {
                        Friction = Mathf.Max(Friction, hit.rigidbody.sharedMaterial.friction);
                    }
                }
            }

            float groundRaySpacing = bounds.extents.x * 0.75f;
            float groundRayDistance = bounds.extents.y + 0.1f;

            for (int ray = -1; ray <= 1; ray++)
            {
                var groundHits = physicsScene.Raycast(
                    origin: origin + new Vector2(ray * groundRaySpacing, 0),
                    direction: Vector2.down,
                    distance: groundRayDistance,
                    contactFilter: contactFilter,
                    results: this.hitBuffer
                );

                for (int i = 0; i < groundHits; i++)
                {
                    var hit = hitBuffer[i];
                    if (hit.collider != null && hit.distance > 0f && hit.normal.y >= 0.5f)
                    {
                        groundNormal += hit.normal;
                    }
                }
            }

            bool touchingGround = groundNormal != Vector2.zero;
            ContactNormal = touchingGround ? groundNormal.normalized : wallNormal.normalized;
            // If we fly, we're always touching the ground for simplicities sake
            OnGround = settings != null && settings.fly || touchingGround;
            // If we fly, we're never wall climbing for simplicities sake
            OnWall = wallStick && !touchingGround && ((settings == null || !settings.fly) && Mathf.Abs(ContactNormal.x) >= 0.75f);
            wallDirectionX = OnWall ? Mathf.Sign(ContactNormal.x) : 0f;
        }
        #endregion Movement

        #region Ladder
        private bool UpdateLadder(float desiredVelocity, float climbVelocity, bool jumpFlag)
        {
            bool onLadder = bodyCollider != null && bodyCollider.IsTouchingLayers(ladderMask);

            if (climbingLadder)
            {
                if (!onLadder || (OnGround && climbVelocity < 0f) || jumpFlag)
                {
                    StopClimbingLadder();
                    return false;
                }

                body!.gravityScale = 0;
                body.linearVelocity = new Vector2(desiredVelocity, climbVelocity * (settings != null ? settings.wallClimbSpeed : 0));
                return true;
            }

            if (onLadder && jumpFlag)
            {
                climbingLadder = true;
                body!.gravityScale = 0;
                body.linearVelocity = Vector2.zero;
                return true;
            }

            return false;
        }

        public void StopClimbingLadder()
        {
            if (!climbingLadder)
            {
                return;
            }

            climbingLadder = false;
            coyoteCounter = settings != null ? settings.coyoteTime : 0;
            if (body != null)
            {
                body.gravityScale = DefaultGravityScale();
            }
        }
        #endregion Ladder

        #region Falling
        private void UpdateFalling()
        {
            if (!OnGround && !OnWall) // Then we're falling
            {
                if (fallingTime == 0)
                {
                    fallingTime = Time.time;
                    fallingStartY = transform.position.y;
                }
            }
            else if (fallingTime > 0)
            {
                LastFallTime = Time.time - fallingTime;
                fallingTime = 0;

                //Debug.Log($"Fall {fallingStartY} {transform.position.y} {fallingStartY - transform.position.y}");

                if (fallingStartY - transform.position.y >= (settings != null ? settings.fallDeathHeight : 27f))
                {
                    Debug.Log("SPLAT");
                    Stop();
                    fallDeathEvent.Invoke();
                }
            }
        }
        #endregion Falling

        #region Jump
        // Self-consistent projectile model for jump steering hints (e.g. gap-jumping).
        // Uses defaultGravityScale so apex height resolves to jumpHeight; an estimate,
        // not an exact landing predictor.
        private float JumpGravity => Mathf.Abs(Physics2D.gravity.y) * Mathf.Max(settings != null ? settings.defaultGravityScale : 1f, 0.01f);
        private float JumpLaunchSpeed => Mathf.Sqrt(2f * JumpGravity * (settings != null ? settings.jumpHeight : 0f));

        // Peak height of a jump above the launch point.
        public float JumpApexHeight => settings != null ? settings.jumpHeight : 0f;

        // Max horizontal distance over level ground at the given speed. Used to bound a
        // landing search; CanReach does the height-aware test.
        public float EstimatedJumpDistance(float horizontalSpeed)
        {
            if (settings == null || horizontalSpeed <= 0f)
            {
                return 0f;
            }

            return horizontalSpeed * (2f * JumpLaunchSpeed / JumpGravity);
        }

        // Can a jump from here clear a landing at relative offset (dx forward, dy up)?
        // dy may be negative (lower) or positive (higher). Tests the jump arc at dx.
        public bool CanReach(float dx, float dy, float horizontalSpeed)
        {
            if (settings == null || horizontalSpeed <= 0f || dx <= 0f)
            {
                return false;
            }

            float t = dx / horizontalSpeed;
            float yArc = (JumpLaunchSpeed * t) - (0.5f * JumpGravity * t * t);
            return yArc >= dy;
        }

        private Vector2 CalcJumpVelocity(Vector2 currentVelocity)
        {
            if ((coyoteCounter > 0 || (jumpPhase < (settings != null ? settings.maxAirJumps : 0) && isJumping)) && !queuedJump)
            {
                jumpAnticipationTimer = jumpAnticipationTime;
                queuedJump = true;
                return currentVelocity; // wait a few frames before jumping
            }

            if (!queuedJump)
            {
                return currentVelocity;
            }

            if (jumpAnticipationTimer > 0f)
            {
                jumpAnticipationTimer -= Time.fixedDeltaTime;
                if (jumpAnticipationTimer > 0f)
                {
                    return currentVelocity; // still anticipating
                }
            }

            queuedJump = false;
            if (isJumping)
            {
                jumpPhase += 1;
            }

            jumpBufferCounter = 0;
            coyoteCounter = 0;
            var jumpSpeed = Mathf.Sqrt(-2f * Physics2D.gravity.y * (settings != null ? settings.jumpHeight : 0));
            isJumping = true;

            if (currentVelocity.y > 0f)
            {
                jumpSpeed = Mathf.Max(jumpSpeed - currentVelocity.y, 0f);
            }
            else if (currentVelocity.y < 0f)
            {
                jumpSpeed += Mathf.Abs(body != null ? body.linearVelocity.y : 0);
            }
            currentVelocity.y += jumpSpeed;
            jumpAnticipationTimer = 0f;

            return currentVelocity;

        }

        #endregion Jump
    }
}