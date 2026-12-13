#nullable enable
using UnityEngine;

namespace HackedDesign
{
    /// <summary>
    /// Stage 3: hold the upload. Implant is loud (+Alarm), then ghosts upload one at a time.
    /// Mouse can walk away mid-upload; each finished ghost waits for her to press E to start the next.
    /// Guards come through base doors on a timer while uploading, and once per finished ghost.
    /// Idle -> Uploading -> Waiting -> Uploading ... -> Done
    /// </summary>
    [RequireComponent(typeof(Interactable))]
    public class ServerObjective : MonoBehaviour
    {
        private enum HoldState { Idle, Uploading, Waiting, Done }

        [SerializeField] private Interactable? interactable;
        [SerializeField] private SpriteRenderer? screen;
        [SerializeField] private Sprite? doneSprite;
        [SerializeField] private SfxDefinition? doneSfx;
        [Tooltip("Played when each ghost finishes. Falls back to Done Sfx.")]
        [SerializeField] private SfxDefinition? ghostSfx;
        [SerializeField] private string doneLabel = "Uploaded";

        [Header("Progress bar (optional)")]
        [Tooltip("World-space bar root, hidden until implanted.")]
        [SerializeField] private GameObject? progressRoot;
        [Tooltip("Left-pivoted sprite scaled 0..1 on X as the ghost uploads.")]
        [SerializeField] private Transform? progressFill;

        [Header("Waiting pulse")]
        [SerializeField] private Color pulseColour = new(1f, 0.3f, 0.8f);
        [SerializeField] private float pulseSpeed = 6f;

        private HoldState state = HoldState.Idle;
        private float progress = 0f;
        private float nextWaveTime = 0f;
        private Color screenColour = Color.white;

        private GameSettings Settings => Game.Instance.GameSettings;

        void Awake()
        {
            this.AutoBind(ref interactable);
            interactable?.interactAction.AddListener(OnInteract);
            if (screen != null) screenColour = screen.color;
            SetBarVisible(false);
        }

        void OnDestroy() => interactable?.interactAction.RemoveListener(OnInteract);

        private void OnInteract()
        {
            switch (state)
            {
                case HoldState.Idle:
                    Implant();
                    break;
                case HoldState.Waiting:
                    StartGhost();
                    break;
            }
        }

        private void Implant()
        {
            var raid = Game.Instance.Raid;
            raid.MaxGhosts = Settings.MaxGhosts;
            raid.AddAlarm(Settings.ImplantAlarm);
            Debug.Log($"Server implanted, alarm +{Settings.ImplantAlarm}", this);
            SetBarVisible(true);
            StartGhost();
        }

        private void StartGhost()
        {
            state = HoldState.Uploading;
            progress = 0f;
            nextWaveTime = Time.time + Settings.HoldGuardInterval;
            if (screen != null) screen.color = screenColour;
        }

        void Update()
        {
            // Only tick while Mouse is in play (not paused, not in the OS screen).
            if (!Game.Instance.CurrentState.PlayerActionAllowed) return;

            switch (state)
            {
                case HoldState.Uploading:
                    TickUpload();
                    break;
                case HoldState.Waiting:
                    if (screen != null)
                    {
                        screen.color = Color.Lerp(screenColour, pulseColour, 0.5f + 0.5f * Mathf.Sin(Time.time * pulseSpeed));
                    }
                    break;
            }

            UpdateLabel();
        }

        private void TickUpload()
        {
            progress += Time.deltaTime / Mathf.Max(0.1f, Settings.GhostUploadSeconds);
            SetFill(progress);

            if (Settings.HoldGuardInterval > 0f && Time.time >= nextWaveTime)
            {
                nextWaveTime = Time.time + Settings.HoldGuardInterval;
                Reinforcements.Call(Game.Instance, Settings.GuardsPerHoldWave, transform.position, "hold timer");
            }

            if (progress >= 1f)
            {
                GhostDone();
            }
        }

        private void GhostDone()
        {
            var raid = Game.Instance.Raid;
            raid.GhostsSaved++;
            raid.ObjectiveDone = true;
            Debug.Log($"Ghost {raid.GhostsSaved}/{raid.MaxGhosts} uploaded", this);
            AudioManager.Instance?.Play(ghostSfx != null ? ghostSfx : doneSfx, transform.position);
            Reinforcements.Call(Game.Instance, Settings.GuardsPerGhost, transform.position, "ghost done");

            if (raid.GhostsSaved >= raid.MaxGhosts)
            {
                Finish();
                return;
            }

            state = HoldState.Waiting;
            SetFill(1f);
        }

        private void Finish()
        {
            state = HoldState.Done;
            SetBarVisible(false);
            if (screen != null)
            {
                screen.color = screenColour;
                if (doneSprite != null) screen.sprite = doneSprite;
            }
            AudioManager.Instance?.Play(doneSfx, transform.position);
        }

        private void UpdateLabel()
        {
            if (interactable == null) return;
            var raid = Game.Instance.Raid;
            interactable.Label = state switch
            {
                HoldState.Idle => "Implant",
                HoldState.Uploading => $"Uploading ghost {raid.GhostsSaved + 1}/{raid.MaxGhosts}  {Mathf.FloorToInt(progress * 100f)}%",
                HoldState.Waiting => $"Next ghost ({raid.GhostsSaved}/{raid.MaxGhosts} saved)",
                _ => doneLabel
            };
        }

        private void SetFill(float t)
        {
            if (progressFill == null) return;
            var s = progressFill.localScale;
            s.x = Mathf.Clamp01(t);
            progressFill.localScale = s;
        }

        private void SetBarVisible(bool visible)
        {
            if (progressRoot != null) progressRoot.SetActive(visible);
            SetFill(0f);
        }
    }
}
