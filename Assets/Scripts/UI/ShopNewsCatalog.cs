using System;
using System.Collections.Generic;
using UnityEngine;

namespace DealGame
{
    /// <summary>
    /// 资讯栏里每一条要显示的内容。编辑器改这份资产，打开资讯时读取。
    /// </summary>
    [CreateAssetMenu(menuName = "文玩交易/资讯目录", fileName = "ShopNewsCatalog")]
    public class ShopNewsCatalog : ScriptableObject
    {
        public const string ResourcePath = "Deal/ShopNewsCatalog";

        [Tooltip("每次打开资讯栏时，从已配置的条目里随机抽出几条。")]
        public int showCount = 4;
        public List<ShopNewsEntry> items = new List<ShopNewsEntry>();

        public static ShopNewsCatalog Load()
        {
            return Resources.Load<ShopNewsCatalog>(ResourcePath);
        }
    }

    [Serializable]
    public class ShopNewsEntry
    {
        public Sprite photo;
        public string title = "标题";
        public Sprite avatar;
        public string user = "用户";
    }
}
