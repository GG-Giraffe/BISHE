using UnityEngine;
using UnityEngine.EventSystems;

namespace DealGame
{
    public class BuffTermHover : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
    {
        DealApp app;
        BuffDefinition buff;

        public void Bind(DealApp owner, BuffDefinition definition)
        {
            app = owner;
            buff = definition;
        }

        public void OnPointerEnter(PointerEventData eventData)
        {
            if (app != null)
                app.ShowBuffTip(buff, (RectTransform)transform);
        }

        public void OnPointerExit(PointerEventData eventData)
        {
            if (app != null)
                app.HideBuffTip();
        }
    }
}
