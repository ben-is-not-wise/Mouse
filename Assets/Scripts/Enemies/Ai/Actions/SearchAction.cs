#nullable enable
using UnityEngine;

namespace HackedDesign
{
    /// <summary>
    /// Katana Zero-style search after losing sight of Mouse: run to the last known position,
    /// keep going a little in the direction Mouse was last heading, then sweep back and forth
    /// before giving up. Scores above Investigate (noise/bodies) and below Attack.
    /// Hiding behind cover breaks line of sight, which hands control from Attack to this.
    /// </summary>
    public class SearchAction : IUtilityAction
    {
        private const float ArrivalRange = 1f;
        private const float OvershootDistance = 3f;
        private const float SweepDistance = 4f;
        private const float SweepPause = 0.6f;
        private const float SearchTime = 6f;
        private const float Score_ = 0.7f;

        private readonly AiSteering steering = new AiSteering();

        private enum Phase { Approach, Overshoot, Sweep }

        private Phase phase;
        private Vector3 origin;
        private Vector3 target;
        private int heading;
        private int sweepDirection;
        private float pauseUntil;
        private float searchUntil;
        private bool gaveUp;
        private Vector3 searchedPosition;

        public float Score(IAi ai, AiContext ctx)
        {
            if (ctx.canSeePlayer || !ctx.hasSeenPlayer)
            {
                // Seeing Mouse again (or forgetting about them) resets the search for next time.
                gaveUp = false;
                return 0f;
            }

            // A fresh sighting/alert somewhere new restarts a search we'd given up on.
            if (gaveUp && (ctx.lastKnownPlayerPosition - searchedPosition).sqrMagnitude > ArrivalRange * ArrivalRange)
            {
                gaveUp = false;
            }

            return gaveUp ? 0f : Score_;
        }

        public void Begin(IAi ai)
        {
            ai.Character.ExecuteCommand(new WalkCommand(false));
            ai.Character.ExecuteCommand(new AimCommand(false));
            ai.Icon.Searching();
            phase = Phase.Approach;
            heading = 0;
            searchUntil = float.PositiveInfinity;
        }

        public void End(IAi ai) => ai.Icon.Hide();

        public void Perform(IAi ai, AiContext ctx)
        {
            if (ctx.playerIsDead)
            {
                return;
            }

            if (phase == Phase.Approach && heading == 0)
            {
                // Remember which way Mouse was heading relative to us when we lost them.
                heading = ctx.lastKnownPlayerPosition.x < ctx.position.x ? -1 : 1;
            }

            if (ctx.settings.Stationary)
            {
                LookAround(ai, ctx);
                return;
            }

            switch (phase)
            {
                case Phase.Approach:
                    target = ctx.lastKnownPlayerPosition;
                    if (Arrived(ctx) || Blocked(ctx))
                    {
                        origin = ctx.position;
                        target = origin + Vector3.right * heading * OvershootDistance;
                        searchedPosition = ctx.lastKnownPlayerPosition;
                        searchUntil = Time.time + SearchTime;
                        phase = Phase.Overshoot;
                    }
                    break;

                case Phase.Overshoot:
                    if (Arrived(ctx) || Blocked(ctx))
                    {
                        StartSweep(ctx, -heading);
                    }
                    break;

                case Phase.Sweep:
                    if (Time.time < pauseUntil)
                    {
                        ai.Character.ExecuteCommand(new MoveCommand(0, Climb(ctx)));
                        return;
                    }
                    if (Arrived(ctx) || Blocked(ctx))
                    {
                        StartSweep(ctx, -sweepDirection);
                    }
                    break;
            }

            if (Time.time >= searchUntil)
            {
                gaveUp = true;
                ai.Character.ExecuteCommand(new MoveCommand(0, Climb(ctx)));
                return;
            }

            steering.MoveToward(ai, ctx, target, ctx.settings.CanJumpGaps);
        }

        private void StartSweep(AiContext ctx, int direction)
        {
            sweepDirection = direction;
            target = origin + Vector3.right * direction * SweepDistance;
            pauseUntil = Time.time + SweepPause;
            phase = Phase.Sweep;
        }

        private bool Arrived(AiContext ctx) => Mathf.Abs(target.x - ctx.position.x) <= ArrivalRange;

        // A ledge we can't jump ends this leg. Walls are left to steering (it jumps them and
        // gives up when stuck); the overall SearchTime stops us pacing at a wall forever.
        // Only counts when we're already facing the target (steering turns us first).
        private bool Blocked(AiContext ctx)
        {
            int toTarget = target.x < ctx.position.x ? -1 : 1;
            return toTarget == ctx.facing && !ctx.flying && ctx.dropInFront && !ctx.settings.CanJumpGaps;
        }

        private static float Climb(AiContext ctx) => ctx.flying ? AiSteering.HoverClimb(ctx) : 0f;

        private void LookAround(IAi ai, AiContext ctx)
        {
            if (searchUntil == float.PositiveInfinity)
            {
                searchedPosition = ctx.lastKnownPlayerPosition;
                searchUntil = Time.time + SearchTime;
                pauseUntil = Time.time;
                sweepDirection = heading;
            }

            if (Time.time >= pauseUntil)
            {
                ai.Character.ExecuteCommand(new FacingCommand(0, sweepDirection));
                sweepDirection = -sweepDirection;
                pauseUntil = Time.time + SweepPause * 2f;
            }

            if (Time.time >= searchUntil)
            {
                gaveUp = true;
            }
        }
    }
}
