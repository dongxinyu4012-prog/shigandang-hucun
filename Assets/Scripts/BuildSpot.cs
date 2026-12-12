using Shigandang.Core;
using UnityEngine;

namespace Shigandang.Tower
{
    /// <summary>
    /// 任务03版（替换任务02版）：建塔位。灰色方块表示这里可以建塔，
    /// 点一下先检查金币，够了才扣钱并在原地生成一座塔，建塔位随即消失；
    /// 金币不足点击无反应，Console 会打印提示。
    /// 注意：物体上必须有 Collider2D，OnMouseDown 才会触发。
    /// </summary>
    public class BuildSpot : MonoBehaviour
    {
        [Header("建造")]
        [Tooltip("把 Tower 预制体拖进来")]
        [SerializeField] private GameObject towerPrefab;

        [Tooltip("建这座塔花多少金币")]
        [SerializeField] private int towerCost = 50;

        private bool isOccupied;

        private void OnMouseDown()
        {
            if (isOccupied)
            {
                return;
            }

            if (towerPrefab == null)
            {
                Debug.LogError("BuildSpot：没有拖入 Tower Prefab");
                return;
            }

            if (GameManager.Instance == null)
            {
                Debug.LogError("BuildSpot：场景里没有 GameManager");
                return;
            }

            // 先扣钱，扣成功才建塔；钱不够 TrySpendGold 会打印提示并返回 false。
            if (!GameManager.Instance.TrySpendGold(towerCost))
            {
                return;
            }

            Instantiate(towerPrefab, transform.position, Quaternion.identity);
            isOccupied = true;

            // 建完塔就把建塔位藏起来，避免重复点击和画面重叠。
            gameObject.SetActive(false);
        }
    }
}
