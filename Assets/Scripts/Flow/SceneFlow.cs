using UnityEngine;
using UnityEngine.SceneManagement;

namespace DealGame
{
    /// <summary>
    /// 按场景名切换。店铺、交易、教学和探索都从这里走。
    /// </summary>
    public class SceneFlow : MonoBehaviour
    {
        public const string ShopSceneName = "Shop";
        public const string BusinessSceneName = "SampleScene";
        public const string TutorialSceneName = "Tutorial";
        public const string ExploreSceneName = "Explore";
        public const string CommissionSceneName = "Commission";

        [Tooltip("开始经营时进入的场景。")]
        public string businessScene = BusinessSceneName;

        [Tooltip("教学关卡场景。")]
        public string tutorialScene = TutorialSceneName;

        [Tooltip("店铺场景。")]
        public string shopScene = ShopSceneName;

        [Tooltip("探索场景。")]
        public string exploreScene = ExploreSceneName;

        [Tooltip("委托场景。")]
        public string commissionScene = CommissionSceneName;

        public void StartBusiness()
        {
            Load(businessScene);
        }

        public void OpenTutorial()
        {
            Load(tutorialScene);
        }

        public void OpenShop()
        {
            Load(shopScene);
        }

        public void OpenExplore()
        {
            Load(exploreScene);
        }

        public void OpenCommission()
        {
            Load(string.IsNullOrEmpty(commissionScene) ? CommissionSceneName : commissionScene);
        }

        public void Load(string sceneName)
        {
            if (string.IsNullOrEmpty(sceneName))
                return;
            SceneManager.LoadScene(sceneName);
        }
    }
}
