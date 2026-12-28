using UnityEngine;
using UnityEngine.EventSystems;

namespace DealGame
{
    public class ExploreMaterialClick : MonoBehaviour, IPointerClickHandler
    {
        public ExploreScreen host;
        public MaterialPiece piece;

        public void OnPointerClick(PointerEventData eventData)
        {
            if (host == null || piece == null)
                return;
            host.PlaceHeldMaterial(piece);
        }
    }

    public class ExploreStagedClick : MonoBehaviour, IPointerClickHandler
    {
        public ExploreScreen host;
        public string point;
        public MaterialPiece piece;

        public void OnPointerClick(PointerEventData eventData)
        {
            if (host != null)
                host.ReturnMaterial(point, piece);
        }
    }
}
