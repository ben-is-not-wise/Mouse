#nullable enable
using UnityEngine;

namespace HackedDesign
{
    /// <summary>
    /// A fixed camera that fills awareness while it can see Mouse and raises Spotting when full.
    /// It never attacks. Faces right, or left when facingLeft is set.
    /// Replaces the old EnemyController-based SecurityCamera prefab. Placed by Level at CameraSpawn points.
    /// </summary>
    [RequireComponent(typeof(TrapController))]
    public class SecurityCamera : MonoBehaviour
    {
        [SerializeField] private Transform? lens;
        [SerializeField] private bool facingLeft = false;
        [SerializeField] private float range = 8f;
        [SerializeField, Range(1f, 180f)] private float fieldOfView = 60f;
        [Tooltip("Pointing down from horizontal, in degrees.")]
        [SerializeField] private float tilt = 30f;
        [Tooltip("Seconds of full view to spot Mouse.")]
        [SerializeField] private float detectionTime = 1f;
        [Tooltip("Seconds to drain from full to empty once she is out of view.")]
        [SerializeField] private float decayTime = 2f;
        [SerializeField] private LayerMask lineOfSightMask;
        [SerializeField] private StatusIcon? icon;

        [Header("Debug")]
        [SerializeField, Range(0f, 1f)] private float awareness = 0f;

        private bool detected = false;
        private TrapController trap = null!;

        private bool CanSee => trap.IsActive && !trap.IsBlind;

        private Vector3 Origin => lens != null ? lens.position : transform.position;

        private Vector2 Forward
        {
            get
            {
                var angle = -tilt * Mathf.Deg2Rad;
                var dir = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
                if (facingLeft) dir.x = -dir.x;
                return dir;
            }
        }

        private void Awake()
        {
            if (icon == null) icon = GetComponentInChildren<StatusIcon>();
            trap = GetComponent<TrapController>();
            trap.OnBroken += _ => { detected = false; awareness = 0f; UpdateIcon(); };
        }

        private void Update()
        {
            var game = Game.Instance;
            if (game == null || game.Player == null || !game.CurrentState.Battle) return;

            var player = game.Player;
            var inSight = false;
            if (CanSee && InView(player.Transform.position))
            {
                var hit = player.Character.CanSee(Origin, range, lineOfSightMask);
                inSight = hit.HasValue && hit.Value.transform != null && hit.Value.transform.CompareTag(Tags.Player);
#if UNITY_EDITOR
                // Scene view: green = sees Mouse, red = blocked (line ends at what blocked it), grey = hit nothing.
                if (hit.HasValue && hit.Value.collider != null)
                    Debug.DrawLine(Origin, hit.Value.point, inSight ? Color.green : Color.red);
                else
                    Debug.DrawLine(Origin, player.Transform.position, Color.grey);
                if (!inSight && hit.HasValue && hit.Value.collider != null && Time.frameCount % 60 == 0)
                    Debug.Log($"{name} view blocked by {hit.Value.collider.name} (layer {LayerMask.LayerToName(hit.Value.collider.gameObject.layer)})", hit.Value.collider);
#endif
            }

            awareness = inSight
                ? awareness + Time.deltaTime / Mathf.Max(detectionTime, 0.01f)
                : awareness - Time.deltaTime / Mathf.Max(decayTime, 0.01f);
            awareness = Mathf.Clamp01(awareness);

            if (awareness >= 1f && !detected)
            {
                detected = true;
                Spotting.Raise(this, player.Transform.position);
            }
            else if (awareness <= 0f)
            {
                detected = false;
            }

            UpdateIcon();
        }

        private void UpdateIcon()
        {
            if (icon == null) return;
            if (trap.IsDead) { icon.Hide(); return; }
            icon.Fill = awareness;
            if (detected) icon.Alert();
            else if (awareness > 0f) icon.Searching();
            else icon.Hide();
        }

        private bool InView(Vector3 target)
        {
            var toTarget = (Vector2)(target - Origin);
            return toTarget.sqrMagnitude <= range * range && Vector2.Angle(Forward, toTarget) <= fieldOfView * 0.5f;
        }

        private void OnDrawGizmosSelected()
        {
            Gizmos.color = Color.red;
            var half = fieldOfView * 0.5f;
            var f = Forward;
            Gizmos.DrawRay(Origin, Quaternion.Euler(0, 0, half) * f * range);
            Gizmos.DrawRay(Origin, Quaternion.Euler(0, 0, -half) * f * range);
        }
    }
}
