#nullable enable
using System;
using UnityEngine;

namespace HackedDesign
{
    // The way out sits at the level's start point. Mouse presses E (interact) to leave,
    // so spawning inside it doesn't end the level straight away.
    // The exit only reports that it was used; the current state decides what that means.
    [RequireComponent(typeof(Interactable))]
    public class LevelExit : MonoBehaviour
    {
        [SerializeField] private Interactable? interactable;
        [SerializeField] private string exitLabel = "Exit";
        [SerializeField] private string bailLabel = "Bail out? (E again)";

        public static event Action<LevelExit>? Reached;

        void Awake()
        {
            this.AutoBind(ref interactable);
            interactable?.interactAction.AddListener(OnInteract);
            ResetLabel();
        }

        void OnDestroy() => interactable?.interactAction.RemoveListener(OnInteract);

        private void OnInteract() => Reached?.Invoke(this);

        public void ShowBailPrompt()
        {
            if (interactable != null) interactable.Label = bailLabel;
        }

        public void ResetLabel()
        {
            if (interactable != null) interactable.Label = exitLabel;
        }
    }
}
