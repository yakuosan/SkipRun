using System.Collections.Generic;
using NUnit.Framework;

namespace SkipRun.Tests
{
    // 要件 NFR-03, VISUAL-06 / 設計 6章「画面の配置(カメラ)」
    public class CameraFramingTests
    {
        const float Eps = 1e-3f;
        const float PlayerX = 123.4f;

        // DE-1.1 に例示されている比率すべて
        static readonly float[] Aspects = { 9f / 32f, 9f / 21f, 9f / 16f, 3f / 4f, 1f, 4f / 3f, 16f / 9f, 21f / 9f, 32f / 9f };
        static readonly float[] Speeds = { Tuning.BaseSpeed, (Tuning.BaseSpeed + Tuning.MaxSpeed) * 0.5f, Tuning.MaxSpeed };

        static IEnumerable<(float aspect, float speed, CameraFrame frame)> AllFrames()
        {
            foreach (float aspect in Aspects)
                foreach (float speed in Speeds)
                    yield return (aspect, speed, CameraFraming.Compute(PlayerX, aspect, speed));
        }

        [Test]
        public void NFR_03_どの比率でも前方が速度と秒数の分だけ見える()
        {
            foreach (var (aspect, speed, f) in AllFrames())
            {
                Assert.That(f.Right - PlayerX, Is.GreaterThanOrEqualTo(speed * Tuning.ViewAheadSeconds - Eps), $"aspect={aspect:F3} v={speed}");
            }
        }

        [Test]
        public void NFR_03_どの比率でも後方がViewBehindだけ見える()
        {
            foreach (var (aspect, speed, f) in AllFrames())
            {
                Assert.That(PlayerX - f.Left, Is.EqualTo(Tuning.ViewBehind).Within(Eps), $"aspect={aspect:F3} v={speed}");
            }
        }

        [Test]
        public void NFR_03_どの比率でも地面の上下が必要なだけ見える()
        {
            foreach (var (aspect, speed, f) in AllFrames())
            {
                Assert.That(-f.Bottom, Is.GreaterThanOrEqualTo(Tuning.ViewBelow - Eps), $"下 aspect={aspect:F3} v={speed}");
                Assert.That(f.Top, Is.GreaterThanOrEqualTo(Tuning.ViewAbove - Eps), $"上 aspect={aspect:F3} v={speed}");
            }
        }

        [Test]
        public void NFR_03_ジャンプの最高点にいるプレイヤーの頭まで見える()
        {
            float peak = Tuning.JumpVelocity * Tuning.JumpVelocity / (2f * Tuning.Gravity);
            Assert.That(Tuning.ViewAbove, Is.GreaterThan(peak + Tuning.PlayerHeight));
        }

        [Test]
        public void VISUAL_06_地面は下からGroundScreenYの位置にある()
        {
            foreach (var (aspect, speed, f) in AllFrames())
            {
                float groundOnScreen = (0f - f.Bottom) / (f.Top - f.Bottom);
                Assert.That(groundOnScreen, Is.EqualTo(Tuning.GroundScreenY).Within(Eps), $"aspect={aspect:F3} v={speed}");
            }
        }

        [Test]
        public void NFR_03_表示範囲の縦横比は画面の比率と一致する()
        {
            foreach (var (aspect, speed, f) in AllFrames())
            {
                Assert.That(f.HalfWidth / f.HalfHeight, Is.EqualTo(aspect).Within(Eps), $"aspect={aspect:F3} v={speed}");
            }
        }

        [Test]
        public void NFR_03_必要以上にカメラを引かない()
        {
            // 幅か高さのどちらかが、ちょうど必要な大きさになっている
            float needH = System.Math.Max(Tuning.ViewBelow / Tuning.GroundScreenY, Tuning.ViewAbove / (1f - Tuning.GroundScreenY));
            foreach (var (aspect, speed, f) in AllFrames())
            {
                float needW = Tuning.ViewBehind + speed * Tuning.ViewAheadSeconds;
                bool widthTight = System.Math.Abs(f.HalfWidth * 2f - needW) < Eps;
                bool heightTight = System.Math.Abs(f.HalfHeight * 2f - needH) < Eps;
                Assert.That(widthTight || heightTight, Is.True, $"aspect={aspect:F3} v={speed}");
            }
        }

        [Test]
        public void NFR_03_縦長の画面でも地面の下が途切れない()
        {
            foreach (var (aspect, speed, f) in AllFrames())
            {
                Assert.That(Tuning.GroundDepth, Is.GreaterThanOrEqualTo(-f.Bottom), $"aspect={aspect:F3} v={speed}");
            }
        }

        [TestCase(0f)]
        [TestCase(-1f)]
        [TestCase(float.NaN)]
        [TestCase(float.PositiveInfinity)]
        public void NFR_03_ウィンドウが潰れた比率でも壊れない(float aspect)
        {
            var f = CameraFraming.Compute(PlayerX, aspect, Tuning.MaxSpeed);
            Assert.That(float.IsNaN(f.HalfHeight) || float.IsInfinity(f.HalfHeight), Is.False);
            Assert.That(f.HalfHeight, Is.GreaterThan(0f));
            Assert.That(f.HalfWidth, Is.GreaterThan(0f));
        }
    }
}
