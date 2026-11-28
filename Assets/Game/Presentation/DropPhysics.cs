// Fixed-timestep physics for a card put down on the table: gravity, an impact with
// restitution, air damping and a rest threshold, in UI panel pixels.
//
// Why not Unity's physics engine: the cards are UI Toolkit elements in panel pixels,
// the motion is one axis, and the drop has to scale with Fast mode. A proxy Rigidbody
// would need a world/panel mapping, would step at the global fixed timestep (50 Hz is
// only ~10 steps for a 0.2 s drop) and could only be sped up through Time.timeScale,
// which affects everything. A small deterministic integrator stepping at 240 Hz of
// simulated time gives the same result at any frame rate and scales cleanly.

using D = AdvDeck.Core.GameConfig.Drop;

namespace AdvDeck.Presentation
{
    public sealed class DropPhysics
    {
        public float Y;          // px below the starting point (down is positive)
        public float V;          // px/s
        public bool Touched;     // has hit the table at least once
        public bool Settled;     // resting on the table
        public int Bounces;
        public float SimTime;

        float _accum;

        public DropPhysics(float initialVelocity)
        {
            V = UnityEngine.Mathf.Clamp(initialVelocity, -D.MaxInheritUpPx, D.MaxInheritDownPx);
        }

        // Advances by simDt seconds of simulated time; returns true on the first touchdown.
        public bool Advance(float simDt)
        {
            bool touchedNow = false;
            _accum += simDt;
            while (_accum >= D.StepSec && !Settled)
            {
                _accum -= D.StepSec;
                SimTime += D.StepSec;
                V += D.GravityPx * D.StepSec;
                V *= 1f - D.AirDamping * D.StepSec;
                Y += V * D.StepSec;
                if (Y >= D.HeightPx)
                {
                    Y = D.HeightPx;
                    if (!Touched) { Touched = true; touchedNow = true; }
                    if (V < D.RestSpeedPx)
                    {
                        V = 0f;
                        Settled = true;
                    }
                    else
                    {
                        V = -V * D.Restitution;
                        Bounces++;
                    }
                }
            }
            return touchedNow;
        }
    }
}
