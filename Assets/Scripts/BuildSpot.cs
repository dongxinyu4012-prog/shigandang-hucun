using Shigandang.Core;
using UnityEngine;

namespace Shigandang.Tower
{
    /// <summary>
    /// 任务07版（替换任务03版）：建塔位。灰色方块表示这里可以建塔。
    /// 本版改成点一下弹出建塔菜单（BuildMenu），由玩家选剑卫还是八卦，
    /// 不再点击直接建塔。扣钱和生成塔都在 BuildMenu 里完成，
    /// 建成后菜单调用这里的 Consume() 把建塔位藏起来。
    /// 注意：物体上必须有 Collider2D，OnMouseDown 才会触发。
    /// </summary>
    public class BuildSpot : MonoBehaviour
    {
        // 下面两个旧字段保留只是为了不丢 Inspector 里已有的引用，
        // 任务07起不再使用，塔的预制体和价格改在 BuildMenu 上配。
        [Header("旧字段（已停用，不用管）")]
        [SerializeField] private GameObject towerPrefab;
        [SerializeField] private int towerCost = 50;

        private bool isOccupied;

        public bool IsOccupied => isOccupied;

        private void OnMouseDown()
        {
            if (isOccupied)
            {
                return;
            }

            // 游戏已经结束（结算面板暂停中）就不再弹菜单。
            if (GameManager.Instance != null && GameManager.Instance.IsGameEnded)
            {
                return;
            }

            if (BuildMenu.Instance == null)
            {
                Debug.LogError("BuildSpot：场景里没有 BuildMenu 物体");
                return;
            }

            BuildMenu.Instance.OpenFor(this);
        }

        /// <summary>塔建成后由 BuildMenu 调用：标记占用并藏起建塔位。</summary>
        public void Consume()
        {
            isOccupied = true;
            gameObject.SetActive(false);
        }
    }
}
