#nullable enable
using UnityEngine;

namespace HackedDesign.UI
{
    // Tutorial hint prompt, docked bottom centre. Lives on its own GameObject under In Game Canvas
    // like the other presenters and is registered on UIManager; HintManager calls Show/Hide on it.
    // Put ChromaticSplit on the label (and frame) for the pink/blue edges; they glitch on enable.
    public class HintPresenter : AbstractPresenter
    {
        [SerializeField] private UnityEngine.UI.Text? label;

        public string Text
        {
            get => label != null ? label.text : "";
            set {
                if (label != null) 
                { 
                    label.text = value; 
                }
            }
        }

        public void Show(string text)
        {
            Text = text;
            Show();
        }
    }
}
