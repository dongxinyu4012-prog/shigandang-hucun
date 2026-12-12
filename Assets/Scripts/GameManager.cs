using System;
using UnityEngine;
using UnityEngine.UI;

namespace Shigandang.Core
{
    /// <summary>
    /// 任务03：游戏总管。管金币、生命、胜负判定，并把数字显示到 UI 上。
    /// 用单例（Singleton）：场景里只放一个 GameManager，
    /// 其他脚本通过 GameManager.Instance 就能找到它，不用逐个拖引用。
    /// </summary>
    public class GameManager : MonoBehaviour
    {
        public static GameManager Instance { get; private set; }

        [Header("开局数值")]
        [Tooltip("开局金币。建一座塔花 50，正好够建 3 座")]
        [SerializeField] private int startGold = 150;

        [Tooltip("村口生命。敌人到达村口扣 1，归零失败")]
        [SerializeField] private int startLives = 10;

        [Header("UI 显示（把 Canvas 里的三个 Text 拖进来）")]
        [Tooltip("显示金币的 Text")]
        [SerializeField] private Text goldText;

        [Tooltip("显示生命的 Text")]
        [SerializeField] private Text livesText;

        [Tooltip("显示波次的 Text")]
        [SerializeField] private Text waveText;

        private int gold;
        private int lives;
        private int currentWave;
        private int totalWaves;

        // 游戏是否已经结束（胜利或失败都算）。生成器靠它停止生成。
        public bool IsGameEnded { get; private set; }

        // 游戏结束时广播一次，EnemySpawner 订阅它来停掉生成协程。
        public event Action OnGameEnded;

        private void Awake()
        {
            // 单例保护：场景里如果误放了两个 GameManager，只保留第一个。
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;
        }

        private void Start()
        {
            gold = startGold;
            lives = startLives;
            RefreshUI();
        }

        /// <summary>
        /// 尝试花钱。钱够就扣掉并返回 true；不够不扣、打印提示、返回 false。
        /// BuildSpot 建塔前先调用这个方法。
        /// </summary>
        public bool TrySpendGold(int cost)
        {
            if (IsGameEnded)
            {
                return false;
            }

            if (gold < cost)
            {
                Debug.Log($"金币不足：需要 {cost}，当前只有 {gold}");
                return false;
            }

            gold -= cost;
            RefreshUI();
            return true;
        }

        /// <summary>击杀敌人时调用，增加金币奖励。</summary>
        public void AddGold(int amount)
        {
            if (IsGameEnded)
            {
                return;
            }

            gold += amount;
            RefreshUI();
        }

        /// <summary>敌人到达村口时调用，扣生命；归零判负。</summary>
        public void LoseLife(int amount)
        {
            if (IsGameEnded)
            {
                return;
            }

            lives = Mathf.Max(0, lives - amount);
            RefreshUI();
            Debug.Log($"敌人到达村口，生命剩余 {lives}");

            if (lives <= 0)
            {
                EndGame(false);
            }
        }

        /// <summary>EnemySpawner 每开始一波时调用，更新波次显示。</summary>
        public void SetWave(int wave, int total)
        {
            currentWave = wave;
            totalWaves = total;
            RefreshUI();
        }

        /// <summary>全部波次打完且场上无敌人时，由 EnemySpawner 调用。</summary>
        public void Win()
        {
            if (!IsGameEnded)
            {
                EndGame(true);
            }
        }

        private void EndGame(bool isVictory)
        {
            IsGameEnded = true;
            Debug.Log(isVictory ? "胜利：守住村子了！" : "失败：村口被攻破！");
            OnGameEnded?.Invoke();
        }

        private void RefreshUI()
        {
            // 每个 Text 都判空：漏拖引用时游戏照常运行，只是那一项不显示。
            if (goldText != null)
            {
                goldText.text = $"金币：{gold}";
            }

            if (livesText != null)
            {
                livesText.text = $"生命：{lives}";
            }

            if (waveText != null)
            {
                waveText.text = totalWaves > 0
                    ? $"波次：{currentWave}/{totalWaves}"
                    : "波次：-";
            }
        }
    }
}
