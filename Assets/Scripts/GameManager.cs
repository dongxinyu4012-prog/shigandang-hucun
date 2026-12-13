using System;
using UnityEngine;
using UnityEngine.UI;

namespace Shigandang.Core
{
    /// <summary>
    /// 任务08版（替换任务06版）：游戏总管。管金币、生命、胜负判定，
    /// 并把数字显示到 UI 上。
    /// 本版新增：游戏结束时弹出结算面板（胜利/失败文字），并暂停游戏；
    /// 点结算面板上的「再来一局」由 GameFlow 负责重开。
    /// 本版平衡修正：开局金币默认值 150 改 200（实测 2 塔第 3 波失败，
    /// 开局要能八卦+剑卫+余钱添油）。注意：场景里已保存的 Inspector 值
    /// 不会被默认值覆盖，必须在 Inspector 里手动把 Start Gold 改成 200。
    /// 注意：原有字段名全部保留，覆盖脚本后 Inspector 里拖好的引用不会丢，
    /// 新增的 resultPanel、resultText 两个槽需要手动拖一次。
    /// </summary>
    public class GameManager : MonoBehaviour
    {
        public static GameManager Instance { get; private set; }

        [Header("开局数值")]
        [Tooltip("开局金币 200：八卦80+剑卫50+余70，或剑卫x3+余50")]
        [SerializeField] private int startGold = 200;

        [Tooltip("村口生命。敌人到达村口扣 1，归零失败")]
        [SerializeField] private int startLives = 10;

        [Header("UI 显示（把 Canvas 里的三个 Text 拖进来）")]
        [Tooltip("显示金币的 Text")]
        [SerializeField] private Text goldText;

        [Tooltip("显示生命的 Text")]
        [SerializeField] private Text livesText;

        [Tooltip("显示波次的 Text")]
        [SerializeField] private Text waveText;

        [Header("结算面板（任务04新增，把 ResultPanel 和它里面的 ResultText 拖进来）")]
        [Tooltip("结算面板，平时隐藏，游戏结束时显示")]
        [SerializeField] private GameObject resultPanel;

        [Tooltip("结算面板里显示胜利/失败的 Text")]
        [SerializeField] private Text resultText;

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

            // 开局先把结算面板藏好，哪怕编辑时忘了取消勾选也不会挡画面。
            if (resultPanel != null)
            {
                resultPanel.SetActive(false);
            }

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

        /// <summary>回春符调用，增加生命。</summary>
        public void AddLives(int amount)
        {
            if (IsGameEnded)
            {
                return;
            }

            lives += amount;
            RefreshUI();
            Debug.Log($"生命 +{amount}，当前生命 {lives}");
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

            // 弹出结算面板。漏拖引用时只打印日志，游戏照常结束，不报错。
            if (resultText != null)
            {
                resultText.text = isVictory ? "胜利：守住村子了！" : "失败：村口被攻破！";
            }

            if (resultPanel != null)
            {
                resultPanel.SetActive(true);
            }
            else
            {
                Debug.LogWarning("GameManager：Result Panel 没有拖引用，结算面板不会显示");
            }

            // 暂停游戏：敌人和塔都停住，结算面板的按钮不受影响，照常能点。
            // 重开时 GameFlow 会把 timeScale 改回 1。
            Time.timeScale = 0f;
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
