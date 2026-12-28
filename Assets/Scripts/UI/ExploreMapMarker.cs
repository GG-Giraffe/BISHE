using UnityEngine;
using UnityEngine.EventSystems;

namespace DealGame
{
    public class ExploreMapMarker : MonoBehaviour, IPointerClickHandler
    {
        public string title = "1";
        [TextArea(2, 5)]
        public string summary = "地点介绍占位，后面再改。";
        public string[] jobs = { "★★★    5:30", "★★      2:30", "★        1:00" };
        public bool scavenge;
        public bool commission;
        public bool hall;
        public string materialName;
        public string craftName;
        public bool shop;
        public int shopGrade;
        public bool home;
        public ExploreScreen host;

        public void OnPointerClick(PointerEventData eventData)
        {
            if (host == null)
                host = FindObjectOfType<ExploreScreen>();
            if (host != null)
                host.OpenSpot(this);
        }
    }
}
