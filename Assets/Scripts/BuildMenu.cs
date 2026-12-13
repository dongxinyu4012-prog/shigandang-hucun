using Shigandang.Core;
using UnityEngine;

namespace Shigandang.Tower
{
    /// <summary>
    /// 任务07新增：建塔选择菜单（单例）。
    /// 点建塔位时 BuildSpot 调用 OpenFor 把菜单打开并记住是哪个位置；
    /// 玩家点「剑卫」或「八卦」按钮时 ChooseTower 扣对应金币、
    /// 在该位置生成塔、藏起建塔位、关闭菜单；
    /// 点「取消」直接关闭，不扣钱。
    /// 金币不足时打印提示且菜单保持打开，玩家可以改选便宜的塔或取消。
    /// 菜单开着时再点另一个建塔位，目标位置会切换过去。
    /// </summary>
    public class BuildMenu : MonoBehaviour
    {
        public static BuildMenu Instance { get; private set; }

        [Header("菜单面板（把 Canvas 里的 BuildMenuPanel 拖进来）")]
        [SerializeField] private GameObject menuPanel;

        [Header("两种塔的预制体")]
        [Tooltip("把 Tower 预制体拖进来（剑卫，蓝色）")]
        [SerializeField] private GameObject jianweiPrefab;

        [Tooltip("把 BaguaTower 预制体拖进来（八卦，紫色）")]
        [SerializeField] private GameObject baguaPrefab;

        [Header("价格")]
        [Tooltip("剑卫价格")]
        [SerializeField] private int jianweiCost = 50;

        [Tooltip("八卦价格")]
        [SerializeField] private int baguaCost = 80;

        private BuildSpot currentSpot;

        private void Awake()
        {
            Instance = this;
        }

        private void Start()
        {
            Close();
        }

        /// <summary>点建塔位时调用：记住位置并显示菜单。</summary>
        public void OpenFor(BuildSpot spot)
        {
            if (spot == null || spot.IsOccupied)
            {
                return;
            }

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

        /// <summary>菜单按钮调用：0=剑卫，1=八卦（On Click 数字框填）。</summary>
        public void ChooseTower(int index)
        {
            if (currentSpot == null)
            {
                Close();
                return;
            }

            GameObject prefab = index == 1 ? baguaPrefab : jianweiPrefab;
            int cost = index == 1 ? baguaCost : jianweiCost;
            string towerName = index == 1 ? "八卦" : "剑卫";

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

            Instantiate(prefab, currentSpot.transform.position, Quaternion.identity);
            Debug.Log("建成" + towerName + "，花费 " + cost + " 金币");

            currentSpot.Consume();
            Close();
        }

        /// <summary>取消按钮调用：关菜单，不扣钱。</summary>
        public void Cancel()
        {
            Close();
        }

        private void Close()
        {
            currentSpot = null;

            if (menuPanel != null)
            {
                menuPanel.SetActive(false);
            }
        }
    }
}
