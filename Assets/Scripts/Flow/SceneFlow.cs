using UnityEngine;
using UnityEngine.SceneManagement;

namespace DealGame
{
    /// <summary>
    /// 按场景名切换。店铺、交易和教学都从这里走。
    /// </summary>
    public class SceneFlow : MonoBehaviour
    {
        public const string ShopSceneName = "Shop";
        public const string BusinessSceneName = "SampleScene";
        public const string TutorialSceneName = "Tutorial";

        [Tooltip("开始经营时进入的场景。")]
        public string businessScene = BusinessSceneName;

        [Tooltip("教学关卡场景。")]
        public string tutorialScene = TutorialSceneName;

        [Tooltip("店铺场景。")]
        public string shopScene = ShopSceneName;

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

        public void Load(string sceneName)
        {
            if (string.IsNullOrEmpty(sceneName))
                return;
            SceneManager.LoadScene(sceneName);
        }
    }
}
