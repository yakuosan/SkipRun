using NUnit.Framework;

namespace SkipRun.Tests
{
    // 要件 MOVE-03〜06 / 設計 3章「ジャンプ」
    public class PlayerControllerTests
    {
        const float Dt = 1f / 60f;

        static PlayerController Grounded()
        {
            var player = new PlayerController();
            player.ResetAt(0f);
            return player;
        }

        [Test]
        public void MOVE_03_接地中のタップでジャンプする()
        {
            var player = Grounded();
            Assert.That(player.TryJump(), Is.True);
            player.Step(Dt, true);
            Assert.That(player.Grounded, Is.False);
            Assert.That(player.Y, Is.GreaterThan(0f));
        }

        [Test]
        public void MOVE_04_空中ではジャンプできない()
        {
            var player = Grounded();
            player.TryJump();
            player.Step(Dt, true);
            Assert.That(player.TryJump(), Is.False);
        }

        [Test]
        public void MOVE_05_ジャンプの最高点と滞空時間が設計どおり()
        {
            var player = Grounded();
            player.TryJump();
            float peak = 0f;
            float airTime = 0f;
            while (!player.Grounded && airTime < 5f)
            {
                player.Step(Dt, true);
                airTime += Dt;
                if (player.Y > peak) peak = player.Y;
            }

            float expectedPeak = Tuning.JumpVelocity * Tuning.JumpVelocity / (2f * Tuning.Gravity);
            float expectedAir = 2f * Tuning.JumpVelocity / Tuning.Gravity;
            Assert.That(player.Grounded, Is.True, "着地していない");
            Assert.That(player.Y, Is.EqualTo(0f));
            Assert.That(peak, Is.EqualTo(expectedPeak).Within(0.1f));
            Assert.That(airTime, Is.EqualTo(expectedAir).Within(2f * Dt));
        }

        [Test]
        public void MOVE_05_地面がなくなると落ち始める()
        {
            var player = Grounded();
            player.Step(Dt, false);
            Assert.That(player.Grounded, Is.False);
            player.Step(Dt, false);
            Assert.That(player.Y, Is.LessThan(0f));
        }

        [Test]
        public void MOVE_06_穴に落ちた後は地面に戻っても着地しない()
        {
            var player = Grounded();
            for (int i = 0; i < 5; i++) player.Step(Dt, false);
            Assert.That(player.Y, Is.LessThan(0f));

            for (int i = 0; i < 5; i++) player.Step(Dt, true);
            Assert.That(player.Grounded, Is.False);
            Assert.That(player.Y, Is.LessThan(0f));
        }

        [Test]
        public void MOVE_05_大きなフレーム落ちでも地面をすり抜けない()
        {
            var player = Grounded();
            player.TryJump();
            // NFR-05:1フレームは最大 1/20 秒
            for (int i = 0; i < 40 && !player.Grounded; i++) player.Step(1f / 20f, true);
            Assert.That(player.Grounded, Is.True);
            Assert.That(player.Y, Is.EqualTo(0f));
        }

        // ---------- MOVE-07 先行入力 ----------

        // ジャンプして、着地まで残り seconds 秒になるところまで進める
        static PlayerController FallingToLand(float secondsBeforeLanding)
        {
            var player = Grounded();
            player.TryJump();
            float airTime = 2f * Tuning.JumpVelocity / Tuning.Gravity;
            for (float t = 0f; t < airTime - secondsBeforeLanding; t += Dt) player.Step(Dt, true);
            Assert.That(player.Grounded, Is.False, "まだ空中のはず");
            return player;
        }

        static float MaxHeightOver(PlayerController player, float seconds)
        {
            float max = player.Y;
            for (float t = 0f; t < seconds; t += Dt)
            {
                player.Step(Dt, true);
                max = System.Math.Max(max, player.Y);
            }
            return max;
        }

        [Test]
        public void MOVE_07_着地直前のタップで着地と同時にジャンプする()
        {
            var player = FallingToLand(Tuning.JumpBufferTime * 0.5f);
            Assert.That(player.TryJump(), Is.False, "空中なのですぐには跳ばない");
            Assert.That(MaxHeightOver(player, 0.4f), Is.GreaterThan(1f), "着地後に跳んでいない");
        }

        [Test]
        public void MOVE_07_早すぎるタップは覚えておかない()
        {
            var player = FallingToLand(Tuning.JumpBufferTime * 3f);
            player.TryJump();
            MaxHeightOver(player, Tuning.JumpBufferTime * 3f + 0.05f); // 着地させる
            Assert.That(player.Grounded, Is.True);
            Assert.That(MaxHeightOver(player, 0.3f), Is.EqualTo(0f), "勝手に跳んだ");
        }

        [Test]
        public void MOVE_07_リセットすると先行入力は消える()
        {
            var player = FallingToLand(Tuning.JumpBufferTime * 0.5f);
            player.TryJump();
            player.ResetAt(0f);
            Assert.That(MaxHeightOver(player, 0.3f), Is.EqualTo(0f));
        }

        // ---------- MOVE-08 コヨーテタイム ----------

        [Test]
        public void MOVE_08_足場から落ちた直後はジャンプできる()
        {
            var player = Grounded();
            for (float t = 0f; t < Tuning.CoyoteTime * 0.5f; t += Dt) player.Step(Dt, false);
            Assert.That(player.Grounded, Is.False);
            Assert.That(player.TryJump(), Is.True);
            player.Step(Dt, false);
            Assert.That(player.Y, Is.GreaterThan(-0.1f));
        }

        [Test]
        public void MOVE_08_猶予を過ぎるとジャンプできない()
        {
            var player = Grounded();
            for (float t = 0f; t < Tuning.CoyoteTime + 2f * Dt; t += Dt) player.Step(Dt, false);
            Assert.That(player.TryJump(), Is.False);
        }

        [Test]
        public void MOVE_08_ジャンプ中に足場がなくなっても空中ジャンプはできない()
        {
            var player = Grounded();
            player.TryJump();
            for (int i = 0; i < 3; i++) player.Step(Dt, false);
            Assert.That(player.TryJump(), Is.False);
        }

        [Test]
        public void MOVE_08_コヨーテジャンプの後は普通に着地する()
        {
            var player = Grounded();
            for (float t = 0f; t < Tuning.CoyoteTime * 0.75f; t += Dt) player.Step(Dt, false);
            Assert.That(player.Y, Is.LessThan(0f), "少し落ちている");
            player.TryJump();
            for (int i = 0; i < 120 && !player.Grounded; i++) player.Step(Dt, true);
            Assert.That(player.Grounded, Is.True);
            Assert.That(player.Y, Is.EqualTo(0f));
        }
    }
}
