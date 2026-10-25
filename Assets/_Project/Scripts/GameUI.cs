using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace SkipRun
{
    // 画面の UI をコードで組み立てる。パラパラ漫画の世界観に合わせ、線は鉛筆、塗りは紙と蛍光ペン(02_design 6.58)
    public class GameUI : MonoBehaviour
    {
        const float LineWidth = 5f;
        const float AdWiggleDegrees = 4f;
        const float AdWiggleHz = 2f;
        const float BlinkHz = 1.5f; // A11Y-03 の上限(3回/秒)より十分ゆっくり

        Text timeText, bestText, coinText, missTitle, missHint, noGaugeText, resultText, tapToStart, tapToReplay;
        GameObject[] gaugeFull, gaugeEmpty;
        RectTransform strip, bookmark, currentMark, adWarning, adNote;
        FlipbookEdgeGraphic edges;
        UIPencilLine stripBase, missTimerLine;
        PageCurlGraphic missCurlShadow, missCurlBack;
        GameObject titlePanel, missPanel, gameOverPanel;
        PageFlipEffect pageFlip;
        Canvas canvas;
        CanvasScaler scaler;
        Texture2D backPage;
        float stripWidth = -1f;
        bool missCanRewind;
        int nextLineId = 5000;

        // 手触りの演出(FX-03, 04, 06, 07)
        const float CoinPopTime = 0.2f, GaugePopTime = 0.3f, CardSettleTime = 0.35f, HanamaruTime = 0.6f;
        static readonly Color[] ConfettiColors = { Palette.Coin, Palette.Block, Palette.GaugeOn, Palette.SkipBlue, Palette.Ad };
        RectTransform[] gaugeCells;
        float[] gaugePopAt;
        float coinPopAt = -99f, resultAt = -99f;
        bool newBestShown;
        RectTransform resultCard;
        UIPencilLine hanamaru;
        Image[] confetti;

        // 初めて遊ぶ人への案内(ONB-02〜05)
        const float RingHz = 1.5f, GaugeToastTime = 2f;
        RectTransform jumpHint, skipHint, rewindHint;
        RectTransform[] skipRings, rewindRings;
        Text gaugeToast;
        float gaugeToastAt = -99f;

        void Awake()
        {
            canvas = gameObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            scaler = gameObject.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            // 基準解像度の範囲が必ず画面に収まるようにする。縦長と横長で基準を切り替える(UI-11)
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
            UpdateReferenceResolution();

            backPage = PageFlipEffect.CreatePage(back: true);
            var root = (RectTransform)transform;
            pageFlip = PageFlipEffect.Create(root); // HUD より奥
            BuildHud(root);
            BuildTitle(root);
            BuildMiss(root);
            BuildGameOver(root);
            BuildHints(root); // 巻き戻しの案内はミス画面の中に置くので、ミス画面を作った後に作る
        }

        void OnDestroy()
        {
            if (backPage != null) Destroy(backPage);
        }

        void Update()
        {
            UpdateReferenceResolution();
            float t = Time.unscaledTime;
            bool blinkOn = Mathf.Repeat(t * BlinkHz, 1f) < 0.7f;
            tapToStart.enabled = blinkOn;
            tapToReplay.enabled = blinkOn;

            // AD 警告の付せんは点滅させず、小さく揺らす(UI-04、A11Y-03)
            adNote.localRotation = Quaternion.Euler(0f, 0f, 45f + AdWiggleDegrees * Mathf.Sin(t * AdWiggleHz * Mathf.PI * 2f));

            AnimateFx(t);

            // ミス画面の左下の角がゆっくりめくれかける(UI-07)
            if (missPanel.activeSelf && missCanRewind)
            {
                float curl = HudMath.MissCurl(t);
                missCurlShadow.SetProgress(curl);
                missCurlBack.SetProgress(curl);
            }
        }

        // Canvas が実際に描いている範囲の比率を使う(Screen ではなく。確認ツールでカメラに描かせたときも正しくなる)
        void UpdateReferenceResolution()
        {
            var rect = canvas.pixelRect;
            if (rect.height <= 0f) return;
            scaler.referenceResolution = HudMath.ReferenceResolution(rect.width / rect.height);
        }

        // ---------- 外から呼ぶ API ----------

        public void SetHud(float time, float best, int gauge, int coins, bool adAhead)
        {
            timeText.text = FormatTime(time);
            bestText.text = best > 0f ? Texts.Format("TXT-10", FormatTime(best)) : "";

            for (int i = 0; i < gaugeFull.Length; i++)
            {
                gaugeFull[i].SetActive(i < gauge);
                gaugeEmpty[i].SetActive(i >= gauge);
            }
            coinText.text = gauge >= Tuning.GaugeMax ? Texts.Get("TXT-13") : Texts.Format("TXT-12", coins);
            adWarning.gameObject.SetActive(adAhead);

            // パラパラ漫画の束の小口(UI-03)
            float width = strip.rect.width;
            if (!Mathf.Approximately(width, stripWidth))
            {
                stripWidth = width;
                stripBase.SetPath(new[] { new Vector2(-width * 0.5f, -18f), new Vector2(width * 0.5f, -18f) }, 4f, 4001);
            }
            var progress = HudMath.Progress(time, best);
            edges.SetProgress(progress.Time);
            SetAnchorX(currentMark, progress.Time);
            bookmark.gameObject.SetActive(progress.ShowBest);
            SetAnchorX(bookmark, progress.Best);
        }

        public void ShowTitle(bool show) => titlePanel.SetActive(show);

        public void ShowMiss(bool canRewind)
        {
            missCanRewind = canRewind;
            missPanel.SetActive(true);
            missTitle.gameObject.SetActive(canRewind);
            missHint.gameObject.SetActive(canRewind);
            missTimerLine.gameObject.SetActive(canRewind);
            noGaugeText.gameObject.SetActive(!canRewind);
            missCurlShadow.gameObject.SetActive(canRewind);
            missCurlBack.gameObject.SetActive(canRewind);
            missCurlShadow.Setup(PageCurlGraphic.Layer.Shadow, null, curlFromRight: false, HudMath.MissCurlRadius);
            missCurlBack.Setup(PageCurlGraphic.Layer.Back, backPage, curlFromRight: false, HudMath.MissCurlRadius);
            SetMissTimer(1f);
        }

        public void HideMiss() => missPanel.SetActive(false);

        public void SetMissTimer(float ratio) => missTimerLine.SetDrawRatio(ratio);

        public void ShowGameOver(float time, float best, bool newBest)
        {
            gameOverPanel.SetActive(true);
            resultAt = Time.unscaledTime;
            newBestShown = newBest;
            hanamaru.gameObject.SetActive(newBest);
            hanamaru.SetDrawRatio(0f);
            foreach (var c in confetti) c.gameObject.SetActive(newBest);
            resultText.text = Texts.Format("TXT-31", FormatTime(time)) + "\n" +
                              (newBest ? Texts.Get("TXT-33") : Texts.Format("TXT-32", FormatTime(best)));
        }

        public void HideGameOver() => gameOverPanel.SetActive(false);

        public void PopCoin() => coinPopAt = Time.unscaledTime;

        // 出す案内を切り替える。jumpAt はジャンプの案内を出す位置(画面に対する割合)
        public void SetHint(Hint hint, Vector2 jumpAt)
        {
            jumpHint.gameObject.SetActive(hint == Hint.Jump);
            if (hint == Hint.Jump) jumpHint.anchorMin = jumpHint.anchorMax = jumpAt;
            skipHint.gameObject.SetActive(hint == Hint.Skip);
            rewindHint.gameObject.SetActive(hint == Hint.Rewind);
        }

        public void ShowGaugeToast() => gaugeToastAt = Time.unscaledTime;

        public void PopGauge(int index)
        {
            if (index >= 0 && index < gaugePopAt.Length) gaugePopAt[index] = Time.unscaledTime;
        }

        public void PlayPageFlip(Side side, Texture snapshot) => pageFlip.Play(side, snapshot);

        public static string FormatTime(float t)
        {
            int seconds = Mathf.FloorToInt(t);
            return $"{seconds / 60}:{seconds % 60:00}";
        }

        // ---------- HUD ----------

        void BuildHud(RectTransform root)
        {
            timeText = NewText(root, "0:00", 96, TextAnchor.UpperLeft);
            Place(timeText.rectTransform, new Vector2(0f, 1f), new Vector2(48f, -40f), new Vector2(500f, 110f));
            bestText = NewText(root, "", 40, TextAnchor.UpperLeft);
            Place(bestText.rectTransform, new Vector2(0f, 1f), new Vector2(52f, -150f), new Vector2(500f, 60f));

            // ゲージ:角を折ったページ(UI-02)
            var gaugeLabel = NewText(root, Texts.Get("TXT-11"), 34, TextAnchor.UpperRight);
            Place(gaugeLabel.rectTransform, new Vector2(1f, 1f), new Vector2(-48f, -36f), new Vector2(300f, 50f));
            gaugeFull = new GameObject[Tuning.GaugeMax];
            gaugeEmpty = new GameObject[Tuning.GaugeMax];
            gaugeCells = new RectTransform[Tuning.GaugeMax];
            gaugePopAt = new float[Tuning.GaugeMax];
            for (int i = 0; i < Tuning.GaugeMax; i++)
            {
                // 弾ませるときに中心で大きさが変わるよう、ピボットを中心にする
                var cell = NewRect("GaugeCell", root);
                Place(cell, new Vector2(1f, 1f), new Vector2(-48f - (Tuning.GaugeMax - 1 - i) * 90f - 36f, -92f - 36f), new Vector2(72f, 72f), Center);
                gaugeCells[i] = cell;
                gaugePopAt[i] = -99f;
                gaugeFull[i] = BuildDogEar(cell, folded: true);
                gaugeEmpty[i] = BuildDogEar(cell, folded: false);
            }

            // コイン:蛍光イエローの丸と数
            var coinIcon = NewImage(root, Shapes.Circle, Palette.Coin);
            Place(coinIcon.rectTransform, new Vector2(1f, 1f), new Vector2(-300f, -190f), new Vector2(40f, 40f), new Vector2(0.5f, 0.5f));
            coinText = NewText(root, "", 34, TextAnchor.MiddleLeft);
            Place(coinText.rectTransform, new Vector2(1f, 1f), new Vector2(-270f, -190f), new Vector2(240f, 50f), new Vector2(0f, 0.5f));

            BuildAdWarning(root);
            BuildEdgeStrip(root);
        }

        // 紙のアイコン。folded = 角が折れて蛍光ミント、そうでなければ点線の枠だけ
        GameObject BuildDogEar(RectTransform cell, bool folded)
        {
            var group = NewRect(folded ? "Full" : "Empty", cell);
            Stretch(group);
            const float h = 36f, fold = 10f; // 折り目は角から 26 px
            if (folded)
            {
                NewPolygon(group, Palette.Paper, new[] { new Vector2(-h, -h), new Vector2(h, -h), new Vector2(h, fold), new Vector2(fold, h), new Vector2(-h, h) });
                NewPolygon(group, Palette.GaugeOn, new[] { new Vector2(fold, h), new Vector2(fold, fold), new Vector2(h, fold) });
                NewLine(group, new[] { new Vector2(-h, -h), new Vector2(h, -h), new Vector2(h, fold), new Vector2(fold, h), new Vector2(-h, h), new Vector2(-h, -h) }, 4f);
                NewLine(group, new[] { new Vector2(fold, h), new Vector2(fold, fold), new Vector2(h, fold) }, 3f);
            }
            else
            {
                var outline = NewLine(group, new[] { new Vector2(-h, -h), new Vector2(h, -h), new Vector2(h, h), new Vector2(-h, h), new Vector2(-h, -h) }, 3f, dashed: true);
                outline.color = WithAlpha(Palette.Ink, 0.5f);
            }
            return group.gameObject;
        }

        // AD 警告:画面の右端からのぞく付せんの角(UI-04)
        void BuildAdWarning(RectTransform root)
        {
            adWarning = NewRect("AdWarning", root);
            Place(adWarning, new Vector2(1f, 1f), new Vector2(0f, -340f), Vector2.zero, new Vector2(0.5f, 0.5f));
            adNote = NewRect("Note", adWarning);
            adNote.sizeDelta = Vector2.zero;
            const float half = 75f;
            var square = new[] { new Vector2(-half, -half), new Vector2(half, -half), new Vector2(half, half), new Vector2(-half, half) };
            NewPolygon(adNote, Palette.Ad, square);
            NewLine(adNote, new[] { square[0], square[1], square[2], square[3], square[0] }, 4f);
            var text = NewText(adWarning, Texts.Get("TXT-14"), 42, TextAnchor.MiddleRight);
            Place(text.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(-130f, 0f), new Vector2(900f, 60f), new Vector2(1f, 0.5f));
            adWarning.gameObject.SetActive(false);
        }

        // 進み具合:パラパラ漫画の束の小口と、ベストのしおり(UI-03)
        void BuildEdgeStrip(RectTransform root)
        {
            strip = NewRect("FlipbookEdge", root);
            strip.anchorMin = new Vector2(0f, 0f);
            strip.anchorMax = new Vector2(1f, 0f);
            strip.pivot = new Vector2(0.5f, 0f);
            strip.offsetMin = new Vector2(48f, 52f);
            strip.offsetMax = new Vector2(-48f, 88f);

            var edgeRect = NewRect("Edges", strip);
            Stretch(edgeRect);
            edges = edgeRect.gameObject.AddComponent<FlipbookEdgeGraphic>();
            edges.color = Palette.Ink;
            stripBase = NewLine(strip, new Vector2[0], 4f);

            bookmark = NewRect("Bookmark", strip);
            Place(bookmark, new Vector2(0f, 0f), Vector2.zero, Vector2.zero, new Vector2(0.5f, 0f));
            var ribbon = new[] { new Vector2(-9f, -10f), new Vector2(0f, -2f), new Vector2(9f, -10f), new Vector2(9f, 62f), new Vector2(-9f, 62f) };
            NewPolygon(bookmark, Palette.Block, ribbon);
            NewLine(bookmark, new[] { ribbon[0], ribbon[1], ribbon[2], ribbon[3], ribbon[4], ribbon[0] }, 3f);

            currentMark = NewRect("Current", strip);
            Place(currentMark, new Vector2(0f, 0f), Vector2.zero, Vector2.zero, new Vector2(0.5f, 0f));
            NewLine(currentMark, new[] { new Vector2(0f, -6f), new Vector2(0f, 48f) }, 6f);
        }

        // ---------- タイトル・ミス・結果 ----------

        void BuildTitle(RectTransform root)
        {
            titlePanel = NewPanel(root, WithAlpha(Palette.Paper, 0.35f));
            var card = BuildCard(titlePanel.transform, new Vector2(900f, 1000f), 0f);
            Place(NewText(card, Texts.Get("TXT-01"), 150, TextAnchor.MiddleCenter).rectTransform, Center, new Vector2(0f, 330f), new Vector2(860f, 200f), Center);
            Place(NewText(card, Texts.Get("TXT-02"), 48, TextAnchor.MiddleCenter).rectTransform, Center, new Vector2(0f, 220f), new Vector2(860f, 70f), Center);
            Place(NewText(card, Texts.Get("TXT-03"), 40, TextAnchor.MiddleCenter).rectTransform, Center, new Vector2(0f, 10f), new Vector2(860f, 320f), Center);
            tapToStart = NewText(card, Texts.Get("TXT-04"), 64, TextAnchor.MiddleCenter);
            Place(tapToStart.rectTransform, Center, new Vector2(0f, -330f), new Vector2(860f, 100f), Center);
        }

        void BuildMiss(RectTransform root)
        {
            missPanel = NewPanel(root, WithAlpha(Palette.Paper, 0.25f));
            var t = missPanel.transform;

            // 左下の角がめくれかける:影と裏面だけ描き、表面(=止まったゲーム画面)はそのまま見せる
            var shadowRect = NewRect("CurlShadow", t);
            Stretch(shadowRect);
            missCurlShadow = shadowRect.gameObject.AddComponent<PageCurlGraphic>();
            var backRect = NewRect("CurlBack", t);
            Stretch(backRect);
            missCurlBack = backRect.gameObject.AddComponent<PageCurlGraphic>();

            missTitle = NewText(t, Texts.Get("TXT-20"), 96, TextAnchor.MiddleCenter);
            Place(missTitle.rectTransform, Center, new Vector2(0f, 140f), new Vector2(1000f, 130f), Center);
            missHint = NewText(t, Texts.Get("TXT-21"), 44, TextAnchor.MiddleCenter);
            Place(missHint.rectTransform, Center, new Vector2(0f, 30f), new Vector2(1000f, 70f), Center);
            var timerRect = NewRect("Timer", t);
            Place(timerRect, Center, new Vector2(0f, -40f), Vector2.zero, Center);
            missTimerLine = NewLine(timerRect, new[] { new Vector2(-260f, 0f), new Vector2(260f, 0f) }, 7f);
            noGaugeText = NewText(t, Texts.Get("TXT-22"), 72, TextAnchor.MiddleCenter);
            Place(noGaugeText.rectTransform, Center, new Vector2(0f, 60f), new Vector2(1000f, 110f), Center);

            missPanel.SetActive(false);
        }

        void BuildGameOver(RectTransform root)
        {
            gameOverPanel = NewPanel(root, WithAlpha(Palette.Paper, 0.35f));
            // パラパラ漫画の最後のページ(UI-08)
            var card = BuildCard(gameOverPanel.transform, new Vector2(860f, 820f), -2f);
            resultCard = card;
            Place(NewText(card, Texts.Get("TXT-30"), 130, TextAnchor.MiddleCenter).rectTransform, Center, new Vector2(0f, 250f), new Vector2(820f, 170f), Center);
            // ベスト更新の花丸:2行目(TXT-33)のまわりに蛍光ピンクのうずまき(FX-07)。文字の奥に描く
            var hanamaruRect = NewRect("Hanamaru", card);
            Place(hanamaruRect, Center, new Vector2(0f, -28f), Vector2.zero, Center);
            var spiral = new List<Vector2>();
            const float turns = 4f * Mathf.PI + 0.6f;
            for (float a = 0f; a <= turns; a += 0.2f)
            {
                float r = (1f + 0.08f * Mathf.Sin(8f * a)) * (1f + 0.05f * a / turns);
                spiral.Add(new Vector2(Mathf.Cos(a) * 230f * r, Mathf.Sin(a) * 52f * r));
            }
            hanamaru = NewLine(hanamaruRect, spiral, 7f);
            hanamaru.color = WithAlpha(Palette.Block, 0.9f);
            hanamaru.gameObject.SetActive(false);
            resultText = NewText(card, "", 60, TextAnchor.MiddleCenter);
            Place(resultText.rectTransform, Center, new Vector2(0f, 20f), new Vector2(820f, 200f), Center);
            tapToReplay = NewText(card, Texts.Get("TXT-34"), 58, TextAnchor.MiddleCenter);
            Place(tapToReplay.rectTransform, Center, new Vector2(0f, -270f), new Vector2(820f, 90f), Center);

            // ベスト更新の紙の切れはし(FX-07)
            confetti = new Image[12];
            for (int i = 0; i < confetti.Length; i++)
            {
                confetti[i] = NewImage(gameOverPanel.transform, Shapes.Square, ConfettiColors[i % ConfettiColors.Length]);
                confetti[i].rectTransform.sizeDelta = new Vector2(18f, 26f);
                confetti[i].gameObject.SetActive(false);
            }
            gameOverPanel.SetActive(false);
        }

        void AnimateFx(float now)
        {
            // タップする場所の輪:広がっては消える(1 秒に 1.5 回、A11Y-03)
            AnimateRings(skipRings, now);
            AnimateRings(rewindRings, now);
            float toast = 1f - Mathf.Clamp01((now - gaugeToastAt) / GaugeToastTime);
            gaugeToast.enabled = toast > 0f;
            gaugeToast.color = WithAlpha(Palette.Ink, Mathf.Clamp01(toast * 3f));

            // コイン数が一瞬大きくなる(FX-03)
            coinText.rectTransform.localScale = Vector3.one * FxMath.Decay(now - coinPopAt, CoinPopTime, 1.3f);

            // 新しく溜まったゲージのアイコンが弾む(FX-04)
            for (int i = 0; i < gaugeCells.Length; i++)
            {
                gaugeCells[i].localScale = Vector3.one * FxMath.Pop((now - gaugePopAt[i]) / GaugePopTime, 0.6f);
            }

            if (!gameOverPanel.activeSelf) return;
            // 結果のカードが傾いた状態から落ち着く(FX-06)
            float settle = Mathf.Clamp01((now - resultAt) / CardSettleTime);
            float ease = 1f - Mathf.Pow(1f - settle, 3f);
            resultCard.localScale = Vector3.one * Mathf.Lerp(1.1f, 1f, ease);
            resultCard.localRotation = Quaternion.Euler(0f, 0f, Mathf.Lerp(-8f, -2f, ease));

            if (!newBestShown) return;
            // 花丸を描き、紙の切れはしが舞い落ちる(FX-07)
            hanamaru.SetDrawRatio((now - resultAt - CardSettleTime) / HanamaruTime);
            float t = now - resultAt;
            for (int i = 0; i < confetti.Length; i++)
            {
                bool falling = t < FxMath.ConfettiTime;
                confetti[i].gameObject.SetActive(falling);
                if (!falling) continue;
                var p = FxMath.Confetti(i, t, 21);
                var rt = confetti[i].rectTransform;
                rt.anchorMin = rt.anchorMax = p;
                rt.anchoredPosition = Vector2.zero;
                rt.localRotation = Quaternion.Euler(0f, 0f, t * 240f + i * 37f);
            }
        }

        // ---------- 初めて遊ぶ人への案内 ----------

        void BuildHints(RectTransform root)
        {
            // ジャンプ:主人公の頭の上に文字と、主人公を指す下向きの矢印
            jumpHint = NewRect("JumpHint", root);
            Place(jumpHint, Center, Vector2.zero, Vector2.zero, Center);
            var jumpText = NewText(jumpHint, Texts.Get("TXT-40"), 46, TextAnchor.LowerCenter);
            Place(jumpText.rectTransform, Center, new Vector2(0f, 40f), new Vector2(600f, 60f), new Vector2(0.5f, 0f));
            NewLine(jumpHint, new[] { new Vector2(0f, 30f), new Vector2(4f, -20f) }, 5f);
            NewLine(jumpHint, new[] { new Vector2(-16f, -4f), new Vector2(4f, -22f), new Vector2(20f, -2f) }, 5f);
            jumpHint.gameObject.SetActive(false);

            // スキップ:画面の右半分に文字と、タップする場所の輪
            skipHint = NewRect("SkipHint", root);
            Place(skipHint, new Vector2(0.75f, 0.42f), Vector2.zero, Vector2.zero, Center);
            // 文字は輪の中心に揃えると縦長の画面で右端からはみ出すので、右端の余白(48)に合わせて右寄せにする
            var skipText = NewText(skipHint, Texts.Get("TXT-41"), 44, TextAnchor.MiddleRight);
            Place(skipText.rectTransform, Center, new Vector2(1080f * 0.25f - 48f, 160f), new Vector2(900f, 60f), new Vector2(1f, 0.5f));
            skipRings = BuildRings(skipHint);
            skipHint.gameObject.SetActive(false);

            // 巻き戻し:ミス画面の左半分にタップする場所の輪(文字はミス画面の TXT-21 を使う)
            rewindHint = NewRect("RewindHint", missPanel.transform);
            Place(rewindHint, new Vector2(0.25f, 0.42f), Vector2.zero, Vector2.zero, Center);
            rewindRings = BuildRings(rewindHint);
            rewindHint.gameObject.SetActive(false);

            // ゲージ:コイン数の下に短く出す
            gaugeToast = NewText(root, Texts.Get("TXT-43"), 32, TextAnchor.UpperRight);
            Place(gaugeToast.rectTransform, new Vector2(1f, 1f), new Vector2(-48f, -225f), new Vector2(700f, 50f));
            gaugeToast.enabled = false;
        }

        RectTransform[] BuildRings(RectTransform parent)
        {
            var rings = new RectTransform[2];
            for (int r = 0; r < rings.Length; r++)
            {
                rings[r] = NewRect("Ring", parent);
                Place(rings[r], Center, Vector2.zero, Vector2.zero, Center);
                var circle = new List<Vector2>();
                for (int a = 0; a <= 380; a += 20) circle.Add(new Vector2(Mathf.Cos(a * Mathf.Deg2Rad), Mathf.Sin(a * Mathf.Deg2Rad)) * 70f);
                NewLine(rings[r], circle, 5f);
            }
            // 指先の点(輪の中心)
            var dot = NewImage(parent, Shapes.Circle, Palette.Ink);
            Place(dot.rectTransform, Center, Vector2.zero, new Vector2(22f, 22f), Center);
            return rings;
        }

        static void AnimateRings(RectTransform[] rings, float now)
        {
            for (int r = 0; r < rings.Length; r++)
            {
                float p = Mathf.Repeat(now * RingHz + r * 0.5f, 1f);
                rings[r].localScale = Vector3.one * Mathf.Lerp(0.6f, 1.2f, p);
                foreach (var g in rings[r].GetComponentsInChildren<Graphic>()) g.color = WithAlpha(Palette.Ink, 1f - p);
            }
        }

        // 紙のカード:紙の色の四角を鉛筆の枠で囲む。枠は一筆で描いて少し行き過ぎる
        RectTransform BuildCard(Transform parent, Vector2 size, float tilt)
        {
            var card = NewRect("Card", parent);
            Place(card, Center, Vector2.zero, size, Center);
            card.localRotation = Quaternion.Euler(0f, 0f, tilt);
            float w = size.x * 0.5f, h = size.y * 0.5f;
            NewPolygon(card, Palette.Paper, new[] { new Vector2(-w, -h), new Vector2(w, -h), new Vector2(w, h), new Vector2(-w, h) });
            NewLine(card, new[] { new Vector2(-w, h), new Vector2(w, h), new Vector2(w, -h), new Vector2(-w, -h), new Vector2(-w, h), new Vector2(-w + 24f, h) }, LineWidth);
            return card;
        }

        // ---------- UI ヘルパー ----------

        static readonly Vector2 Center = new Vector2(0.5f, 0.5f);

        static RectTransform NewRect(string name, Transform parent)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            return (RectTransform)go.transform;
        }

        static void Stretch(RectTransform rt)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = rt.offsetMax = Vector2.zero;
        }

        // 座標は親の中心からの px
        UIPencilLine NewLine(Transform parent, IEnumerable<Vector2> path, float width, bool dashed = false)
        {
            var rt = NewRect("PencilLine", parent);
            Place(rt, Center, Vector2.zero, Vector2.zero, Center);
            var line = rt.gameObject.AddComponent<UIPencilLine>();
            line.color = Palette.Ink;
            line.SetPath(path, width, nextLineId++ * 31, dashed);
            return line;
        }

        static UIPolygon NewPolygon(Transform parent, Color color, IEnumerable<Vector2> corners)
        {
            var rt = NewRect("Fill", parent);
            Place(rt, Center, Vector2.zero, Vector2.zero, Center);
            var polygon = rt.gameObject.AddComponent<UIPolygon>();
            polygon.color = color;
            polygon.SetCorners(corners);
            return polygon;
        }

        static Image NewImage(Transform parent, Sprite sprite, Color color)
        {
            var image = NewRect("Image", parent).gameObject.AddComponent<Image>();
            image.sprite = sprite;
            image.color = color;
            image.raycastTarget = false;
            return image;
        }

        static Text NewText(Transform parent, string text, int size, TextAnchor align)
        {
            var label = NewRect("Text", parent).gameObject.AddComponent<Text>();
            label.font = Shapes.Font;
            label.text = text;
            label.fontSize = size;
            label.alignment = align;
            label.color = Palette.Ink;
            label.horizontalOverflow = HorizontalWrapMode.Overflow;
            // Klee One は行の高さが大きく、枠に収まらないと文字が丸ごと消えるので、はみ出しを許す
            label.verticalOverflow = VerticalWrapMode.Overflow;
            label.raycastTarget = false;
            return label;
        }

        static GameObject NewPanel(Transform parent, Color color)
        {
            var image = NewImage(parent, null, color);
            Stretch(image.rectTransform);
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

        static void SetAnchorX(RectTransform rt, float x)
        {
            x = Mathf.Clamp01(x);
            rt.anchorMin = new Vector2(x, rt.anchorMin.y);
            rt.anchorMax = new Vector2(x, rt.anchorMax.y);
        }

        static Color WithAlpha(Color c, float a) => new Color(c.r, c.g, c.b, a);
    }
}
