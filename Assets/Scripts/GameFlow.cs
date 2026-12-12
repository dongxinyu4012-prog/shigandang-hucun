using Shigandang.Enemy;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Shigandang.Core
{
    /// <summary>
    /// 任务04新增：游戏流程控制。只管两件事——
    /// 点「开始游戏」：藏起开始面板，通知生成器出怪；
    /// 点「再来一局」：重新加载当前场景，一切回到开局状态。
    /// 这两个方法要在 Inspector 里绑到按钮的 On Click 上（见任务文档第 4 步）。
    /// </summary>
    public class GameFlow : MonoBehaviour
    {
        [Header("开始面板")]
        [Tooltip("把 Canvas 里的 StartPanel 拖进来")]
        [SerializeField] private GameObject startPanel;

        [Header("生成器")]
        [Tooltip("把 Hierarchy 里的 EnemySpawner 物体拖进来")]
        [SerializeField] private EnemySpawner enemySpawner;

        /// <summary>「开始游戏」按钮点击时调用。</summary>
        public void StartGame()
        {
            // 保险：万一上一局暂停状态没恢复，先把时间流速改回来。
            Time.timeScale = 1f;

            if (startPanel != null)
            {
                startPanel.SetActive(false);
            }
            else
            {
                Debug.LogWarning("GameFlow：Start Panel 没有拖引用，开始面板不会消失");
            }

            if (enemySpawner != null)
            {
                enemySpawner.BeginWaves();
            }
            else
            {
                Debug.LogError("GameFlow：Enemy Spawner 没有拖引用，点了开始也不会出怪");
            }
        }

        /// <summary>结算面板「再来一局」按钮点击时调用。</summary>
        public void RestartGame()
        {
            // 游戏结束时 GameManager 把 timeScale 设成了 0（暂停），
            // 重开前必须改回 1，否则新场景里一切都会静止不动。
            Time.timeScale = 1f;

            // 重新加载当前场景：金币、生命、塔、建塔位全部回到初始状态，
            // 不用逐个手动重置。这是原型阶段最简单可靠的重开方式。
            SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
        }
    }
}
