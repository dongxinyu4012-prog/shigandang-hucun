using UnityEngine;

namespace Shigandang.Tower
{
    /// <summary>
    /// 任务02：建塔位。灰色方块表示这里可以建塔，
    /// 点一下就在原地生成一座塔，建塔位随即消失。
    /// 注意：物体上必须有 Collider2D，OnMouseDown 才会触发。
    /// 后面做金币系统时，扣钱的逻辑加在这里。
    /// </summary>
    public class BuildSpot : MonoBehaviour
    {
        [Header("建造")]
        [Tooltip("把 Tower 预制体拖进来")]
        [SerializeField] private GameObject towerPrefab;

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

            Instantiate(towerPrefab, transform.position, Quaternion.identity);
            isOccupied = true;

            // 建完塔就把建塔位藏起来，避免重复点击和画面重叠。
            gameObject.SetActive(false);
        }
    }
}
