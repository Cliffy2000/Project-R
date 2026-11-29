// Card elements (ui.js cardFace, Slay the Spire style). A card is a container: its
// shadows and selection ring are drawn behind a face. The face's painted pieces (frame
// with texture and ornament, rarity ribbon, cost gem, card art, direction emblems) are
// images rendered from the web version's own stylesheet by tools/bake.mjs into
// Resources/CardFace; everything else is laid out here in card-width units like the web
// version's em layout (1em = W / 10). Cards are built at the hand width (W = 150) and
// scaled for the shop and the zoom.

using System.Collections.Generic;
using System.Text.RegularExpressions;
using AdvDeck.Core;
using Unity.Scripting.LifecycleManagement;
using UnityEngine;
using UnityEngine.TextCore.Text;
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

    [NoAutoStaticsCleanup] // texture cache of read-only assets
    public static class CardView
    {
        // Hand card width (CSS px; height is 1.4 W). The panel lays out at 1280 x 720 and is
        // scaled to 1920 x 1080, so six cards and both side panels fit side by side at 132.
        public const float W = 132f;
        const float Bake = 450f;     // width the face pieces were rendered at (tools/bake.mjs)

        static readonly Dictionary<string, Texture2D> Tex = new Dictionary<string, Texture2D>();

        static Texture2D T(string name)
        {
            if (Tex.TryGetValue(name, out var t) && t != null) return t;
            t = Resources.Load<Texture2D>("CardFace/" + name);
            Tex[name] = t;
            return t;
        }

        // Per character: text ink, keyword color, cost digit color.
        static Color Ink(CardDef d) => Pal.C(d.Owner == Owners.Mage ? "#f1e7e7" : "#1d2128");
        static string Kw(CardDef d) => d.Owner == Owners.Mage ? "#F3C75B" : "#8A5C08";
        static Color OrbInk(CardDef d) => Pal.C(d.Owner == Owners.Mage ? "#fff4f4" : "#2a1d06");
        static Color BandInk(string rarity) => Pal.C(rarity == "uncommon" ? "#ffffff" : rarity == "rare" ? "#2a1d06" : "#f4f5f7");

        public static VisualElement Build(CardInfo info, bool ghost, bool zoom = false)
        {
            var def = info.Def;
            float k = W / Bake; // CSS px per baked px
            var el = new VisualElement { name = "card", userData = info };
            el.AddToClassList("card");
            el.AddToClassList("card--" + def.Owner);
            el.AddToClassList("is-" + def.Rarity);
            el.style.width = W;
            el.style.height = W * 1.4f;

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

            // The frame: fill, grain, ornament and edge shading, all in one image.
            var face = Box("card__face", 0f, 0f, W, W * 1.4f);
            face.style.backgroundImage = T("frame_" + def.Owner);
            el.Add(face);

            // Picture window: the upper half.
            var art = Box("card__art", W * 0.065f, W * 0.065f, W * 0.87f, W * 0.6f);
            art.style.backgroundImage = def.Art != null ? T("Art/" + def.Id) : T("emblem_" + (def.Tags.Length > 0 ? def.Tags[0] : "arrow"));
            Radius(art, W * 0.05f);
            face.Add(art);

            // Name ribbon across the middle, the name set along its arch.
            float pad = 12f * k;
            var banner = Box("card__banner", -W * 0.05f - pad, W * 0.565f - pad, 519f * k, 132f * k);
            banner.style.backgroundImage = T("ribbon_" + def.Rarity);
            face.Add(banner);
            ArcName(banner, def, pad);

            // Text: two lines, centered between the ribbon's lower edge and the bottom.
            var text = Box("card__text", W * 0.07f, W * 0.718f, W * 0.86f, W * (1.4f - 0.718f));
            text.style.paddingTop = text.style.paddingBottom = W * 0.04f;
            var lines = def.Text.Split('\n');
            for (int i = 0; i < lines.Length; i++)
            {
                var line = MakeLabel(Highlight(lines[i], def), "card__line", i == 0 ? "w-600" : null);
                if (i > 0) line.AddToClassList("card__line--2");
                float fs = W * (i == 0 ? 0.084f : 0.07f);
                line.style.fontSize = fs;
                line.style.color = Ink(def);
                if (i > 0) { line.style.marginTop = W * 0.025f; line.style.opacity = 0.85f; }
                // Small view: at most two lines each (the zoomed card shows everything).
                if (!zoom) { line.style.maxHeight = fs * 1.3f * 2f; line.style.overflow = Overflow.Hidden; }
                text.Add(line);
            }
            face.Add(text);

            // Cost gem.
            float orbSize = 106f * k, orbInset = 10f * k;
            var orb = Box("card__orb", -W * 0.04f - orbInset, -W * 0.04f - orbInset, orbSize, orbSize);
            orb.style.backgroundImage = T("orb_" + def.Owner);
            var cost = MakeLabel(info.Cost.ToString(), "card__cost-num", "w-800");
            cost.style.position = Position.Absolute;
            cost.style.left = cost.style.top = orbInset;
            cost.style.width = cost.style.height = 85.5f * k;
            cost.style.fontSize = W * 0.1f;
            // Text centers its line box, not the digit: move the digit's ink onto the gem's center.
            var ink = InkOffset(UiFonts.Font("w-800"), info.Cost.ToString(), W * 0.1f);
            cost.style.translate = new Translate(-ink.x, -ink.y);
            cost.style.color = info.Cost < def.Cost ? Pal.C("#7be08c") : info.Cost > def.Cost ? Pal.C("#ff8f86") : OrbInk(def);
            orb.Add(cost);
            el.Add(orb);

            if (info.Order >= 0)
            {
                var order = MakeLabel((info.Order + 1).ToString(), "card__badge", "card__order", "w-700");
                el.Add(order);
            }

            UiFonts.Apply(el);
            return el;
        }

        static VisualElement Box(string cls, float x, float y, float w, float h)
        {
            var b = new VisualElement { pickingMode = PickingMode.Ignore };
            b.AddToClassList(cls);
            b.style.position = Position.Absolute;
            b.style.left = x;
            b.style.top = y;
            b.style.width = w;
            b.style.height = h;
            return b;
        }

        static void Radius(VisualElement e, float r) =>
            e.style.borderTopLeftRadius = e.style.borderTopRightRadius = e.style.borderBottomLeftRadius = e.style.borderBottomRightRadius = r;

        // ---------- The name along the ribbon's arch ----------

        // The arch the name follows, in the ribbon SVG's units (viewBox 220 x 48):
        // M22 29 Q110 9 198 29. The baked ribbon draws that viewBox at 2.25x, offset by
        // the drop-shadow padding.
        static readonly Vector2 A0 = new Vector2(22, 29), A1 = new Vector2(110, 9), A2 = new Vector2(198, 29);

        static Vector2 ArcAt(float t)
        {
            float u = 1f - t;
            return u * u * A0 + 2f * u * t * A1 + t * t * A2;
        }

        static void ArcName(VisualElement banner, CardDef def, float pad)
        {
            string name = def.IsUpgraded && def.Name.EndsWith("+") ? def.Name.Substring(0, def.Name.Length - 1) : def.Name;
            string text = name + (def.IsUpgraded ? "+" : "");
            float unit = 2.25f * (W / Bake); // CSS px per SVG unit
            // CJK glyphs are about twice as wide as Latin ones, so they count double for the size.
            int width = 0;
            foreach (char ch in name) width += ch >= 0x2E80 ? 2 : 1;
            float sizeSvg = width > 17 ? 12.5f : width > 13 ? 13.5f : 15f;
            float fontPx = sizeSvg * unit;
            var font = UiFonts.Font("w-800");

            // Glyph advances (font units scaled to px), with letter-spacing 0.02em.
            var adv = new float[text.Length];
            float total = 0f;
            for (int i = 0; i < text.Length; i++)
            {
                adv[i] = Advance(font, text[i], fontPx) + fontPx * 0.02f;
                total += adv[i];
            }

            // The arch as a polyline with cumulative length, to place glyphs by distance.
            const int N = 64;
            var pts = new Vector2[N + 1];
            var len = new float[N + 1];
            for (int i = 0; i <= N; i++)
            {
                pts[i] = ArcAt(i / (float)N);
                if (i > 0) len[i] = len[i - 1] + Vector2.Distance(pts[i - 1], pts[i]);
            }
            float s = (len[N] - total / unit) / 2f; // centered (text-anchor: middle)

            var ink = BandInk(def.Rarity);
            var plus = def.Rarity == "common" ? Pal.C("#b3550f") : Pal.C(GameConfig.Palette.Accent);
            for (int i = 0; i < text.Length; i++)
            {
                float mid = s + adv[i] / unit / 2f;
                s += adv[i] / unit;
                int j = 1;
                while (j < N && len[j] < mid) j++;
                float f = Mathf.InverseLerp(len[j - 1], len[j], mid);
                Vector2 p = Vector2.Lerp(pts[j - 1], pts[j], f);
                Vector2 d = pts[j] - pts[j - 1];
                float angle = Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg;

                var g = MakeLabel(text[i].ToString(), "card__glyph", "w-800");
                float gw = fontPx * 1.4f, gh = fontPx * 1.6f;
                g.style.position = Position.Absolute;
                g.style.left = pad + p.x * unit - gw / 2f;
                g.style.top = pad + p.y * unit - gh / 2f;
                g.style.width = gw;
                g.style.height = gh;
                g.style.fontSize = fontPx;
                g.style.color = def.IsUpgraded && i == text.Length - 1 ? plus : ink;
                g.style.rotate = new Rotate(angle);
                banner.Add(g);
            }
        }

        // How far the ink of `s` sits from the center of its line box (x right, y down), in px.
        static Vector2 InkOffset(FontAsset font, string s, float px)
        {
            if (font == null || string.IsNullOrEmpty(s)) return Vector2.zero;
            var fi = font.faceInfo;
            float u = px / fi.pointSize * fi.scale;
            float pen = 0f, left = float.MaxValue, right = float.MinValue, top = float.MinValue, bottom = float.MaxValue;
            foreach (char c in s)
            {
                if (!font.TryGetGlyphIndex(c, out uint index) || !font.TryGetGlyphMetrics(index, out var m)) return Vector2.zero;
                left = Mathf.Min(left, pen + m.horizontalBearingX);
                right = Mathf.Max(right, pen + m.horizontalBearingX + m.width);
                top = Mathf.Max(top, m.horizontalBearingY);
                bottom = Mathf.Min(bottom, m.horizontalBearingY - m.height);
                pen += m.horizontalAdvance;
            }
            float dx = (left + right) / 2f - pen / 2f;
            float dy = (fi.ascentLine + fi.descentLine) / 2f - (top + bottom) / 2f;
            return new Vector2(dx, dy) * u;
        }

        static float Advance(FontAsset font, char c, float px)
        {
            if (font != null)
            {
                if (font.TryGetGlyphIndex(c, out uint index) && font.TryGetGlyphMetrics(index, out var m))
                    return m.horizontalAdvance * px / font.faceInfo.pointSize * font.faceInfo.scale;
            }
            // Chinese comes from the fallback font (PuHuiTi), so measure it there.
            var cjk = UiFonts.Cjk;
            if (cjk != null && cjk.TryGetGlyphIndex(c, out uint ci) && cjk.TryGetGlyphMetrics(ci, out var cm))
                return cm.horizontalAdvance * px / cjk.faceInfo.pointSize * cjk.faceInfo.scale;
            return px * (c == ' ' ? 0.3f : c >= 0x2E80 ? 1f : 0.58f);
        }

        // ---------- Text ----------

        // Keywords are bold, in the character's keyword color. Chinese has no word boundaries,
        // so there the name is matched as is.
        static string Highlight(string line, CardDef def)
        {
            foreach (var k in Cards.Keywords)
            {
                string pattern = Lang.Zh ? Regex.Escape(k.Name) : $@"\b{Regex.Escape(k.Name)}\b";
                line = Regex.Replace(line, pattern, $"<b><color={Kw(def)}>{k.Name}</color></b>");
            }
            return line;
        }

        // Beside a zoomed card: a box with its tags (character, direction, type) as chips,
        // then one box per keyword. Sized in card units (font 0.47em, width 12em of that).
        public static VisualElement KeywordPanel(CardDef def)
        {
            float f = W / 10f * 0.47f;
            var panel = new VisualElement { pickingMode = PickingMode.Ignore };
            panel.AddToClassList("card__kw");
            panel.style.width = f * 12f;

            // Tags: padding 0.5em, chips 0.35em apart (their right/bottom margins, so the
            // last row's margin comes off the bottom padding).
            var tags = KwBox(f);
            tags.AddToClassList("card__kw-tags");
            tags.style.paddingLeft = tags.style.paddingTop = f * 0.5f;
            tags.style.paddingRight = f * 0.5f;
            tags.style.paddingBottom = f * 0.15f;
            var all = new List<string> { def.Owner };
            all.AddRange(def.Tags);
            all.Add(def.Type);
            foreach (var t in all)
            {
                var chip = MakeLabel(Lang.Tr("tag." + t).ToUpperInvariant(), "card__kw-tag", "w-700");
                chip.style.fontSize = f * 0.9f;
                chip.style.marginRight = chip.style.marginBottom = f * 0.35f;
                tags.Add(chip);
            }
            panel.Add(tags);

            foreach (var id in def.Keywords)
            {
                var k = Cards.Keyword(id);
                if (k == null) continue;
                var box = KwBox(f);
                box.style.marginTop = f * 0.45f;
                var name = MakeLabel(k.Name, "card__kw-name", "w-700");
                name.style.fontSize = f * 1.1f;
                var text = MakeLabel(k.Text, "card__kw-text", null);
                text.style.fontSize = f;
                box.Add(name);
                box.Add(text);
                panel.Add(box);
            }
            UiFonts.Apply(panel);
            return panel;
        }

        static VisualElement KwBox(float f)
        {
            var b = new VisualElement { pickingMode = PickingMode.Ignore };
            b.AddToClassList("card__kw-box");
            b.style.paddingLeft = b.style.paddingRight = f * 0.65f;
            b.style.paddingTop = b.style.paddingBottom = f * 0.55f;
            Radius(b, f * 0.6f);
            return b;
        }

        public static int UidOf(VisualElement el) => (el.userData as CardInfo)?.Uid ?? -1;

        // Played on its own, not as part of the queue.
        public static void RemoveOrderBadge(VisualElement el)
        {
            el.Query(className: "card__order").ToList().ForEach(b => b.RemoveFromHierarchy());
        }

        static void AddShadow(VisualElement el, string cls, float offsetY, float blur, float alpha)
        {
            var s = new SoftShadow(offsetY, blur, alpha, W * 0.09f);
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
