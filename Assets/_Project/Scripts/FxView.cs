using System.Collections.Generic;
using UnityEngine;

namespace SkipRun
{
    // ワールドの手触りの演出(02_design 6.59):ジャンプの足元の線、着地の点、コインの粒。
    // スプライトを使い回し、位置と不透明度は FxMath と経過時間から毎フレーム決める
    public class FxView : MonoBehaviour
    {
        const int PoolSize = 80;
        const int Order = 15; // 主人公の手前
        const float JumpLife = 0.2f, DustLife = 0.25f, CoinLife = 0.35f;
        const int CoinDots = 6;

        enum Kind { JumpMark, Dust, Coin, Crumb }

        struct Effect
        {
            public Kind Kind;
            public Vector2 Origin;
            public float Start;
            public int Seed;
            public float Carry; // 消しゴムのかすが引き継ぐ走る速さ
        }

        readonly List<Effect> effects = new List<Effect>();
        SpriteRenderer[] pool;
        int used;
        int nextSeed;

        void Awake()
        {
            pool = new SpriteRenderer[PoolSize];
            for (int i = 0; i < PoolSize; i++)
            {
                pool[i] = Shapes.Rect(transform, "Fx", Vector2.zero, Vector2.one, Color.white, Order);
                pool[i].enabled = false;
            }
        }

        public void JumpMarks(Vector2 feet, float time) => Add(Kind.JumpMark, feet, time);
        public void LandDust(Vector2 feet, float time) => Add(Kind.Dust, feet, time);
        public void CoinBurst(Vector2 position, float time) => Add(Kind.Coin, position, time);
        // 消しゴムのかす(FX-10)。start はページめくりが終わる時刻(それまでは描かない)
        public void EraserCrumbs(Vector2 center, float start, float runSpeed) =>
            effects.Add(new Effect { Kind = Kind.Crumb, Origin = center, Start = start, Seed = nextSeed++, Carry = runSpeed });

        void Add(Kind kind, Vector2 origin, float time) =>
            effects.Add(new Effect { Kind = kind, Origin = origin, Start = time, Seed = nextSeed++ });

        public void Tick(float time)
        {
            effects.RemoveAll(e => time - e.Start > Life(e.Kind));
            used = 0;
            foreach (var e in effects)
            {
                float t = time - e.Start;
                if (t < 0f) continue;
                switch (e.Kind)
                {
                    case Kind.JumpMark:
                        // 踏み切った足元に鉛筆の短い線が2本。地面に隠れないよう、地面より上に描く(FX-01)
                        for (int s = -1; s <= 1; s += 2)
                        {
                            var p = e.Origin + new Vector2(s * 0.14f, 0.2f - 0.25f * t);
                            Draw(Shapes.Square, p, new Vector2(0.04f, 0.3f), Palette.Ink, 1f - t / JumpLife, s * 12f);
                        }
                        break;
                    case Kind.Dust:
                        // 足元の左右に鉛筆の点が3つずつ散る(FX-02)
                        for (int s = -1; s <= 1; s += 2)
                        {
                            for (int k = 0; k < 3; k++)
                            {
                                var p = e.Origin + new Vector2(s * (0.2f + k * 0.12f + 1.6f * t * (1f + k * 0.3f)), 0.05f + 0.5f * t * (1f - k * 0.3f));
                                Draw(Shapes.Circle, p, Vector2.one * 0.08f, Palette.Ink, 1f - t / DustLife, 0f);
                            }
                        }
                        break;
                    case Kind.Coin:
                        // 蛍光イエローの粒が散る(FX-03)
                        for (int i = 0; i < CoinDots; i++)
                        {
                            var dot = FxMath.Particle(i, CoinDots, t, CoinLife, e.Origin, e.Seed);
                            Draw(Shapes.Circle, dot.Position, Vector2.one * 0.14f, Palette.Coin, dot.Alpha, 0f);
                        }
                        break;
                    case Kind.Crumb:
                        // 消しゴムのかす:小さな点を曲がった線の上に重ねて並べた、よじれた粒。地面に落ちると止まる(FX-10)
                        for (int i = 0; i < FxMath.CrumbCount; i++)
                        {
                            var c = FxMath.Crumb(i, t, e.Origin, e.Seed, e.Carry);
                            var color = i % 2 == 0 ? Palette.Eraser : Palette.EraserDirty;
                            int dots = 3 + i % 2;
                            float bend = PencilLine.Noise(e.Seed, i, 0, 20) * 50f; // 粒ごとの曲がり具合(度)
                            float rad = c.Angle * Mathf.Deg2Rad;
                            var p = c.Position + new Vector2(0f, 0.03f);
                            for (int d = 0; d < dots; d++)
                            {
                                Draw(Shapes.Circle, p, Vector2.one * (0.055f - 0.006f * d), color, c.Alpha, 0f);
                                rad += bend * Mathf.Deg2Rad;
                                p += new Vector2(Mathf.Cos(rad), Mathf.Sin(rad)) * 0.035f;
                            }
                        }
                        break;
                }
            }
            for (int i = used; i < PoolSize; i++) pool[i].enabled = false;
        }

        void Draw(Sprite sprite, Vector2 position, Vector2 size, Color color, float alpha, float angle)
        {
            if (used >= PoolSize) return;
            var sr = pool[used++];
            sr.enabled = true;
            sr.sprite = sprite;
            sr.color = new Color(color.r, color.g, color.b, Mathf.Clamp01(alpha));
            sr.transform.localPosition = position;
            sr.transform.localScale = new Vector3(size.x, size.y, 1f);
            sr.transform.localRotation = Quaternion.Euler(0f, 0f, angle);
        }

        static float Life(Kind kind) =>
            kind == Kind.JumpMark ? JumpLife : kind == Kind.Dust ? DustLife : kind == Kind.Coin ? CoinLife : Tuning.CrumbLife;
    }
}
