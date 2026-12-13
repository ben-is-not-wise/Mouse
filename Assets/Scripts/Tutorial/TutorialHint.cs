#nullable enable
using UnityEngine;
using UnityEngine.InputSystem;

namespace HackedDesign
{
    // A one-line tutorial prompt, separate from dialog. Text can hold action tokens such as {Ping} or
    // {Secondary}; HintManager swaps each one for the action's current binding (rebinds and gamepad
    // included). The hint closes when Action is performed, or after the timeout if one is set.
    [CreateAssetMenu(fileName = "TutorialHint", menuName = "Mouse/Tutorial Hint")]
    public class TutorialHint : ScriptableObject
    {
        [SerializeField, Tooltip("Saved in GameData once seen, so keep it stable. Falls back to the asset name if empty.")]
        private string id = "";
        [SerializeField, TextArea, Tooltip("e.g. 'Press {Ping} to activate PING'. Tokens are action names from the input actions asset.")]
        private string text = "";
        [SerializeField, Tooltip("Performing this action closes the hint.")]
        private InputActionReference? action;
        [SerializeField, Tooltip("Seconds before the hint closes on its own. 0 waits for the action.")]
        private float timeout = 0f;
        [SerializeField, Tooltip("Disable every other action in the same action map while the hint is up.")]
        private bool blockOtherInput = false;

        public string Id => string.IsNullOrWhiteSpace(id) ? name : id;
        public string Text => text;
        public InputActionReference? Action => action;
        public float Timeout => timeout;
        public bool BlockOtherInput => blockOtherInput;
    }
}
