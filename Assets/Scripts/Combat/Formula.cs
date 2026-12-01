// Formulas: the small expression language card, keyword and relic data is written in
// (Data/combat_settings.json, _names, lists what they can read). Parsed once when the data
// loads (a mistake fails there, with where it is), then worked out as often as needed.
// Parsed by hand, never run as code, so data files can't do anything but arithmetic.
//
//   numbers      2  0.5
//   names        d  per  combo  streak ...
//   arithmetic   + - * / %   unary -
//   comparison   == != < <= > >=   (true is 1, false is 0)
//   logic        && || !
//   functions    floor ceil round abs min max  if(condition, then, else)
//   brackets     ( )
//
// e.g. "d + floor(combo / per)"   "hits % every == every - 1"

using System;
using System.Collections.Generic;
using System.Globalization;

public sealed class Formula
{
    // Whatever a formula reads its names from.
    public interface IReader
    {
        double Read(string name);
    }

    public string Source { get; }
    public IReadOnlyCollection<string> Names => _names;

    readonly Node _root;
    readonly HashSet<string> _names = new();

    Formula(string source, Node root)
    {
        Source = source;
        _root = root;
        root.CollectNames(_names);
    }

    // A number stays a number; anything else is parsed. Throws with `where` on a mistake.
    public static Formula Parse(string source, string where)
    {
        try { return new Formula(source, new Parser(source).ParseAll()); }
        catch (FormatException e) { throw new FormatException($"{where}: formula \"{source}\": {e.Message}"); }
    }

    public static Formula Constant(double value) =>
        new Formula(value.ToString(CultureInfo.InvariantCulture), new Num(value));

    public double Eval(IReader reader) => _root.Eval(reader);

    // A whole number (rounded down), for counts and damage.
    public int EvalInt(IReader reader) => (int)Math.Floor(_root.Eval(reader) + 1e-9);

    public bool IsConstant => _root is Num;

    // ---------- The tree ----------

    abstract class Node
    {
        public abstract double Eval(IReader r);
        public virtual void CollectNames(HashSet<string> into) { }
    }

    sealed class Num : Node
    {
        readonly double _v;
        public Num(double v) => _v = v;
        public override double Eval(IReader r) => _v;
    }

    sealed class Name : Node
    {
        readonly string _name;
        public Name(string name) => _name = name;
        public override double Eval(IReader r) => r.Read(_name);
        public override void CollectNames(HashSet<string> into) => into.Add(_name);
    }

    sealed class Unary : Node
    {
        readonly char _op; readonly Node _a;
        public Unary(char op, Node a) { _op = op; _a = a; }
        public override double Eval(IReader r) => _op == '-' ? -_a.Eval(r) : (_a.Eval(r) != 0 ? 0 : 1);
        public override void CollectNames(HashSet<string> into) => _a.CollectNames(into);
    }

    sealed class Binary : Node
    {
        readonly string _op; readonly Node _a, _b;
        public Binary(string op, Node a, Node b) { _op = op; _a = a; _b = b; }
        public override void CollectNames(HashSet<string> into) { _a.CollectNames(into); _b.CollectNames(into); }
        public override double Eval(IReader r)
        {
            if (_op == "&&") return _a.Eval(r) != 0 && _b.Eval(r) != 0 ? 1 : 0;
            if (_op == "||") return _a.Eval(r) != 0 || _b.Eval(r) != 0 ? 1 : 0;
            double a = _a.Eval(r), b = _b.Eval(r);
            switch (_op)
            {
                case "+": return a + b;
                case "-": return a - b;
                case "*": return a * b;
                case "/": return b == 0 ? 0 : a / b;
                case "%": return b == 0 ? 0 : a % b;
                case "==": return Math.Abs(a - b) < 1e-9 ? 1 : 0;
                case "!=": return Math.Abs(a - b) < 1e-9 ? 0 : 1;
                case "<": return a < b ? 1 : 0;
                case "<=": return a <= b ? 1 : 0;
                case ">": return a > b ? 1 : 0;
                case ">=": return a >= b ? 1 : 0;
            }
            throw new InvalidOperationException(_op);
        }
    }

    sealed class Call : Node
    {
        readonly string _f; readonly Node[] _args;
        public Call(string f, Node[] args) { _f = f; _args = args; }
        public override void CollectNames(HashSet<string> into) { foreach (var a in _args) a.CollectNames(into); }
        public override double Eval(IReader r)
        {
            switch (_f)
            {
                case "if": return _args[0].Eval(r) != 0 ? _args[1].Eval(r) : _args[2].Eval(r);
                case "floor": return Math.Floor(_args[0].Eval(r));
                case "ceil": return Math.Ceiling(_args[0].Eval(r));
                case "round": return Math.Round(_args[0].Eval(r), MidpointRounding.AwayFromZero);
                case "abs": return Math.Abs(_args[0].Eval(r));
                case "min": { double m = _args[0].Eval(r); for (int i = 1; i < _args.Length; i++) m = Math.Min(m, _args[i].Eval(r)); return m; }
                case "max": { double m = _args[0].Eval(r); for (int i = 1; i < _args.Length; i++) m = Math.Max(m, _args[i].Eval(r)); return m; }
            }
            throw new InvalidOperationException(_f);
        }
    }

    // ---------- Parsing (precedence climbing) ----------

    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup] // fixed tables, never changed
    sealed class Parser
    {
        static readonly string[][] Levels =
        {
            new[] { "||" }, new[] { "&&" }, new[] { "==", "!=" }, new[] { "<", "<=", ">", ">=" },
            new[] { "+", "-" }, new[] { "*", "/", "%" },
        };
        static readonly Dictionary<string, (int min, int max)> Functions = new()
        {
            ["if"] = (3, 3), ["floor"] = (1, 1), ["ceil"] = (1, 1), ["round"] = (1, 1), ["abs"] = (1, 1),
            ["min"] = (1, 99), ["max"] = (1, 99),
        };

        readonly List<(char kind, string text)> _tokens = new(); // kind: n(umber), a(name), o(perator)
        int _p;

        public Parser(string src)
        {
            int i = 0;
            while (i < src.Length)
            {
                char c = src[i];
                if (char.IsWhiteSpace(c)) { i++; continue; }
                if (char.IsDigit(c) || c == '.')
                {
                    int j = i; while (j < src.Length && (char.IsDigit(src[j]) || src[j] == '.')) j++;
                    _tokens.Add(('n', src.Substring(i, j - i))); i = j;
                }
                else if (char.IsLetter(c) || c == '_')
                {
                    int j = i; while (j < src.Length && (char.IsLetterOrDigit(src[j]) || src[j] == '_')) j++;
                    _tokens.Add(('a', src.Substring(i, j - i))); i = j;
                }
                else
                {
                    string two = i + 1 < src.Length ? src.Substring(i, 2) : "";
                    if (two is "==" or "!=" or "<=" or ">=" or "&&" or "||") { _tokens.Add(('o', two)); i += 2; }
                    else if ("+-*/%<>!(),".IndexOf(c) >= 0) { _tokens.Add(('o', c.ToString())); i++; }
                    else throw new FormatException($"unexpected \"{c}\"");
                }
            }
        }

        public Node ParseAll()
        {
            var node = Level(0);
            if (_p < _tokens.Count) throw new FormatException($"unexpected \"{_tokens[_p].text}\"");
            return node;
        }

        bool IsOp(string op) => _p < _tokens.Count && _tokens[_p].kind == 'o' && _tokens[_p].text == op;

        void Expect(string op)
        {
            if (!IsOp(op)) throw new FormatException($"expected \"{op}\"");
            _p++;
        }

        Node Level(int n)
        {
            if (n == Levels.Length) return UnaryNode();
            var left = Level(n + 1);
            while (_p < _tokens.Count && _tokens[_p].kind == 'o' && Array.IndexOf(Levels[n], _tokens[_p].text) >= 0)
            {
                string op = _tokens[_p++].text;
                left = new Binary(op, left, Level(n + 1));
            }
            return left;
        }

        Node UnaryNode()
        {
            if (IsOp("-")) { _p++; return new Unary('-', UnaryNode()); }
            if (IsOp("!")) { _p++; return new Unary('!', UnaryNode()); }
            return Primary();
        }

        Node Primary()
        {
            if (_p >= _tokens.Count) throw new FormatException("unexpected end");
            var (kind, text) = _tokens[_p++];
            if (kind == 'n')
            {
                if (!double.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out double v))
                    throw new FormatException($"bad number \"{text}\"");
                return new Num(v);
            }
            if (kind == 'o' && text == "(") { var e = Level(0); Expect(")"); return e; }
            if (kind == 'a')
            {
                if (!IsOp("(")) return new Name(text);
                _p++;
                var args = new List<Node>();
                if (!IsOp(")")) { args.Add(Level(0)); while (IsOp(",")) { _p++; args.Add(Level(0)); } }
                Expect(")");
                if (!Functions.TryGetValue(text, out var count)) throw new FormatException($"unknown function \"{text}\"");
                if (args.Count < count.min || args.Count > count.max) throw new FormatException($"{text}() takes {(count.min == count.max ? count.min.ToString() : $"{count.min} or more")} arguments");
                return new Call(text, args.ToArray());
            }
            throw new FormatException($"unexpected \"{text}\"");
        }
    }
}
