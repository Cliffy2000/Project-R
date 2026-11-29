// Formulas (js/cards/formula.js): the small expression language card, relic and keyword
// effects are written in. Parsed once into a tree, evaluated against an environment each
// time; parsed by hand, so the data files can't run code. Same grammar as the web version:
//
//   numbers 2 0.5 · strings 'arrow' · names d per combo color ... · + - * / % · unary -
//   == != < <= > >= (true is 1, false is 0) · && || ! · floor ceil round abs min max
//   if(cond, then, else) · owned('card_id') · ( )
//
// Numbers are doubles, as in JavaScript; round() rounds .5 up like Math.round.

using System;
using System.Collections.Generic;
using System.Globalization;
using Unity.Scripting.LifecycleManagement;

namespace AdvDeck.Core
{
    // What a formula can read: names (number or string; null when unknown) and owned('id').
    public interface IFormulaEnv
    {
        object Get(string name);
        int Owned(string id);
    }

    [NoAutoStaticsCleanup] // read-only operator and function tables
    public sealed class Formula
    {
        public readonly string Src;
        public readonly HashSet<string> Names = new HashSet<string>();
        readonly Node _tree;
        readonly string _where;

        Formula(string src, Node tree, string where)
        {
            Src = src; _tree = tree; _where = where;
            Collect(tree);
        }

        // A formula from data: a string, or a number standing for itself.
        public static Formula Compile(object src, string where = "")
        {
            string text = src is string s ? s : Convert.ToDouble(src, CultureInfo.InvariantCulture).ToString(CultureInfo.InvariantCulture);
            try { return new Formula(text, new Parser(Tokenize(text)).Parse(), where); }
            catch (FormulaException e) { throw new FormulaException($"Formula \"{text}\"{(where != "" ? $" in {where}" : "")}: {e.Message}"); }
        }

        public object Eval(IFormulaEnv env)
        {
            try { return Evaluate(_tree, env); }
            catch (FormulaException e) { throw new FormulaException($"Formula \"{Src}\"{(_where != "" ? $" in {_where}" : "")}: {e.Message}"); }
        }

        public double Number(IFormulaEnv env) => ToD(Eval(env));
        public bool Truthy(IFormulaEnv env) => IsTrue(Eval(env));

        // ---------- Tree ----------

        sealed class Node
        {
            public string Kind;   // num str var neg not call bin
            public double Num;
            public string Str;    // string value, name, operator or function
            public Node A, B;
            public List<Node> Args;
        }

        void Collect(Node n)
        {
            if (n == null) return;
            if (n.Kind == "var") Names.Add(n.Str);
            Collect(n.A); Collect(n.B);
            if (n.Args != null) foreach (var a in n.Args) Collect(a);
        }

        // ---------- Tokens ----------

        struct Tok { public string T, V; public double N; }

        static List<Tok> Tokenize(string src)
        {
            var o = new List<Tok>();
            int i = 0;
            while (i < src.Length)
            {
                char c = src[i];
                if (char.IsWhiteSpace(c)) { i++; continue; }
                if (char.IsDigit(c) || c == '.')
                {
                    int j = i;
                    while (j < src.Length && (char.IsDigit(src[j]) || src[j] == '.')) j++;
                    o.Add(new Tok { T = "num", N = double.Parse(src.Substring(i, j - i), CultureInfo.InvariantCulture) });
                    i = j;
                }
                else if (char.IsLetter(c) || c == '_')
                {
                    int j = i;
                    while (j < src.Length && (char.IsLetterOrDigit(src[j]) || src[j] == '_')) j++;
                    o.Add(new Tok { T = "name", V = src.Substring(i, j - i) });
                    i = j;
                }
                else if (c == '\'' || c == '"')
                {
                    int j = src.IndexOf(c, i + 1);
                    if (j < 0) throw new FormulaException("unclosed string");
                    o.Add(new Tok { T = "str", V = src.Substring(i + 1, j - i - 1) });
                    i = j + 1;
                }
                else
                {
                    string two = i + 1 < src.Length ? src.Substring(i, 2) : "";
                    if (two == "==" || two == "!=" || two == "<=" || two == ">=" || two == "&&" || two == "||") { o.Add(new Tok { T = "op", V = two }); i += 2; }
                    else if ("+-*/%<>!(),".IndexOf(c) >= 0) { o.Add(new Tok { T = "op", V = c.ToString() }); i++; }
                    else throw new FormulaException($"unexpected \"{c}\"");
                }
            }
            return o;
        }

        // ---------- Parse (precedence climbing) ----------

        static readonly string[][] Binary =
        {
            new[] { "||" }, new[] { "&&" }, new[] { "==", "!=" }, new[] { "<", "<=", ">", ">=" }, new[] { "+", "-" }, new[] { "*", "/", "%" },
        };
        static readonly HashSet<string> Functions = new HashSet<string> { "floor", "ceil", "round", "abs", "min", "max", "if", "owned" };

        sealed class Parser
        {
            readonly List<Tok> _t;
            int _p;
            public Parser(List<Tok> t) { _t = t; }

            bool IsOp(string v) => _p < _t.Count && _t[_p].T == "op" && _t[_p].V == v;
            void Expect(string v) { if (!IsOp(v)) throw new FormulaException($"expected \"{v}\""); _p++; }

            public Node Parse()
            {
                var n = Level(0);
                if (_p < _t.Count) throw new FormulaException($"unexpected \"{_t[_p].V ?? _t[_p].N.ToString(CultureInfo.InvariantCulture)}\"");
                return n;
            }

            Node Level(int k)
            {
                if (k == Binary.Length) return Unary();
                var left = Level(k + 1);
                while (_p < _t.Count && _t[_p].T == "op" && Array.IndexOf(Binary[k], _t[_p].V) >= 0)
                {
                    string op = _t[_p++].V;
                    left = new Node { Kind = "bin", Str = op, A = left, B = Level(k + 1) };
                }
                return left;
            }

            Node Unary()
            {
                if (IsOp("-")) { _p++; return new Node { Kind = "neg", A = Unary() }; }
                if (IsOp("!")) { _p++; return new Node { Kind = "not", A = Unary() }; }
                return Primary();
            }

            Node Primary()
            {
                if (_p >= _t.Count) throw new FormulaException("unexpected end");
                var tok = _t[_p++];
                if (tok.T == "num") return new Node { Kind = "num", Num = tok.N };
                if (tok.T == "str") return new Node { Kind = "str", Str = tok.V };
                if (tok.T == "op" && tok.V == "(") { var e = Level(0); Expect(")"); return e; }
                if (tok.T == "name")
                {
                    if (!IsOp("(")) return new Node { Kind = "var", Str = tok.V };
                    _p++;
                    var args = new List<Node>();
                    if (!IsOp(")")) { args.Add(Level(0)); while (IsOp(",")) { _p++; args.Add(Level(0)); } }
                    Expect(")");
                    if (!Functions.Contains(tok.V)) throw new FormulaException($"unknown function \"{tok.V}\"");
                    if (tok.V == "if" && args.Count != 3) throw new FormulaException("if() takes 3 arguments");
                    return new Node { Kind = "call", Str = tok.V, Args = args };
                }
                throw new FormulaException($"unexpected \"{tok.V}\"");
            }
        }

        // ---------- Evaluate ----------

        static double ToD(object v) => v switch
        {
            double d => d,
            int i => i,
            null => throw new FormulaException("a value is missing"),
            _ => throw new FormulaException($"\"{v}\" is not a number"),
        };

        static bool IsTrue(object v) => v is string s ? s.Length > 0 : v != null && ToD(v) != 0;

        static object Evaluate(Node n, IFormulaEnv env)
        {
            switch (n.Kind)
            {
                case "num": return n.Num;
                case "str": return n.Str;
                case "var":
                {
                    var v = env.Get(n.Str);
                    if (v == null) throw new FormulaException($"unknown name \"{n.Str}\"");
                    return v is int i ? (double)i : v;
                }
                case "neg": return -ToD(Evaluate(n.A, env));
                case "not": return IsTrue(Evaluate(n.A, env)) ? 0.0 : 1.0;
                case "call":
                {
                    if (n.Str == "if") return IsTrue(Evaluate(n.Args[0], env)) ? Evaluate(n.Args[1], env) : Evaluate(n.Args[2], env);
                    if (n.Str == "owned") return (double)env.Owned(Evaluate(n.Args[0], env) as string);
                    var a = n.Args.ConvertAll(x => ToD(Evaluate(x, env)));
                    switch (n.Str)
                    {
                        case "floor": return Math.Floor(a[0]);
                        case "ceil": return Math.Ceiling(a[0]);
                        case "round": return Math.Floor(a[0] + 0.5);
                        case "abs": return Math.Abs(a[0]);
                        case "min": { double m = double.PositiveInfinity; foreach (var x in a) m = Math.Min(m, x); return m; }
                        case "max": { double m = double.NegativeInfinity; foreach (var x in a) m = Math.Max(m, x); return m; }
                    }
                    break;
                }
                case "bin":
                {
                    if (n.Str == "&&") return IsTrue(Evaluate(n.A, env)) && IsTrue(Evaluate(n.B, env)) ? 1.0 : 0.0;
                    if (n.Str == "||") return IsTrue(Evaluate(n.A, env)) || IsTrue(Evaluate(n.B, env)) ? 1.0 : 0.0;
                    var l = Evaluate(n.A, env);
                    var r = Evaluate(n.B, env);
                    if (n.Str == "==") return Equals(l is int li ? (double)li : l, r is int ri ? (double)ri : r) ? 1.0 : 0.0;
                    if (n.Str == "!=") return Equals(l is int li2 ? (double)li2 : l, r is int ri2 ? (double)ri2 : r) ? 0.0 : 1.0;
                    double x = ToD(l), y = ToD(r);
                    switch (n.Str)
                    {
                        case "+": return x + y;
                        case "-": return x - y;
                        case "*": return x * y;
                        case "/": return x / y;
                        case "%": return x % y;
                        case "<": return x < y ? 1.0 : 0.0;
                        case "<=": return x <= y ? 1.0 : 0.0;
                        case ">": return x > y ? 1.0 : 0.0;
                        case ">=": return x >= y ? 1.0 : 0.0;
                    }
                    break;
                }
            }
            throw new FormulaException("bad formula");
        }
    }

    public sealed class FormulaException : Exception
    {
        public FormulaException(string message) : base(message) { }
    }
}
