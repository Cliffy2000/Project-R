// Card elements (ui.js renderHand markup). A card is a container: its shadows and
// selection ring are drawn behind a face that carries the background and text.

using AdvDeck.Core;
using UnityEngine.UIElements;

namespace AdvDeck.Presentation
{
    public sealed class CardInfo
    {
        public int Uid;
        public CardDef Def;
        public int Cost;       // effective cost when rendered
        public int Order = -1; // position in the queued sequence, -1 if not queued

        public CardInfo With(int order) { var c = (CardInfo)MemberwiseClone(); c.Order = order; return c; }
    }

    public static class CardView
    {
        public static VisualElement Build(CardInfo info, bool ghost)
        {
            var def = info.Def;
            int order = info.Order;
            var el = new VisualElement { name = "card", userData = info };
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
            // An upgraded card's + shows in the accent color.
            string name = def.IsUpgraded && def.Name.EndsWith("+") ? def.Name.Substring(0, def.Name.Length - 1) + "<color=#F2A65A>+</color>" : def.Name;
            face.Add(MakeLabel(name, "card__name", "w-700"));
            face.Add(MakeLabel(def.Text, "card__text", null));
            face.Add(MakeLabel(TagLine(def), "card__tags", "w-600"));

            var cost = MakeLabel(info.Cost.ToString(), "card__badge", "card__cost", "w-700");
            if (info.Cost < def.Cost) cost.AddToClassList("is-reduced");
            else if (info.Cost > def.Cost) cost.AddToClassList("is-raised");
            el.Add(cost);
            if (order >= 0) el.Add(MakeLabel((order + 1).ToString(), "card__badge", "card__order", "w-700"));

            UiFonts.Apply(el);
            return el;
        }

        // Footer tag line: owner and tags, e.g. "ELF · ARROW" (uppercased like the CSS).
        public static string TagLine(CardDef def)
        {
            var parts = new System.Collections.Generic.List<string>();
            if (!string.IsNullOrEmpty(def.Owner) && def.Owner != Owners.Neutral) parts.Add(def.Owner);
            parts.AddRange(def.Tags);
            return string.Join(" · ", parts).ToUpperInvariant();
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
