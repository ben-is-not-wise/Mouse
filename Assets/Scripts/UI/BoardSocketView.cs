#nullable enable
using UnityEngine;
using UnityEngine.UI;

namespace HackedDesign.UI
{
    public class BoardSocketView : MonoBehaviour
    {
        [SerializeField] private Image? frame;
        [SerializeField] private Image? icon;
        [SerializeField] private Text? label;
        [SerializeField] private Text? detail;

        public void Show(Item? item, string detailText, Color colour)
        {
            if (this.frame != null)
            {
                this.frame.color = colour;
            }
            if (this.icon != null)
            {
                this.icon.sprite = item != null ? item.icon : null;
                this.icon.enabled = item != null && item.icon != null;
            }
            if (this.label != null)
            {
                this.label.text = item != null ? item.displayName : "EMPTY";
            }
            if (this.detail != null)
            {
                this.detail.text = detailText;
            }
        }
    }
}
