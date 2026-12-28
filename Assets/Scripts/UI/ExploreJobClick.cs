using UnityEngine;
using UnityEngine.EventSystems;

namespace DealGame
{
    public class ExploreJobClick : MonoBehaviour, IPointerClickHandler
    {
        public ExploreScreen host;
        public string job;

        public void OnPointerClick(PointerEventData eventData)
        {
            if (host != null)
                host.SelectJob(job);
        }
    }
}
