#nullable enable
using UnityEngine;
using UnityEngine.Events;

namespace HackedDesign
{
    [RequireComponent(typeof(CharController))]
    public class NpcController : MonoBehaviour
    {
        [Header("Game Objects")]
        [SerializeField] private CharController? character = null;
        [Header("Settings")]
        [SerializeField] private string displayName = "";
        [SerializeField] private NpcPose pose = NpcPose.Idle;
        [SerializeField] private string dialogName = "";
        [SerializeField] private bool facePlayer = true;
        [SerializeField] private float facePlayerRange = 4f;
        [Header("Actions")]
        [SerializeField] private UnityEvent dialogOverActions = new();

        public string DisplayName => this.displayName;
        public CharController? Character => this.character;

        void Awake()
        {
            this.AutoBind(ref this.character);
        }

        void Start()
        {
            if (this.character == null)
            {
                return;
            }

            this.character.Reset();
            this.character.SetMovement(0f, 0f);
            this.ApplyPose();
        }

        void Update()
        {
            if (this.character != null)
            {
                this.character.OperatingSystem.UpdateBehaviour();
            }
        }

        void FixedUpdate()
        {
            if (this.character == null)
            {
                return;
            }

            this.UpdateFacing();
            this.character.Physics();
        }

        void LateUpdate()
        {
            if (this.character != null)
            {
                this.character.Animate();
            }
        }

        public void Talk()
        {
            if (string.IsNullOrEmpty(this.dialogName))
            {
                Debug.Log($"{this.displayName} has no dialog set", this);
                return;
            }

            if (Game.Instance == null || Game.Instance.DialogManager == null)
            {
                return;
            }

            Game.Instance.DialogManager.ShowDialog(this.dialogName, () => this.dialogOverActions.Invoke());
        }

        public void SetPose(NpcPose newPose)
        {
            this.pose = newPose;
            this.ApplyPose();
        }

        private void ApplyPose()
        {
            if (this.character == null)
            {
                return;
            }

            switch (this.pose)
            {
                case NpcPose.Sitting:
                    this.character.SetStateSitting();
                    break;
                case NpcPose.Sleeping:
                    this.character.SetStateSleeping();
                    break;
                default:
                    this.character.SetStateIdle();
                    break;
            }
        }

        private void UpdateFacing()
        {
            if (this.character == null || !this.facePlayer || this.pose != NpcPose.Idle)
            {
                return;
            }

            if (Game.Instance == null || Game.Instance.Player == null)
            {
                return;
            }

            var offset = Game.Instance.Player.transform.position.x - this.transform.position.x;
            if (Mathf.Abs(offset) <= this.facePlayerRange)
            {
                this.character.UpdateSpriteDirection(0f, Mathf.Sign(offset));
            }
        }
    }

    public enum NpcPose
    {
        Idle,
        Sitting,
        Sleeping
    }
}
