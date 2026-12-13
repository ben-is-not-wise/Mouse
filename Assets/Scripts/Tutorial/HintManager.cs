#nullable enable
using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using HackedDesign.UI;
using UnityEngine;
using UnityEngine.InputSystem;

namespace HackedDesign
{
    // Shows one TutorialHint at a time in the bottom-centre prompt and closes it when the hint's
    // action is performed (or it times out). Seen hint ids are saved in GameData, so each hint
    // shows once per save unless Show is forced.
    public class HintManager : MonoBehaviour
    {
        private static readonly Regex TokenRegex = new Regex(@"\{([^{}]+)\}");

        [SerializeField, Tooltip("Used for the current control scheme so tokens show keyboard or gamepad glyphs.")]
        private PlayerInput? playerInput;
        [SerializeField, Tooltip("Wrapped around each resolved binding, {0} is the binding.")]
        private string bindingFormat = "[{0}]";

        private readonly List<InputAction> blockedActions = new();
        private InputAction? watchedAction;
        private float timeoutAt = -1f;

        private HintPresenter? Presenter => Game.Instance.UI.Hint;

        public TutorialHint? Current { get; private set; }
        public bool IsShowing => Current != null;

        // Fired when a hint closes; the bool is true if the player performed the action.
        public event Action<TutorialHint, bool>? HintClosed;

        private void OnEnable()
        {
            if (playerInput != null) playerInput.onControlsChanged += OnControlsChanged;
        }

        private void OnDisable()
        {
            if (playerInput != null) playerInput.onControlsChanged -= OnControlsChanged;
            Hide();
        }

        private void Update()
        {
            if (Current != null && timeoutAt >= 0f && Time.unscaledTime >= timeoutAt)
            {
                Close(false);
            }
        }

        public bool HasSeen(TutorialHint hint) => Game.Instance.GameData.HasSeenHint(hint.Id);

        // Returns false if the hint was already seen on this save (and force is off).
        public bool Show(TutorialHint? hint, bool force = false)
        {
            if (hint == null || (!force && HasSeen(hint)))
            {
                return false;
            }

            Hide();
            Current = hint;

            // Show first: AbstractPresenter.Show re-enables the UI actions asset, which would undo blocking.
            Presenter?.Show(Resolve(hint));

            watchedAction = hint.Action != null ? hint.Action.action : null;
            if (watchedAction != null)
            {
                watchedAction.performed += OnActionPerformed;
                if (hint.BlockOtherInput) BlockOthers(watchedAction);
            }

            timeoutAt = hint.Timeout > 0f ? Time.unscaledTime + hint.Timeout : -1f;
            return true;
        }

        // Closes the current hint without marking it seen.
        public void Hide()
        {
            if (Current == null) return;
            var hint = Current;
            Cleanup();
            HintClosed?.Invoke(hint, false);
        }

        public string Resolve(TutorialHint hint)
        {
            var asset = hint.Action != null ? hint.Action.action?.actionMap?.asset : null;
            var group = playerInput != null ? playerInput.currentControlScheme : null;

            return TokenRegex.Replace(hint.Text, match =>
            {
                var actionName = match.Groups[1].Value;
                var action = asset != null ? asset.FindAction(actionName) : null;
                if (action == null)
                {
                    Debug.LogWarning($"TutorialHint '{hint.Id}': no input action named '{actionName}'", hint);
                    return match.Value;
                }

                var display = string.IsNullOrEmpty(group)
                    ? action.GetBindingDisplayString()
                    : action.GetBindingDisplayString(InputBinding.MaskByGroup(group));
                if (string.IsNullOrEmpty(display)) display = action.GetBindingDisplayString();
                return string.Format(bindingFormat, display);
            });
        }

        private void OnActionPerformed(InputAction.CallbackContext ctx) => Close(true);

        private void Close(bool performed)
        {
            if (Current == null) return;
            var hint = Current;
            Game.Instance.GameData.MarkHintSeen(hint.Id);
            Cleanup();
            HintClosed?.Invoke(hint, performed);
        }

        private void Cleanup()
        {
            if (watchedAction != null) watchedAction.performed -= OnActionPerformed;
            watchedAction = null;
            RestoreBlocked();
            timeoutAt = -1f;
            Current = null;
            Presenter?.Hide();
        }

        private void BlockOthers(InputAction keep)
        {
            var map = keep.actionMap;
            if (map == null) return;
            foreach (var action in map.actions)
            {
                if (action != keep && action.enabled)
                {
                    action.Disable();
                    blockedActions.Add(action);
                }
            }
        }

        private void RestoreBlocked()
        {
            foreach (var action in blockedActions) action.Enable();
            blockedActions.Clear();
        }

        private void OnControlsChanged(PlayerInput _)
        {
            var presenter = Presenter;
            if (Current != null && presenter != null) presenter.Text = Resolve(Current);
        }
    }
}
