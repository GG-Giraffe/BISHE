using UnityEngine;

namespace DealGame
{
    [CreateAssetMenu(menuName = "文玩交易/文玩", fileName = "文玩")]
    public class ArtifactDefinition : ScriptableObject
    {
        public string displayName = "新文玩";
        [TextArea(3, 8)] public string description;
        public int costPrice = 100;
    }
}
