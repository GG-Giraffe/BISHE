using UnityEngine;
using UnityEngine.UI;

namespace DealGame
{
    public class BattleHudView : MonoBehaviour
    {
        public Text artifactText;
        public Text priceText;
        public RectTransform priceRise;
        public Text priceRiseText;
        public Text customerText;
        public RectTransform intentTerms;
        public RectTransform customerShieldHit;
        public Text customerShieldText;
        public RectTransform interestBlock;
        public Text interestStageText;
        public Text interestNextText;
        public RectTransform interestFill;
        public Text interestRatioText;
        public RectTransform interestMarkup;
        public Text interestMarkupText;
        public RectTransform interestStarRow;
        public RectTransform customerBuffRow;
        public RectTransform patienceHit;
        public Text patienceText;
        public RectTransform shieldHit;
        public Text shieldText;
        public RectTransform pressureHit;
        public Text pressureText;
        public RectTransform playerBuffRow;
        public Button endTurnButton;
        public Text endTurnLabel;
        public Button endDealButton;
        public Button deckButton;
        public Text deckCountText;
        public Button discardButton;
        public Text discardCountText;
        public RectTransform handContent;
        public RectTransform handViewport;
        public ScrollRect handScroll;
        public RectTransform playZone;
        public Image playZoneImage;
        public Text playZoneLabel;
        public RectTransform dragLayer;
    }
}
