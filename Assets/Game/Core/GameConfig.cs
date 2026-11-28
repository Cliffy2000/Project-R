// All tunable numbers live here: rules, cards, waves, animation timings,
// field layout and the color palette. Mirrors data.js plus the constants
// scattered through the HTML prototype's scene/board/drag/main/style files.
// Plain C#, no engine types, so the rules can run (and be tested) anywhere.

using System;
using System.Collections.Generic;
using Unity.Scripting.LifecycleManagement;

namespace AdvDeck.Core
{
    // Constant data: nothing here changes at runtime, so nothing needs resetting between play sessions.
    [NoAutoStaticsCleanup]
    public static class GameConfig
    {
        // ---------- Rules (data.js RULES) ----------
        public static class Rules
        {
            public const int HandSize = 6;
            public const int ActionPoints = 4;
            public const int RoundsPerWave = 3;
            public const int TokensPerUnusedRound = 1;
        }

        // ---------- Cards (data.js CARDS) ----------
        public sealed class CardDef
        {
            public string Id;
            public string Name;
            public int Cost;
            public string Text;
            public Action<PlayContext> Play;
        }

        public static readonly Dictionary<string, CardDef> Cards = new Dictionary<string, CardDef>
        {
            ["strike"] = new CardDef
            {
                Id = "strike",
                Name = "Strike",
                Cost = 1,
                Text = "Deal 1 damage.",
                Play = ctx => ctx.Deal(1),
            },
        };

        public static readonly string[] StarterDeck = Repeat("strike", 12);

        // ---------- Waves (data.js WAVES) ----------
        // Filler cards cap damage at 4 per round, 12 per wave.
        public sealed class WaveDef
        {
            public string Name;
            public int Hp;
            public int Reward;
            public bool Boss;
        }

        public static readonly WaveDef[] Waves =
        {
            new WaveDef { Name = "Minion", Hp = 8, Reward = 3, Boss = false },
            new WaveDef { Name = "Minion", Hp = 8, Reward = 3, Boss = false },
            new WaveDef { Name = "Boss", Hp = 11, Reward = 6, Boss = true },
        };

        // ---------- Animation timing (ms, before the speed factor) ----------
        public static class Timing
        {
            public const float FastFactor = 0.5f;      // settings.js FAST_FACTOR

            // main.js
            public const float SequenceBeatMs = 100f;  // pause after each card lands in a sequence
            // Sequence cards fly from their hand slot to a spot near the screen center
            // (random offset within +/- spread so they don't stack exactly), then drop there.
            public const float SequenceFlyMs = 220f;
            public const float SequenceSpreadXPx = 40f;
            public const float SequenceSpreadYPx = 24f;

            // board.js
            public const float HoldMs = 550f;          // rest after touchdown before going to the pile
            public const float SweepMs = 340f;
            public const float SweepStaggerMs = 70f;
            public const float SweepScale = 0.12f;
            public const float SweepOpacity = 0.3f;

            // drag.js
            public const float DragThresholdPx = 6f;
            public const float ReturnMs = 240f;        // ghost removed after this
            public const float ReturnTransitionMs = 220f;
            public const float HandDropMarginPx = 8f;  // ui.js canDrop

            // ui.js / style.css keyframe animations
            public const float DamageStaggerMs = 90f;
            public const float FlinchMs = 280f;
            public const float FloaterMs = 800f;
            public const float BumpMs = 300f;
            public const float BobMs = 400f;
            public const float UnitFadeMs = 500f;
            public const float UnitFadeDelayMs = 350f;
            public const float OnBoardShadowMs = 150f;

            // scene.js
            public const float WalkMs = 1600f;
        }

        // ---------- Card drop physics (panel px and seconds of simulated time) ----------
        // A played card falls onto the table under gravity, bounces with restitution and
        // settles in about 0.2 s. Fast mode runs the simulation clock faster (Speed.Factor).
        public static class Drop
        {
            public const float HeightPx = 16f;          // the table is this far below where the card is put down
            public const float GravityPx = 3200f;       // px/s^2: a 16 px fall from rest takes 0.1 s
            public const float Restitution = 0.35f;     // share of impact speed kept by each bounce
            public const float AirDamping = 1.5f;       // 1/s, linear drag while airborne
            public const float RestSpeedPx = 30f;       // impacts slower than this stop the card
            public const float StepSec = 1f / 240f;     // fixed integration step
            public const float MaxInheritDownPx = 600f; // cap on the drag release velocity a card keeps
            public const float MaxInheritUpPx = 300f;
            public const float VelocityWindowSec = 0.06f; // pointer velocity smoothing window
        }

        // ---------- 2.5D field layout (scene.js) ----------
        [NoAutoStaticsCleanup]
        public static class Field
        {
            public const float CamHeight = 2f;
            public const float PathNear = 8.6f;
            public const float PathFar = 12.2f;
            public const float Spacing = 7f;          // world units between waves
            public const float PartyOffset = -7f;     // party anchor relative to the current enemy
            public const float CamOffset = -3.5f;     // camera x relative to the current enemy
            public const float HorizonFrac = 0.38f;   // horizon = H * 0.38
            public const float FocalFrac = 1.4f;      // f = H * 1.4
            public const float FocalXMaxFrac = 0.78f; // fx = min(f, W * 0.78)

            public const float EnemyDepth = 10.2f;
            public const float MinionHeight = 1.3f;
            public const float BossHeight = 2.2f;

            public const int DetailSeed = 7;
            public const int DetailCount = 340;

            public sealed class PartyMember
            {
                public string Label;
                public string Glyph;
                public float Dx;
                public float Depth;
                public float Height;
            }

            public static readonly PartyMember[] Party =
            {
                new PartyMember { Label = "Elf", Glyph = "E", Dx = 0f, Depth = 9.4f, Height = 1.5f },
                new PartyMember { Label = "Mage", Glyph = "M", Dx = -1.6f, Depth = 10.8f, Height = 1.5f },
            };
        }

        // ---------- Palette (style.css :root tokens) ----------
        public static class Palette
        {
            public const string Bg = "#0e0f12";
            public const string Text = "#ecebe8";
            public const string Muted = "#a3a8b0";
            public const string Accent = "#f2a65a";
            public const string AccentSoft = "#f2a65a47"; // rgba(242,166,90,0.28)
            public const string Card = "#f4f2ee";
            public const string CardText = "#1b1c1f";

            public const string SkyTop = "#8da3b3";
            public const string SkyBottom = "#d3d9d3";
            public const string HillFar = "#a8b6b4";
            public const string HillMid = "#93a597";
            public const string HillNear = "#809582";
            public const string GroundFar = "#a3b18f";
            public const string GroundNear = "#86996f";
            public const string Path = "#cdbf9e";
            public const string PathEdge = "#b9aa87";
            public const string Stone = "#b3ad9d";
            public const string Tuft = "#6c8160";

            public const string Ally = "#f1efe9";
            public const string AllyText = "#2a2c30";
            public const string Enemy = "#3c424b";
            public const string UnitLabel = "#181a1eb8"; // rgba(24,26,30,0.72)
            public const string UnitShadow = "#141812";  // rgba(20,24,18, 0.38 -> 0)
            public const float UnitShadowAlpha = 0.38f;
        }

        static string[] Repeat(string id, int n)
        {
            var a = new string[n];
            for (int i = 0; i < n; i++) a[i] = id;
            return a;
        }
    }
}
