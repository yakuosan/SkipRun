namespace SkipRun
{
    // プレイヤーの縦方向の動き(ジャンプ・落下)。横位置は Timeline が決める
    public class PlayerController
    {
        float velocityY;
        float jumpBufferTimer; // 先行入力の残り時間(MOVE-07)
        float coyoteTimer;     // コヨーテタイムの残り時間(MOVE-08)

        public float Y { get; private set; }
        public bool Grounded { get; private set; }

        // 演出用:ジャンプ・着地した回数(位置合わせの ResetAt は数えない)
        public int JumpCount { get; private set; }
        public int LandCount { get; private set; }

        public void ResetAt(float y)
        {
            Y = y;
            velocityY = 0f;
            Grounded = true;
            jumpBufferTimer = 0f;
            coyoteTimer = 0f;
        }

        // 跳べなかったタップは、着地したときのために少しの間だけ覚えておく
        public bool TryJump()
        {
            if (!Grounded && coyoteTimer <= 0f)
            {
                jumpBufferTimer = Tuning.JumpBufferTime;
                return false;
            }
            Jump();
            return true;
        }

        public void Step(float dt, bool groundBelow)
        {
            jumpBufferTimer -= dt;
            coyoteTimer -= dt;

            if (Grounded && !groundBelow)
            {
                // ジャンプせずに足場から落ち始めたときだけ、コヨーテタイムを与える
                Grounded = false;
                velocityY = 0f;
                coyoteTimer = Tuning.CoyoteTime;
            }
            if (Grounded) return;

            float previousY = Y;
            velocityY -= Tuning.Gravity * dt;
            Y += velocityY * dt;

            // 地面の高さ(0)を上から通過したときだけ着地。穴に落ちた後は着地しない
            if (groundBelow && previousY >= 0f && Y <= 0f)
            {
                bool buffered = jumpBufferTimer > 0f;
                ResetAt(0f);
                LandCount++;
                if (buffered) Jump();
            }
        }

        void Jump()
        {
            JumpCount++;
            velocityY = Tuning.JumpVelocity;
            Grounded = false;
            jumpBufferTimer = 0f;
            coyoteTimer = 0f;
        }
    }
}
