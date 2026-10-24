using UnityEngine;
using UnityEngine.UI;

namespace SkipRun
{
    // スキップ・巻き戻しのページめくり演出(UI-06)。1枚目は直前の画面、2枚目以降は罫線入りの白紙
    public class PageFlipEffect : MonoBehaviour
    {
        GameObject[] pages;
        PageCurlGraphic[,] layers; // [ページ, 影/表/裏]
        Texture2D blankPage, backPage;
        CanvasGroup label;
        Text labelText;
        float elapsed = float.MaxValue;
        float labelTimer;
        bool labelPending;

        public static PageFlipEffect Create(RectTransform parent)
        {
            var go = new GameObject("PageFlip", typeof(RectTransform));
            var rt = (RectTransform)go.transform;
            rt.SetParent(parent, false);
            Stretch(rt);
            var effect = go.AddComponent<PageFlipEffect>();
            effect.Build();
            return effect;
        }

        void Build()
        {
            blankPage = CreatePage(back: false);
            backPage = CreatePage(back: true);
            pages = new GameObject[Tuning.FlipPageCount];
            layers = new PageCurlGraphic[pages.Length, 3];
            // 下のページから作り、ページ 0 をいちばん上に重ねる。1枚の中は 影 → 表 → 裏 の順
            for (int i = pages.Length - 1; i >= 0; i--)
            {
                pages[i] = new GameObject($"Page{i}", typeof(RectTransform));
                var rt = (RectTransform)pages[i].transform;
                rt.SetParent(transform, false);
                Stretch(rt);
                for (int k = 0; k < 3; k++)
                {
                    var layer = new GameObject(((PageCurlGraphic.Layer)k).ToString(), typeof(RectTransform));
                    var lrt = (RectTransform)layer.transform;
                    lrt.SetParent(rt, false);
                    Stretch(lrt);
                    layers[i, k] = layer.AddComponent<PageCurlGraphic>();
                    layers[i, k].raycastTarget = false;
                }
                pages[i].SetActive(false);
            }

            var labelRoot = new GameObject("SeekLabel", typeof(RectTransform));
            var labelRt = (RectTransform)labelRoot.transform;
            labelRt.SetParent(transform, false);
            labelRt.sizeDelta = new Vector2(560f, 160f);
            // 鉛筆で書いたように少し傾ける(色の帯は付けない)
            labelRt.localRotation = Quaternion.Euler(0f, 0f, -4f);
            label = labelRoot.AddComponent<CanvasGroup>();
            label.alpha = 0f;

            labelText = new GameObject("Text", typeof(RectTransform)).AddComponent<Text>();
            labelText.rectTransform.SetParent(labelRt, false);
            labelText.rectTransform.sizeDelta = labelRt.sizeDelta;
            labelText.font = Shapes.Font;
            labelText.fontSize = 120;
            labelText.alignment = TextAnchor.MiddleCenter;
            labelText.horizontalOverflow = HorizontalWrapMode.Overflow;
            // Klee One は行の高さが大きく、枠に収まらないと Unity は文字を丸ごと消すので、はみ出しを許す
            labelText.verticalOverflow = VerticalWrapMode.Overflow;
            labelText.color = Palette.Ink;
            labelText.raycastTarget = false;
        }

        public void Play(Side side, Texture snapshot)
        {
            bool skip = side == Side.Right;
            elapsed = 0f;
            for (int i = 0; i < pages.Length; i++)
            {
                // スキップは右下の角から、巻き戻しは左下の角からめくる
                var face = i == 0 && snapshot != null ? snapshot : blankPage;
                layers[i, 0].Setup(PageCurlGraphic.Layer.Shadow, null, skip);
                layers[i, 1].Setup(PageCurlGraphic.Layer.Front, face, skip);
                layers[i, 2].Setup(PageCurlGraphic.Layer.Back, backPage, skip);
                pages[i].SetActive(true);
            }
            labelText.text = Texts.Get(skip ? "TXT-15" : "TXT-16");
            labelPending = true;
            label.alpha = 0f;
        }

        void Update()
        {
            // RunRules と同じ上限で時間を進め、ゲームが止まっている時間と演出の長さを合わせる
            float dt = Mathf.Min(Time.deltaTime, 1f / 20f);

            if (elapsed < Tuning.FlipEffectDuration)
            {
                elapsed += dt;
                for (int i = 0; i < pages.Length; i++)
                {
                    float p = PageFlip.PageProgress(i, elapsed);
                    for (int k = 0; k < 3; k++) layers[i, k].SetProgress(p);
                    if (p >= 1f) pages[i].SetActive(false);
                }
            }

            if (labelPending && !PageFlip.IsPlaying(elapsed))
            {
                labelPending = false;
                labelTimer = Tuning.SeekTextTime;
            }

            if (labelTimer > 0f)
            {
                labelTimer -= dt;
                float a = Mathf.Clamp01(labelTimer / Tuning.SeekTextTime);
                label.alpha = a;
                // 書かれた瞬間に少し大きく、すぐ落ち着く
                label.transform.localScale = Vector3.one * Mathf.Lerp(1f, 1.15f, Mathf.Pow(a, 6f));
            }
            else
            {
                label.alpha = 0f;
            }
        }

        void OnDestroy()
        {
            if (blankPage != null) Destroy(blankPage);
            if (backPage != null) Destroy(backPage);
        }

        // ノートの白紙のページ(紙の色、罫線、左の余白線)。裏面は少し暗い紙に罫線がうっすら透ける
        public static Texture2D CreatePage(bool back)
        {
            const int width = 256, height = 512, ruleSpacing = 24, marginX = 30;
            var tex = new Texture2D(width, height, TextureFormat.RGBA32, false)
            {
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear,
            };
            Color paper = back ? Palette.Paper * 0.96f : Palette.Paper;
            paper.a = 1f;
            Color32 paper32 = paper;
            Color32 rule = back ? Color.Lerp(paper, Palette.Rule, 0.35f) : Palette.Rule;
            Color32 margin = back ? Color.Lerp(paper, Palette.Margin, 0.35f) : Palette.Margin;
            var pixels = new Color32[width * height];
            for (int y = 0; y < height; y++)
            {
                bool onRule = y % ruleSpacing < 2 && y < height - ruleSpacing;
                for (int x = 0; x < width; x++)
                {
                    bool onMargin = x >= marginX && x < marginX + 2;
                    pixels[y * width + x] = onMargin ? margin : onRule ? rule : paper32;
                }
            }
            tex.SetPixels32(pixels);
            tex.Apply();
            return tex;
        }

        static void Stretch(RectTransform rt)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = rt.offsetMax = Vector2.zero;
        }
    }
}
