using UnityEngine;
using UnityEngine.EventSystems;

namespace DealGame
{
    public class NoteHover : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
    {
        DealApp app;
        string title;
        string body;

        public void Bind(DealApp owner, string noteTitle, string noteBody)
        {
            app = owner;
            title = noteTitle;
            body = noteBody;
        }

        public void OnPointerEnter(PointerEventData eventData)
        {
            if (app != null)
                app.ShowNote(title, body, (RectTransform)transform);
        }

        public void OnPointerExit(PointerEventData eventData)
        {
            if (app != null)
                app.HideBuffTip();
        }
    }
}
