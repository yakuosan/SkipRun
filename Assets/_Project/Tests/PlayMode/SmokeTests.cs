using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace SkipRun.Tests.PlayMode
{
    // T-24:実際にゲームを動かし、表示側も含めて例外が出ないことを確かめる(NFR-09)。
    // 例外やエラーログが出ると、Test Framework がテストを自動で失敗にする
    public class SmokeTests
    {
        static readonly string[] CreatedObjects = { "GameManager", "Main Camera", "Paper", "Course", "Player", "Fx", "UI" };

        int frame;

        // ジャンプを連打し、たまにスキップし、ミスしたら巻き戻し、ゲームオーバーなら再開する
        TapResult Bot(RunRules rules)
        {
            frame++;
            switch (rules.State)
            {
                case RunState.Title:
                case RunState.GameOver:
                    return new TapResult { Tap = true };
                case RunState.Miss:
                    return new TapResult { Tap = true, DoubleLeft = true };
                default:
                    if (frame % 400 == 0) return new TapResult { Tap = true, DoubleRight = true };
                    return new TapResult { Tap = frame % 25 == 0 };
            }
        }

        [UnityTest]
        public IEnumerator NFR_09_自動操作で走り続けても例外が出ない()
        {
            var camera = new GameObject("Main Camera").AddComponent<Camera>();
            camera.tag = "MainCamera";
            var game = new GameObject("GameManager").AddComponent<GameManager>();
            int runs = 0, seeks = 0;
            game.Rules.RunStarted += () => runs++;
            game.Rules.Seeked += _ => seeks++;
            game.InputOverride = () => Bot(game.Rules);

            float savedTimeScale = Time.timeScale;
            Time.timeScale = 3f;
            try
            {
                float end = Time.realtimeSinceStartup + 12f;
                while (Time.realtimeSinceStartup < end) yield return null;
            }
            finally
            {
                Time.timeScale = savedTimeScale;
            }

            Assert.That(game.Rules.Time > 0f || runs > 0, Is.True, "ゲームが進んでいない");
            Assert.That(seeks, Is.GreaterThan(0), "スキップも巻き戻しも一度も起きていない");
            // 画面外のチャンクが破棄されている(CourseView のカリング)
            Assert.That(GameObject.Find("Course").transform.childCount, Is.LessThan(20));
        }

        [TearDown]
        public void TearDown()
        {
            foreach (string name in CreatedObjects)
            {
                var go = GameObject.Find(name);
                if (go != null) Object.Destroy(go);
            }
        }
    }
}
