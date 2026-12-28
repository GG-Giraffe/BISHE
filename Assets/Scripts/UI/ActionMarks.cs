using UnityEngine;
using UnityEngine.UI;

namespace DealGame
{
    public static class ActionMarks
    {
        public const string FullPath = "Deal/实心闪电";
        public const string EmptyPath = "Deal/空心闪电";

        public static void Apply(Image[] slots, int action, ref Sprite full, ref Sprite empty)
        {
            if (slots == null)
                return;
            if (full == null)
                full = Resources.Load<Sprite>(FullPath);
            if (empty == null)
                empty = Resources.Load<Sprite>(EmptyPath);
            for (int i = 0; i < slots.Length; i++)
            {
                var image = slots[i];
                if (image == null)
                    continue;
                var sprite = i < action ? full : empty;
                if (sprite != null)
                {
                    image.sprite = sprite;
                    image.color = Color.white;
                    image.preserveAspect = true;
                }
            }
        }
    }
}
