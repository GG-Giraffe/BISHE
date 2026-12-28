using UnityEngine;

namespace DealGame
{
    /// <summary>
    /// 主界面美术层的前后顺序。数字越大越靠前。只和同样挂了此组件的兄弟比。
    /// </summary>
    [DisallowMultipleComponent]
    [ExecuteAlways]
    public class ShopLayerOrder : MonoBehaviour
    {
        [Tooltip("数字越大越靠前。只和挂了「界面层级」的兄弟比，状态栏仍在它们前面。")]
        public int order = 0;

        int lastApplied = int.MinValue;

        void OnValidate()
        {
            Apply();
        }

        void OnEnable()
        {
            Apply();
        }

        public void Apply()
        {
            Transform parent = transform.parent;
            if (parent == null)
                return;
            if (lastApplied == order && Application.isPlaying)
                return;

            var layers = new ShopLayerOrder[parent.childCount];
            int count = 0;
            for (int i = 0; i < parent.childCount; i++)
            {
                var layer = parent.GetChild(i).GetComponent<ShopLayerOrder>();
                if (layer != null)
                    layers[count++] = layer;
            }

            if (count == 0)
                return;

            for (int i = 0; i < count - 1; i++)
            {
                int min = i;
                for (int j = i + 1; j < count; j++)
                {
                    if (layers[j].order < layers[min].order)
                        min = j;
                }

                if (min != i)
                {
                    var swap = layers[i];
                    layers[i] = layers[min];
                    layers[min] = swap;
                }
            }

            for (int i = 0; i < count; i++)
            {
                layers[i].transform.SetSiblingIndex(i);
                layers[i].lastApplied = layers[i].order;
            }
        }
    }
}
