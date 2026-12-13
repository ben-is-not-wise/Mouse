using UnityEngine;
using System.Collections;
using System.Diagnostics.CodeAnalysis;

namespace HackedDesign
{
    [RequireComponent(typeof(Interactable))]
    [RequireComponent(typeof(Animator))]
    public class Door : MonoBehaviour, ILockable
    {
        [field: SerializeField, NotNull] private Animator animator;
        [field: SerializeField, NotNull] private Interactable interactable;
        [Tooltip("Mirror the whole door left/right before opening so it swings away from the player. The animation is authored for a player on the left.")]
        [SerializeField] private bool openAwayFromPlayer = false;

        private float timerStart = 0;

        void Awake()
        {
            this.AutoBind(ref animator);
            this.AutoBind(ref interactable);
            interactable.interactAction.AddListener(Trigger);
        }

        private float lockedUntil = 0f;

        public bool IsOpen { get; private set; } = false;

        public bool IsLocked => Time.time < this.lockedUntil;

        public bool Lock(float duration)
        {
            if (IsOpen)
            {
                Close();
            }
            this.lockedUntil = Mathf.Max(this.lockedUntil, Time.time + duration);
            return true;
        }

        public void Trigger()
        {
            if (IsLocked)
            {
                return;
            }
            if (!IsOpen)
            {
                Open();
            }
            else
            {
                Close();
            }
        }

        private void Open()
        {
            IsOpen = true;
            FaceAwayFromPlayer();
            if(animator != null)
            {
                animator.SetTrigger("open");
            }
            this.timerStart = Time.time;
            StartCoroutine(AutoClose());
        }

        private void FaceAwayFromPlayer()
        {
            if (!openAwayFromPlayer || Game.Instance == null || Game.Instance.Player == null)
            {
                return;
            }
            bool playerOnRight = Game.Instance.Player.transform.position.x > transform.position.x;
            var scale = transform.localScale;
            scale.x = Mathf.Abs(scale.x) * (playerOnRight ? -1f : 1f);
            transform.localScale = scale;
        }

        private void Close()
        {
            IsOpen = false;
            if (animator != null)
            {
                animator.SetTrigger("close");
            }
        }

        private IEnumerator AutoClose()
        {
            //yield return new WaitForSeconds(6);
            while (Time.time < (this.timerStart + 2))
            {
                yield return null;
            }

            Close();
        }

        void OnCollisionStay(Collision collision) => this.timerStart = Time.time;
    }
}