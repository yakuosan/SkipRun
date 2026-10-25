using System.Collections.Generic;
using UnityEngine;

namespace SkipRun
{
    // 背景の落書き(VISUAL-19)と、前のページの裏写り(VISUAL-20)を描く(02_design 6.56)。
    // カメラに映る区画だけを作り、外れたら破棄する
    public class BackgroundView : MonoBehaviour
    {
        const int OrderDoodle = -8;       // 罫線(−10)より手前、コースより奥
        const int OrderShowThrough = -12; // 罫線より奥
        const float DoodleWidth = 0.035f;
        const float ShowThroughWidth = 0.05f;

        class Layer
        {
            public Transform Root;
            public int Index; // 0 = 落書き、1 = 裏写り
            public readonly Dictionary<int, PencilSketch> Slots = new Dictionary<int, PencilSketch>(); // 落書きのない区画は null
            public readonly List<int> RemoveBuffer = new List<int>();
        }

        Layer doodles, showThrough;
        int seed;

        void Awake()
        {
            doodles = NewLayer("Doodles", 0);
            showThrough = NewLayer("ShowThrough", 1);
        }

        // ランが変わったら、そのランのシードで落書きを置き直す(巻き戻しでは変わらない)
        public void Init(int runSeed)
        {
            seed = runSeed;
            Clear(doodles);
            Clear(showThrough);
        }

        public void Refresh(CameraFrame frame, float time)
        {
            int boil = PencilLine.BoilFrame(time);
            // 落書きはページに描かれているので、ワールドにそのまま置く
            Refresh(doodles, frame.Left, frame.Right, boil);
            // 裏写りは奥の層。層ごと動かして、コースより遅く流れて見せる
            float layerX = BackgroundSketch.ShowThroughLayerX(frame.CenterX);
            showThrough.Root.localPosition = new Vector3(layerX, 0f, 0f);
            Refresh(showThrough, frame.Left - layerX, frame.Right - layerX, boil);
        }

        void Refresh(Layer layer, float xMin, float xMax, int boil)
        {
            // 落書きは区画の外に最大 1.8 unit(裏写りの大きさ)はみ出すので、1区画ずつ余分に見る
            int first = Mathf.FloorToInt(xMin / Tuning.DoodleSpacing) - 1;
            int last = Mathf.FloorToInt(xMax / Tuning.DoodleSpacing) + 1;

            layer.RemoveBuffer.Clear();
            foreach (var index in layer.Slots.Keys)
            {
                if (index < first || index > last) layer.RemoveBuffer.Add(index);
            }
            foreach (var index in layer.RemoveBuffer)
            {
                if (layer.Slots[index] != null) Destroy(layer.Slots[index].gameObject);
                layer.Slots.Remove(index);
            }

            for (int i = first; i <= last; i++)
            {
                if (!layer.Slots.ContainsKey(i)) layer.Slots[i] = Build(layer, i);
            }
            foreach (var sketch in layer.Slots.Values)
            {
                if (sketch != null) sketch.Refresh(boil);
            }
        }

        PencilSketch Build(Layer layer, int index)
        {
            if (!BackgroundSketch.Slot(seed, index, layer.Index, out var doodle)) return null;

            var go = new GameObject($"{doodle.Kind} {index}");
            go.transform.SetParent(layer.Root, false);
            var sketch = go.AddComponent<PencilSketch>();
            bool front = layer.Index == 0;
            var color = new Color(Palette.Ink.r, Palette.Ink.g, Palette.Ink.b, front ? Tuning.DoodleAlpha : Tuning.ShowThroughAlpha);
            int id = index * 31 + layer.Index * 7;
            foreach (var stroke in BackgroundSketch.Strokes(doodle))
            {
                // 線の数を減らすため、かすれ線は付けない(6.56)
                sketch.AddStroke(stroke, front ? DoodleWidth : ShowThroughWidth, color, front ? OrderDoodle : OrderShowThrough, id++, grain: false);
            }
            return sketch;
        }

        Layer NewLayer(string name, int index)
        {
            var root = new GameObject(name).transform;
            root.SetParent(transform, false);
            return new Layer { Root = root, Index = index };
        }

        static void Clear(Layer layer)
        {
            foreach (var sketch in layer.Slots.Values)
            {
                if (sketch != null) Destroy(sketch.gameObject);
            }
            layer.Slots.Clear();
        }
    }
}
