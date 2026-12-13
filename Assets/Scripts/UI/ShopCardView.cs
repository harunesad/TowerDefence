using UnityEngine;
using UnityEngine.UI;
using TMPro;

namespace TowerDefence.UI
{
    public class ShopCardView : MonoBehaviour
    {
        [HideInInspector] public string productId;
        public Image icon;
        public TextMeshProUGUI title;
        public TextMeshProUGUI description;
        public GameObject karmaReward;
        public TextMeshProUGUI karmaRewardText;
        public GameObject crystalReward;
        public TextMeshProUGUI crystalRewardText;
        public GameObject badge;
        public TextMeshProUGUI badgeText;
        public Button buyButton;
        public TextMeshProUGUI priceText;
        public Image buttonImage;
    }
}
