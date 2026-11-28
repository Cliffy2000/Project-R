// Card elements (ui.js renderHand markup). A card is a container: its shadows and
// selection ring are drawn behind a face that carries the background and text.

using AdvDeck.Core;
using UnityEngine.UIElements;

namespace AdvDeck.Presentation
{
    public sealed class CardInfo
    {
        public int Uid;
        public int Order = -1; // position in the queued sequence, -1 if not queued
    }

    public static class CardView
    {
        public static VisualElement Build(Card card, int order, bool ghost)
        {
            var def = card.Def;
            var el = new VisualElement { name = "card", userData = new CardInfo { Uid = card.Uid, Order = order } };
            el.AddToClassList("card");

            if (ghost)
            {
                el.AddToClassList("card--ghost");
                el.pickingMode = PickingMode.Ignore;
                AddShadow(el, "card__shadow--drag", 26f, 44f, 0.45f);
                AddShadow(el, "card__shadow--board", 3f, 8f, 0.28f);
            }
            else
            {
                AddShadow(el, "card__shadow--rest", 8f, 22f, 0.32f);
                AddShadow(el, "card__shadow--hover", 18f, 32f, 0.4f);
                AddShadow(el, "card__shadow--selhover", 20f, 34f, 0.42f);
            }

            var ring = new VisualElement { pickingMode = PickingMode.Ignore };
            ring.AddToClassList("card__ring");
            el.Add(ring);

            var face = new VisualElement { pickingMode = PickingMode.Ignore };
            face.AddToClassList("card__face");
            el.Add(face);
            face.Add(MakeLabel(def.Name, "card__name", "w-700"));
            face.Add(MakeLabel(def.Text, "card__text", null));

            el.Add(MakeLabel(def.Cost.ToString(), "card__badge", "card__cost", "w-700"));
            if (order >= 0) el.Add(MakeLabel((order + 1).ToString(), "card__badge", "card__order", "w-700"));

            UiFonts.Apply(el);
            return el;
        }

        public static int UidOf(VisualElement el) => (el.userData as CardInfo)?.Uid ?? -1;

        // Played on its own, not as part of the queue.
        public static void RemoveOrderBadge(VisualElement el)
        {
            el.Query(className: "card__order").ToList().ForEach(b => b.RemoveFromHierarchy());
        }

        static void AddShadow(VisualElement el, string cls, float offsetY, float blur, float alpha)
        {
            var s = new SoftShadow(offsetY, blur, alpha, 14f);
            s.AddToClassList("card__shadow");
            s.AddToClassList(cls);
            el.Add(s);
        }

        static Label MakeLabel(string text, params string[] classes)
        {
            var l = new Label(text) { pickingMode = PickingMode.Ignore };
            foreach (var c in classes) if (c != null) l.AddToClassList(c);
            return l;
        }
    }
}
