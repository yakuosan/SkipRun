using UnityEngine;
using UnityEngine.UI;

namespace SkipRun
{
    // 画面UIをすべてコードで組み立てる(素材なしで動かすため)
    public class GameUI : MonoBehaviour
    {
        Text timeText, bestText, coinText, adWarning, missText, resultText, tapToStart, tapToReplay;
        Image[] gaugeCells;
        RectTransform seekFill, seekKnob, bestMarker, missTimerFill;
        GameObject titlePanel, missPanel, gameOverPanel;
        PageFlipEffect pageFlip;

        void Awake()
        {
            var canvas = gameObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = gameObject.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1080f, 1920f);
            // 1080×1920 の範囲が必ず画面に収まるようにする(UI-11)
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;

            var root = (RectTransform)transform;
            pageFlip = PageFlipEffect.Create(root); // HUD より奥
            BuildHud(root);
            BuildTitle(root);
            BuildMiss(root);
            BuildGameOver(root);
        }

        void Update()
        {
            bool blinkOn = Mathf.Repeat(Time.unscaledTime * 1.5f, 1f) < 0.7f;
            tapToStart.enabled = blinkOn;
            tapToReplay.enabled = blinkOn;
        }

        // ---------- 外から呼ぶ API ----------

        public void SetHud(float time, float best, int gauge, int coins, bool adAhead)
        {
            timeText.text = FormatTime(time);
            bestText.text = best > 0f ? Texts.Format("TXT-10", FormatTime(best)) : "";

            for (int i = 0; i < gaugeCells.Length; i++)
            {
                gaugeCells[i].color = i < gauge ? Palette.GaugeOn : new Color(1f, 1f, 1f, 0.6f);
            }
            coinText.text = gauge >= Tuning.GaugeMax ? Texts.Get("TXT-13") : Texts.Format("TXT-12", coins);
            adWarning.enabled = adAhead && Mathf.Repeat(Time.unscaledTime * 3f, 1f) < 0.6f;

            // シークバー:ベスト記録を「動画の長さ」に見立てる
            float total = Mathf.Max(30f, best, time);
            SetAnchorX(seekFill, time / total, true);
            SetAnchorX(seekKnob, time / total, false);
            bestMarker.gameObject.SetActive(best > 0f);
            SetAnchorX(bestMarker, best / total, false);
        }

        public void ShowTitle(bool show) => titlePanel.SetActive(show);

        public void ShowMiss(bool canRewind)
        {
            missPanel.SetActive(true);
            missText.text = canRewind ? Texts.Get("TXT-20") + "\n" + Texts.Get("TXT-21") : Texts.Get("TXT-22");
            missTimerFill.parent.gameObject.SetActive(canRewind);
            SetMissTimer(1f);
        }

        public void HideMiss() => missPanel.SetActive(false);

        public void SetMissTimer(float ratio) => missTimerFill.anchorMax = new Vector2(Mathf.Clamp01(ratio), 1f);

        public void ShowGameOver(float time, float best, bool newBest)
        {
            gameOverPanel.SetActive(true);
            resultText.text = Texts.Format("TXT-31", FormatTime(time)) + "\n" +
                              (newBest ? Texts.Get("TXT-33") : Texts.Format("TXT-32", FormatTime(best)));
        }

        public void HideGameOver() => gameOverPanel.SetActive(false);

        public void PlayPageFlip(Side side, Texture snapshot) => pageFlip.Play(side, snapshot);

        public static string FormatTime(float t)
        {
            int seconds = Mathf.FloorToInt(t);
            return $"{seconds / 60}:{seconds % 60:00}";
        }

        // ---------- 組み立て ----------

        void BuildHud(RectTransform root)
        {
            timeText = NewText(root, "0:00", 96, TextAnchor.UpperLeft, Palette.Ink);
            Place(timeText.rectTransform, new Vector2(0f, 1f), new Vector2(48f, -48f), new Vector2(500f, 110f));
            bestText = NewText(root, "", 40, TextAnchor.UpperLeft, Palette.Ink);
            Place(bestText.rectTransform, new Vector2(0f, 1f), new Vector2(48f, -160f), new Vector2(500f, 60f));

            var gaugeLabel = NewText(root, Texts.Get("TXT-11"), 36, TextAnchor.UpperRight, Palette.Ink);
            Place(gaugeLabel.rectTransform, new Vector2(1f, 1f), new Vector2(-48f, -48f), new Vector2(300f, 50f));
            gaugeCells = new Image[Tuning.GaugeMax];
            for (int i = 0; i < gaugeCells.Length; i++)
            {
                gaugeCells[i] = NewImage(root, Shapes.Square, Color.white);
                float x = -48f - (Tuning.GaugeMax - 1 - i) * 90f;
                Place(gaugeCells[i].rectTransform, new Vector2(1f, 1f), new Vector2(x, -105f), new Vector2(78f, 36f));
            }
            coinText = NewText(root, "", 36, TextAnchor.UpperRight, Palette.Ink);
            Place(coinText.rectTransform, new Vector2(1f, 1f), new Vector2(-48f, -155f), new Vector2(400f, 50f));

            adWarning = NewText(root, Texts.Get("TXT-14"), 48, TextAnchor.MiddleCenter, Palette.SeekRed);
            Place(adWarning.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -300f), new Vector2(1000f, 80f));

            // 画面下のシークバー
            var bar = NewImage(root, Shapes.Square, new Color(1f, 1f, 1f, 0.6f)).rectTransform;
            bar.anchorMin = new Vector2(0f, 0f);
            bar.anchorMax = new Vector2(1f, 0f);
            bar.pivot = new Vector2(0.5f, 0f);
            bar.offsetMin = new Vector2(48f, 60f);
            bar.offsetMax = new Vector2(-48f, 74f);

            seekFill = NewImage(bar, Shapes.Square, Palette.SeekRed).rectTransform;
            seekFill.anchorMin = Vector2.zero;
            seekFill.anchorMax = new Vector2(0f, 1f);
            seekFill.offsetMin = seekFill.offsetMax = Vector2.zero;

            bestMarker = NewImage(bar, Shapes.Square, Palette.Ink).rectTransform;
            Place(bestMarker, new Vector2(0f, 0.5f), Vector2.zero, new Vector2(6f, 34f), new Vector2(0.5f, 0.5f));
            seekKnob = NewImage(bar, Shapes.Circle, Palette.SeekRed).rectTransform;
            Place(seekKnob, new Vector2(0f, 0.5f), Vector2.zero, new Vector2(40f, 40f), new Vector2(0.5f, 0.5f));
        }

        void BuildTitle(RectTransform root)
        {
            titlePanel = NewPanel(root, new Color(1f, 1f, 1f, 0.55f));
            var t = titlePanel.transform;
            var title = NewText(t, Texts.Get("TXT-01"), 150, TextAnchor.MiddleCenter, Palette.Ink);
            Place(title.rectTransform, Center, new Vector2(0f, 400f), new Vector2(1000f, 200f), Center);
            var subtitle = NewText(t, Texts.Get("TXT-02"), 48, TextAnchor.MiddleCenter, Palette.Ink);
            Place(subtitle.rectTransform, Center, new Vector2(0f, 290f), new Vector2(1000f, 70f), Center);
            var howTo = NewText(t, Texts.Get("TXT-03"), 40, TextAnchor.MiddleCenter, Palette.Ink);
            Place(howTo.rectTransform, Center, new Vector2(0f, 80f), new Vector2(1000f, 320f), Center);
            tapToStart = NewText(t, Texts.Get("TXT-04"), 64, TextAnchor.MiddleCenter, Palette.SeekRed);
            Place(tapToStart.rectTransform, Center, new Vector2(0f, -250f), new Vector2(1000f, 100f), Center);
        }

        void BuildMiss(RectTransform root)
        {
            missPanel = NewPanel(root, new Color(0f, 0f, 0f, 0.35f));
            var t = missPanel.transform;

            // 一時停止アイコン(||)
            for (int i = 0; i < 2; i++)
            {
                var bar = NewImage(t, Shapes.Square, Color.white);
                Place(bar.rectTransform, Center, new Vector2(i == 0 ? -32f : 32f, 220f), new Vector2(36f, 120f), Center);
            }
            missText = NewText(t, "", 56, TextAnchor.MiddleCenter, Color.white);
            Place(missText.rectTransform, Center, new Vector2(0f, 30f), new Vector2(1000f, 200f), Center);

            var timerBg = NewImage(t, Shapes.Square, new Color(1f, 1f, 1f, 0.3f)).rectTransform;
            Place(timerBg, Center, new Vector2(0f, -120f), new Vector2(600f, 16f), Center);
            missTimerFill = NewImage(timerBg, Shapes.Square, Color.white).rectTransform;
            missTimerFill.anchorMin = Vector2.zero;
            missTimerFill.anchorMax = Vector2.one;
            missTimerFill.offsetMin = missTimerFill.offsetMax = Vector2.zero;

            missPanel.SetActive(false);
        }

        void BuildGameOver(RectTransform root)
        {
            gameOverPanel = NewPanel(root, new Color(0f, 0f, 0f, 0.45f));
            var t = gameOverPanel.transform;
            var title = NewText(t, Texts.Get("TXT-30"), 120, TextAnchor.MiddleCenter, Color.white);
            Place(title.rectTransform, Center, new Vector2(0f, 260f), new Vector2(1000f, 160f), Center);
            resultText = NewText(t, "", 60, TextAnchor.MiddleCenter, Color.white);
            Place(resultText.rectTransform, Center, new Vector2(0f, 50f), new Vector2(1000f, 200f), Center);
            tapToReplay = NewText(t, Texts.Get("TXT-34"), 64, TextAnchor.MiddleCenter, Palette.Coin);
            Place(tapToReplay.rectTransform, Center, new Vector2(0f, -200f), new Vector2(1000f, 100f), Center);
            gameOverPanel.SetActive(false);
        }

        // ---------- UI ヘルパー ----------

        static readonly Vector2 Center = new Vector2(0.5f, 0.5f);

        static RectTransform NewRect(string name, Transform parent)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            return (RectTransform)go.transform;
        }

        static Image NewImage(Transform parent, Sprite sprite, Color color)
        {
            var image = NewRect("Image", parent).gameObject.AddComponent<Image>();
            image.sprite = sprite;
            image.color = color;
            image.raycastTarget = false;
            return image;
        }

        static Text NewText(Transform parent, string text, int size, TextAnchor align, Color color)
        {
            var label = NewRect("Text", parent).gameObject.AddComponent<Text>();
            label.font = Shapes.Font;
            label.text = text;
            label.fontSize = size;
            label.alignment = align;
            label.color = color;
            label.horizontalOverflow = HorizontalWrapMode.Overflow;
            label.verticalOverflow = VerticalWrapMode.Overflow;
            label.raycastTarget = false;
            return label;
        }

        static GameObject NewPanel(Transform parent, Color color)
        {
            var image = NewImage(parent, null, color);
            var rt = image.rectTransform;
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = rt.offsetMax = Vector2.zero;
            return image.gameObject;
        }

        // anchor の位置に pivot を合わせて置く(pivot 省略時は anchor と同じ)
        static void Place(RectTransform rt, Vector2 anchor, Vector2 position, Vector2 size, Vector2? pivot = null)
        {
            rt.anchorMin = rt.anchorMax = anchor;
            rt.pivot = pivot ?? anchor;
            rt.anchoredPosition = position;
            rt.sizeDelta = size;
        }

        static void SetAnchorX(RectTransform rt, float x, bool maxOnly)
        {
            x = Mathf.Clamp01(x);
            if (maxOnly)
            {
                rt.anchorMax = new Vector2(x, rt.anchorMax.y);
                return;
            }
            rt.anchorMin = new Vector2(x, rt.anchorMin.y);
            rt.anchorMax = new Vector2(x, rt.anchorMax.y);
        }
    }
}
