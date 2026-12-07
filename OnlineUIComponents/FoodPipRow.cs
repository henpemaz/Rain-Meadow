using System.Collections.Generic;
using UnityEngine;

namespace RainMeadow
{
    public class FoodPipRow
    {
        public List<FSprite> pips = new();
        public List<FSprite> fills = new();
        public FSprite divider;
        public FSprite? quarter;
        public FContainer container;
        public int food;
        public int quarters;
        public int maxFood;
        public int need;
        public float pipScale = 0.5f;
        public float pipGap = 2f;

        public static bool Available =>
            Futile.atlasManager.DoesContainElementWithName("FoodCircleA")
            && Futile.atlasManager.DoesContainElementWithName("FoodCircleB")
            && Futile.atlasManager.DoesContainElementWithName("pixel");

        public FoodPipRow(FContainer parent)
        {
            container = new FContainer();
            parent.AddChild(container);
            divider = new FSprite("pixel") { scaleX = 2f };
            container.AddChild(divider);
            if (Futile.atlasManager.DoesContainElementWithName("QuarterPips1"))
            {
                quarter = new FSprite("QuarterPips1") { isVisible = false };
                container.AddChild(quarter);
            }
            container.alpha = 0f;
            container.isVisible = false;
        }

        public void Set(int maxFood, int need, int food, int quarters, Color color)
        {
            maxFood = Mathf.Max(0, maxFood);
            this.maxFood = maxFood;
            this.need = need;
            this.food = food;
            this.quarters = quarters;

            while (pips.Count < maxFood)
            {
                var pip = new FSprite("FoodCircleA");
                var fill = new FSprite("FoodCircleB");
                container.AddChild(pip);
                container.AddChild(fill);
                pips.Add(pip);
                fills.Add(fill);
                quarter?.MoveToFront();
            }
            while (pips.Count > maxFood)
            {
                pips[pips.Count - 1].RemoveFromContainer();
                pips.RemoveAt(pips.Count - 1);
                fills[fills.Count - 1].RemoveFromContainer();
                fills.RemoveAt(fills.Count - 1);
            }

            for (int i = 0; i < pips.Count; i++)
            {
                pips[i].color = color;
                fills[i].color = color;
                fills[i].isVisible = i < food;
            }

            divider.color = color;

            if (quarter != null)
            {
                quarter.isVisible = quarters >= 1 && quarters <= 3 && food < maxFood;
                if (quarter.isVisible)
                {
                    quarter.SetElementByName("QuarterPips" + quarters);
                    quarter.color = color;
                }
            }
        }

        public void Draw(float rightX, float y, float alpha)
        {
            if (alpha <= 0.001f || pips.Count == 0)
            {
                container.isVisible = false;
                return;
            }

            container.isVisible = true;
            container.alpha = alpha;

            float width = pips[0].element.sourcePixelSize.x * pipScale;
            float spacing = width + pipGap;
            float total = pips.Count * spacing - pipGap;
            float left = rightX - total;

            for (int i = 0; i < pips.Count; i++)
            {
                pips[i].scale = pipScale;
                pips[i].x = left + width / 2f + i * spacing;
                pips[i].y = y;
                fills[i].scale = pipScale;
                fills[i].x = pips[i].x;
                fills[i].y = pips[i].y;
            }

            if (need > 0)
            {
                divider.isVisible = true;
                divider.x = left + Mathf.Min(need, pips.Count) * spacing - pipGap / 2f;
                divider.y = y;
                divider.scaleY = width * 1.4f;
            }
            else
            {
                divider.isVisible = false;
            }

            if (quarter != null && quarter.isVisible && food >= 0 && food < pips.Count)
            {
                quarter.scale = pipScale;
                quarter.x = pips[food].x;
                quarter.y = pips[food].y;
            }
        }

        public void Remove()
        {
            container.RemoveFromContainer();
        }
    }
}
