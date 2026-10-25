using System;
using System.Collections.Generic;
using UnityEngine;

namespace SkipRun
{
    public enum RunState { Title, Running, Miss, GameOver }

    // ゲームのルール(時間・ゲージ・コイン・ミス・スコア・状態遷移)。
    // 表示は持たず、出来事をイベントで知らせる。Unity を起動しなくてもテストできる
    public class RunRules
    {
        public const float SkipPoseTime = 0.35f;
        public const float GameOverInputDelay = 0.6f;
        public const float NoGaugeMissTime = 0.8f;

        readonly Func<int> nextSeed;
        readonly HashSet<int> collectedCoins = new HashSet<int>();

        public RunState State { get; private set; } = RunState.Title;
        public Course Course { get; private set; }
        public PlayerController Player { get; } = new PlayerController();

        public float Time { get; private set; }           // 再生位置
        public float BestTimeInRun { get; private set; }  // このランで到達した最大の Time
        public float Best { get; private set; }           // これまでのベスト
        public bool IsNewBest { get; private set; }
        public int Gauge { get; private set; }
        public int Coins { get; private set; }
        public float InvincibleTimer { get; private set; }
        public float SkipPoseTimer { get; private set; }
        public float RewindPoseTimer { get; private set; } // 巻き戻しのポーズ(FX-09)
        public float StateTimer { get; private set; }
        public float FreezeTimer { get; private set; }    // ページめくり演出の残り時間(FLOW-07)

        // ミス画面で巻き戻しを待つ時間。巻き戻しを覚えるまでは長くする(ONB-04)
        public float MissWaitTime { get; set; } = Tuning.MissWaitTime;

        public float Score => BestTimeInRun;
        public float PlayerX => Timeline.Distance(Time);
        public bool Invincible => InvincibleTimer > 0f;
        public float MissTimeRatio => StateTimer / MissWaitTime;

        public event Action RunStarted;
        public event Action<int> CoinCollected;
        public event Action<Side> Seeked;  // Right = スキップ、Left = 巻き戻し
        public event Action Missed;
        public event Action GameEnded;

        // 演出用の出来事(FX)。判定には使わない
        public event Action Jumped;
        public event Action Landed;
        public event Action<Vector2> CoinPicked;  // 取ったコインの位置
        public event Action<int> GaugeFilled;     // 増えた後のゲージの数

        public RunRules(float best, Func<int> nextSeed)
        {
            Best = best;
            this.nextSeed = nextSeed;
            StartNewRun();
        }

        public bool IsCollected(int coinId) => collectedCoins.Contains(coinId);

        public void Update(float dt, TapResult input)
        {
            // ページめくり演出の間は、時間も入力も止める
            if (FreezeTimer > 0f)
            {
                FreezeTimer = Mathf.Max(0f, FreezeTimer - dt);
                return;
            }

            switch (State)
            {
                case RunState.Title:
                    if (input.Tap) State = RunState.Running;
                    break;
                case RunState.Running:
                    UpdateRunning(dt, input);
                    break;
                case RunState.Miss:
                    StateTimer -= dt;
                    if (Gauge > 0 && input.DoubleLeft)
                    {
                        Rewind();
                        return;
                    }
                    if (StateTimer <= 0f) EndGame();
                    break;
                case RunState.GameOver:
                    StateTimer -= dt;
                    if (StateTimer <= 0f && input.Tap)
                    {
                        StartNewRun();
                        State = RunState.Running;
                    }
                    break;
            }
        }

        void UpdateRunning(float dt, TapResult input)
        {
            // ダブルタップの2回目はタップとしても届くので、スキップを先に処理してジャンプさせない
            if (input.DoubleRight && Gauge > 0)
            {
                Skip();
                return;
            }
            int jumps = Player.JumpCount, lands = Player.LandCount;
            if (input.Tap) Player.TryJump();

            Time += dt;
            BestTimeInRun = Mathf.Max(BestTimeInRun, Time);
            InvincibleTimer = Mathf.Max(0f, InvincibleTimer - dt);
            SkipPoseTimer = Mathf.Max(0f, SkipPoseTimer - dt);
            RewindPoseTimer = Mathf.Max(0f, RewindPoseTimer - dt);

            float x = PlayerX;
            // 無敵中は穴の上でも地面があることにする(スキップ先が穴でも落ちない)
            Player.Step(dt, Invincible || Course.HasGround(x, Tuning.PlayerHalfWidth * 0.6f));
            if (Player.LandCount != lands) Landed?.Invoke();
            if (Player.JumpCount != jumps) Jumped?.Invoke();
            CollectCoins(x);

            if (Player.Y < Tuning.FallLimit || (!Invincible && Course.HitsObstacle(x, Player.Y)))
            {
                Miss();
            }
        }

        void Skip()
        {
            Gauge--;
            Time += Tuning.SkipSeconds;
            BestTimeInRun = Mathf.Max(BestTimeInRun, Time);
            Player.ResetAt(0f);
            InvincibleTimer = Tuning.InvincibleTime;
            SkipPoseTimer = SkipPoseTime;
            RewindPoseTimer = 0f;
            FreezeTimer = Tuning.FlipEffectDuration;
            Seeked?.Invoke(Side.Right);
        }

        void Rewind()
        {
            Gauge--;
            Time = Mathf.Max(0f, Time - Tuning.SkipSeconds);
            Player.ResetAt(0f);
            InvincibleTimer = Tuning.InvincibleTime;
            RewindPoseTimer = Tuning.RewindPoseTime;
            SkipPoseTimer = 0f;
            State = RunState.Running;
            FreezeTimer = Tuning.FlipEffectDuration;
            Seeked?.Invoke(Side.Left);
        }

        void Miss()
        {
            State = RunState.Miss;
            StateTimer = Gauge > 0 ? MissWaitTime : NoGaugeMissTime;
            Missed?.Invoke();
        }

        void EndGame()
        {
            IsNewBest = Score > Best;
            if (IsNewBest) Best = Score;
            State = RunState.GameOver;
            StateTimer = GameOverInputDelay;
            GameEnded?.Invoke();
        }

        void StartNewRun()
        {
            Course = new Course(nextSeed());
            collectedCoins.Clear();
            Time = 0f;
            BestTimeInRun = 0f;
            IsNewBest = false;
            Gauge = Tuning.GaugeStart;
            Coins = 0;
            InvincibleTimer = 0f;
            SkipPoseTimer = 0f;
            RewindPoseTimer = 0f;
            StateTimer = 0f;
            FreezeTimer = 0f;
            Player.ResetAt(0f);
            RunStarted?.Invoke();
        }

        void CollectCoins(float x)
        {
            float reach = Tuning.PlayerHalfWidth + 0.3f;
            foreach (var item in Course.ItemsInRange(x - reach, x + reach))
            {
                if (item.Type != ItemType.Coin || collectedCoins.Contains(item.Id)) continue;
                if (item.Y < Player.Y - 0.3f || item.Y > Player.Y + Tuning.PlayerHeight + 0.3f) continue;

                collectedCoins.Add(item.Id);
                int gauge = Gauge, coins = Coins;
                bool filled = ApplyCoin(ref gauge, ref coins);
                Gauge = gauge;
                Coins = coins;
                CoinCollected?.Invoke(item.Id);
                CoinPicked?.Invoke(new Vector2(item.X + item.Width * 0.5f, item.Y));
                if (filled) GaugeFilled?.Invoke(Gauge);
            }
        }

        // コイン1枚ぶんのゲージ計算(GAUGE-03, GAUGE-04)。ゲージが増えたら true
        public static bool ApplyCoin(ref int gauge, ref int coins)
        {
            coins++;
            if (coins < Tuning.CoinsPerGauge) return false;
            if (gauge < Tuning.GaugeMax)
            {
                gauge++;
                coins = 0;
                return true;
            }
            coins = Tuning.CoinsPerGauge;
            return false;
        }
    }
}
