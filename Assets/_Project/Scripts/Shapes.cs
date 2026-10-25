using UnityEngine;

namespace SkipRun
{
    // 05_world_and_art の「3. 配色」
    public static class Palette
    {
        public static readonly Color Paper = Hex(0xFBF7EE);       // 紙
        public static readonly Color Rule = Hex(0xB9D3EE);        // 罫線
        public static readonly Color Margin = Hex(0xF2A0A0);      // 余白線
        public static readonly Color Ink = Hex(0x3A3A44);         // 鉛筆
        public static readonly Color GroundFill = Hex(0xEDE5D3);  // 地面の中(仮:T-41 で斜線にする)
        public static readonly Color Block = Hex(0xFF8FB1);       // 蛍光ピンク:危険
        public static readonly Color Coin = Hex(0xFFE45C);        // 蛍光イエロー
        public static readonly Color Ad = Hex(0xFFB347);          // 蛍光オレンジ:付せん
        public static readonly Color GaugeOn = Hex(0x7EE0B5);     // 蛍光ミント
        public static readonly Color SkipBlue = Hex(0x6EC6FF);    // 蛍光ブルー:スキップ
        public static readonly Color Eraser = Hex(0xD7AEB6);      // 消しゴムのかす(FX-10)
        public static readonly Color EraserDirty = Hex(0x9C949A); // 黒鉛が混ざった消しゴムのかす

        static Color Hex(int rgb) => new Color(((rgb >> 16) & 0xFF) / 255f, ((rgb >> 8) & 0xFF) / 255f, (rgb & 0xFF) / 255f);
    }

    // 画像素材なしで使える図形スプライトとフォント
    public static class Shapes
    {
        static Sprite square, circle, triangle;
        static Font font;

        public static Sprite Square
        {
            get
            {
                if (square == null) square = CreateSprite(4, (u, v) => 1f);
                return square;
            }
        }

        public static Sprite Circle
        {
            get
            {
                if (circle == null)
                {
                    circle = CreateSprite(64, (u, v) =>
                    {
                        float d = Vector2.Distance(new Vector2(u, v), new Vector2(0.5f, 0.5f));
                        return Mathf.Clamp01((0.5f - d) * 64f);
                    });
                }
                return circle;
            }
        }

        // 右向きの三角形(▶)
        public static Sprite Triangle
        {
            get
            {
                if (triangle == null)
                {
                    triangle = CreateSprite(64, (u, v) =>
                    {
                        float halfHeight = 0.5f * (1f - u);
                        return Mathf.Clamp01((halfHeight - Mathf.Abs(v - 0.5f)) * 64f);
                    });
                }
                return triangle;
            }
        }

        // 同梱のサブセットフォント(Klee One)。WebGL は OS のフォントに頼れないので、表示する文字はすべてここに入れる(UI-10)
        public static Font Font
        {
            get
            {
                if (font != null) return font;
                font = Resources.Load<Font>("Fonts/FlipRunFont");
                if (font == null)
                {
                    Debug.LogWarning("[FLIP RUN] Fonts/FlipRunFont が見つからないので標準フォントで代用します。tools/fonts/build_font.sh を実行してください");
                    font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
                }
                return font;
            }
        }

        public static SpriteRenderer Rect(Transform parent, string name, Vector2 center, Vector2 size, Color color, int order)
        {
            var sr = NewRenderer(parent, name, Square, color, order);
            sr.transform.localPosition = center;
            sr.transform.localScale = new Vector3(size.x, size.y, 1f);
            return sr;
        }

        public static SpriteRenderer Disc(Transform parent, string name, Vector2 center, float diameter, Color color, int order)
        {
            var sr = NewRenderer(parent, name, Circle, color, order);
            sr.transform.localPosition = center;
            sr.transform.localScale = new Vector3(diameter, diameter, 1f);
            return sr;
        }

        public static SpriteRenderer Arrow(Transform parent, string name, Vector2 center, Vector2 size, Color color, int order)
        {
            var sr = NewRenderer(parent, name, Triangle, color, order);
            sr.transform.localPosition = center;
            sr.transform.localScale = new Vector3(size.x, size.y, 1f);
            return sr;
        }

        public static TextMesh Label(Transform parent, string text, Vector2 position, float height, Color color, int order)
        {
            const int fontSize = 64;
            var go = new GameObject("Label");
            go.transform.SetParent(parent, false);
            go.transform.localPosition = position;
            var tm = go.AddComponent<TextMesh>();
            tm.font = Font;
            tm.text = text;
            tm.fontSize = fontSize;
            tm.characterSize = height * 10f / fontSize;
            tm.anchor = TextAnchor.MiddleCenter;
            tm.alignment = TextAlignment.Center;
            tm.color = color;
            var mr = go.GetComponent<MeshRenderer>();
            mr.sharedMaterial = Font.material;
            mr.sortingOrder = order;
            return tm;
        }

        static SpriteRenderer NewRenderer(Transform parent, string name, Sprite sprite, Color color, int order)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            sr.color = color;
            sr.sortingOrder = order;
            return sr;
        }

        // 1辺 size ピクセル、1 unit 角のスプライトを alpha 関数から作る
        static Sprite CreateSprite(int size, System.Func<float, float, float> alpha)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear,
            };
            var pixels = new Color32[size * size];
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float a = alpha((x + 0.5f) / size, (y + 0.5f) / size);
                    pixels[y * size + x] = new Color(1f, 1f, 1f, a);
                }
            }
            tex.SetPixels32(pixels);
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), size);
        }
    }
}
