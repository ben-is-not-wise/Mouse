using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace HackedDesign
{
    public class ComputerMessage : MonoBehaviour
    {
        [SerializeField] private Text titleText;
        [SerializeField] private Image icon;

        public DialogLine Line { get; set; }

        public UnityAction<DialogLine> clickEvent;

        public void Click()
        {
            clickEvent.Invoke(Line);
        }

    }
}
