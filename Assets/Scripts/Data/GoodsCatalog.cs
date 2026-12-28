using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace DealGame
{
    /// <summary>
    /// 商品目录。编辑器改这份资产，开局仓库按这里的图片、名称和初始价格放入商品。
    /// </summary>
    [CreateAssetMenu(menuName = "文玩交易/商品目录", fileName = "GoodsCatalog")]
    public class GoodsCatalog : ScriptableObject
    {
        public const string ResourcePath = "Deal/GoodsCatalog";

        public List<GoodsEntry> items = new List<GoodsEntry>();

        public static GoodsCatalog Load()
        {
            return Resources.Load<GoodsCatalog>(ResourcePath);
        }

        public static void Paint(Image image, GoodsItem entry)
        {
            if (image == null || entry == null)
                return;
            if (entry.Image != null)
            {
                image.sprite = entry.Image;
                image.color = Color.white;
                image.preserveAspect = true;
                return;
            }

            image.sprite = null;
            image.color = entry.Color;
            image.preserveAspect = false;
        }
    }

    [Serializable]
    public class GoodsEntry
    {
        public Sprite image;
        public string name = "商品";
        public int initialPrice = 100;
    }
}
