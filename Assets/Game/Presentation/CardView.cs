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
            face.Add(MakeLabel(BoldKeywords(def.Text), "card__text", null));
            face.Add(MakeLabel(TagLine(def), "card__tags", "w-600"));
            // Rarity gem at the bottom.
            var gem = new VisualElement { pickingMode = PickingMode.Ignore, tooltip = Cap(def.Rarity) };
            gem.AddToClassList("card__rarity");
            gem.AddToClassList("is-" + def.Rarity);
            face.Add(gem);

            var cost = MakeLabel(info.Cost.ToString(), "card__badge", "card__cost", "w-700");
            if (info.Cost < def.Cost) cost.AddToClassList("is-reduced");
            else if (info.Cost > def.Cost) cost.AddToClassList("is-raised");
            el.Add(cost);
            if (order >= 0) el.Add(MakeLabel((order + 1).ToString(), "card__badge", "card__order", "w-700"));

            UiFonts.Apply(el);
            return el;
        }

        // Type line: character · direction · card type, e.g. "ELF · ARROW · ATTACK".
        public static string TagLine(CardDef def)
        {
            var parts = new System.Collections.Generic.List<string> { def.Owner };
            parts.AddRange(def.Tags);
            parts.Add(def.Type);
            return string.Join(" · ", parts).ToUpperInvariant();
        }

        static string Cap(string s) => string.IsNullOrEmpty(s) ? s : char.ToUpperInvariant(s[0]) + s.Substring(1);

        // Keywords are shown bold (and in the card's text color).
        static string BoldKeywords(string text)
        {
            foreach (var k in Cards.Keywords)
                text = System.Text.RegularExpressions.Regex.Replace(text, $@"\b{k.Name}\b", $"<b><color=#1B1C1F>{k.Name}</color></b>");
            return text;
        }

        // Keyword explanations beside a zoomed card (null if the card has none).
        public static VisualElement KeywordPanel(CardDef def)
        {
            if (def.Keywords.Length == 0) return null;
            var panel = new VisualElement { pickingMode = PickingMode.Ignore };
            panel.AddToClassList("card__kw");
            foreach (var id in def.Keywords)
            {
                var k = Cards.Keyword(id);
                if (k == null) continue;
                var block = new VisualElement { pickingMode = PickingMode.Ignore };
                block.AddToClassList("card__kw-item");
                if (panel.childCount > 0) block.AddToClassList("card__kw-item--gap");
                block.Add(MakeLabel(k.Name, "card__kw-name", "w-700"));
                block.Add(MakeLabel(k.Text, "card__kw-text", null));
                panel.Add(block);
            }
            UiFonts.Apply(panel);
            return panel;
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
