using UnityEngine;

namespace HackedDesign
{
    public class Act0RoofBehaviour : PhasedCutsceneBehaviour
    {
        [Header("Ping tutorial (end of Phase 1)")]
        [SerializeField, Tooltip("Hint shown while waiting for the player to press Ping, e.g. 'Press {Ping} to activate PING'.")]
        private TutorialHint pingHint;
        [SerializeField, Tooltip("Seconds to let the Ping wave play before Phase 2 starts.")]
        private float pingHoldTime = 1.0f;

        [Header("Interior switch (between Phase 3 and Phase 4)")]
        [SerializeField, Tooltip("Building to flip from exterior to interior, e.g. 'Building1 Base'.")]
        private Building interiorBuilding;
        [SerializeField, Tooltip("Where the player is teleported when the interior shows, e.g. Interior/Spawn_1.")]
        private Transform interiorSpawn;

        [Header("Hack tutorial (end of Phase 2)")]
        [SerializeField, Tooltip("Shown while waiting for the player to fire the active hack, e.g. a 'Press [Hack]' label.")]
        private GameObject hackPrompt;
        [SerializeField, Tooltip("Fixed target for the scripted aim line. Must be within the hack's range.")]
        private Interactable hackTarget;
        [SerializeField, Tooltip("Where the scripted aim line and packet land (e.g. the target's chest). Falls back to hackTarget's pivot if empty.")]
        private Transform hackAimPoint;
        [SerializeField, Tooltip("Seconds to let the hack land and play out before fading to Phase 3.")]
        private float hackHoldTime = 1.0f;

        private bool waitingForHack;
        private float hackAdvanceTimer = -1f;

        private bool waitingForPing;
        private float pingAdvanceTimer = -1f;

        private void Update()
        {
            if (waitingForPing && game != null && game.Player.TryTutorialPing())
            {
                waitingForPing = false;
                if (game.HintManager != null && game.HintManager.Current == pingHint) game.HintManager.Hide();
                pingAdvanceTimer = pingHoldTime;
            }

            if (pingAdvanceTimer >= 0f)
            {
                pingAdvanceTimer -= Time.deltaTime;
                if (pingAdvanceTimer < 0f)
                {
                    GoToPhase(1);
                }
            }

            if (waitingForHack && game != null && game.Player.TryTutorialHack(hackTarget, hackAimPoint))
            {
                waitingForHack = false;
                if (hackPrompt != null) hackPrompt.SetActive(false);
                hackAdvanceTimer = hackHoldTime;
            }

            if (hackAdvanceTimer >= 0f)
            {
                hackAdvanceTimer -= Time.deltaTime;
                if (hackAdvanceTimer < 0f)
                {
                    GoToPhase(2);
                }
            }
        }

        public override void Stop(IGame game)
        {
            game.DialogManager.HideDialog();
            waitingForPing = false;
            pingAdvanceTimer = -1f;
            if (game.HintManager != null && game.HintManager.Current == pingHint) game.HintManager.Hide();
            waitingForHack = false;
            hackAdvanceTimer = -1f;
            if (hackPrompt != null) hackPrompt.SetActive(false);
            base.Stop(game);
        }

        protected override void OnPhaseDialogOver(int index)
        {
            // End of Phase 1 (index 0): restricted tutorial, only Ping is accepted.
            if (index == 0)
            {
                waitingForPing = true;
                // Forced: the cutscene gates on Ping, so the prompt must show even on a replay.
                if (game.HintManager != null) game.HintManager.Show(pingHint, force: true);
                return;
            }

            // Phase 3 (index 2) is preceded by a fade-to-black.
            // End of Phase 2 (index 1): restricted tutorial, fire the active hack (Breaker) down a
            // scripted aim line at hackTarget, then go to Phase 3.
            if (index == 1)
            {
                waitingForHack = true;
                if (hackPrompt != null) hackPrompt.SetActive(true);
                return;
            }

            // End of Phase 3 (index 2): static fade, then show the building interior, move the player inside, start Phase 4.
            if (index == 2)
            {
                game.UI.FullScreenFX.FadeToBlack(new UnityEngine.Events.UnityAction(() =>
                {
                    SwitchToInterior();
                    GoToPhase(3);
                }));
                return;
            }

            base.OnPhaseDialogOver(index);
        }

        protected override void OnCutsceneComplete()
        {
            Stop(game);
            game.Player.Reset();
            game.SetStateAct0LoadTutorialLevel();
        }

        // Also usable from a phase's onEnter UnityEvent.
        public void SwitchToInterior()
        {
            if (interiorBuilding != null)
            {
                interiorBuilding.SetInternal();
            }

            if (interiorSpawn != null)
            {
                game.Player.Teleport(interiorSpawn.position);
            }
        }

        // Wire these into each phase's onEnter UnityEvent in the Inspector.

        public void FaceUp() => game.Player.Character.ExecuteCommand(new FacingCommand(0, 1f));

        public void FaceDown() => game.Player.Character.ExecuteCommand(new FacingCommand(0, -1f));

        public void SetSitting()
        {
            game.Player.Character.SetStateSitting();
            game.Player.Character.Animate();
        }

        public void SetIdle()
        {
            game.Player.Character.SetStateIdle();
            game.Player.Character.Animate();
        }

        public void Animate() => game.Player.Character.Animate();
    }
}
