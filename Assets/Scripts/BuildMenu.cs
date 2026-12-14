using Shigandang.Core;
using UnityEngine;
using UnityEngine.UI;

namespace Shigandang.Tower
{
    /// <summary>
    /// 任务09版（替换任务07版）：建塔菜单 + 升级面板（单例）。
    /// 点建塔位时 BuildSpot 调用 OpenFor 打开建塔菜单；
    /// ChooseTower 按钮：0=剑卫 50，1=八卦 80，2=令牌 70（本版新增）。
    /// 点已建好的塔时 Tower 调用 OpenUpgradeFor 打开升级面板，
    /// 显示等级与伤害（或光环）变化和升级费用；
    /// UpgradeCurrent 扣费升级，CancelUpgrade 关面板不扣钱。
    /// 金币不足时打印提示且面板保持打开；满级显示「已满级」。
    /// 两个面板互斥：打开一个会自动关掉另一个。
    /// </summary>
    public class BuildMenu : MonoBehaviour
    {
        public static BuildMenu Instance { get; private set; }

        [Header("建塔菜单面板（把 Canvas 里的 BuildMenuPanel 拖进来）")]
        [SerializeField] private GameObject menuPanel;

        [Header("升级面板（把 Canvas 里的 UpgradePanel 拖进来）")]
        [SerializeField] private GameObject upgradePanel;

        [Tooltip("升级面板上的信息 Text，运行时填等级/伤害/费用")]
        [SerializeField] private Text upgradeInfoText;

        [Header("三种塔的预制体")]
        [Tooltip("把 Tower 预制体拖进来（剑卫，蓝色）")]
        [SerializeField] private GameObject jianweiPrefab;

        [Tooltip("把 TowerBagua 预制体拖进来（八卦，紫色）")]
        [SerializeField] private GameObject baguaPrefab;

        [Tooltip("把 TowerLingpai 预制体拖进来（令牌，金色）")]
        [SerializeField] private GameObject lingpaiPrefab;

        [Header("价格")]
        [Tooltip("剑卫价格")]
        [SerializeField] private int jianweiCost = 50;

        [Tooltip("八卦价格")]
        [SerializeField] private int baguaCost = 80;

        [Tooltip("令牌价格")]
        [SerializeField] private int lingpaiCost = 70;

        private BuildSpot currentSpot;
        private Tower currentTower;

        private void Awake()
        {
            Instance = this;
        }

        private void Start()
        {
            CloseBuildMenu();
            CloseUpgradePanel();
        }

        /// <summary>点建塔位时调用：记住位置并显示建塔菜单。</summary>
        public void OpenFor(BuildSpot spot)
        {
            if (spot == null || spot.IsOccupied)
            {
                return;
            }

            CloseUpgradePanel();
            currentSpot = spot;

            if (menuPanel != null)
            {
                menuPanel.SetActive(true);
            }
            else
            {
                Debug.LogError("BuildMenu：没有拖入 Menu Panel");
            }
        }

        /// <summary>建塔按钮调用：0=剑卫，1=八卦，2=令牌（On Click 数字框填）。</summary>
        public void ChooseTower(int index)
        {
            if (currentSpot == null)
            {
                CloseBuildMenu();
                return;
            }

            GameObject prefab;
            int cost;
            string towerName;
            if (index == 1)
            {
                prefab = baguaPrefab;
                cost = baguaCost;
                towerName = "八卦";
            }
            else if (index == 2)
            {
                prefab = lingpaiPrefab;
                cost = lingpaiCost;
                towerName = "令牌";
            }
            else
            {
                prefab = jianweiPrefab;
                cost = jianweiCost;
                towerName = "剑卫";
            }

            if (prefab == null)
            {
                Debug.LogError("BuildMenu：没有拖入" + towerName + "预制体");
                return;
            }

            if (GameManager.Instance == null)
            {
                Debug.LogError("BuildMenu：场景里没有 GameManager");
                return;
            }

            // 先扣钱，扣成功才建塔。钱不够 TrySpendGold 会打印提示，
            // 菜单保持打开，玩家可以改选便宜的或点取消。
            if (!GameManager.Instance.TrySpendGold(cost))
            {
                return;
            }

            GameObject towerObject = Instantiate(
                prefab, currentSpot.transform.position, Quaternion.identity);
            Debug.Log("建成" + towerName + "，花费 " + cost + " 金币");

            // 建成令牌时报一下光环罩住了几座塔，方便验证摆位。
            Tower tower = towerObject.GetComponent<Tower>();
            if (tower != null && tower.IsSupport)
            {
                Debug.Log("令牌光环罩住 " + tower.CountAlliesInAura()
                    + " 座塔（半径 " + tower.AuraRadius + " 内攻速 +"
                    + Mathf.RoundToInt(tower.CurrentAuraBonus * 100f) + "%）");
            }

            currentSpot.Consume();
            CloseBuildMenu();
        }

        /// <summary>建塔菜单的取消按钮调用：关菜单，不扣钱。</summary>
        public void Cancel()
        {
            CloseBuildMenu();
        }

        /// <summary>点已建好的塔时调用：记住这座塔并显示升级面板。</summary>
        public void OpenUpgradeFor(Tower tower)
        {
            if (tower == null)
            {
                return;
            }

            CloseBuildMenu();
            currentTower = tower;
            RefreshUpgradePanel();

            if (upgradePanel != null)
            {
                upgradePanel.SetActive(true);
            }
            else
            {
                Debug.LogError("BuildMenu：没有拖入 Upgrade Panel");
            }
        }

        /// <summary>升级按钮调用：扣费升级，成功后刷新面板（可连升）。</summary>
        public void UpgradeCurrent()
        {
            if (currentTower == null)
            {
                CloseUpgradePanel();
                return;
            }

            // 满级/金币不足时 TryUpgrade 内部打印提示、不扣钱，
            // 面板保持打开；升级成功则刷新显示新等级。
            if (currentTower.TryUpgrade())
            {
                RefreshUpgradePanel();
            }
        }

        /// <summary>升级面板的取消按钮调用：关面板，不扣钱。</summary>
        public void CancelUpgrade()
        {
            CloseUpgradePanel();
        }

        // 把当前塔的等级、属性变化和费用填进升级面板的信息 Text。
        private void RefreshUpgradePanel()
        {
            if (upgradeInfoText == null || currentTower == null)
            {
                if (upgradeInfoText == null)
                {
                    Debug.LogError("BuildMenu：没有拖入 Upgrade Info Text");
                }
                return;
            }

            if (currentTower.IsMaxLevel)
            {
                upgradeInfoText.text = currentTower.IsSupport
                    ? currentTower.TowerName + " Lv" + currentTower.Level
                        + " 光环攻速 +" + Mathf.RoundToInt(currentTower.CurrentAuraBonus * 100f)
                        + "%\n已满级"
                    : currentTower.TowerName + " Lv" + currentTower.Level
                        + " 伤害 " + currentTower.CurrentDamage + "\n已满级";
                return;
            }

            upgradeInfoText.text = currentTower.IsSupport
                ? currentTower.TowerName + " Lv" + currentTower.Level
                    + "→Lv" + (currentTower.Level + 1)
                    + " 光环攻速 +" + Mathf.RoundToInt(currentTower.CurrentAuraBonus * 100f)
                    + "%→+" + Mathf.RoundToInt(currentTower.NextLevelAuraBonus * 100f) + "%"
                    + "\n升级 " + currentTower.UpgradeCost + " 金币"
                : currentTower.TowerName + " Lv" + currentTower.Level
                    + "→Lv" + (currentTower.Level + 1)
                    + " 伤害 " + currentTower.CurrentDamage
                    + "→" + currentTower.NextLevelDamage
                    + "\n升级 " + currentTower.UpgradeCost + " 金币";
        }

        private void CloseBuildMenu()
        {
            currentSpot = null;

            if (menuPanel != null)
            {
                menuPanel.SetActive(false);
            }
        }

        private void CloseUpgradePanel()
        {
            currentTower = null;

            if (upgradePanel != null)
            {
                upgradePanel.SetActive(false);
            }
        }
    }
}
