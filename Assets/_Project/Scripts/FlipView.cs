using System.Collections.Generic;
using UnityEngine;

namespace SkipRun
{
    // 主人公フリップの描画(02_design 6.5)。関節は FlipRig、線の揺れは PencilLine が決め、ここは LineRenderer に渡すだけ
    public class FlipView : MonoBehaviour
    {
        const int OrderFar = 9, OrderScarf = 10, OrderTorso = 11, OrderHeadFill = 12, OrderNear = 13, OrderFace = 14;
        const float FarAlpha = 0.5f;

        // 1本の鉛筆の線 = 太い線 + かすれ用の細い線
        class Stroke
        {
            public LineRenderer Main, Grain;
            public int Id;
        }

        readonly List<Stroke> strokes = new List<Stroke>();
        readonly List<Renderer> renderers = new List<Renderer>();
        readonly List<(LineRenderer line, Color color)> lineColors = new List<(LineRenderer, Color)>();
        readonly List<(SpriteRenderer sprite, Color color)> spriteColors = new List<(SpriteRenderer, Color)>();
        float alpha = 1f;
        bool ghost;
        readonly List<Vector2> controls = new List<Vector2>();
        readonly List<Vector3> points = new List<Vector3>();
        readonly Vector2[] scarf = new Vector2[Tuning.ScarfSegments + 1];

        Material material;
        Stroke legFar, armFar, torso, head, legNear, armNear, scarfInk, spiral;
        Stroke[] crossEyes;
        LineRenderer scarfBand, scarfTail;
        SpriteRenderer headFill, eyeBack, eyeFront;

        FlipPose pose = FlipPoses.Idle;
        ScarfWeights scarfWeights = ScarfWeights.Only(ScarfShape.Hang);
        float runPhase;

        void Awake()
        {
            // Sprites/Default は SpriteRenderer が使うので、ビルドにも必ず含まれる
            material = new Material(Shader.Find("Sprites/Default"));
            float w = FlipRig.LineWidth;

            legFar = NewStroke("LegFar", w, OrderFar, FarAlpha);
            armFar = NewStroke("ArmFar", w * 0.9f, OrderFar, FarAlpha);
            scarfTail = NewLine("ScarfTail", 0.1f, WithAlpha(Palette.Block, 0.9f), OrderScarf);
            scarfBand = NewLine("ScarfBand", 0.11f, WithAlpha(Palette.Block, 0.9f), OrderScarf);
            scarfInk = NewStroke("ScarfInk", 0.02f, OrderScarf, 0.6f);
            torso = NewStroke("Torso", w, OrderTorso, 1f);
            headFill = Shapes.Disc(transform, "HeadFill", Vector2.zero, FlipRig.HeadRadius * 2f, Palette.Paper, OrderHeadFill);
            head = NewStroke("Head", w * 0.9f, OrderNear, 1f);
            eyeBack = Shapes.Disc(transform, "EyeBack", Vector2.zero, 0.06f, Palette.Ink, OrderFace);
            eyeFront = Shapes.Disc(transform, "EyeFront", Vector2.zero, 0.06f, Palette.Ink, OrderFace);
            crossEyes = new Stroke[4];
            for (int i = 0; i < crossEyes.Length; i++) crossEyes[i] = NewStroke("CrossEye", 0.025f, OrderFace, 1f);
            spiral = NewStroke("Spiral", 0.025f, OrderFace, 1f);
            legNear = NewStroke("LegNear", w, OrderNear, 1f);
            armNear = NewStroke("ArmNear", w * 0.9f, OrderNear, 1f);

            renderers.AddRange(GetComponentsInChildren<Renderer>());
            foreach (var r in renderers)
            {
                if (r is LineRenderer line) lineColors.Add((line, line.startColor));
                else if (r is SpriteRenderer sprite) spriteColors.Add((sprite, sprite.color));
            }
        }

        // 巻き戻しの残像(FX-09):マフラーと線のかすれを描かず、体の線だけにする
        public void MakeGhost() => ghost = true;

        // 全体の不透明度(巻き戻しの残像に使う、FX-09)
        public void SetAlpha(float value)
        {
            if (Mathf.Approximately(alpha, value)) return;
            alpha = value;
            foreach (var (line, color) in lineColors) line.startColor = line.endColor = new Color(color.r, color.g, color.b, color.a * value);
            foreach (var (sprite, color) in spriteColors) sprite.color = new Color(color.r, color.g, color.b, color.a * value);
        }

        void OnDestroy()
        {
            if (material != null) Destroy(material);
        }

        public void Animate(float dt, FlipPoseKind kind, float runSpeed, bool blink, float time)
        {
            if (kind == FlipPoseKind.Run) runPhase += dt * runSpeed * Tuning.RunCycleRate;
            // 巻き戻しは足を逆回しにする。止まっていても回るように、最低でも走り始めの速さで速めに回す(FX-09)
            if (kind == FlipPoseKind.Rewind) runPhase -= dt * Mathf.Max(runSpeed, Tuning.BaseSpeed) * Tuning.RunCycleRate * 1.8f;
            float blend = 1f - Mathf.Exp(-Tuning.PoseBlendRate * dt);
            pose = FlipPose.Lerp(pose, FlipPoses.Get(kind, runPhase), blend);
            scarfWeights = ScarfWeights.Lerp(scarfWeights, ScarfWeights.For(kind), blend);

            var j = FlipRig.Solve(pose);
            int frame = PencilLine.BoilFrame(time);

            Draw(legFar, frame, j.Hip, j.KneeFar, j.FootFar);
            Draw(armFar, frame, j.Shoulder, j.ElbowFar, j.HandFar);
            DrawScarf(j, frame, time);
            Draw(torso, frame, j.Hip, j.Neck);
            DrawHead(j, frame, kind == FlipPoseKind.Miss);
            Draw(legNear, frame, j.Hip, j.KneeNear, j.FootNear);
            Draw(armNear, frame, j.Shoulder, j.ElbowNear, j.HandNear);

            // 無敵中の点滅(VISUAL-03)。光過敏に配慮して 1秒に BlinkPerSecond 回まで(A11Y-03)
            bool visible = !blink || Mathf.Repeat(time * Tuning.BlinkPerSecond, 1f) < 0.5f;
            if (visible) ApplyVisibility(kind == FlipPoseKind.Miss);
            else foreach (var r in renderers) r.enabled = false;
        }

        void DrawScarf(FlipJoints j, int frame, float time)
        {
            FlipScarf.Solve(j.Neck, scarfWeights, time, scarf);
            controls.Clear();
            controls.AddRange(scarf);
            SetLine(scarfTail, controls, 50, frame, Tuning.WobbleAmp);
            SetLine(scarfInk.Main, controls, scarfInk.Id, frame, Tuning.WobbleAmp * 0.7f);
            scarfInk.Grain.positionCount = 0;

            var across = FlipRig.Up(pose.Lean + 90f) * 0.09f;
            controls.Clear();
            controls.Add(j.Neck - across);
            controls.Add(j.Neck + across);
            SetLine(scarfBand, controls, 51, frame, Tuning.WobbleAmp);
        }

        void DrawHead(FlipJoints j, int frame, bool miss)
        {
            headFill.transform.localPosition = j.Head;

            // 少し行き過ぎて閉じる手描きの丸。半径もコマごとにわずかに揺らす
            controls.Clear();
            float start = PencilLine.Noise(head.Id, 0, frame, 2) * 180f;
            for (int a = 0; a <= 385; a += 25)
            {
                float r = FlipRig.HeadRadius * (1f + 0.03f * PencilLine.Noise(head.Id, a, frame, 3));
                float rad = (start + a) * Mathf.Deg2Rad;
                controls.Add(j.Head + new Vector2(Mathf.Cos(rad), Mathf.Sin(rad)) * r);
            }
            SetStroke(head, frame);

            var forward = FlipRig.Up(pose.Lean + 90f);
            var up = FlipRig.Up(pose.Lean);
            var eye1 = j.Head + forward * (0.25f * FlipRig.HeadRadius) + up * (0.12f * FlipRig.HeadRadius);
            var eye2 = j.Head + forward * (0.62f * FlipRig.HeadRadius) + up * (0.12f * FlipRig.HeadRadius);
            eyeBack.transform.localPosition = eye1;
            eyeFront.transform.localPosition = eye2;

            if (!miss) return;
            // ミス:目が「×」になり、頭の上にぐるぐる
            const float s = 0.035f;
            DrawCross(crossEyes[0], crossEyes[1], eye1, s, frame);
            DrawCross(crossEyes[2], crossEyes[3], eye2, s, frame);
            controls.Clear();
            var center = j.Head + up * (FlipRig.HeadRadius + 0.22f);
            for (int a = 0; a < 15; a++)
            {
                controls.Add(center + new Vector2(Mathf.Cos(a * 0.5f + frame) * 0.02f * a, Mathf.Sin(a * 0.5f + frame) * 0.012f * a));
            }
            SetStroke(spiral, frame);
        }

        void DrawCross(Stroke a, Stroke b, Vector2 c, float s, int frame)
        {
            Draw(a, frame, c + new Vector2(-s, s), c + new Vector2(s, -s));
            Draw(b, frame, c + new Vector2(-s, -s), c + new Vector2(s, s));
        }

        void ApplyVisibility(bool miss)
        {
            foreach (var r in renderers) r.enabled = true;
            eyeBack.enabled = eyeFront.enabled = !miss;
            foreach (var cross in crossEyes) cross.Main.enabled = cross.Grain.enabled = miss;
            spiral.Main.enabled = spiral.Grain.enabled = miss;
            if (!ghost) return;
            scarfTail.enabled = scarfBand.enabled = scarfInk.Main.enabled = false;
            foreach (var stroke in strokes) stroke.Grain.enabled = false;
        }

        // ---------- 線を引く ----------

        void Draw(Stroke stroke, int frame, params Vector2[] joints)
        {
            controls.Clear();
            controls.AddRange(joints);
            SetStroke(stroke, frame);
        }

        void SetStroke(Stroke stroke, int frame)
        {
            SetLine(stroke.Main, controls, stroke.Id, frame, Tuning.WobbleAmp);
            SetLine(stroke.Grain, controls, stroke.Id + 1000, frame, Tuning.WobbleAmp * 1.6f);
        }

        void SetLine(LineRenderer line, List<Vector2> source, int id, int frame, float amp)
        {
            PencilLine.Build(source, amp, id, frame, points);
            line.positionCount = points.Count;
            for (int i = 0; i < points.Count; i++) line.SetPosition(i, points[i]);
        }

        Stroke NewStroke(string name, float width, int order, float alpha)
        {
            var stroke = new Stroke
            {
                Id = strokes.Count * 7 + 1,
                Main = NewLine(name, width, WithAlpha(Palette.Ink, alpha), order),
                Grain = NewLine(name + "Grain", width * 0.35f, WithAlpha(Palette.Ink, alpha * 0.3f), order),
            };
            strokes.Add(stroke);
            return stroke;
        }

        LineRenderer NewLine(string name, float width, Color color, int order)
        {
            var go = new GameObject(name);
            go.transform.SetParent(transform, false);
            var line = go.AddComponent<LineRenderer>();
            line.useWorldSpace = false;
            line.sharedMaterial = material;
            line.widthMultiplier = width;
            line.numCapVertices = 4;
            line.numCornerVertices = 3;
            line.startColor = line.endColor = color;
            line.sortingOrder = order;
            line.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            line.receiveShadows = false;
            line.positionCount = 0;
            return line;
        }

        static Color WithAlpha(Color c, float a) => new Color(c.r, c.g, c.b, a);
    }
}
