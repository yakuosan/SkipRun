using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.UI;

namespace SkipRun.Tests
{
    // 自作の UI 部品の約束ごと。破ると Unity 上で何も描かれない(テストやコンパイルでは気づけない)
    public class UiComponentTests
    {
        [Test]
        public void UI_06_自作のGraphicはCanvasRendererを必ず付ける()
        {
            var graphics = typeof(GameManager).Assembly.GetTypes()
                .Where(t => typeof(Graphic).IsAssignableFrom(t) && !t.IsAbstract).ToList();
            Assert.That(graphics.Count, Is.GreaterThan(0));
            foreach (var type in graphics)
            {
                bool required = type.GetCustomAttributes(typeof(RequireComponent), true)
                    .Cast<RequireComponent>()
                    .Any(r => r.m_Type0 == typeof(CanvasRenderer) || r.m_Type1 == typeof(CanvasRenderer) || r.m_Type2 == typeof(CanvasRenderer));
                Assert.That(required, Is.True, $"{type.Name} に [RequireComponent(typeof(CanvasRenderer))] がない");
            }
        }
    }
}
