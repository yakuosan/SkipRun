using System.Collections.Generic;
using UnityEngine;

namespace SkipRun
{
    // ノートの罫線(05_world_and_art の「7. 背景」の1層目)。罫線は横に無限に続くので、カメラに合わせて並べ直すだけでよい
    public class PaperBackground : MonoBehaviour
    {
        const float LineSpacing = 1f;
        const float LineThickness = 0.04f;
        const int Order = -10; // 地面(20)や障害物(5)より奥

        readonly List<SpriteRenderer> lines = new List<SpriteRenderer>();

        public void Refresh(CameraFrame frame)
        {
            int first = Mathf.CeilToInt(frame.Bottom / LineSpacing);
            int count = Mathf.FloorToInt(frame.Top / LineSpacing) - first + 1;
            while (lines.Count < count)
            {
                lines.Add(Shapes.Rect(transform, "Rule", Vector2.zero, Vector2.one, Palette.Rule, Order));
            }

            float width = frame.HalfWidth * 2f + 1f;
            for (int i = 0; i < lines.Count; i++)
            {
                bool visible = i < count;
                lines[i].enabled = visible;
                if (!visible) continue;
                lines[i].transform.localPosition = new Vector3(frame.CenterX, (first + i) * LineSpacing, 0f);
                lines[i].transform.localScale = new Vector3(width, LineThickness, 1f);
            }
        }
    }
}
