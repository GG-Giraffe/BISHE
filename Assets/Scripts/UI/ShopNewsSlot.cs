using UnityEngine;
using UnityEngine.UI;

namespace DealGame
{
    public class ShopNewsSlot : MonoBehaviour
    {
        public enum Kind
        {
            Photo,
            Avatar
        }

        public Kind kind;
        public Image image;

        void Awake()
        {
            if (image == null)
                image = GetComponent<Image>();
        }
    }
}
