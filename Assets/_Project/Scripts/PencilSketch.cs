using System.Collections.Generic;
using UnityEngine;

namespace SkipRun
{
    // 鉛筆の線をいくつも持って LineRenderer で描く(02_design 6.55)。
    // 線の形は動かないので、揺れ方が変わる(コマ番号が変わる)ときだけ描き直す
    public class PencilSketch : MonoBehaviour
    {
        class Stroke
        {
            public List<Vector2> Controls;
            public LineRenderer Line;
            public int Id;
            public float Amp;
        }

        static Material material;

        readonly List<Stroke> strokes = new List<Stroke>();
        readonly List<Vector3> points = new List<Vector3>();
        int drawnFrame = int.MinValue;

        // Sprites/Default は SpriteRenderer が使うので、ビルドにも必ず含まれる
        public static Material Material
        {
            get
            {
                if (material == null) material = new Material(Shader.Find("Sprites/Default"));
                return material;
            }
        }

        // かすれ(grain)ありの線は、細い線をもう1本少しずらして重ねる
        public void AddStroke(List<Vector2> controls, float width, Color color, int order, int id, bool grain = true)
        {
            AddLine(controls, width, color, order, id, Tuning.WobbleAmp);
            if (grain)
            {
                var faint = new Color(color.r, color.g, color.b, color.a * 0.3f);
                AddLine(controls, width * 0.35f, faint, order, id + 1000, Tuning.WobbleAmp * 1.6f);
            }
            drawnFrame = int.MinValue;
        }

        public void Refresh(int boilFrame)
        {
            if (boilFrame == drawnFrame) return;
            drawnFrame = boilFrame;
            foreach (var stroke in strokes)
            {
                PencilLine.Build(stroke.Controls, stroke.Amp, stroke.Id, boilFrame, points);
                stroke.Line.positionCount = points.Count;
                for (int i = 0; i < points.Count; i++) stroke.Line.SetPosition(i, points[i]);
            }
        }

        void AddLine(List<Vector2> controls, float width, Color color, int order, int id, float amp)
        {
            var go = new GameObject("Stroke");
            go.transform.SetParent(transform, false);
            var line = go.AddComponent<LineRenderer>();
            line.useWorldSpace = false;
            line.sharedMaterial = Material;
            line.widthMultiplier = width;
            line.numCapVertices = 3;
            line.numCornerVertices = 2;
            line.startColor = line.endColor = color;
            line.sortingOrder = order;
            line.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            line.receiveShadows = false;
            line.positionCount = 0;
            strokes.Add(new Stroke { Controls = controls, Line = line, Id = id, Amp = amp });
        }
    }
}
